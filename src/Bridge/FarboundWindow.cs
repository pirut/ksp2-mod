using System;
using KSP.UI.Screens;
using UnityEngine;

[assembly: KSPAssembly("Farbound", 0, 2)]

namespace Farbound
{
    [KSPAddon(KSPAddon.Startup.AllGameScenes, false)]
    public sealed class FarboundWindow : MonoBehaviour
    {
        private enum Page { Overview, Workshop, Explore, Flight, Drives, Colonies, Shipyard, Industry, Friends, Studio }
        private static readonly string[] Titles =
        { "Home", "Design", "Explore", "Flight", "Drives", "Colonies", "Shipyard", "Industry", "Friends", "Studio" };
        private const string LockName = "Farbound.Console";
        private static FarboundWindow current;
        private ApplicationLauncherButton button;
        private Texture2D icon, fill, accent;
        private GUIStyle heading, card, small, navigation, selected;
        private Page tab;
        private FarboundExtensions.Panel extension;
        private bool shown, hidden, editing, clearFocus;
        private ControlTypes locked;
        private Rect area;
        private Vector2 scroll;
        private int controlId, driveView;
        private CatalogReport report;
        private bool checking;
        private static readonly string[] DriveViews = { "Propulsion and routes", "Binary navigation" };
        private readonly Vector2[] pageScroll = new Vector2[Titles.Length];

        public static void OpenWorkshop()
        {
            if (current == null) return;
            current.Select(Page.Workshop);
            current.SetVisible(true);
        }

        private void Start()
        {
            current = this;
            controlId = GetInstanceID();
            area = new Rect(Mathf.Max(0, (Screen.width - 560) / 2f), 62, 560, 580);
            icon = Beacon();
            tab = HighLogic.LoadedSceneIsEditor ? Page.Workshop : Page.Overview;
            GameEvents.onGUIApplicationLauncherReady.Add(AddButton);
            GameEvents.onGUIApplicationLauncherDestroyed.Add(RemoveButton);
            GameEvents.onHideUI.Add(Hide);
            GameEvents.onShowUI.Add(Show);
            AddButton();
        }

        private void AddButton()
        {
            if (button != null || !ApplicationLauncher.Ready || ApplicationLauncher.Instance == null) return;
            var scenes = ApplicationLauncher.AppScenes.FLIGHT | ApplicationLauncher.AppScenes.MAPVIEW
                       | ApplicationLauncher.AppScenes.VAB | ApplicationLauncher.AppScenes.SPH
                       | ApplicationLauncher.AppScenes.SPACECENTER | ApplicationLauncher.AppScenes.TRACKSTATION;
            button = ApplicationLauncher.Instance.AddModApplication(
                () => SetVisible(true), () => SetVisible(false), null, null, null, null, scenes, icon);
            if (shown && button != null) button.SetTrue(false);
        }

        private void RemoveButton()
        {
            if (button != null && ApplicationLauncher.Instance != null)
                ApplicationLauncher.Instance.RemoveModApplication(button);
            button = null;
        }

        private void OnDestroy()
        {
            GameEvents.onGUIApplicationLauncherReady.Remove(AddButton);
            GameEvents.onGUIApplicationLauncherDestroyed.Remove(RemoveButton);
            GameEvents.onHideUI.Remove(Hide);
            GameEvents.onShowUI.Remove(Show);
            SetLock(ControlTypes.None);
            RemoveButton();
            if (current == this) current = null;
            if (icon != null) Destroy(icon);
            if (fill != null) Destroy(fill);
            if (accent != null) Destroy(accent);
        }

        private void Hide() { hidden = true; SetLock(ControlTypes.None); }
        private void Show() { hidden = false; }
        private void SetVisible(bool value)
        {
            shown = value;
            if (!shown) { clearFocus = true; editing = false; SetLock(ControlTypes.None); }
            if (button == null) return;
            if (shown) button.SetTrue(false); else button.SetFalse(false);
        }

        private void Select(Page page)
        {
            extension = null;
            if (page == tab) return;
            pageScroll[(int)tab] = scroll;
            scroll = pageScroll[(int)page];
            tab = page;
            editing = false;
        }

        private void SetLock(ControlTypes bits)
        {
            if (locked == bits) return;
            if (locked != ControlTypes.None) InputLockManager.RemoveControlLock(LockName);
            if (bits != ControlTypes.None) InputLockManager.SetControlLock(bits, LockName);
            locked = bits;
        }

