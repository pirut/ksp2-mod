using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Farbound
{
    public static partial class WorkshopPanel
    {
        private static readonly string[] Pages = { "Payload", "Wings", "Paint", "Bench", "Views", "Trip" };
        private static readonly string[] Scopes = { "One", "Symmetry", "Same type", "Whole craft" };
        private static readonly int[] Palette = { 0xFFFFFF, 0xBAC7CF, 0x3C4856, 0xC65039, 0xFF923F,
            0xF2D462, 0x8AB470, 0x41B6A6, 0x4994CE, 0xA98FD4 };
        private static EditorLogic session;
        private static int page, scope = 1, brush = 0x41B6A6;
        private static Part wing, paint;
        private static WingPlan draft;
        private static bool pitch, yaw, roll, stripe;
        private static string note, payload = "0", goal = "3400";
        private static bool vacuum = true;
        private static readonly List<PayloadStage> stages = new List<PayloadStage>();
        private static readonly List<AssemblyCard> cards = new List<AssemblyCard>();

        private sealed class AssemblyCard
        {
            internal string Name;
            internal int Parts;
            internal float Mass;
            internal ConfigNode Design;
            internal string Root;
            internal bool Stack, Surface, Command;
            internal PreviewMap Map;
        }

        public static string Status()
        {
            if (HighLogic.LoadedSceneIsFlight) return "Live stage performance";
            if (!HighLogic.LoadedSceneIsEditor || EditorLogic.fetch == null) return "Open in the VAB or SPH";
            ShipConstruct ship = EditorLogic.fetch.ship;
            if (ship == null || ship.Count == 0) return "Ready to build";
            VesselDeltaV dv = ship.vesselDeltaV;
            return ship.Count + " parts" + (dv != null && dv.IsReady
                ? "  /  " + dv.TotalDeltaVVac.ToString("N0") + " m/s vacuum" : "");
        }

        private static void CheckSession()
        {
            if (session == EditorLogic.fetch) return;
            session = EditorLogic.fetch;
            cards.Clear();
            ResetTrip();
            ResetEnvironment();
            ResetBench();
            saves = null;
            workspace = "Expedition";
            wing = paint = null;
            draft = null;
            stripe = false;
            note = null;
            scope = 1;
            payload = "0";
        }

        internal static void Select(Part part, bool shaping)
        {
            if (!HighLogic.LoadedSceneIsEditor || EditorLogic.fetch == null || part == null) return;
            CheckSession();
            if (session.ship == null || !session.ship.Contains(part))
            {
                ScreenMessages.PostScreenMessage("Attach the part before editing it in Farbound.", 3f, ScreenMessageStyle.UPPER_CENTER);
                return;
            }
            page = shaping ? 1 : 2;
            if (shaping)
            {
                wing = part;
                draft = null;
            }
            else
            {
                paint = part;
                scope = 1;
            }
            note = null;
            FarboundWindow.OpenWorkshop();
        }

        public static void Draw()
        {
            if (HighLogic.LoadedSceneIsFlight && FlightGlobals.ActiveVessel != null)
            {
                LiveStages(FlightGlobals.ActiveVessel);
                return;
            }
            if (!HighLogic.LoadedSceneIsEditor || EditorLogic.fetch == null)
            {
                GUILayout.Label("Open the Workshop in the VAB or spaceplane hangar to size a payload, shape a wing or paint a craft.");
                return;
            }
            CheckSession();
            ShipConstruct ship = session.ship;
            if (ship == null) return;
            int next = GUILayout.Toolbar(page, Pages);
            if (next != page) note = null;
            page = next;
            GUILayout.Space(6);
            if (page == 3) Bench(ship);
            else if (page == 5) Trip(ship);
            else if (ship.Count == 0) GUILayout.Label("Place the first part to begin.");
            else if (page == 0) Budget(ship);
            else if (page == 4) DraftingView.Draw(ship);
            else if (page == 1) Wings(ship);
            else Paint(ship);
            if (!string.IsNullOrEmpty(note)) GUILayout.Label(note);
        }

        private static void RecordChange(ShipConstruct ship)
        {
            GameEvents.onEditorShipModified.Fire(ship);
            EditorLogic.fetch.SetBackup();
        }

        private static void Budget(ShipConstruct ship)
        {
            float dry, resources;
            ship.GetShipMass(out dry, out resources);
            GUILayout.Label(string.Format("{0} parts    {1:N2} t dry    {2:N2} t resources    {3:N2} t loaded",
                ship.Count, dry, resources, ship.GetTotalMass()));
            if (!ship.parts.Exists(p => p != null && p.FindModuleImplementing<ModuleCommand>() != null))
                GUILayout.Label("No command module found. Check how you will control the craft.");
            VesselDeltaV dv = ship.vesselDeltaV;
            if (dv == null || !dv.IsReady || dv.OperatingStageInfo == null)
            {
                GUILayout.Label("Waiting for KSP's stage simulation. Check that the craft has a staged engine.");
                return;
            }
            if (!Analyze(dv)) return;
            GUILayout.Label("How much extra mass can the launcher carry?");
            GUILayout.BeginHorizontal();
            GUILayout.Label("Add tonnes");
            GUI.SetNextControlName("FarboundInputPayload");
            payload = GUILayout.TextField(payload, 12, GUILayout.Width(95));
            GUILayout.Label("Goal (m/s)");
            GUI.SetNextControlName("FarboundInputGoal");
            goal = GUILayout.TextField(goal, 12, GUILayout.Width(95));
            GUILayout.EndHorizontal();
            double extra, target;
            if (!Number(payload, out extra) || !Number(goal, out target) || target <= 0)
            {
                GUILayout.Label("Enter non-negative tonnes and a positive goal using a decimal point.");
                return;
            }
            double stock = vacuum ? dv.TotalDeltaVVac : dv.TotalDeltaVASL;
            if (unknownStages.Count > 0)
            {
                StageTable(extra);
                return;
            }
            if (!local && Math.Abs(PayloadStage.Total(stages, 0, vacuum) - stock) > Math.Max(1, stock * .005))
            {
                GUILayout.Label("Stage totals disagree with KSP. Showing stock total only.");
                GUILayout.Label(stock.ToString("N0") + " m/s");
                return;
            }
            double delta = PayloadStage.Total(stages, extra, vacuum);
            double? limit = PayloadStage.Limit(stages, target, vacuum);
            GUILayout.Label(string.Format("{0:N0} m/s with payload    {1:+#,##0;-#,##0;0} m/s margin", delta, delta - target));
            GUILayout.Label(limit.HasValue ? "Payload at goal   " + limit.Value.ToString("N2") + " t"
                : "The current craft falls short even without added mass.");
            StageTable(extra);
            if (stages[0].Twr(extra) < 1)
                GUILayout.Label("First stage has less thrust than weight " + (local ? "here." : "at sea level.") + " Check vertical liftoff.");
            GUILayout.Label("Estimate only. Added payload stays aboard through every stage. The limit ignores drag, gravity losses and minimum thrust.");
        }

        private static bool Number(string text, out double value)
        {
            return double.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value)
                && value >= 0 && value < 1e9;
        }

        private static void Row(string label, string dv, string twr, string duration)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(68));
            GUILayout.Label(dv, GUILayout.Width(110));
            GUILayout.Label(twr, GUILayout.Width(106));
            GUILayout.Label(duration);
            GUILayout.EndHorizontal();
        }

        // Always select from parts attached to this ship. Parts in the catalog,
        // discarded undo states and other ships are never changed.
        private static Part Pick<T>(ShipConstruct ship, Part current) where T : PartModule
        {
            var choices = new List<Part>();
            foreach (Part p in ship.parts)
                if (p != null && p.FindModuleImplementing<T>() != null) choices.Add(p);
            if (choices.Count == 0) return null;
            int index = Math.Max(0, choices.IndexOf(current));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("<", GUILayout.Width(34))) index = (index + choices.Count - 1) % choices.Count;
            GUILayout.Label(string.Format("{0} / {1}    {2}", index + 1, choices.Count, choices[index].partInfo.title));
            if (GUILayout.Button(">", GUILayout.Width(34))) index = (index + 1) % choices.Count;
            GUILayout.EndHorizontal();
            if (choices[index] != current) note = null;
            return choices[index];
        }

        private static float Slider(string name, float value, float low, float high, float step, string units)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(name, GUILayout.Width(100));
            float changed = GUILayout.HorizontalSlider(value, low, high, GUILayout.MinWidth(96));
            float result = Mathf.Clamp(Mathf.Round(changed / step) * step, low, high);
            GUILayout.Label(result.ToString(step == 1 ? "0" : "0.00") + units, GUILayout.Width(74));
            GUILayout.EndHorizontal();
            return result;
        }

        private static void Wings(ShipConstruct ship)
        {
            Part selected = Pick<FarboundWing>(ship, wing);
            if (selected == null)
            {
                GUILayout.Label("Add a Spar wing, elevon or stabilator from Aerodynamics. Right-click the part and choose Shape wing in Workshop.");
                return;
            }
            FarboundWing module = selected.FindModuleImplementing<FarboundWing>();
            if (!module.Ready)
            {
                GUILayout.Label("The wing's stock frame or lifting surface is unavailable. Check the KSP log.");
                return;
            }
            if (selected != wing || draft == null) ResetShape(module);
            wing = selected;
            SparRole kind = module.Role;
            GUILayout.BeginHorizontal();
            if (kind == SparRole.Wing)
            {
                if (GUILayout.Button("Trainer")) draft = new WingPlan(4, 2.5f, 1, 1.5f, .2f);
                if (GUILayout.Button("Glider")) draft = new WingPlan(9, 2, .75f, .5f, .16f);
                if (GUILayout.Button("Delta")) draft = new WingPlan(4, 6, .5f, 2.75f, .27f);
            }
            else if (kind == SparRole.Flap)
            {
                if (GUILayout.Button("Elevon")) SetControls(new WingPlan(2, .9f, .5f, 0, .1f, kind), true, false, true);
                if (GUILayout.Button("Aileron")) SetControls(new WingPlan(3, .55f, .4f, 0, .08f, kind), false, false, true);
                if (GUILayout.Button("Flap")) SetControls(new WingPlan(2, .75f, .75f, 0, .1f, kind), false, false, false);
            }
            else
            {
                if (GUILayout.Button("Stabilator")) SetControls(new WingPlan(2.5f, 2, .8f, .8f, .16f, kind), true, false, false);
                if (GUILayout.Button("Rudder")) SetControls(new WingPlan(2, 2.5f, 1, 1, .16f, kind), false, true, false);
                if (GUILayout.Button("Canard")) SetControls(new WingPlan(1.5f, 1.5f, .5f, .5f, .12f, kind), true, false, true);
            }
            if (GUILayout.Button("Revert draft")) ResetShape(module);
            GUILayout.EndHorizontal();
            draft = new WingPlan(
                Slider("Span", draft.Span, WingPlan.MinSpan, WingPlan.MaxSpan, .05f, " m"),
                Slider("Root chord", draft.Root, WingPlan.MinRoot, WingPlan.MaxRoot, .05f, " m"),
                Slider("Tip chord", draft.Tip, WingPlan.MinTip, WingPlan.MaxTip, .05f, " m"),
                kind == SparRole.Flap ? 0 : Slider("Setback", draft.Setback, WingPlan.MinSetback, WingPlan.MaxSetback, .05f, " m"),
                Slider("Thickness", draft.Depth, WingPlan.MinDepth, WingPlan.MaxDepth, .01f, " m"), kind);
            if (module.Control != null)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("Steer");
                pitch = GUILayout.Toggle(pitch, "Pitch");
                yaw = GUILayout.Toggle(yaw, "Yaw");
                roll = GUILayout.Toggle(roll, "Roll");
                GUILayout.EndHorizontal();
                GUILayout.Label(!pitch && !yaw && !roll ? "Deploy only. Bind Deploy in KSP's action groups."
                    : "Set authority and deployment in the part's right-click menu.");
            }
            PlanView(draft);
            GUILayout.Label(string.Format("Per part    {0:N2} m²    {1:N2} lift    {2:N3} t    {3:N0} funds",
                draft.Area, draft.Lift, draft.Mass, draft.Cost));
            var set = new List<FarboundWing> { module };
            foreach (Part p in wing.symmetryCounterparts)
            {
                if (p == null || !ship.Contains(p)) continue;
                FarboundWing image = p.FindModuleImplementing<FarboundWing>();
                if (image == null || !image.Ready || image.Role != kind)
                {
                    GUILayout.Label("Finish placing the symmetry set before applying changes.");
                    return;
                }
                if (!set.Contains(image)) set.Add(image);
            }
            foreach (FarboundWing item in set)
                if (item.part.children.Count > 0)
                {
                    GUILayout.Label("Mounted parts keep their positions. Check their fit after resizing.");
                    break;
                }
            if (GUILayout.Button("Apply to " + set.Count + (set.Count == 1 ? " surface" : " surfaces")))
            {
                foreach (FarboundWing item in set)
                {
                    item.Apply(draft);
                    if (item.Control == null) continue;
                    item.Control.ignorePitch = !pitch;
                    item.Control.ignoreYaw = !yaw;
                    item.Control.ignoreRoll = !roll;
                }
                RecordChange(ship);
                note = "Shape applied. Check the center of lift against the center of mass.";
            }
        }

        private static void SetControls(WingPlan shape, bool p, bool y, bool r)
        {
            draft = shape;
            pitch = p;
            yaw = y;
            roll = r;
        }

        private static void ResetShape(FarboundWing module)
        {
            ModuleControlSurface c = module.Control;
            if (c == null) draft = module.Plan;
            else SetControls(module.Plan, !c.ignorePitch, !c.ignoreYaw, !c.ignoreRoll);
        }

        private static void PlanView(WingPlan shape)
        {
            Rect rect = GUILayoutUtility.GetRect(100, 96, GUILayout.ExpandWidth(true));
            if (Event.current.type != EventType.Repaint) return;
            float front = Mathf.Max(shape.Root / 2, shape.Tip / 2 - shape.Setback);
            float rear = Mathf.Max(shape.Root / 2, shape.Tip / 2 + shape.Setback);
            float scale = Mathf.Min((rect.width - 14) / shape.Span, (rect.height - 12) / (front + rear));
            float left = rect.center.x - shape.Span * scale / 2;
            float zero = rect.center.y + (front - rear) * scale / 2;
            Color prior = GUI.color;
            GUI.color = new Color(.075f, .1f, .13f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = new Color(.36f, .77f, .81f);
            const int columns = 96;
            float step = shape.Span * scale / columns;
            for (int i = 0; i < columns; ++i)
            {
                float station = (i + .5f) / columns;
                float height = shape.Chord(station) * scale;
                GUI.DrawTexture(new Rect(left + step * i, zero + station * shape.Setback * scale - height / 2,
                    step + 1, height), Texture2D.whiteTexture);
            }
            if (shape.Role != SparRole.Wing)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(left, zero + shape.OriginY * scale - 1, shape.Span * scale, 2), Texture2D.whiteTexture);
            }
            GUI.color = new Color(1, .65f, .25f);
            GUI.DrawTexture(new Rect(left + (shape.OriginX - shape.CenterX) * scale - 3, zero + (shape.OriginY - shape.CenterY) * scale - 3,
                6, 6), Texture2D.whiteTexture);
            GUI.color = prior;
        }

        private static void Paint(ShipConstruct ship)
        {
            Identity(ship);
            paint = Pick<FarboundFinish>(ship, paint);
            if (paint == null)
            {
                GUILayout.Label("No paintable parts on this craft. Add a Spar or install ModuleManager to paint compatible parts.");
                return;
            }
            GUILayout.Label("Right-click a part and choose Paint in Workshop to select it directly.");
            FarboundWing selected = paint.FindModuleImplementing<FarboundWing>();
            stripe = selected != null && GUILayout.Toolbar(stripe ? 1 : 0, new[] { "Body", "Spar stripes" }) == 1;
            GUILayout.BeginHorizontal();
            Color old = GUI.color;
            foreach (int rgb in Palette)
            {
                Rect square = GUILayoutUtility.GetRect(22, 28, GUILayout.ExpandWidth(true));
                if (GUI.Button(square, GUIContent.none)) brush = rgb;
                if (Event.current.type != EventType.Repaint) continue;
                GUI.color = FarboundFinish.Swatch(rgb);
                GUI.DrawTexture(new Rect(square.x + 3, square.y + 3, square.width - 6, square.height - 6),
                    Texture2D.whiteTexture);
                GUI.color = old;
            }
            GUILayout.EndHorizontal();
            int red = (int)Slider("Red", (brush >> 16) & 255, 0, 255, 1, "");
            int green = (int)Slider("Green", (brush >> 8) & 255, 0, 255, 1, "");
            int blue = (int)Slider("Blue", brush & 255, 0, 255, 1, "");
            brush = (red << 16) + (green << 8) + blue;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Brush   #" + brush.ToString("X6"), GUILayout.Width(135));
            Rect sample = GUILayoutUtility.GetRect(64, 23, GUILayout.ExpandWidth(true));
            GUI.color = FarboundFinish.Swatch(brush);
            GUI.DrawTexture(sample, Texture2D.whiteTexture);
            GUI.color = old;
            if (GUILayout.Button("Sample selected"))
            {
                int current = stripe ? selected.accent : paint.FindModuleImplementing<FarboundFinish>().tint;
                brush = current < 0 ? 0xFFFFFF : current;
            }
            GUILayout.EndHorizontal();
            scope = GUILayout.Toolbar(scope, Scopes);
            GUILayout.BeginHorizontal();
            bool apply = GUILayout.Button("Apply tint");
            bool reset = GUILayout.Button("Restore original");
            GUILayout.EndHorizontal();
            if (!apply && !reset) return;
            int count = 0;
            foreach (Part target in ship.parts)
            {
                if (target == null) continue;
                if (target != paint && !(scope == 1 && paint.symmetryCounterparts.Contains(target))
                    && !(scope == 2 && paint.partInfo == target.partInfo) && scope != 3) continue;
                FarboundFinish coat = target.FindModuleImplementing<FarboundFinish>();
                if (coat == null) continue;
                int rgb = reset ? -1 : brush;
                if (stripe)
                {
                    FarboundWing airfoil = target.FindModuleImplementing<FarboundWing>();
                    if (airfoil != null && airfoil.SetPaint(coat.tint, rgb)) ++count;
                }
                else if (coat.SetTint(rgb)) ++count;
            }
            if (count > 0) RecordChange(ship);
            note = count > 0 ? string.Format("Updated {0} compatible part(s).", count)
                : "No compatible surfaces changed. Some shaders cannot be tinted.";
        }
    }
}
