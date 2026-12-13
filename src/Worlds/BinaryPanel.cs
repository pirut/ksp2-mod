using System;
using UnityEngine;

namespace Farbound
{
    // Snapshots and burns below belong only to the simulator. The separate,
    // two-step live control never executes a plotted impulse on the vessel.
    public static class BinaryPanel
    {
        private static readonly BinaryArc Arc = new BinaryArc();
        private static readonly BinaryChart Chart = new BinaryChart();
        private static BinaryPair pair = BinaryPair.Ideal;
        private static PairState origin = BinaryPair.Ideal.Circular(false);
        private static string scenario = "Mysa departure", notice;
        private static int dx = 30, dy = -160, dz, cursor;
        private static double playStart;
        private static bool dirty = true, playing, usedFlight;
        private static Guid pending;

        private static void Start(BinaryPair model, PairState state, string name, bool sampled,
            int x = 0, int y = 0)
        {
            pair = model;
            origin = state;
            scenario = name;
            usedFlight = sampled;
            dx = x; dy = y; dz = 0;
            cursor = 0;
            dirty = true;
            playing = false;
            notice = null;
        }

        public static void Draw()
        {
            BinaryFlight flight = BinaryFlight.Current;
            Vessel ship = flight == null ? null : FlightGlobals.ActiveVessel;
            string host = ship == null || ship.mainBody == null ? null : ship.mainBody.bodyName;
            bool inPair = host == "Mysa" || host == "Tirin";
            if (flight == null || !inPair || ship.id != pending) pending = Guid.Empty;

            if (flight != null && flight.Active)
            {
                if (GUILayout.Button("Turn OFF local gravity     •     " + flight.Applied.ToString("F5") + " m/s² added"))
                    flight.Stop("Pilot request.");
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Flyby")) Start(BinaryPair.Ideal, BinaryPair.Ideal.Circular(false),
                "Mysa departure", false, 30, -160);
            if (GUILayout.Button("Mysa")) Start(BinaryPair.Ideal, BinaryPair.Ideal.Circular(false), "Mysa orbit", false);
            if (GUILayout.Button("Tirin")) Start(BinaryPair.Ideal, BinaryPair.Ideal.Circular(true), "Tirin orbit", false);
            if (GUILayout.Button("L1 drift")) Start(BinaryPair.Ideal, BinaryPair.Ideal.Saddle, "L1 + 1 m/s", false);
            if (inPair && GUILayout.Button("Sample ship"))
            {
                notice = flight.Capture(out BinaryPair live, out PairState snapshot);
                if (notice == null) Start(live, snapshot, "Flight snapshot", true);
            }
            GUILayout.EndHorizontal();
            if (notice != null) GUILayout.Label(notice);

            if (dirty)
            {
                Arc.Trace(pair, origin, new PairVector(dx, dy, dz));
                Chart.Render(pair, Arc);
                dirty = false;
            }
            if (playing && Event.current.type == EventType.Repaint)
            {
                double seconds = (Time.realtimeSinceStartup - playStart) * 1800;
                while (cursor < Arc.Last && Arc.Times[cursor + 1] <= seconds) cursor++;
                if (cursor == Arc.Last) playing = false;
            }
            GUILayout.Label(scenario + "    •    " + (usedFlight ? "Loaded period" : "Ideal pair") +
                " " + (pair.Period / 3600).ToString("F2") + " h    •    " + Result());
            Rect bounds = GUILayoutUtility.GetRect(40f, 182f, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint) Chart.Draw(bounds, Arc.States[cursor].Position);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(playing ? "Pause" : "Play", GUILayout.Width(70)))
            {
                playing = !playing;
                if (playing && cursor == Arc.Last) cursor = 0;
                playStart = Time.realtimeSinceStartup - Arc.Times[cursor] / 1800;
            }
            int seek = Mathf.RoundToInt(GUILayout.HorizontalSlider(cursor, 0, Math.Max(1, Arc.Last)));
            if (cursor != seek) Move(Math.Min(seek, Arc.Last));
            GUILayout.Label("+" + Duration(Arc.Times[cursor]), GUILayout.Width(85));
            GUILayout.EndHorizontal();
            PairState selected = Arc.States[cursor];
            GUILayout.Label("Mysa " + Km((selected.Position - pair.A).Length - BinaryPair.RadiusA) +
                "     Tirin " + Km((selected.Position - pair.B).Length - BinaryPair.RadiusB) +
                "     Height off plane " + Km(selected.Position.Z));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Near Mysa")) Move(Arc.ClosestA);
            if (GUILayout.Button("Near Tirin")) Move(Arc.ClosestB);
            if (Arc.Transition >= 0 && GUILayout.Button("SOI change")) Move(Arc.Transition);
            if (GUILayout.Button("Coast from here") && pair.Classify(selected) == ArcEnd.Horizon)
                Start(pair, selected, "Next leg", usedFlight);
            GUILayout.EndHorizontal();
            var impulse = new PairVector(dx, dy, dz);
            GUILayout.Label("Trial burn at start    •    " +
                impulse.Length.ToString("F1") + " m/s    •    Simulation only");
            Adjust("X  toward Tirin", ref dx);
            Adjust("Y  along orbit", ref dy);
            Adjust("Z  orbit normal", ref dz);
            if (pair.BurnComponents(origin, impulse, out PairVector burn))
                GUILayout.Label("Prograde " + Signed(burn.X) + "    Radial out " + Signed(burn.Y) +
                                "    Normal " + Signed(burn.Z) + " m/s");
            if (GUILayout.Button("Clear trial burn")) { dx = dy = dz = 0; Move(0); dirty = true; }
            GUILayout.Label("Top view in the rotating frame. Orange is Mysa, blue is Tirin. The dashed circle marks Tirin's stock sphere of influence. The cross marks L1, " +
                Km(pair.B.X - pair.L1) + " from Tirin's center.");
            GUILayout.Label("The plot includes both gravity fields for up to one orbit. Play runs at 1,800×. Coast from here starts another leg at the marker. KSP map lines use one field at a time.");
            if (!inPair)
                GUILayout.Label("For a flight snapshot, fly above 6 km near Mysa or Tirin with the optional systems installed.");
            else if (!flight.Active)
                DrawConsent(flight, ship);
        }

