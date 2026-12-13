using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Farbound
{
    public static class IndustryPanel
    {
        private static Vessel Active => HighLogic.LoadedSceneIsFlight && FlightGlobals.ready
            ? FlightGlobals.ActiveVessel : null;

        private static List<Part> Parts()
        {
            if (HighLogic.LoadedSceneIsEditor && EditorLogic.fetch != null && EditorLogic.fetch.ship != null)
                return EditorLogic.fetch.ship.parts;
            Vessel v = Active;
            return v != null && v.loaded ? v.parts : null;
        }

        public static string Status()
        {
            List<Part> parts = Parts();
            int running = 0, count = 0;
            if (parts != null)
                foreach (Part p in parts)
                {
                    if (p == null || p.partInfo == null || !IndustrialProcess.Catalog.ContainsKey(p.partInfo.name)) continue;
                    FarboundPlant module = p.FindModuleImplementing<FarboundPlant>();
                    if (module == null) continue;
                    ++count;
                    if (module.workMode > 0) running++;
                }
            return count == 0 ? "Plan a refinery and cooling" : count + " units  /  " + running + " selected processes";
        }

        public static void Draw()
        {
            var grid = new IndustrialGrid();
            var machines = new List<FarboundPlant>();
            List<Part> parts = Parts();
            if (parts != null)
                foreach (Part p in parts)
                {
                    if (p == null || p.partInfo == null || !IndustrialProcess.Catalog.ContainsKey(p.partInfo.name)) continue;
                    FarboundPlant live = p.FindModuleImplementing<FarboundPlant>();
                    if (live == null) continue;
                    grid.Add(live.Snapshot());
                    machines.Add(live);
                }
            if (machines.Count == 0)
            {
                GUILayout.Label("Build your first refinery");
                GUILayout.Label("Add a Bloom processor, Prism generator, Leaf radiator and battery. Carry ore or mine it with a Sieve. Bring an empty hydrogen tank or a Courier for kits.");
                GUILayout.Label("Select processes here or right-click a machine. Generators and processors start off. The on-board heat loop automatically limits output when cooling runs short.");
                GUILayout.Label("On another world, sift helium-3 and produce metallic hydrogen or pellets with a Quartz press. Use a Coda fusion plant to power a larger installation.");
                return;
            }
            Vessel vessel = Active;
            if (vessel != null && vessel.mainBody != null)
            {
                if (!IndustrySimulation.CanRun(vessel))
                {
                    GUILayout.Label("Take control of this vessel in Luna before running industrial processes.");
                    return;
                }
                IndustrySimulation.Environment(vessel, grid.Site);
                GUILayout.Label(string.Format("{0}   /   Ore {1}   /   {2:N1} kPa   /   Cooling ×{3:N2}",
                    vessel.mainBody.bodyName, grid.Site.Landed ? grid.Site.Ore.ToString("P1") : "land to survey",
                    grid.Site.Pressure, grid.Site.Cooling));
            }
            else GUILayout.Label("Design estimate in sunlit vacuum. Choose a process to include its nominal load.");
            double cooling = grid.Cooling * grid.Site.Cooling;
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label(string.Format("Industrial power   {0:N0} EC/s supply   /   {1:N0} EC/s demand", grid.Supply, grid.Demand));
            GUILayout.Label(string.Format("Full load   {0:N0} kW heat   /   {1:N0} kW cooling   /   {2:P0} stored",
                grid.FullHeat, cooling, grid.Heat / grid.Capacity));
            if (grid.FullHeat > cooling) GUILayout.Label("Add radiator capacity or expect throttling at full output.");
            if (grid.Demand > grid.Supply) GUILayout.Label("Bring batteries or external power to cover the difference.");
            GUILayout.EndVertical();
            for (int i = 0; i < machines.Count; i++)
            {
                IndustrialUnit item = grid.Units[i];
                FarboundPlant machine = machines[i];
                GUILayout.BeginVertical(GUI.skin.box);
                GUILayout.Label((i + 1) + "   " + machine.part.partInfo.title);
                if (item.Options.Length == 0)
                {
                    GUILayout.Label((item.Cooling * grid.Site.Cooling).ToString("N0") + " kW loop cooling");
                    GUILayout.EndVertical();
                    continue;
                }
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("<", GUILayout.Width(34)))
                    machine.Select((item.Mode + item.Options.Length) % (item.Options.Length + 1));
                GUILayout.Label(item.Active == null ? "Off" : item.Active.Name);
                if (GUILayout.Button(">", GUILayout.Width(34))) machine.Cycle();
                if (GUILayout.Button("Stop", GUILayout.Width(74))) machine.StopPlant();
                GUILayout.EndHorizontal();
                IndustrialProcess p = item.Active;
                if (p != null)
                {
                    var rates = new StringBuilder();
                    rates.AppendFormat("{0:+0;-0;0} EC/s     {1:N0} kW", -p.Draw, p.Heat);
                    foreach (var rate in p.Rates)
                        rates.AppendFormat("     {0:+0.#####;-0.#####;0} {1}/s", rate.Value, IndustrialProcess.Label(rate.Key));
                    GUILayout.Label(rates.ToString());
                    if (vessel != null)
                        GUILayout.Label(grid.Site.Factor(p.Site) <= 0 ? grid.Site.Report(p.Site) : machine.activity);
                }
                GUILayout.EndVertical();
            }
            GUILayout.Label("Rates are nominal. Tanks must be unlocked. Processors and generators share the vessel's power and cooling allowance.");
        }
    }
}
