using System;
using UnityEngine;

namespace Farbound
{
    internal static class FlightWorkshop
    {
        private static readonly Color Night = new Color32(13, 27, 42, 255);
        private static readonly Color Sea = new Color32(24, 73, 105, 255);
        private static readonly Color Slate = new Color32(69, 107, 144, 255);
        private static readonly Color Mint = new Color32(111, 233, 203, 255);
        private static readonly Color Amber = new Color32(255, 190, 98, 255);
        private static readonly Color Pale = new Color32(212, 228, 244, 255);
        private static readonly string[] Exercises = { "Straight approach", "Drifting approach" };
        private static readonly string[] Profiles = { "Wings level", "45 degree bank" };
        private static Approach approach = new Approach(false);
        private static int course, profile;
        private static float speed = 65, angle = 3, throttle = 35;
        private static float orbitSpeed = 2110;
        private static GUIStyle caption;

        private static void Block(float x, float y, float width, float height, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture);
        }

        private static void Letter(float x, float y, string title, Color color)
        {
            if (caption == null)
                caption = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft, wordWrap = false, padding = new RectOffset(0, 0, 0, 0) };
            caption.normal.textColor = color;
            GUI.color = Color.white;
            GUI.Label(new Rect(x, y, 220, 18), title, caption);
        }

        private static void Canvas(int height, Action<float> render)
        {
            Rect box = GUILayoutUtility.GetRect(10, height, GUILayout.ExpandWidth(true));
            if (Event.current.type != EventType.Repaint) return;
            var previous = GUI.color;
            var matrix = GUI.matrix;
            GUI.BeginGroup(box);
            try
            {
                Block(0, 0, box.width, height, Night);
                render(box.width);
            }
            finally
            {
                GUI.matrix = matrix;
                GUI.color = previous;
                GUI.EndGroup();
            }
        }

        private static void Rotate(float degrees, float x, float y, Action render)
        {
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(degrees, new Vector2(x, y));
            render();
            GUI.matrix = matrix;
        }

        private static float Slider(string name, float value, float min, float max, string unit, float step = 1)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(name + "  " + value.ToString("0.#") + unit, GUILayout.Width(174));
            if (GUILayout.Button("-", GUILayout.Width(30))) value -= step;
            value = GUILayout.HorizontalSlider(value, min, max);
            if (GUILayout.Button("+", GUILayout.Width(30))) value += step;
            GUILayout.EndHorizontal();
            return Mathf.Clamp(Mathf.Round(value / step) * step, min, max);
        }

        private static void PauseReminder()
        {
            if (HighLogic.LoadedSceneIsFlight && Time.timeScale > 0)
                GUILayout.Label("Live flight continues. Pause KSP or practise from the space center.");
        }

        internal static void Docking()
        {
            PauseReminder();
            int next = GUILayout.Toolbar(course, Exercises);
            if (next != course) { course = next; approach = new Approach(course == 1); }
            var sim = approach;
            Canvas(169, DrawApproach);
            GUILayout.Label("Close at 0.1 to 0.3 m/s. Stay within 0.25 m of centre, stop sideways drift and square the ports to within 5 degrees.");
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && sim.Result == ApproachResult.Free;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Forward")) sim.Pulse(1, 0, 0);
            if (GUILayout.Button("Brake")) sim.Pulse(-1, 0, 0);
            if (GUILayout.Button("Slide up")) sim.Pulse(0, 1, 0);
            if (GUILayout.Button("Slide down")) sim.Pulse(0, -1, 0);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Nose up")) sim.Pulse(0, 0, 1);
            if (GUILayout.Button("Nose down")) sim.Pulse(0, 0, -1);
            if (GUILayout.Button("Coast 1 s")) sim.Step(1);
            if (GUILayout.Button("Coast 5 s")) sim.Step(5);
            GUI.enabled = enabled;
            if (GUILayout.Button("Retry")) approach = new Approach(course == 1);
            GUILayout.EndHorizontal();
            GUILayout.Label(sim.Feedback(), GUI.skin.box);
            GUILayout.Label("One pulse changes speed by 0.1 m/s or angle by 5 degrees. Only Coast advances the clock. The gold dot predicts your position after five seconds.");
            GUILayout.Label("In flight, match orbital planes, plan a close approach and slow relative to the target using Target mode on the navball. Select the target port and choose Control From Here on your own port. Use RCS translation for a final nudge. A short opposite pulse stops drift.");
        }

        private static void DrawApproach(float width)
        {
            var sim = approach;
            float port = width - 61, scale = (port - 62) / 20;
            float x = port - scale * (float)sim.Range, y = 84 - 10 * (float)sim.Offset;
            for (int i = 0; i < 20; i++)
            {
                Block(port - i * scale, 84, 6, 1, Mint);
                if (i % 5 == 0) Block(port - i * scale, 79, 1, 11, Slate);
            }
            Block(port + 8, 59, 43, 50, Pale);
            Block(port + 22, 29, 13, 110, Slate);
            Block(port + 1, 77, 12, 14, Mint);
            Block(port, 75, 3, 18, Mint);
            Rotate(-(float)sim.Yaw, x, y, () =>
            {
                Block(x - 44, y - 10, 29, 20, Pale);
                Block(x - 27, y - 7, 19, 14, Slate);
                Block(x - 9, y - 4, 8, 8, Pale);
                Block(x - 3, y - 8, 3, 16, Mint);
                Block(x - 50, y - 6, 6, 12, Slate);
                Block(x - 39, y - 5, 9, 10, Sea);
            });
            float time = sim.Closing > 0 ? Mathf.Min(5, (float)(sim.Range / sim.Closing)) : 5;
            if (sim.Result == ApproachResult.Free)
                Block(x + scale * (float)sim.Closing * time - 3, y - 10 * (float)sim.Drift * time - 3, 6, 6, Amber);
            Block(0, 0, width, 22, Night);
            Block(0, 146, width, 23, Night);
            Letter(10, 3, "RANGE  " + sim.Range.ToString("0.0") + " m", Pale);
            Letter(width * 0.33f, 3, "CLOSE  " + sim.Closing.ToString("0.0") + " m/s", Pale);
            Letter(width * 0.68f, 3, "NOSE  " + sim.Yaw.ToString("+0;-0;0") + " deg", Mint);
            Letter(10, 147, "OFFSET  " + sim.Offset.ToString("+0.00;-0.00;0") + " m", Pale);
            Letter(width * 0.33f, 147, "DRIFT  " + sim.Drift.ToString("+0.0;-0.0;0") + " m/s", Pale);
            Letter(width * 0.68f, 147, sim.Elapsed.ToString("0.0") + " s", Amber);
        }

        internal static void Aircraft()
        {
            PauseReminder();
            profile = GUILayout.Toolbar(profile, Profiles);
            float bank = profile == 0 ? 0 : 45;
            var trim = new WingTrim(speed, angle, bank, throttle / 100);
            Canvas(143, w => DrawWing(w, trim, bank));
            GUILayout.Label("Find a steady speed. Match vertical lift to weight within 5% and thrust to drag within 0.3 kN.");
            speed = Slider("Airspeed", speed, 40, 125, " m/s");
            angle = Slider("Attack angle", angle, 0, 24, " deg", 0.5f);
            throttle = Slider("Throttle", throttle, 0, 100, "%");
            GUILayout.Label(trim.Feedback(), GUI.skin.box);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Show level trim")) { speed = 90; angle = 2; throttle = 27; profile = 0; }
            if (GUILayout.Button("Try a stall")) { speed = 51; angle = 20; throttle = 45; }
            GUILayout.EndHorizontal();
            GUILayout.Label("Lift grows with air density, wing area and speed squared. Angle of attack is the angle between the wing and the incoming air. Try banking from level trim. You need more lift for a level turn.");
            GUILayout.Label("In the SPH, start with the lift marker a little behind the mass marker. Check again with empty tanks. Use a tailplane for pitch, a fin for yaw and ailerons for roll. Test Survey run above 200 m over Kerbin.");
        }

        private static void DrawWing(float width, WingTrim trim, float bank)
        {
            float cx = width * 0.26f;
            float shift = (Time.realtimeSinceStartup * speed) % 26;
            for (int i = 0; i < 5; i++)
                for (float x = 22 - shift; x < width * 0.43f; x += 26)
                    Block(x, 27 + 15 * i + (trim.Stalled && x > cx ? Mathf.Sin(x * 0.15f) * 9 : 0), 12, 1, Slate);
            Rotate(angle, cx, 56, () =>
            {
                for (int j = 0; j < 50; j++)
                {
                    float fraction = j / 50f;
                    float height = Mathf.Sqrt(fraction) * (1 - fraction) * 43;
                    Block(cx - 73 + j * 3, 60 - height, 3, height + 1, Pale);
                }
                Block(cx - 70, 59, 143, 1, Amber);
            });
            Letter(12, 5, trim.Stalled ? "FLOW   /   STALL" : "FLOW   /   ATTACHED", trim.Stalled ? Amber : Mint);
            Letter(12, 105, "WING LOAD   " + trim.Load.ToString("0.00") + " g", Pale);
            float roll = width * 0.75f;
            Block(roll - 80, 69, 160, 1, Slate);
            Rotate(bank, roll, 69, () =>
            {
                Block(roll - 62, 67, 124, 4, Pale);
                Block(roll - 6, 62, 12, 14, Amber);
                float tall = Mathf.Min(44, (float)trim.Load * 26);
                Block(roll - 1, 62 - tall, 2, tall, Mint);
                Block(roll - 3, 62 - tall, 6, 3, Mint);
            });
            Block(roll - 1, 76, 2, 26, Amber);
            Letter(roll - 99, 5, "BANK    " + bank + " deg", Pale);
            Letter(roll - 99, 103, "LIFT Y   " + (trim.Vertical / 1000).ToString("0.0") + " / 36.3 kN", Mint);
            Letter(roll - 99, 121, "THRUST   " + (trim.Thrust / 1000).ToString("0.0") + " / " +
                (trim.Drag / 1000).ToString("0.0") + " kN drag", Pale);
        }

        internal static void Orbit()
        {
            var orbit = new OrbitExercise(orbitSpeed);
            float otherKm = (float)((orbit.Other - OrbitExercise.Radius) / 1000);
            Canvas(146, w =>
            {
                float center = w * 0.28f, scale = 65f / 850000;
                const int y = 73;
                for (int i = -51; i <= 51; i++)
                {
                    float edge = Mathf.Sqrt(51 * 51 - i * i);
                    Block(center - edge, y + i, 2 * edge, 1, Slate);
                    if (Math.Abs(i) > 46) continue;
                    edge = Mathf.Sqrt(46 * 46 - i * i);
                    Block(center - edge, y + i, 2 * edge, 1, Sea);
                }
                for (int i = 0; i < 166; i++)
                {
                    double u, v;
                    orbit.Position(2 * Math.PI * i / 166, out u, out v);
                    Block(center + scale * (float)u, y - scale * (float)v, 2, 2, otherKm > 70 ? Mint : Amber);
                }
                double x, z;
                orbit.Position(Time.realtimeSinceStartup * 0.8, out x, out z);
                Block(center + scale * (float)x - 2, y - scale * (float)z - 2, 5, 5, Pale);
                Block(center + (float)OrbitExercise.Start * scale - 2, y - 2, 5, 5, Amber);
                Letter(w * 0.49f, 15, "KERBIN    /    100 km burn", Pale);
                Letter(w * 0.49f, 43, "FAR SIDE   " + otherKm.ToString("0.0") + " km", otherKm > 70 ? Mint : Amber);
                Letter(w * 0.49f, 71, "CIRCULAR    " + OrbitExercise.Circular.ToString("0") + " m/s", Pale);
                Letter(w * 0.49f, 100, otherKm <= 0 ? "Crosses the ground" : otherKm <= 70 ? "Crosses the air" : "Clear of the air", Mint);
            });
            orbitSpeed = Slider("Speed after burn", orbitSpeed, 2050, 2350, " m/s");
            GUILayout.Label("Try a prograde burn at the gold point. Raise the far side above 70 km, then make both ends equal. The animation traces the ideal ellipse even where terrain or drag would interrupt it.");
        }

        internal static void Stack(int step)
        {
            Canvas(102, w =>
            {
                float x = w * 0.20f;
                Block(x - 50, 91, 100, 3, Slate);
                for (int i = 0; i < 18; i++)
                    Block(x - 7 - i / 2f, 22 + i, 14 + i, 1, step > 0 ? Pale : Slate);
                Block(x - 8, 25, 16, 7, Sea);
                Block(x - 7, 12, 14, 9, step > 1 ? Pale : Slate);
                Block(x - 14, 41, 28, 42, step > 2 ? Pale : Slate);
                Block(x - 14, 45, 28, 5, Amber);
                Block(x - 8, 83, 16, 7, Slate);
                Letter(w * 0.39f, 6, "2   Mk16 parachute", step == 1 ? Amber : Mint);
                Letter(w * 0.39f, 26, "1   Mk1 Command Pod", step == 0 ? Amber : Mint);
                Letter(w * 0.39f, 52, "3   RT-5 Flea", step == 2 ? Amber : Mint);
                Letter(w * 0.39f, 76, "4   Engine before chute", step == 3 ? Amber : Mint);
            });
        }
    }
}