        private static void DrawConsent(BinaryFlight flight, Vessel ship)
        {
            GUILayout.Label("Experimental in-flight gravity    •    OFF");
            if (!String.IsNullOrEmpty(flight.Status)) GUILayout.Label(flight.Status);
            GUILayout.Label("This changes the actual flight path of the active craft at 1×. It stops on warp, packing or a vessel change. Use a test save without multiplayer or other gravity mods.");
            if (pending == Guid.Empty)
            {
                if (GUILayout.Button("Review local gravity for this craft")) pending = ship.id;
            }
            else
            {
                GUILayout.Label("Apply the second gravity field to " + ship.vesselName + "? Trial burns stay in the simulator.");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Enable on this vessel")) { pending = Guid.Empty; flight.EnableHere(); }
                if (GUILayout.Button("Cancel")) pending = Guid.Empty;
                GUILayout.EndHorizontal();
            }
        }

        private static void Move(int index) { playing = false; cursor = index; }

        private static void Adjust(string name, ref int value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(name, GUILayout.Width(118));
            int next = Mathf.RoundToInt(GUILayout.HorizontalSlider(value, -350, 350));
            if (GUILayout.Button("−", GUILayout.Width(28))) next--;
            if (GUILayout.Button("+", GUILayout.Width(28))) next++;
            next = Math.Max(-350, Math.Min(350, next));
            GUILayout.Label(next.ToString("+0;-0;0"), GUILayout.Width(48));
            GUILayout.EndHorizontal();
            if (value != next) { value = next; Move(0); dirty = true; }
        }

