using System;
using UnityEngine;
using static Farbound.FlightTelemetry;

namespace Farbound
{
    [KSPScenario(ScenarioCreationOptions.AddToAllGames, GameScenes.FLIGHT)]
    public sealed class FarboundFlightDeck : ScenarioModule
    {
        internal static FarboundFlightDeck Instance { get; private set; }
        internal readonly FlightTelemetry Data = new FlightTelemetry();
        internal bool Readout, MapGuides, OnRight;
        private bool hidden;
        private Vessel launchShip;
        private double launchUT;
        private GUIStyle small, title;
        private static readonly Color Background = new Color(0.03f, 0.065f, 0.10f, 0.92f);
        private static readonly Color Cyan = new Color(0.32f, 0.91f, 0.98f);
        private static readonly Color Yellow = new Color(1f, 0.79f, 0.30f);
        private static readonly Color Violet = new Color(0.8f, 0.64f, 1f);
        private static readonly Color Warning = new Color(1f, 0.53f, 0.4f);

        public override void OnAwake()
        {
            base.OnAwake();
            Instance = this;
            GameEvents.onHideUI.Add(Hide);
            GameEvents.onShowUI.Add(Show);
        }

        private void OnDestroy()
        {
            GameEvents.onHideUI.Remove(Hide);
            GameEvents.onShowUI.Remove(Show);
            if (Instance == this) Instance = null;
        }

        private void Hide() { hidden = true; }
        private void Show() { hidden = false; }

        public override void OnLoad(ConfigNode node)
        {
            base.OnLoad(node);
            bool.TryParse(node.GetValue("readout"), out Readout);
            bool.TryParse(node.GetValue("mapGuides"), out MapGuides);
            bool.TryParse(node.GetValue("onRight"), out OnRight);
        }

        public override void OnSave(ConfigNode node)
        {
            base.OnSave(node);
            node.SetValue("readout", Readout.ToString(), true);
            node.SetValue("mapGuides", MapGuides.ToString(), true);
            node.SetValue("onRight", OnRight.ToString(), true);
        }

        internal bool Counting => CurrentCount >= 0;

        internal static int CurrentCount
        {
            get
            {
                if (Instance == null || Instance.launchShip == null) return -1;
                double remaining = Instance.launchUT - Planetarium.GetUniversalTime();
                if (!CanCount(Instance.launchShip) || remaining <= -1.5 || remaining > 10)
                {
                    CancelCount();
                    return -1;
                }
                return Math.Max(0, (int)Math.Ceiling(remaining));
            }
        }

        private static bool CanCount(Vessel ship) =>
            ship != null && ship == FlightGlobals.ActiveVessel && ship.loaded &&
            (ship.situation == Vessel.Situations.PRELAUNCH || ship.LandedOrSplashed);

        internal static void CancelCount()
        {
            if (Instance != null) Instance.launchShip = null;
        }

        internal static void StartCount()
        {
            if (Instance == null || !CanCount(FlightGlobals.ActiveVessel)) return;
            Instance.launchShip = FlightGlobals.ActiveVessel;
            Instance.launchUT = Planetarium.GetUniversalTime() + 10;
        }

        private void OnGUI()
        {
            if (hidden || FlightPanel.Planning || Event.current.type != EventType.Repaint || !FlightGlobals.ready) return;
            bool map = MapGuides && MapView.MapIsEnabled;
            if (!Readout && !map && !Counting) return;
            Vessel ship = FlightGlobals.ActiveVessel;
            if (ship == null || !ship.loaded || ship.orbit == null || ship.mainBody == null) return;
            if (small == null)
            {
                small = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip,
                    wordWrap = false, richText = false
                };
                title = new GUIStyle(small) { fontStyle = FontStyle.Bold };
            }

            Color original = GUI.color;
            try
            {
                if (Readout || map) Data.Refresh(ship, map);
                if (map && PlanetariumCamera.Camera != null && !ship.LandedOrSplashed &&
                    ship.situation != Vessel.Situations.PRELAUNCH) DrawMap(PlanetariumCamera.Camera);
                if (Readout) DrawReadout(ship);
                if (Counting)
                {
                    int seconds = CurrentCount;
                    Badge(Screen.width / 2f - 75, Screen.height * 0.28f,
                        seconds > 0 ? "L A U N C H     T−" + seconds.ToString("0") : "READY TO STAGE", Yellow);
                }
            }
            finally { GUI.color = original; }
        }