        private void Update()
        {
            if (FlightPanel.Planning) { editing = false; SetLock(ControlTypes.None); return; }
            if (hidden) return;
            if (Input.GetKeyDown(KeyCode.B) && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
                && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))) SetVisible(!shown);
            if (!shown) return;
            var mouse = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            bool over = area.Contains(mouse);
            if (!over && Input.GetMouseButtonDown(0)) { editing = false; clearFocus = true; }
            ControlTypes bits = ControlTypes.None;
            if (over)
            {
                if (HighLogic.LoadedSceneIsEditor) bits |= ControlTypes.EDITOR_LOCK;
                else if (HighLogic.LoadedSceneIsFlight) bits |= ControlTypes.CAMERACONTROLS |
                    ControlTypes.MAP_UI | ControlTypes.TWEAKABLES_ANYCONTROL | ControlTypes.TARGETING;
                else bits |= ControlTypes.KSC_FACILITIES | ControlTypes.TRACKINGSTATION_UI;
            }
            if (editing) bits |= ControlTypes.KEYBOARDINPUT | ControlTypes.ALL_SHIP_CONTROLS;
            SetLock(bits);
        }

        private void OnGUI()
        {
            if (FlightPanel.Planning || !shown || hidden || HighLogic.CurrentGame == null || HighLogic.Skin == null) return;
            var previous = GUI.skin;
            try
            {
                GUI.skin = HighLogic.Skin;
                if (heading == null) Style();
                area.width = Mathf.Min(560, Screen.width - 4);
                area.height = Mathf.Min(645, Screen.height - 12);
                area.x = Mathf.Clamp(area.x, 0, Screen.width - area.width);
                area.y = Mathf.Clamp(area.y, 0, Screen.height - area.height);
                area = GUILayout.Window(controlId, area, Draw, GUIContent.none,
                    GUILayout.Width(area.width), GUILayout.Height(area.height));
            }
            finally { GUI.skin = previous; }
        }

        private void Draw(int id)
        {
            if (clearFocus || Event.current.type == EventType.MouseDown || (editing && Event.current.type == EventType.KeyDown
                && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.Escape)))
            {
                clearFocus = false;
                GUI.FocusControl(null);
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label(icon, GUILayout.Width(36), GUILayout.Height(36));
            GUILayout.Label("F A R B O U N D", heading, GUILayout.Height(36));
            GUILayout.FlexibleSpace();
            GUILayout.Label("CTRL + SHIFT + B", small, GUILayout.Height(36));
            if (GUILayout.Button("Close", GUILayout.Width(62), GUILayout.Height(30))) SetVisible(false);
            GUILayout.EndHorizontal();

            for (int i = 0; i < Titles.Length; i += 5)
            {
                GUILayout.BeginHorizontal();
                for (int j = i; j < i + 5; ++j)
                {
                    if (GUILayout.Button(Titles[j], (int)tab == j ? selected : navigation,
                        GUILayout.Width((area.width - 47) / 5f), GUILayout.Height(29)))
                    {
                        GUI.FocusControl(null);
                        Select((Page)j);
                    }
                }
                GUILayout.EndHorizontal();
            }
            if (BinaryFlight.Current != null && BinaryFlight.Current.Active)
            {
                if (GUILayout.Button("Two-body gravity active     /     Open binary controls"))
                { Select(Page.Drives); driveView = 1; scroll = Vector2.zero; }
            }
            GUILayout.Space(6);
            scroll = GUILayout.BeginScrollView(scroll, false, true, GUILayout.ExpandHeight(true));
            GUILayout.BeginVertical(GUILayout.Width(area.width - 56));
            switch (tab)
            {
                case Page.Overview: Overview(); break;
                case Page.Workshop: WorkshopPanel.Draw(); break;
                case Page.Explore: ExplorationPanel.Draw(); break;
                case Page.Flight: FlightPanel.Draw(); break;
                case Page.Drives:
                    driveView = GUILayout.Toolbar(driveView, DriveViews);
                    if (driveView == 0) DrivePanel.Draw();
                    else BinaryPanel.Draw();
                    break;
                case Page.Colonies: SettlementPanel.Draw(); break;
                case Page.Shipyard: YardPanel.Draw(); break;
                case Page.Industry: IndustryPanel.Draw(); break;
                case Page.Friends: MultiplayerPanel.Draw(); break;
                case Page.Studio: AmbiencePanel.Draw(); break;
            }
            GUILayout.EndVertical();
            GUILayout.EndScrollView();
            if (Event.current.type == EventType.Repaint)
                editing = GUIUtility.keyboardControl != 0 &&
                    (GUI.GetNameOfFocusedControl() ?? "").StartsWith("FarboundInput", StringComparison.Ordinal);
            GUI.DragWindow(new Rect(0, 0, area.width - 90, 55));
        }

        private void Overview()
        {
            if (extension != null && !extension.Disposed)
            {
                var active = extension;
                if (GUILayout.Button("<  Mission desk")) { extension = null; scroll = Vector2.zero; return; }
                GUILayout.Label(active.Title, heading);
                var skin = GUI.skin;
                var tint = GUI.color;
                bool enabled = GUI.enabled;
                try { active.Draw(); }
                catch (ExitGUIException) { throw; }
                catch (Exception ex)
                {
                    Debug.LogError("[Farbound] Extension " + active.Id + " stopped: " + ex);
                    active.Dispose();
                    extension = null;
                    GUIUtility.ExitGUI();
                }
                finally { GUI.skin = skin; GUI.color = tint; GUI.enabled = enabled; }
                return;
            }
            var vessel = HighLogic.LoadedSceneIsFlight && FlightGlobals.ready ? FlightGlobals.ActiveVessel : null;
            GUILayout.Label(vessel != null && vessel.mainBody != null
                ? vessel.vesselName + "   /   " + vessel.mainBody.bodyName : "Mission desk", heading);
            var sim = SettlementScenario.Current;
            if (GUILayout.Button(checking ? "<  Back to missions" : "Check installation    /    Core or Full"))
                checking = !checking;
            if (checking) { Readiness(); return; }
            if (vessel != null && sim != null && sim.Ready && !LunaRelay.GuestMode && sim.Data.Sites.Count > 0)
                NetworkReport(sim);
            GUILayout.Label("First flight", small);
            GUILayout.Label("Start with a short hop and a safe recovery. Open Explore for a flight lesson, a science reading and your next objective.");
            Link(Page.Explore, ExplorationPanel.Status());
            Link(Page.Workshop, WorkshopPanel.Status());
            if (vessel != null) Link(Page.Flight, FlightPanel.Status());
            GUILayout.Space(6);
            GUILayout.Label("Build away from home", small);
            GUILayout.Label("Commission a crewed Hearth. In Colonies, open Plan and place a pad beside HQ. File a design in the VAB, then build it at your new yard.");
            Link(Page.Colonies, SettlementPanel.Status());
            Link(Page.Shipyard, HighLogic.LoadedSceneIsEditor ? BasePanel.Status() : YardPanel.Status());
            Link(Page.Industry, IndustryPanel.Status());
            GUILayout.Space(6);
            GUILayout.Label("Beyond the home system", small);
            bool extras = FlightGlobals.Bodies != null && FlightGlobals.Bodies.Exists(b => b != null && b.bodyName == "Oriven");
            GUILayout.Label(extras ? "Oriven and Caldris are charted. Open Drives for the Mysa and Tirin gravity simulator."
                : "The home system is available. The optional star pack needs Kopernicus and its dependencies.");
            Link(Page.Drives, DrivePanel.Status());
            Link(Page.Friends, MultiplayerPanel.Status());
            Link(Page.Studio, AmbiencePanel.Status());
            var registered = FarboundExtensions.Snapshot;
            if (registered.Length > 0) GUILayout.Label("Installed extensions", small);
            foreach (var item in registered)
            {
                if (item.Disposed) continue;
                string detail = null;
                try { detail = item.Summary?.Invoke(); }
                catch (ExitGUIException) { throw; }
                catch (Exception ex)
                {
                    Debug.LogError("[Farbound] Extension " + item.Id + " summary stopped: " + ex);
                    item.Dispose();
                    continue;
                }
                if (GUILayout.Button(item.Title + (string.IsNullOrEmpty(detail) ? "" : "   /   " + detail)))
                {
                    extension = item;
                    scroll = Vector2.zero;
                }
            }
        }

        private void Readiness()
        {
            string version = Versioning.version_major + "." + Versioning.version_minor + "." + Versioning.Revision;
            GUILayout.Label("KSP " + version + "    /    Farbound " + typeof(FarboundWindow).Assembly.GetName().Version, small);
            GUILayout.Label("Choose the archive you installed. Check what KSP loaded before starting an expedition.");
            GUILayout.BeginHorizontal();
            bool core = GUILayout.Button("Check Core");
            bool full = GUILayout.Button("Check Full");
            GUILayout.EndHorizontal();
            if (core || full)
            {
                report = new CatalogReport();
                try { FarboundSmoke.Catalog(report.Accept); }
                catch (Exception ex) { report.Problems.Add("Scan interrupted (" + ex.GetType().Name + ")."); }
                report.Finish(full, version);
            }
            if (report == null) return;
            GUILayout.Label(report.Problems.Count == 0 ? "Catalog checks passed" : "Review the installation", heading);
            GUILayout.Label(report.Parts + " parts    /    " + report.Resources + " resources    /    " +
                report.Experiments + " experiments    /    " + report.Bodies + " bodies checked");
            if (report.Mods.Count > 0) GUILayout.Label(string.Join("    /    ", report.Mods.ToArray()));
            if (report.Omitted) GUILayout.Label("Kerbalism compatibility omits the nine science parts.");
            foreach (string problem in report.Problems) GUILayout.Label(problem);
            GUILayout.Label(report.Problems.Count == 0
                ? "Next, try the flight school, launch a stock pod, quicksave and reload. This scan cannot test flight or persistence."
                : "Quit before loading a save that depends on missing parts or worlds. Check that the right dependencies are installed.");
        }

        private void NetworkReport(SettlementScenario game)
        {
            int online = 0, staff = 0, paused = 0, moving = 0;
            double kits = 0;
            foreach (var s in game.Data.Sites)
            {
                if (!s.Online) continue;
                online++; staff += s.Workers; kits += s.Stock(Freight.Kits);
                if (s.Mining != null && s.Mining.Stage == RunStage.Service && !s.Mining.Enabled) paused++;
            }
            foreach (var route in game.Data.Routes)
            {
                if (route.InTransit) moving++;
                else if (!route.Enabled) paused++;
            }
            GUILayout.Label("SETTLEMENTS    /    SHIFT " + game.Data.Days.ToString("N0"), small);
            GUILayout.BeginHorizontal(card);
            GUILayout.BeginVertical();
            GUILayout.Label(online + " / " + game.Data.Sites.Count + " online     " + staff +
                " working     " + kits.ToString("N1") + " kits");
            GUILayout.Label(moving + " loads in flight    /    " + paused + " services paused");
            GUILayout.EndVertical();
            if (GUILayout.Button("Manage  >", GUILayout.Width(102), GUILayout.Height(43))) Select(Page.Colonies);
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
        }

        private void Link(Page page, string detail)
        {
            GUILayout.BeginHorizontal(card);
            GUILayout.Label(detail ?? "", GUILayout.ExpandWidth(true));
            if (GUILayout.Button(Titles[(int)page] + "  >", GUILayout.Width(102))) Select(page);
            GUILayout.EndHorizontal();
        }

        private void Style()
        {
            fill = Swatch(new Color32(32, 47, 61, 255));
            accent = Swatch(new Color32(36, 116, 116, 255));
            heading = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            heading.normal.textColor = Color.white;
            small = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            small.normal.textColor = new Color32(129, 229, 208, 255);
            card = new GUIStyle { padding = new RectOffset(8, 4, 3, 3), margin = new RectOffset(0, 0, 2, 2) };
            card.normal.background = fill;
            navigation = new GUIStyle(GUI.skin.button) { fontSize = 13, margin = new RectOffset(2, 2, 2, 2),
                border = new RectOffset(0, 0, 0, 0), padding = new RectOffset(2, 2, 2, 2) };
            navigation.normal.background = fill;
            navigation.normal.textColor = new Color32(221, 231, 239, 255);
            navigation.hover.background = accent;
            selected = new GUIStyle(navigation) { fontStyle = FontStyle.Bold };
            selected.normal.background = accent;
            selected.normal.textColor = Color.white;
        }

        private static Texture2D Swatch(Color c)
        {
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        private static Texture2D Beacon()
        {
            var t = new Texture2D(38, 38, TextureFormat.RGBA32, false);
            for (int i = 0; i < 38; i++)
                for (int j = 0; j < 38; j++)
                {
                    float x = i - 18.5f, y = j - 18.5f, r = Mathf.Sqrt(x * x + y * y);
                    Color32 c = new Color32(18, 35, 48, 255);
                    if (r > 18) c.a = 0;
                    if (Mathf.Abs(r - 14) < 1 && x + y < 10) c = new Color32(81, 202, 190, 255);
                    if (Mathf.Abs(x + 1) < 1.5f || Mathf.Abs(y - 1) < 1.5f)
                        if (Mathf.Abs(x + 1) + Mathf.Abs(y - 1) < 10) c = new Color32(248, 249, 249, 255);
                    if ((x - 10) * (x - 10) + (y - 10) * (y - 10) < 9) c = new Color32(255, 183, 74, 255);
                    t.SetPixel(i, j, c);
                }
            t.Apply();
            return t;
        }
    }
}
