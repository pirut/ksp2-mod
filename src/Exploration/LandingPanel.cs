using System;
using UnityEngine;

namespace Farbound
{
    // This panel has only an in-memory training craft. No flight input bindings,
    // scenario hooks, time settings, vessel resources or save writes.
    internal static class LandingPanel
    {
        private static readonly string[] Names = { "Minmus    /    1", "Mun    /    2", "Tylo    /    3" };
        private static readonly Color Mint = new Color32(111, 233, 203, 255);
        private static readonly Color Amber = new Color32(255, 190, 98, 255);
        private static readonly Color Pale = new Color32(212, 228, 244, 255);
        private static readonly Color Dark = new Color32(13, 27, 42, 255);
        private static readonly Color[] Terrain =
        {
            new Color32(63, 124, 123, 255), new Color32(92, 101, 119, 255), new Color32(151, 100, 68, 255)
        };
        private static readonly double[] Best = { -1, -1, -1 };
        private static int course;
        private static LandingModel ship = new LandingModel(LandingCourse.Courses[0]);
        private static bool running, demonstration;
        private static float lastDraw = -1;
        private static double accumulator;
        private static GUIStyle legend;

        internal static void Suspend()
        {
            running = false;
            lastDraw = -1;
        }

        private static void Restart(int index)
        {
            course = index;
            ship = new LandingModel(LandingCourse.Courses[index]);
            accumulator = 0;
            demonstration = false;
            Suspend();
        }

        private static void Advance(double seconds)
        {
            ship.Advance(seconds, demonstration);
            if (ship.Result == Touchdown.Flying) return;
            running = false;
            if (ship.Result == Touchdown.Landed && !ship.UsedCoach)
                Best[course] = Math.Max(Best[course], ship.Remaining);
        }

        private static void Clock()
        {
            // Layout occurs before repaint. Ignore intervals while hidden and
            // discard long frame gaps instead of catching up a missed landing.
            if (Event.current.type != EventType.Layout) return;
            float now = Time.realtimeSinceStartup;
            float elapsed = now - lastDraw;
            if (lastDraw >= 0 && elapsed > 0.5f) running = false;
            if (running && lastDraw >= 0 && elapsed > 0)
            {
                accumulator += elapsed * 0.5;
                double seconds = Math.Floor(accumulator * 100) / 100;
                if (seconds > 0) { Advance(seconds); accumulator -= seconds; }
            }
            lastDraw = now;
        }

        internal static void Draw()
        {
            Clock();
            if (HighLogic.LoadedSceneIsFlight && Time.timeScale > 0)
                GUILayout.Label("Live flight continues. Pause KSP first or practise from the space center.");
            int next = GUILayout.Toolbar(course, Names);
            if (next != course) Restart(next);

            var box = GUILayoutUtility.GetRect(10, 160, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint) Paint(box);
            bool active = ship.Result == Touchdown.Flying;
            GUILayout.BeginHorizontal();
            bool original = GUI.enabled;
            GUI.enabled = original && active;
            if (GUILayout.Button(running ? "Pause sim" : "Fly at 1/2x")) running = !running;
            if (GUILayout.Button("Step 0.5 s")) { running = false; Advance(0.5); }
            if (GUILayout.Button(demonstration ? "Take over" : "Show me"))
            {
                if (demonstration) demonstration = false;
                else { Restart(course); demonstration = running = true; }
            }
            GUI.enabled = original;
            if (GUILayout.Button("Retry")) Restart(course);
            GUILayout.EndHorizontal();

            GUI.enabled = original && ship.Result == Touchdown.Flying && !demonstration;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Power " + (ship.Throttle * 100).ToString("0") + "%", GUILayout.Width(95));
            float throttle = GUILayout.HorizontalSlider((float)ship.Throttle, 0f, 1f);
            if (throttle != (float)ship.Throttle) throttle = (float)Math.Round(throttle, 2);
            if (GUILayout.Button("Cut", GUILayout.Width(48))) throttle = 0;
            if (GUILayout.Button("Hover", GUILayout.Width(62))) throttle = (float)ship.Hover;
            if (GUILayout.Button("Full", GUILayout.Width(48))) throttle = 1;
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Tilt " + ship.Tilt.ToString("+0;-0;0") + " deg", GUILayout.Width(95));
            float tilt = GUILayout.HorizontalSlider((float)ship.Tilt, -(float)LandingModel.MaxTilt, (float)LandingModel.MaxTilt);
            if (tilt != (float)ship.Tilt) tilt = (float)Math.Round(tilt);
            if (GUILayout.Button("Level", GUILayout.Width(65))) tilt = 0;
            GUILayout.EndHorizontal();
            if (GUI.enabled && (Math.Abs(throttle - ship.Throttle) > 1e-6 || Math.Abs(tilt - ship.Tilt) > 1e-5))
                ship.Set(throttle, tilt);
            GUI.enabled = original;

            GUILayout.Label(ship.Feedback());
            GUILayout.Label("Touch down on the green pad within " + ship.Course.HalfPad.ToString("0") +
                " m of center. Limits are 2.5 m/s down, 1.5 m/s sideways and 8 degrees tilt.");
            GUILayout.Label("Gravity " + ship.Gravity.ToString("0.00") + " m/s²   /   Level hover " +
                (100 * ship.Hover).ToString("0") + "%   /   " +
                (Best[course] < 0 ? "No solo landing yet" : "Best reserve " + Best[course].ToString("0.00") + " kg"));
            GUILayout.Label("Show me replays the approach with guidance. Step advances the simulator only. " +
                "The brake cue estimates the height needed at full vertical thrust. Leave margin for tilt and fuel.");
        }