        private static void Fill(float x, float y, float width, float height, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture);
        }

        private void Badge(float x, float y, string text, Color accent)
        {
            Fill(x, y, 148, 23, Background);
            Fill(x, y, 3, 23, accent);
            GUI.color = accent;
            GUI.Label(new Rect(x + 8, y, 138, 23), text, title);
        }

        private void DrawReadout(Vessel ship)
        {
            float x = OnRight ? Screen.width - 306 : 20;
            float y = Mathf.Min(118, Screen.height * 0.19f);
            Fill(x, y, 286, 116, Background);
            Fill(x, y, 286, 2, Cyan);
            GUI.color = Cyan;
            GUI.Label(new Rect(x + 10, y + 5, 264, 20),
                ship.mainBody.bodyName + "     " + TimeWarp.CurrentRate.ToString("N0") + "×", title);
            GUI.color = Color.white;
            GUI.Label(new Rect(x + 10, y + 27, 264, 20), "AP  " +
                (ship.orbit.eccentricity < 1 ? Distance(ship.orbit.ApA) : "escape") + "     PE  " +
                Distance(ship.orbit.PeA), small);
            GUI.Label(new Rect(x + 10, y + 47, 264, 20), "AGL  " + Distance(ship.radarAltitude) +
                "     Vertical  " + ship.verticalSpeed.ToString("+0.0;-0.0;0.0") + " m/s", small);
            string next = "No burn planned";
            if (Data.HasBurn) next = "Burn in " + TimeLeft(Data.BurnStart - Data.UT) +
                                    "    for " + TimeLeft(Data.Estimate.Duration);
            if (Data.Crossing > Data.UT && !(Data.BurnStart < Data.Crossing))
                next = Data.Destination + " SOI in " + TimeLeft(Data.Crossing - Data.UT);
            if (Data.Entry > Data.UT && !(Data.BurnStart < Data.Entry))
                next = "Air entry in " + TimeLeft(Data.Entry - Data.UT);
            if (Data.Descending && ship.radarAltitude < 10000)
                next = Data.Descent.CanBrake ? "Est. ignition in " + TimeLeft(Data.Descent.IgnitionTime) :
                                               "Insufficient active thrust";
            if (FarboundRailPilot.Instance != null && FarboundRailPilot.Instance.Armed) next = DrivePanel.Status();
            GUI.color = Yellow;
            GUI.Label(new Rect(x + 10, y + 67, 264, 20), next, small);
            GUI.color = Data.Heat > 0.85 ? Warning : Color.white;
            GUI.Label(new Rect(x + 10, y + 87, 264, 20), "Heat  " + Data.Heat.ToString("P0") +
                      "    " + Data.HotPart, small);
        }

        private bool Project(Camera camera, DriveVector p, out Vector3 pixel)
        {
            Vector3d world = Data.Ship.mainBody.position + new Vector3d(p.X, p.Z, p.Y);
            pixel = camera.WorldToScreenPoint((Vector3)ScaledSpace.LocalToScaledSpace(world));
            pixel.y = Screen.height - pixel.y;
            return pixel.z > 0 && pixel.x >= 0 && pixel.y >= 0 &&
                   pixel.x < Screen.width && pixel.y < Screen.height;
        }

        private void Ring(Camera camera, double radius, DriveVector x, DriveVector y, Color color)
        {
            if (!(radius > 0) || !DriveMath.Finite(radius)) return;
            const int steps = 112;
            Vector3 previous = new Vector3(-100, -100, 0);
            for (int i = 0; i < steps; i++)
            {
                double phi = i * (2 * Math.PI / steps);
                DriveVector p = x * (radius * Math.Cos(phi)) + y * (radius * Math.Sin(phi));
                Vector3 pixel;
                if (!Project(camera, p, out pixel)) continue;
                if (Mathf.Abs(pixel.x - previous.x) + Mathf.Abs(pixel.y - previous.y) < 4) continue;
                Fill(pixel.x - 1, pixel.y - 1, 2, 2, color);
                previous = pixel;
            }
        }

        private void Point(Camera camera, double time, string label, Color color)
        {
            if (!DriveMath.Finite(time) || time < Data.UT || time > Data.Crossing || time > Data.Node) return;
            DriveVector p = FarboundRailPilot.Sample(Data.Ship.orbit, time).Position;
            Vector3 pixel;
            if (!Project(camera, p, out pixel)) return;
            Fill(pixel.x - 3, pixel.y - 3, 6, 6, color);
            Badge(Mathf.Clamp(pixel.x + 7, 0, Screen.width - 150),
                  Mathf.Clamp(pixel.y - 12, 0, Screen.height - 24),
                  label + "  " + TimeLeft(time - Data.UT), color);
        }

        private void DrawMap(Camera camera)
        {
            RailState state = FarboundRailPilot.Sample(Data.Ship.orbit, Data.UT);
            DriveVector x = state.Position.Unit;
            DriveVector y = x.Cross(state.Velocity).Cross(x).Unit;
            CelestialBody body = Data.Ship.mainBody;
            if (body.atmosphere) Ring(camera, body.Radius + body.atmosphereDepth, x, y, Cyan);
            Ring(camera, body.sphereOfInfluence, x, y, Violet);
            Point(camera, Data.Entry, "Air entry", Cyan);
            Point(camera, Data.Crossing, "SOI", Violet);
            if (!Data.HasTrack) return;

            Vector3 first = default(Vector3), last = default(Vector3);
            bool visible = Project(camera, Data.Track[0], out first);
            foreach (DriveVector point in Data.Track)
                if (Project(camera, point, out last)) Fill(last.x - 2, last.y - 2, 4, 4, Yellow);
            if (visible) Badge(first.x + 6, first.y - 26, "Start  " + TimeLeft(Data.BurnStart - Data.UT), Yellow);
            if (Project(camera, Data.Track[Data.Track.Length - 1], out last))
                Badge(last.x + 6, last.y + 3, "Cutoff  " + TimeLeft(Data.BurnStart + Data.Estimate.Duration - Data.UT), Yellow);
        }
    }
}
