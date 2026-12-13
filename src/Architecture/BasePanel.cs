using System;
using System.Collections.Generic;
using UnityEngine;

namespace Farbound
{
    public sealed class FarboundBay : PartModule
    {
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Station duty")]
        public string assignment = "Greenhouse";

        [KSPEvent(guiActiveEditor = true, guiName = "Change station duty")]
        public void Cycle()
        {
            if (!HighLogic.LoadedSceneIsEditor) return;
            int next = (Array.IndexOf(BaseLayout.Assignments, assignment) + 1) % BaseLayout.Assignments.Length;
            Assign(BaseLayout.Assignments[next]);
        }

        internal void Assign(string duty)
        {
            if (!HighLogic.LoadedSceneIsEditor || EditorLogic.fetch == null || part == null ||
                Array.IndexOf(BaseLayout.Assignments, duty) < 0 || assignment == duty) return;
            assignment = duty;
            foreach (Part counterpart in part.symmetryCounterparts)
            {
                FarboundBay linked = counterpart == null ? null : counterpart.FindModuleImplementing<FarboundBay>();
                if (linked != null) linked.assignment = duty;
            }
            EditorLogic.fetch.SetBackup();
            GameEvents.onEditorShipModified.Fire(EditorLogic.fetch.ship);
        }

        public override string GetInfo() => "Choose Greenhouse, Foundry or Depot in the editor. Requires an attached Hearth.";
    }

    public static class BasePanel
    {
        private static readonly string[] Screens = { "Sections", "Drums", "Stability" };
        private static readonly Dictionary<Vessel, BaseLayout> cache = new Dictionary<Vessel, BaseLayout>();
        private static int cacheFrame = -1, page;
        private static bool surface = true;
        private static float slope = 5;

        // SettlementScenario requests a bonus per facility. A vessel may be a loaded
        // assembly or only a persisted part list. Either case is scanned once per frame.
        public static int GetBonus(Vessel vessel, string facility)
        {
            if (vessel == null || string.IsNullOrEmpty(facility)) return 0;
            if (Time.frameCount != cacheFrame)
            {
                cache.Clear();
                cacheFrame = Time.frameCount;
            }
            BaseLayout layout;
            if (!cache.TryGetValue(vessel, out layout))
            {
                layout = ScanVessel(vessel);
                cache.Add(vessel, layout);
            }
            return layout.Hearths > 0 ? layout.Bonus(facility) : 0;
        }

        private static BaseLayout ScanVessel(Vessel vessel)
        {
            bool landed = vessel.situation == Vessel.Situations.LANDED || vessel.situation == Vessel.Situations.PRELAUNCH;
            if (vessel.loaded && vessel.parts != null) return Scan(vessel.parts, landed);
            var layout = new BaseLayout();
            if (vessel.protoVessel == null || vessel.protoVessel.protoPartSnapshots == null) return layout;
            foreach (ProtoPartSnapshot part in vessel.protoVessel.protoPartSnapshots)
            {
                if (part == null) continue;
                string duty = null;
                if (part.partName == BaseLayout.Bay && part.modules != null)
                    foreach (ProtoPartModuleSnapshot module in part.modules)
                        if (module != null && module.moduleName == nameof(FarboundBay) && module.moduleValues != null)
                            duty = module.moduleValues.GetValue("assignment");
                layout.Add(part.partName, duty);
            }
            layout.Dispatch(landed);
            return layout;
        }

        private static BaseLayout Scan(List<Part> parts, bool landed)
        {
            var layout = new BaseLayout();
            foreach (Part part in parts)
            {
                if (part == null || part.partInfo == null) continue;
                FarboundBay bay = part.partInfo.name == BaseLayout.Bay ?
                    part.FindModuleImplementing<FarboundBay>() : null;
                layout.Add(part.partInfo.name, bay == null ? null : bay.assignment);
            }
            layout.Dispatch(landed);
            return layout;
        }