        private static void Rectangle(float x, float y, float width, float height, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture);
        }

        private static void Text(float x, float y, string title, Color color)
        {
            GUI.color = Color.white;
            legend.normal.textColor = color;
            GUI.Label(new Rect(x, y, 165, 20), title, legend);
        }

        private static void Paint(Rect box)
        {
            if (legend == null)
                legend = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft,
                    wordWrap = false, padding = new RectOffset(0, 0, 0, 0)
                };
            var previous = GUI.color;
            var matrix = GUI.matrix;
            GUI.BeginGroup(box);
            try
            {
                float width = box.width, ground = box.height - 21;
                float center = width / 2, scale = width / 250f;
                float pad = scale * (float)ship.Course.HalfPad;
                float x = center + scale * (float)ship.X;
                float y = ground - (float)(ship.Height / Math.Max(ship.Course.Height, ship.Height)) * (ground - 44);
                Rectangle(0, 0, width, box.height, Dark);
                for (int i = 1; i < 32; i++)
                    Rectangle(i * 137 % 479 * width / 480, 28 + (i * 43 % 74), 1, 1, Pale);
                Color baseColor = Terrain[course];
                Color ridge = Color.Lerp(Dark, baseColor, 0.55f);
                for (int i = 0; i < 64; ++i)
                {
                    float h = 7 + 7 * Mathf.Cos(i * 0.3f + course) + 9 * Mathf.Abs(Mathf.Sin(i * 0.21f));
                    Rectangle(i * width / 64, ground - h, width / 64 + 1, h, ridge);
                }
                Rectangle(0, ground, width, 4, baseColor);
                Rectangle(center - pad, ground - 2, 2 * pad, 5, Mint);
                for (int i = 0; i < 10; i++) Rectangle(center, ground - 4 - i * 10, 1, 5, Mint);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    float post = center + sign * pad;
                    Rectangle(post, ground - 10, 1, 10, Pale);
                    Rectangle(post - 2, ground - 13, 5, 4, Mint);
                }
                GUIUtility.RotateAroundPivot((float)ship.Tilt, new Vector2(x, y - 10));
                if (ship.Throttle > 0 && ship.Result == Touchdown.Flying)
                {
                    float plume = 3 + (float)ship.Throttle * (10 + 2 * Mathf.Sin((float)ship.Elapsed * 38));
                    Rectangle(x - 2, y - 4, 4, plume, Amber);
                    Rectangle(x - 1, y - 4, 2, plume * 0.65f, Color.white);
                }
                Rectangle(x - 5, y - 19, 10, 4, Pale);
                Rectangle(x - 8, y - 16, 16, 9, Pale);
                Rectangle(x - 5, y - 15, 10, 4, Dark);
                Rectangle(x - 3, y - 7, 6, 3, Amber);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Rectangle(x + sign * 8 - 1, y - 11, 2, 10, Pale);
                    Rectangle(x + sign * 8 - 3, y - 2, 6, 2, Pale);
                }
                GUI.matrix = matrix;
                Rectangle(0, 0, width, 22, Dark);
                Text(8, 1, "ALT   " + ship.Height.ToString("0.0") + " m", Pale);
                Text(width * 0.24f, 1, (ship.Vertical > 0 ? "UP   " : "DOWN   ") + Math.Abs(ship.Vertical).ToString("0.0") + " m/s", Pale);
                Text(width * 0.52f, 1, "DRIFT   " + ship.Horizontal.ToString("+0.0;-0.0;0.0") + " m/s", Pale);
                Text(width * 0.80f, 1, "FUEL   " + ship.Remaining.ToString("0.0") + " kg", Mint);
                Rectangle(0, 22, width * (float)(ship.Remaining / ship.Course.Fuel), 2, Mint);
                Text(8, ground + 3, ship.Result != Touchdown.Flying ? ship.Result.ToString().ToUpperInvariant() :
                    (demonstration ? "COACH" : running ? "FLYING" : "PAUSED") + "   " + ship.Elapsed.ToString("0.0") + " s", Mint);
                Text(width * 0.36f, ground + 3, "OFFSET   " + ship.X.ToString("+0.0;-0.0;0.0") + " m", Pale);
                Text(width * 0.70f, ground + 3, "BRAKE   " + ship.StopHeight.ToString("0.0") + " m", Amber);
            }
            finally
            {
                GUI.matrix = matrix;
                GUI.color = previous;
                GUI.EndGroup();
            }
        }
    }
}
