using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Farbound
{
    [KSPScenario(ScenarioCreationOptions.AddToAllGames, GameScenes.FLIGHT,
        GameScenes.SPACECENTER, GameScenes.TRACKSTATION, GameScenes.EDITOR)]
    public sealed class SettlementScenario : ScenarioModule
    {
        internal static SettlementScenario Current { get; private set; }
        internal SettlementNetwork Data = new SettlementNetwork();
        internal bool Ready;
        private float nextCheck;
        private readonly Dictionary<uint, Vessel> anchors = new Dictionary<uint, Vessel>();
        private readonly Dictionary<Vessel, Settlement> beneficiaries = new Dictionary<Vessel, Settlement>();

        public override void OnAwake()
        {
            base.OnAwake();
            Current = this;
        }

        public override void OnLoad(ConfigNode node)
        {
            base.OnLoad(node);
            Current = this;
            Data = SettlementSave.Load(node);
            anchors.Clear();
            Ready = false;
            nextCheck = 0;
        }

        public override void OnSave(ConfigNode node)
        {
            base.OnSave(node);
            SettlementSave.Save(node, Data);
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        private void Update()
        {
            if (LunaRelay.GuestMode) { Ready = false; return; }
            if (Current != this || !HighLogic.LoadedSceneIsFlight || !FlightGlobals.ready ||
                FlightGlobals.ActiveVessel == null || FlightGlobals.Vessels == null) return;
            double now = Planetarium.GetUniversalTime();
            if (Time.realtimeSinceStartup >= nextCheck || now - Data.LastUT >= SettlementNetwork.Day)
            {
                RefreshAnchors();
                nextCheck = Time.realtimeSinceStartup + 1f;
            }
            Ready = Data.Advance(now, 512);
            if (!Ready || Data.Sites.Count == 0) return;
            Vessel v = FlightGlobals.ActiveVessel;
            if (v.mainBody == null || v.mainBody.isHomeWorld || v.mainBody.isStar || v.isEVA || !v.isCommandable) return;
            if (v.situation == Vessel.Situations.LANDED) Data.RecordFirst("land-" + v.mainBody.bodyName);
            else if (StableOrbit(v)) Data.RecordFirst("orbit-" + v.mainBody.bodyName);
        }

        internal Vessel Anchor(Settlement site)
        {
            Vessel result;
            return site.Online && anchors.TryGetValue(site.Core, out result) ? result : null;
        }

        internal static bool StableOrbit(Vessel v)
        {
            return v.situation == Vessel.Situations.ORBITING && v.orbit != null &&
                v.orbit.PeA > (v.mainBody.atmosphere ? v.mainBody.atmosphereDepth : 0);
        }

        private static bool AtSite(Settlement site, Vessel v)
        {
            if (v == null || v.mainBody == null || v.mainBody.bodyName != site.Body) return false;
            if (site.Orbital) return StableOrbit(v);
            if (v.situation != Vessel.Situations.LANDED) return false;
            var body = v.mainBody;
            return (body.GetWorldSurfacePosition(site.Latitude, site.Longitude, 0)
                - body.GetWorldSurfacePosition(v.latitude, v.longitude, 0)).magnitude <= 2000;
        }

        // The registry is disposable. Scanning both live and proto parts keeps docked cores
        // discoverable even after changing vessels, packing, decoupling, or reloading.
        internal void RefreshAnchors()
        {
            anchors.Clear();
            if (Data.Sites.Count == 0) return;
            foreach (Vessel v in FlightGlobals.Vessels)
            {
                if (v == null || v.mainBody == null) continue;
                if (v.loaded)
                {
                    foreach (Part p in v.parts)
                        if (SettlementServices.Named(p, SettlementServices.CorePart)) anchors[p.persistentId] = v;
                }
                else if (v.protoVessel != null && v.protoVessel.protoPartSnapshots != null)
                {
                    foreach (ProtoPartSnapshot p in v.protoVessel.protoPartSnapshots)
                        if (p != null && p.partName == SettlementServices.CorePart) anchors[p.persistentId] = v;
                }
            }
            beneficiaries.Clear();
            foreach (Settlement site in Data.Sites)
            {
                Array.Clear(site.Bonuses, 0, site.Bonuses.Length);
                Vessel owner;
                site.Online = anchors.TryGetValue(site.Core, out owner) && AtSite(site, owner);
                if (!site.Online) continue;
                // Two Hearths can dock. A set of physical sections belongs to one site only.
                Settlement other;
                if (!beneficiaries.TryGetValue(owner, out other) || other.Core > site.Core)
                    beneficiaries[owner] = site;
            }
            foreach (var pair in beneficiaries)
            {
                var site = pair.Value;
                for (int i = 0; i < site.Bonuses.Length; i++)
                {
                    if (site.Orbital && i == (int)Facility.Drill) continue;
                    int levels = BasePanel.GetBonus(pair.Key, ((Facility)i).ToString());
                    site.Bonuses[i] = Math.Max(0, Math.Min(3, levels));
                }
            }
        }

        internal bool InRange(Settlement site, Vessel v)
        {
            Vessel anchor;
            if (LunaRelay.GuestMode || !Ready || !site.Online || v == null || !v.loaded || v.isEVA ||
                !anchors.TryGetValue(site.Core, out anchor) || !AtSite(site, anchor) ||
                v.mainBody != anchor.mainBody) return false;
            if (anchor == v) return true;
            if (!site.Orbital)
                return v.situation == Vessel.Situations.LANDED &&
                    (v.GetWorldPos3D() - anchor.GetWorldPos3D()).magnitude <= 2000;
            return anchor.loaded && StableOrbit(v) &&
                (v.GetWorldPos3D() - anchor.GetWorldPos3D()).magnitude <= 250 &&
                (v.obt_velocity - anchor.obt_velocity).magnitude <= 2;
        }

        internal Settlement Nearby(Vessel v, bool yard)
        {
            Settlement found = null;
            double bestDistance = double.MaxValue;
            foreach (Settlement s in Data.Sites)
            {
                if ((yard && !s.HasYard) || !InRange(s, v)) continue;
                if (anchors[s.Core] == v) return s;
                double d = (v.GetWorldPos3D() - anchors[s.Core].GetWorldPos3D()).magnitude;
                if (d < bestDistance) { bestDistance = d; found = s; }
            }
            return found;
        }
    }

    public static class SettlementServices
    {
        internal const string CorePart = "FarboundHearth", PodPart = "FarboundCourier";
        internal const string KitResource = "FarboundKits", PayloadResource = "FarboundManifest";

        internal static bool Named(Part part, string partName)
        {
            return part != null && part.partInfo != null && part.partInfo.name == partName;
        }

        public static string CoreId(Vessel vessel)
        {
            var game = SettlementScenario.Current;
            if (game != null && vessel != null && vessel.loaded)
                foreach (Part p in vessel.parts)
                    if (Named(p, CorePart) && game.Data.Find(p.persistentId) != null)
                        return p.persistentId.ToString(CultureInfo.InvariantCulture);
            return null;
        }

        public static bool TryGetSite(Vessel vessel, out string siteId, out string siteName, out double availableKits)
        {
            siteId = siteName = null;
            availableKits = 0;
            var game = SettlementScenario.Current;
            if (game == null || !game.Ready || !LunaRelay.CanControl(vessel)) return false;
            Settlement site = game.Nearby(vessel, true);
            if (site == null) return false;
            siteId = site.Core.ToString(CultureInfo.InvariantCulture);
            siteName = site.Name;
            availableKits = site.Stock(Freight.Kits);
            return true;
        }

        internal static Settlement GetSite(string siteId)
        {
            uint core;
            var game = SettlementScenario.Current;
            return game != null && uint.TryParse(siteId, NumberStyles.Integer, CultureInfo.InvariantCulture, out core)
                ? game.Data.Find(core) : null;
        }

        public static bool TrySpendKits(string siteId, double kits)
        {
            Settlement s = GetSite(siteId);
            return s != null && s.HasYard && LunaRelay.CanControl(FlightGlobals.ActiveVessel) && SettlementScenario.Current.InRange(s, FlightGlobals.ActiveVessel)
                && s.Spend(Freight.Kits, kits);
        }

        public static void RefundKits(string siteId, double kits)
        {
            Settlement s = GetSite(siteId);
            if (s != null && SettlementNetwork.Positive(kits))
                s.Stocks[(int)Freight.Kits] += Math.Min(s.Space(Freight.Kits), kits);
        }

        internal static Part NewCore(SettlementScenario game, Vessel vessel)
        {
            if (vessel == null || !vessel.loaded) return null;
            foreach (Part part in vessel.parts)
                if (Named(part, CorePart) && part.persistentId != 0 && game.Data.Find(part.persistentId) == null)
                    return part;
            return null;
        }

        internal static string Found(SettlementScenario game, Vessel v, string name, out uint selected)
        {
            selected = 0;
            if (LunaRelay.GuestMode || !game.Ready || v == null || !LunaRelay.CanControl(v) || !v.loaded || v.packed || v.mainBody == null || v.isEVA ||
                !v.IsControllable || Time.timeScale <= 0 || TimeWarp.CurrentRateIndex != 0)
                return "Return to flight at normal speed.";
            if (v.GetCrewCount() < 1) return "Bring a crew member to commission the Hearth.";
            bool orbital = SettlementScenario.StableOrbit(v);
            if (!orbital && v.situation != Vessel.Situations.LANDED)
                return "Land on solid ground or lift periapsis clear of the atmosphere.";
            if (game.Nearby(v, false) != null) return "Move outside the existing site's service area.";
            Part core = NewCore(game, v);
            if (core == null) return "No unused Hearth found.";
            PartResource stock = core.Resources[KitResource];
            if (stock == null || !stock.flowState || !(stock.amount >= 10) || stock.amount > 50.001)
                return "Unlock at least 10 kits in the Hearth.";
            var site = new Settlement
            {
                Core = core.persistentId, Name = SettlementSave.CleanName(name),
                Body = v.mainBody.bodyName, Orbital = orbital, Latitude = v.latitude, Longitude = v.longitude,
                Yield = orbital ? 0 : Survey(v)
            };
            // The part is dedicated to this operation. Only unload its own contents.
            site.Stocks[(int)Freight.Kits] = stock.amount - 10;
            stock.amount = 0;
            game.Data.Sites.Add(site);
            game.RefreshAnchors();
            game.Data.RecordFirst((orbital ? "station-" : "base-") + site.Body);
            selected = site.Core;
            return site.Name + " online. The Hearth must stay here.";
        }

        private static double Survey(Vessel v)
        {
            // Crushed rock yields a trickle even on ore-poor terrain. Richer sites can
            // support more than the starting workshop before extraction upgrades.
            const double baseline = 8;
            if (ResourceMap.Instance == null) return baseline;
            var request = new AbundanceRequest
            {
                BodyId = v.mainBody.flightGlobalsIndex, ResourceName = "Ore",
                ResourceType = HarvestTypes.Planetary, Latitude = v.latitude, Longitude = v.longitude,
                Altitude = v.altitude, CheckForLock = false
            };
            double abundance = ResourceMap.Instance.GetAbundance(request);
            return SettlementNetwork.Positive(abundance) ? Math.Min(100, baseline + 800 * abundance) : baseline;
        }

        private static double FillCells(Vessel v, double request)
        {
            double remaining = Math.Floor(-request), accepted = 0;
            foreach (Part part in v.parts)
            {
                if (remaining < 1) break;
                if (part == null || !part.Resources.Contains("FarboundPulseCell")) continue;
                var cells = part.Resources["FarboundPulseCell"];
                if (!cells.flowState || !(cells.amount >= 0 && cells.maxAmount >= cells.amount)) continue;
                double units = Math.Min(remaining, Math.Floor(cells.maxAmount - cells.amount));
                cells.amount += units;
                remaining -= units;
                accepted += units;
            }
            return -accepted;
        }

        // A positive request moves material from the craft into the settlement.
        // A negative request fills the craft. Bill only the amount actually transferred.
        internal static double Transfer(SettlementScenario game, Settlement s, Vessel v,
            Freight kind, string resource, double requested, double unitsPerStock)
        {
            if (!game.InRange(s, v) || !LunaRelay.CanControl(v) || v.packed || !v.IsControllable || Time.timeScale <= 0 || TimeWarp.CurrentRateIndex != 0 ||
                v.rootPart == null || !SettlementNetwork.Positive(unitsPerStock))
                return 0;
            return s.Exchange(kind, requested, unitsPerStock,
                demand => resource == "FarboundPulseCell" && demand < 0 ? FillCells(v, demand) :
                    v.rootPart.RequestResource(resource, demand, ResourceFlowMode.ALL_VESSEL));
        }

        internal static bool Courier(SettlementScenario game, Settlement site, Vessel v, Part pod, Freight cargo)
        {
            if (!game.InRange(site, v) || !LunaRelay.CanControl(v) || v.packed || !v.IsControllable || Time.timeScale <= 0 || TimeWarp.CurrentRateIndex != 0 ||
                !Named(pod, PodPart) || !v.parts.Contains(pod)) return false;
            PartResource seal = pod.Resources[PayloadResource];
            if (seal == null || seal.maxAmount < 1) return false;
            double now = Planetarium.GetUniversalTime();
            if (game.Data.Manifest(pod.persistentId) != null)
            {
                if (seal.amount < 1 || !game.Data.UnloadTrial(pod.persistentId, site, now)) return false;
                seal.amount = 0;
            }
            else
            {
                if (seal.amount != 0 || !game.Data.LoadTrial(pod.persistentId, site, cargo, now)) return false;
                seal.amount = 1;
            }
            return true;
        }
    }

    public static partial class FarboundExtensions
    {
        public static SiteInfo[] Sites()
        {
            var sim = SettlementScenario.Current;
            if (sim == null || !sim.Ready || LunaRelay.GuestMode || !HighLogic.LoadedSceneIsFlight)
                return new SiteInfo[0];
            return sim.Data.Sites.ConvertAll(s => new SiteInfo(s)).ToArray();
        }
    }
}