        private static string Km(double meters) => (meters / 1000).ToString("F1") + " km";
        private static string Signed(double value) => value.ToString("+0.0;-0.0;0.0");
        private static string Duration(double seconds) => TimeSpan.FromSeconds(seconds).ToString(@"hh\:mm\:ss");
        private static string Result()
        {
            switch (Arc.End)
            {
                case ArcEnd.Mysa: return "Mysa below 6 km";
                case ArcEnd.Tirin: return "Tirin below 6 km";
                case ArcEnd.Range: return "Out of range";
                case ArcEnd.Invalid: return "Invalid trajectory";
                default: return "Coasting";
            }
        }
    }

    // Cached orthographic plot. The pixel buffer changes only on a new trace,
    // so a moving marker costs two draws independently of the sample count.
    internal sealed class BinaryChart
    {
        private const int W = 500, H = 182;
        private readonly Color32[] pixels = new Color32[W * H];
        private Texture2D plot;
        private double scale, x0, y0;
        private static readonly Color32 Grid = new Color32(29, 51, 65, 255);
        private static readonly Color32 Track = new Color32(100, 233, 208, 255);
        private static readonly Color32 White = new Color32(249, 246, 218, 255);

        private int X(PairVector p) => (int)Math.Round(x0 + p.X * scale);
        private int Y(PairVector p) => (int)Math.Round(y0 + p.Y * scale);

        private void Pixel(int x, int y, Color32 c)
        {
            if ((uint)x < W && (uint)y < H) pixels[y * W + x] = c;
        }

        private void Disk(PairVector p, double radius, Color32 c)
        {
            int r = Math.Max(2, (int)Math.Round(radius * scale)), cx = X(p), cy = Y(p);
            for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                    if (x * x + y * y <= r * r) Pixel(cx + x, cy + y, c);
        }

        internal void Render(BinaryPair pair, BinaryArc arc)
        {
            double left = pair.A.X - 420000, right = pair.B.X + BinaryPair.SphereB;
            double top = BinaryPair.SphereB, bottom = -top;
            for (int i = 0; i <= arc.Last; i++)
            {
                var r = arc.States[i].Position;
                left = Math.Min(left, r.X); right = Math.Max(right, r.X);
                top = Math.Max(top, r.Y); bottom = Math.Min(bottom, r.Y);
            }
            scale = Math.Min((W - 22) / (right - left), (H - 18) / (top - bottom));
            x0 = .5 * (W - (left + right) * scale);
            y0 = .5 * (H - (top + bottom) * scale);
            Color32 sky = new Color32(10, 23, 34, 255);
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = (i % W % 40 == 10 || i / W % 40 == 10) ? Grid : sky;
            for (int x = 0; x < W; x++) Pixel(x, (int)y0, new Color32(60, 84, 94, 255));
            Color32 circle = new Color32(91, 145, 195, 255);
            for (int i = 0; i < 720; i++)
            {
                if (i % 15 >= 9) continue;
                double angle = i * Math.PI / 360;
                var point = pair.B + new PairVector(Math.Cos(angle), Math.Sin(angle)) * BinaryPair.SphereB;
                Pixel(X(point), Y(point), circle);
            }
            Disk(pair.A, BinaryPair.RadiusA, new Color32(222, 128, 76, 255));
            Disk(pair.B, BinaryPair.RadiusB, new Color32(115, 188, 242, 255));
            for (int i = 0; i <= arc.Last; i++)
            {
                var p = arc.States[i].Position;
                Pixel(X(p), Y(p), Track);
                Pixel(X(p), Y(p) + 1, Track);
            }
            var l1 = new PairVector(pair.L1, 0);
            for (int i = -4; i <= 4; i++)
            {
                Pixel(X(l1) + i, Y(l1), White);
                Pixel(X(l1), Y(l1) + i, White);
            }
            Disk(arc.States[0].Position, 0, White);
            if (plot == null) plot = new Texture2D(W, H, TextureFormat.RGBA32, false);
            plot.SetPixels32(pixels);
            plot.Apply(false);
        }

        internal void Draw(Rect bounds, PairVector p)
        {
            if (plot == null) return;
            float factor = Mathf.Min(bounds.width / W, bounds.height / H);
            Rect rect = new Rect(bounds.center.x - factor * W / 2, bounds.center.y - factor * H / 2,
                                 factor * W, factor * H);
            GUI.DrawTexture(rect, plot);
            float x = rect.x + factor * X(p), y = rect.yMax - factor * Y(p);
            GUI.DrawTexture(new Rect(x - 3, y - 3, 7, 7), Texture2D.whiteTexture);
        }
    }
}