        private static List<Part> CurrentParts()
        {
            if (HighLogic.LoadedSceneIsEditor && EditorLogic.fetch != null && EditorLogic.fetch.ship != null)
                return EditorLogic.fetch.ship.parts;
            if (HighLogic.LoadedSceneIsFlight && FlightGlobals.ready && FlightGlobals.ActiveVessel != null &&
                FlightGlobals.ActiveVessel.loaded) return FlightGlobals.ActiveVessel.parts;
            return null;
        }

        public static string Status()
        {
            List<Part> parts = CurrentParts();
            if (parts == null) return "Assembly in the VAB or SPH";
            BaseLayout layout = Scan(parts, surface);
            return layout.Sections + " sections    " + layout.Reactors + " power units";
        }

        public static void Draw()
        {
            List<Part> parts = CurrentParts();
            if (parts == null || parts.Count == 0)
            {
                GUILayout.Label("Open a craft in the VAB or SPH to design a connected base.");
                return;
            }
            bool editor = HighLogic.LoadedSceneIsEditor;
            if (editor) surface = GUILayout.Toolbar(surface ? 0 : 1, new[] { "Surface design", "Orbital design" }) == 0;
            bool ground = editor ? surface : FlightGlobals.ActiveVessel.situation == Vessel.Situations.LANDED ||
                                             FlightGlobals.ActiveVessel.situation == Vessel.Situations.PRELAUNCH;
            BaseLayout layout = Scan(parts, ground);
            page = GUILayout.Toolbar(page, Screens);
            if (page == 0) Inventory(layout, ground);
            else if (page == 1) Duties(parts, editor);
            else if (ground) Stability(parts, editor);
            else GUILayout.Label("Surface stability applies to landers. Brace long orbital spans before maneuvers.");
        }

        private static void Inventory(BaseLayout layout, bool ground)
        {
            GUILayout.Label("Hearths " + layout.Hearths + "    Spines " + layout.Frames +
                            "    Piers " + layout.Feet + "    Moorings " + layout.Ports);
            GUILayout.Label("Section power    " + layout.Used + " MW in use    " + layout.Required +
                            " MW demand    " + layout.Available + " MW installed");
            if (layout.Required > layout.Available)
                GUILayout.Label("Power shortfall. Add a Beacon generator for 6 MW.");
            if (layout.Hearths == 0)
                GUILayout.Label("Attach a Hearth or dock with one to contribute these sections.");
            else if (layout.Hearths > 1)
                GUILayout.Label("A shared vessel can serve only one Hearth at a time.");
            if (layout.Sections == 0)
            {
                GUILayout.Label("Search for Farbound in the part list. Add a Beacon, Quarters and a Service Drum. Choose a drum duty before launch.");
                return;
            }
            GUILayout.Label("Connected sections    Powered / installed");
            for (int i = 0; i < BaseLayout.Facilities.Length; i++)
                if (layout.Installed[i] > 0)
                    GUILayout.Label(BaseLayout.Facilities[i] + "    " + layout.Active[i] + " / " + layout.Installed[i]);
            if (!ground && layout.Installed[2] > 0) GUILayout.Label("The harvester requires solid ground.");
            GUILayout.Label("Permanent and attached facilities share a limit of three levels, or one shipyard.");
            GUILayout.Label("Commission the Hearth in Colonies. Only physically connected sections contribute. Dock a new branch or undock one to change capacity.");
        }

        private static void Duties(List<Part> parts, bool editor)
        {
            GUILayout.Label(editor ? "Set each Service Drum's duty. Symmetry partners update together." :
                "Service Drum assignments are fixed at launch.");
            int number = 0;
            foreach (Part part in parts)
            {
                if (part == null || part.partInfo == null || part.partInfo.name != BaseLayout.Bay) continue;
                FarboundBay bay = part.FindModuleImplementing<FarboundBay>();
                if (bay == null) continue;
                GUILayout.BeginHorizontal();
                GUILayout.Label("Drum " + (++number), GUILayout.Width(72));
                if (editor)
                {
                    int index = Array.IndexOf(BaseLayout.Assignments, bay.assignment);
                    int selected = GUILayout.Toolbar(index, BaseLayout.Assignments);
                    if (selected != index && selected >= 0) bay.Assign(BaseLayout.Assignments[selected]);
                }
                else GUILayout.Label(bay.assignment);
                GUILayout.EndHorizontal();
            }
            GUILayout.Label("Greenhouse    2 MW    Meals for four residents");
            GUILayout.Label("Foundry    3 MW    Ore processing and pellet refining");
            GUILayout.Label("Depot    Passive    Extra capacity for all freight");
        }

