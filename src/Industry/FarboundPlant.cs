using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Farbound
{
    public sealed class FarboundPlant : PartModule
    {
        [KSPField(isPersistant = true)] public int workMode;
        [KSPField(isPersistant = true)] public double heatKj;
        [KSPField(isPersistant = true)] public double workUT = -1;
        [KSPField(guiActive = true, guiActiveEditor = true, guiName = "Industry")] public string activity = "Off";

        public override void OnStart(StartState state)
        {
            base.OnStart(state);
            if (part.partInfo == null || !IndustrialProcess.Catalog.ContainsKey(part.partInfo.name)) return;
            IndustrialUnit item = Snapshot();
            workMode = item.Mode;
            Events[nameof(Cycle)].active = item.Options.Length > 0;
            Events[nameof(StopPlant)].active = item.Options.Length > 0;
            activity = item.Active == null ? item.State : item.Active.Name;
        }

        internal IndustrialUnit Snapshot() => new IndustrialUnit(part.partInfo.name, workMode, heatKj, workUT);

        [KSPEvent(guiName = "Next industrial process", guiActive = true, guiActiveEditor = true)]
        public void Cycle()
        {
            IndustrialUnit unit = Snapshot();
            Select((unit.Mode + 1) % (unit.Options.Length + 1));
        }

        [KSPEvent(guiName = "Stop industrial process", guiActive = true, guiActiveEditor = true)]
        public void StopPlant() => Select(0);

        internal void Select(int mode)
        {
            if (HighLogic.LoadedSceneIsFlight && vessel != null)
            {
                if (!IndustrySimulation.CanRun(vessel)) return;
                IndustrySimulation.Run(vessel, Planetarium.GetUniversalTime());
            }
            workMode = mode;
            IndustrialUnit item = Snapshot();
            activity = item.Active == null ? item.State : item.Active.Name;
            if (!HighLogic.LoadedSceneIsEditor || EditorLogic.fetch == null) return;
            GameEvents.onEditorShipModified.Fire(EditorLogic.fetch.ship);
            EditorLogic.fetch.SetBackup();
        }
    }

    // One inventory per physical vessel. No static per-save cache survives
    // docking, staging or a quickload. Plant clocks and heat live on the parts.
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public sealed class IndustrySimulation : MonoBehaviour
    {
        private float nextReal;
        private double nextUT;

        internal static bool CanRun(Vessel vessel)
        {
            // Physical production follows the active pilot in multiplayer.
            // Never write unloaded copies of another client's vessel.
            bool online = LunaRelay.GuestMode || (LunaRelay.Current != null && LunaRelay.Current.Available);
            return !online || (vessel == FlightGlobals.ActiveVessel && vessel.loaded && vessel.IsControllable && LunaRelay.CanControl(vessel));
        }

        private void Update()
        {
            if (!FlightGlobals.ready || FlightGlobals.Vessels == null || FlightGlobals.ActiveVessel == null) return;
            double now = Planetarium.GetUniversalTime();
            float real = Time.realtimeSinceStartup;
            if (real < nextReal && now < nextUT) return;
            nextReal = real + .5f;
            nextUT = now + 60;
            foreach (Vessel vessel in FlightGlobals.Vessels)
                if (vessel != null && vessel.mainBody != null && !vessel.isEVA && vessel.state != Vessel.State.DEAD &&
                    CanRun(vessel)) Run(vessel, now);
        }

        private static double Number(ConfigNode node, string key, double fallback)
        {
            double value;
            return double.TryParse(node.GetValue(key), NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                ? value : fallback;
        }

        internal static void Environment(Vessel vessel, IndustrialSite site)
        {
            site.Away = !vessel.mainBody.isHomeWorld && !vessel.mainBody.isStar;
            site.Landed = vessel.situation == Vessel.Situations.LANDED;
            site.Water = vessel.situation == Vessel.Situations.SPLASHED;
            site.Shade = vessel.loaded && !vessel.directSunlight;
            double pressure = vessel.mainBody.atmosphere
                ? vessel.mainBody.GetPressure(Math.Max(0, vessel.altitude)) : 0;
            site.Pressure = pressure > 0 && pressure < 1e10 ? pressure : 0;
            if (!site.Landed || ResourceMap.Instance == null) return;
            var query = new AbundanceRequest
            {
                BodyId = vessel.mainBody.flightGlobalsIndex, ResourceName = "Ore",
                ResourceType = HarvestTypes.Planetary, Latitude = vessel.latitude,
                Longitude = vessel.longitude, Altitude = vessel.altitude, CheckForLock = false
            };
            double ore = ResourceMap.Instance.GetAbundance(query);
            site.Ore = ore > 0 && ore <= 1 ? ore : 0;
        }

        internal static void Run(Vessel vessel, double now)
        {
            IndustrialGrid grid = null;
            List<Action> links = null;
            if (vessel.loaded)
            {
                foreach (Part p in vessel.parts)
                {
                    if (p == null || p.partInfo == null || !IndustrialProcess.Catalog.ContainsKey(p.partInfo.name)) continue;
                    FarboundPlant live = p.FindModuleImplementing<FarboundPlant>();
                    if (live == null) continue;
                    if (grid == null) { grid = new IndustrialGrid(); links = new List<Action>(); }
                    IndustrialUnit item = live.Snapshot();
                    grid.Add(item);
                    links.Add(() =>
                    {
                        live.heatKj = item.Heat;
                        live.workUT = item.Clock;
                        live.activity = item.Active == null ? item.State : item.Active.Name + " / " + item.State
                            + " " + item.Duty.ToString("P0");
                    });
                }
            }
            else
            {
                if (vessel.protoVessel == null || vessel.protoVessel.protoPartSnapshots == null) return;
                foreach (ProtoPartSnapshot p in vessel.protoVessel.protoPartSnapshots)
                {
                    if (p == null || p.partName == null || p.modules == null ||
                        !IndustrialProcess.Catalog.ContainsKey(p.partName)) continue;
                    foreach (ProtoPartModuleSnapshot mod in p.modules)
                    {
                        if (mod == null || mod.moduleName != nameof(FarboundPlant) || mod.moduleValues == null) continue;
                        if (grid == null) { grid = new IndustrialGrid(); links = new List<Action>(); }
                        ConfigNode saved = mod.moduleValues;
                        var item = new IndustrialUnit(p.partName, (int)Number(saved, "workMode", 0),
                            Number(saved, "heatKj", 0), Number(saved, "workUT", -1));
                        grid.Add(item);
                        links.Add(() =>
                        {
                            saved.SetValue("heatKj", item.Heat.ToString("R", CultureInfo.InvariantCulture), true);
                            saved.SetValue("workUT", item.Clock.ToString("R", CultureInfo.InvariantCulture), true);
                        });
                    }
                }
            }
            if (grid == null) return;
            Environment(vessel, grid.Site);
            grid.Get(IndustrialProcess.Charge);

            // Reserve only unlocked stores on this vessel. Other vessel types,
            // deposits and sealed settlement manifests are never changed.
            if (vessel.loaded)
            {
                foreach (Part p in vessel.parts)
                    if (p != null)
                        foreach (PartResource resource in p.Resources)
                            if (resource != null && resource.flowState && grid.Bins.ContainsKey(resource.resourceName))
                                Connect(grid.Get(resource.resourceName), resource.amount, resource.maxAmount, p.resourcePriorityOffset,
                                    amount => resource.amount = amount, links);
            }
            else
            {
                foreach (ProtoPartSnapshot p in vessel.protoVessel.protoPartSnapshots)
                    if (p != null && p.resources != null)
                        foreach (ProtoPartResourceSnapshot resource in p.resources)
                            if (resource != null && resource.flowState && grid.Bins.ContainsKey(resource.resourceName))
                                Connect(grid.Get(resource.resourceName), resource.amount, resource.maxAmount, p.resourcePriorityOffset,
                                    amount => resource.amount = amount, links);
            }
            grid.Advance(now);
            foreach (var store in grid.Bins.Values) store.Allocate();
            foreach (Action write in links) write();
        }

        private static void Connect(IndustrialGrid.Store store, double amount, double max, int priority, Action<double> change,
            List<Action> links)
        {
            if (!(amount >= 0 && max >= amount && max > 0 && max < 1e18)) return;
            var group = store.Link(amount, max, priority);
            links.Add(() =>
            {
                double next = group.Distribute(amount, max);
                if (next != amount) change(next);
            });
        }
    }
}
