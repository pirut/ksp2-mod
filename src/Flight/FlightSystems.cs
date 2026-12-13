using System;
using UnityEngine;

namespace Farbound
{
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public sealed class FlightSystems : MonoBehaviour
    {
        internal static FlightSystems Instance { get; private set; }
        private const string LockName = "Farbound.Systems";
        private const int PerPage = 6;
        private static readonly string[] Modes = { "10%", "Half", "Fill", "Balance" };
        private VesselSystems view;
        private Vessel requested;
        private float nextRefresh;
        private double frozenUT;
        private int resource, page, from = -1, to = -1, mode;
        private string message;
        private Rect window;
        private Vector2 scroll;
        private PauseAction choice;

        private void Awake()
        {
            Instance = this;
            GameEvents.onHideUI.Add(Hide);
        }

        private void OnDestroy()
        {
            GameEvents.onHideUI.Remove(Hide);
            if (Instance != this) return;
            Hide();
            Instance = null;
        }

        private void Hide()
        {
            requested = null;
            if (FlightPanel.Planning) Finish(PauseAction.Discard);
        }

        private static string Check(Vessel ship, bool resuming = false)
        {
            if (ship == null || !ship.loaded || !FlightGlobals.ready || ship != FlightGlobals.ActiveVessel ||
                !ship.IsControllable || ship.isEVA) return "Take control of a vessel to edit systems.";
            if (FlightDriver.Pause || PauseMenu.isOpen || (!resuming && Time.timeScale <= 0))
                return "Resume normal flight first.";
            if (ship.packed || TimeWarp.CurrentRateIndex != 0 || TimeWarp.CurrentRate != 1)
                return "Return to 1× before editing systems.";
            if (LunaRelay.GuestMode || (LunaRelay.Current != null && LunaRelay.Current.Available) ||
                !LunaRelay.CanControl(ship)) return "Paused editing is available in single player.";
            FarboundRailPilot pilot = FarboundRailPilot.Instance;
            if (pilot != null && (pilot.Armed || pilot.Watching)) return "Cancel drive guidance before editing systems.";
            return null;
        }

        // Change pause ownership only between IMGUI passes. Exiting through a
        // stock menu, a vessel switch or another mod must never apply commands.
        private void Update()
        {
            if (FlightPanel.Planning)
            {
                bool valid = HighLogic.LoadedSceneIsFlight && FlightGlobals.ready && view != null &&
                             view.SameShip && Planetarium.GetUniversalTime() == frozenUT &&
                             !Input.GetKeyDown(KeyCode.Escape);
                PauseAction result = SystemsPlan.Resolve(FlightDriver.Pause, PauseMenu.isOpen, valid, choice);
                if (result != PauseAction.Wait) Finish(result);
                return;
            }
            if (requested == null) return;
            Vessel ship = requested;
            requested = null;
            message = Check(ship);
            if (message != null) return;
            try
            {
                view = new VesselSystems(ship);
                ResetSelection();
                window = new Rect((Screen.width - 540) / 2f, (Screen.height - 630) / 2f, 540, 630);
                choice = PauseAction.Wait;
                FlightPanel.Planning = true;
                InputLockManager.SetControlLock(ControlTypes.ALL_SHIP_CONTROLS | ControlTypes.TIMEWARP |
                    ControlTypes.MAP_UI | ControlTypes.TWEAKABLES_ANYCONTROL | ControlTypes.TARGETING, LockName);
                FlightDriver.SetPause(true, false);
                frozenUT = Planetarium.GetUniversalTime();
                if (!FlightDriver.Pause) Finish(PauseAction.Relinquish);
            }
            catch (Exception ex)
            {
                Debug.LogError("[Farbound] Could not open systems: " + ex);
                if (FlightPanel.Planning) Finish(PauseAction.Discard);
                message = "Could not pause for editing. Check the log.";
            }
        }

        private void Finish(PauseAction result)
        {
            bool owned = result != PauseAction.Relinquish && FlightDriver.Pause && !PauseMenu.isOpen;
            FlightPanel.Planning = false;
            message = "Draft discarded.";
            try
            {
                try { InputLockManager.RemoveControlLock(LockName); }
                finally { if (owned) FlightDriver.SetPause(false, false); }
                if (!owned) return;
                if (result != PauseAction.Apply || view == null || !HighLogic.LoadedSceneIsFlight) return;
                string issue = Check(view.Ship, true) ?? view.Commit();
                message = issue == null ? "Applied batch of " + view.Draft.Count + " edits." :
                    "Batch stopped. " + issue;
            }
            catch (Exception ex)
            {
                Debug.LogError("[Farbound] Could not resume from systems: " + ex);
                message = "System edit failed. Verify tank levels and action groups.";
            }
            finally
            {
                nextRefresh = 0;
                view = null;
                ResetSelection();
            }
        }

        private void OnGUI()
        {
            if (!FlightPanel.Planning || choice != PauseAction.Wait || view == null || !FlightDriver.Pause || PauseMenu.isOpen) return;
            GUISkin previous = GUI.skin;
            try
            {
                GUI.skin = HighLogic.Skin;
                window.width = Mathf.Min(540, Screen.width - 4);
                window.height = Mathf.Min(630, Screen.height - 10);
                window.x = Mathf.Clamp(window.x, 0, Screen.width - window.width);
                window.y = Mathf.Clamp(window.y, 0, Screen.height - window.height);
                window = GUILayout.Window(GetInstanceID(), window, DrawPaused, "FARBOUND    /    SYSTEMS PAUSED",
                    GUILayout.Width(window.width), GUILayout.Height(window.height));
            }
            catch (ExitGUIException) { throw; }
            catch (Exception ex)
            {
                Debug.LogError("[Farbound] Could not draw systems: " + ex);
                choice = PauseAction.Discard;
            }
            finally { GUI.skin = previous; }
        }

        private void DrawPaused(int id)
        {
            SystemsPlan plan = view.Draft;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Discard & resume")) choice = PauseAction.Discard;
            if (plan.Count > 0)
            {
                if (GUILayout.Button("Undo")) { plan.Reset(true); message = null; }
                if (GUILayout.Button("Clear")) { plan.Reset(false); message = null; }
                if (GUILayout.Button("Apply " + plan.Count + " & resume")) choice = PauseAction.Apply;
            }
            GUILayout.EndHorizontal();

            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label(view.Ship.vesselName + "    ·    Draft changes only");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Lights  " + (plan.Lights ? "ON" : "OFF")))
                message = plan.Queue(new SystemOrder(SystemEdit.Lights, !plan.Lights));
            if (GUILayout.Button("RCS  " + (plan.Rcs ? "ON" : "OFF")))
                message = plan.Queue(new SystemOrder(SystemEdit.Rcs, !plan.Rcs));
            GUILayout.EndHorizontal();
            GUILayout.Label("Review your stock group bindings. Only final states apply.");
            if (message != null) GUILayout.Label(message);
            DrawTanks(true);
            if (plan.Count > 0) GUILayout.Label("Review batch");
            for (int i = 0; i < plan.Count; i++)
                GUILayout.Label((i + 1) + ".  " + Describe(plan.Order(i)));
            GUILayout.EndScrollView();
            GUI.DragWindow(new Rect(0, 0, window.width, 20));
        }

        private string Describe(SystemOrder order)
        {
            TankState[] tanks = view.Draft.Tanks;
            switch (order.Kind)
            {
                case SystemEdit.Transfer:
                    return order.Units.ToString("N3") + " " + view.Name(order.From) + "   #" +
                           tanks[order.From].Part + " → #" + tanks[order.To].Part;
                case SystemEdit.Flow:
                    return (order.Enable ? "Unlock " : "Lock ") + view.Name(order.From) +
                        "   #" + tanks[order.From].Part;
                default:
                    return (order.Kind == SystemEdit.Rcs ? "RCS" : "Lights") + (order.Enable ? " on" : " off");
            }
        }

        internal void DrawLive(Vessel ship)
        {
            if (view == null || !view.SameShip ||
                (Event.current.type == EventType.Layout && Time.realtimeSinceStartup >= nextRefresh))
            {
                if (view == null || view.Ship != ship) ResetSelection();
                view = new VesselSystems(ship);
                nextRefresh = Time.realtimeSinceStartup + 0.25f;
            }
            string issue = Check(ship);
            if (issue != null) GUILayout.Label(issue);
            else if (GUILayout.Button("Pause to plan transfers, reserves and action groups"))
                requested = ship;
            if (!string.IsNullOrEmpty(message)) GUILayout.Label(message);
            DrawTanks(false);
        }

        private void ResetSelection()
        {
            from = to = -1;
            page = 0;
            scroll = Vector2.zero;
        }

        private void DrawTanks(bool editing)
        {
            if (view.Names.Count == 0)
            {
                GUILayout.Label("No visible resources on this vessel.");
                return;
            }
            resource = Mathf.Clamp(resource, 0, view.Names.Count - 1);
            string name = view.Names[resource];
            TankState[] tanks = view.Draft.Tanks;
            double open = 0, locked = 0, capacity = 0;
            int count = 0, first = -1;
            for (int i = 0; i < tanks.Length; ++i)
            {
                TankState tank = tanks[i];
                if (tank.Resource != name) continue;
                if (first < 0) first = i;
                count++;
                capacity += tank.Capacity;
                if (tank.Open) open += tank.Amount;
                else locked += tank.Amount;
            }
            GUILayout.BeginHorizontal();
            int step = 0;
            if (GUILayout.Button("‹", GUILayout.Width(48))) step = -1;
            GUILayout.Label(view.Name(first) + "    " + (resource + 1) + " / " + view.Names.Count);
            if (GUILayout.Button("›", GUILayout.Width(48))) step = 1;
            GUILayout.EndHorizontal();
            if (step != 0)
            {
                resource = (resource + step + view.Names.Count) % view.Names.Count;
                ResetSelection();
                return;
            }
            GUILayout.Label("Open " + open.ToString("N2") + "    Locked " + locked.ToString("N2") +
                "    Capacity " + capacity.ToString("N2"));
            Gauge(open, locked, capacity);

            if (editing && from >= 0 && to >= 0) Transfer();
            int pages = (count + PerPage - 1) / PerPage;
            page = Math.Min(page, pages - 1);
            if (pages > 1)
            {
                GUILayout.BeginHorizontal();
                if (page > 0 && GUILayout.Button("Previous")) page--;
                GUILayout.Label(count + " tanks    Page " + (page + 1) + " / " + pages);
                if (page + 1 < pages && GUILayout.Button("Next")) page++;
                GUILayout.EndHorizontal();
            }
            int index = 0;
            for (int i = 0; i < tanks.Length; ++i)
            {
                TankState tank = tanks[i];
                if (tank.Resource != name || index++ / PerPage != page) continue;
                GUILayout.Label(view.PartTitle(i) + "    #" + tank.Part);
                GUILayout.BeginHorizontal();
                GUILayout.Label(tank.Amount.ToString("N3") + " / " + tank.Capacity.ToString("N3"));
                if (editing && tank.CanLock)
                {
                    if (GUILayout.Button(tank.Open ? "Lock" : "Unlock", GUILayout.Width(77)))
                        message = view.Draft.Queue(new SystemOrder(SystemEdit.Flow, !tank.Open, i));
                }
                else GUILayout.Label(tank.Open ? "Open" : "Locked");
                if (editing && tank.CanPump)
                {
                    if (GUILayout.Button(from == i ? "From ✓" : "From", GUILayout.Width(72)))
                    {
                        if (to == i) to = -1;
                        from = from == i ? -1 : i;
                    }
                    if (GUILayout.Button(to == i ? "To ✓" : "To", GUILayout.Width(62)))
                    {
                        if (from == i) from = -1;
                        to = to == i ? -1 : i;
                    }
                }
                GUILayout.EndHorizontal();
            }
        }

        private static void Gauge(double open, double locked, double capacity)
        {
            if (!(capacity > 0) || !DriveMath.Finite(open + locked + capacity)) return;
            Rect bar = GUILayoutUtility.GetRect(40, 6, GUILayout.ExpandWidth(true));
            if (Event.current.type != EventType.Repaint) return;
            Color color = GUI.color;
            GUI.color = new Color(0.11f, 0.15f, 0.2f);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            float width = bar.width;
            bar.width = width * Mathf.Clamp01((float)((open + locked) / capacity));
            GUI.color = new Color(1, 0.77f, 0.31f);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            bar.width = width * Mathf.Clamp01((float)(open / capacity));
            GUI.color = new Color(0.26f, 0.82f, 0.86f);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = color;
        }

        private void Transfer()
        {
            GUILayout.BeginHorizontal();
            mode = GUILayout.Toolbar(mode, Modes);
            if (GUILayout.Button("Swap"))
            {
                int temp = from;
                from = to;
                to = temp;
            }
            GUILayout.EndHorizontal();
            SystemOrder order;
            string issue = view.Draft.Preview(from, to, (PumpMode)mode, out order) ?? view.PathIssue(from, to);
            if (issue != null) GUILayout.Label(issue);
            else if (GUILayout.Button("Queue   " + Describe(order))) message = view.Draft.Queue(order);
        }
    }
}