        private static void Stability(List<Part> parts, bool editor)
        {
            if (parts[0] == null) return;
            Vector3 origin = parts[0].transform.position;
            Vector3 up = editor ? Vector3.up :
                (Vector3)(FlightGlobals.ActiveVessel.GetWorldPos3D() - FlightGlobals.ActiveVessel.mainBody.position).normalized;
            Vector3 axis = Vector3.Cross(up, Mathf.Abs(up.x) < 0.8f ? Vector3.right : Vector3.forward).normalized;
            Vector3 other = Vector3.Cross(up, axis);
            var foot = new Foundation();
            foreach (Part part in parts)
            {
                if (part == null || part.partInfo == null) continue;
                Vector3 p = part.transform.TransformPoint(part.CoMOffset) - origin;
                double x = Vector3.Dot(p, axis), z = Vector3.Dot(p, other), y = Vector3.Dot(p, up);
                foot.AddMass((double)part.mass + part.GetResourceMass(), x, y, z);
                if (part.partInfo.name == BaseLayout.Foot) foot.AddPier(x, y, z);
            }
            if (!foot.Calculate())
            {
                GUILayout.Label("Place level Farbound Pier plates beneath the base. Their footprint is used to check tipping risk.");
                return;
            }

            GUILayout.Label("Complete craft    " + foot.Mass.ToString("N2") + " t    Mass center " +
                            foot.Height.ToString("N2") + " m above piers");
            GUILayout.Label("Estimated tipping angle " + foot.Tilt.ToString("N1") + "°    Test slope " +
                            slope.ToString("N1") + "°");
            slope = GUILayout.HorizontalSlider(slope, 0, 35);
            double reserve = foot.Reserve(slope);
            GUILayout.Label("Worst-side margin    " + reserve.ToString("N2") + " m");
            GUILayout.Label(reserve > 0 ? "Mass projection stays inside the estimated footprint." :
                "Tip risk. Spread the piers, lower heavy parts or move the load inward.");
            DrawPlan(foot);
            GUILayout.Label("Top view    Teal support outline    Gold mass center");
            GUILayout.Label("Assumes all piers are level and touching. Excludes other landing gear. Check the final base without its launcher.");
        }

        private static void DrawPlan(Foundation foot)
        {
            Rect box = GUILayoutUtility.GetRect(180, 156, GUILayout.ExpandWidth(true));
            if (Event.current.type != EventType.Repaint) return;
            FoundationPoint center = foot.Center;
            double extent = 0.1;
            foreach (FoundationPoint p in foot.Hull)
                extent = Math.Max(extent, Math.Max(Math.Abs(p.X - center.X), Math.Abs(p.Z - center.Z)));
            double scale = 0.43 * Math.Min(box.height, box.width) / extent;
            Color old = GUI.color;
            GUI.color = new Color(0.035f, 0.079f, 0.10f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = new Color(0.2f, 0.8f, 0.7f);
            for (int i = 0; i < foot.Hull.Count; i++)
            {
                FoundationPoint a = foot.Hull[i], b = foot.Hull[(i + 1) % foot.Hull.Count];
                float dx = (float)((b.X - a.X) * scale), dz = (float)((b.Z - a.Z) * scale);
                float x = box.center.x + (float)((a.X - center.X) * scale);
                float y = box.center.y + (float)((a.Z - center.Z) * scale);
                int steps = Math.Max(1, (int)(Math.Sqrt(dx * dx + dz * dz) / 3));
                for (int j = 0; j <= steps; j++)
                    GUI.DrawTexture(new Rect(x + dx * j / steps - 1, y + dz * j / steps - 1, 2, 2), Texture2D.whiteTexture);
            }
            GUI.color = new Color(1f, 0.75f, 0.29f);
            GUI.DrawTexture(new Rect(box.center.x - 4, box.center.y - 4, 8, 8), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
