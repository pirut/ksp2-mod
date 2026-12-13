using System;
using System.Threading;

namespace Farbound
{
    internal enum FlightMood { Pad, Climb, Air, Descent, Entry, Coast, Orbit, Crossing, Surface, Water, Eva }
    internal enum FlightChime { Silent, Count, Go, Stage, Lift, Arrival, Orbit, Entry, Land, Splash }

    // Follow the flight deck's existing clock. Never stage a vessel or run a second clock.
    internal sealed class CountdownTracker
    {
        private int previous = -1;
        internal FlightChime Observe(int seconds)
        {
            if (seconds == previous) return FlightChime.Silent;
            previous = seconds;
            if (seconds < 0) return FlightChime.Silent;
            return seconds == 0 ? FlightChime.Go : FlightChime.Count;
        }
    }

    internal static class SoundMap
    {
        internal static readonly string[] Labels =
            { "Launch site", "Climb", "Atmospheric flight", "Descent", "Fast descent",
              "Coasting", "Orbit", "Deep space", "Surface", "Afloat", "EVA" };

        internal static FlightMood Air(double vertical, double speed)
        {
            if (vertical < -8) return speed > 750 ? FlightMood.Entry : FlightMood.Descent;
            return vertical > 12 ? FlightMood.Climb : FlightMood.Air;
        }

        internal static float Wind(double pressureKpa)
        {
            if (!(pressureKpa > 0) || double.IsInfinity(pressureKpa)) return 0;
            return (float)Math.Sqrt(pressureKpa / (pressureKpa + 12));
        }

        internal static FlightChime Transition(FlightMood oldMood, FlightMood mood, bool changedBody)
        {
            if (changedBody) return FlightChime.Arrival;
            if (mood == oldMood || mood == FlightMood.Eva || oldMood == FlightMood.Eva)
                return FlightChime.Silent;
            if (mood == FlightMood.Water) return FlightChime.Splash;
            if (mood == FlightMood.Surface) return FlightChime.Land;
            if (oldMood == FlightMood.Pad) return FlightChime.Lift;
            if (mood == FlightMood.Orbit) return FlightChime.Orbit;
            if (mood == FlightMood.Entry) return FlightChime.Entry;
            return FlightChime.Silent;
        }
    }

    // Original, sample-free stereo score. The main thread writes only scalar targets.
    // Unity's PCM callback owns the voices, clock and noise state. No Unity calls or
    // per-block buffers are required while rendering.
    internal sealed class FlightSound
    {
        internal const int Rate = 32000;
        private const int Period = 4096;
        private static readonly float[] Wave = MakeWave();
        private static readonly int[] Roots = { 38, 34, 41, 36, 38, 41, 34, 36 };
        private static readonly int[] Thirds = { 15, 16, 16, 16, 15, 16, 16, 16 };
        private static readonly int[] Fifths = { 19, 23, 19, 21, 22, 19, 23, 19 };
        private static readonly int[] Treble = { 62, 69, 65, 72, 67, 74, 69, 65, 60, 65, 67, 69, 72, 69, 62, 60 };
        private static readonly int[] Transpose = { 0, -2, 3, 5, -3, 2, 7 };
        private readonly Voice[] voices = new Voice[16];
        private readonly Voice[] bells = new Voice[4];
        internal readonly Exhaust Engine = new Exhaust();
        private int next, bell, pulse, untilPulse, cue;
        private volatile int body, mood;
        private volatile float targetScore, targetWind, targetCue, peakLeft, peakRight;
        internal float Left { get { return peakLeft; } }
        internal float Right { get { return peakRight; } }
        private float score, wind, tone, hiss, rumble;
        private uint random = 0x9e3779b9;

        internal void Set(FlightMood state, int planet, float music, float airflow, float chimes)
        {
            body = planet & 0x7fffffff;
            mood = (int)state;
            targetScore = Gain(music);
            targetWind = Gain(airflow);
            targetCue = Gain(chimes);
        }

        private static float Gain(float n) { return n > 0 ? Math.Min(1, n) : 0; }

        internal void Cue(FlightChime signal)
        {
            if (signal != FlightChime.Silent) Interlocked.Exchange(ref cue, (int)signal);
        }

        private static float[] MakeWave()
        {
            var table = new float[Period + 1];
            for (int i = 0; i < Period; i++) table[i] = (float)Math.Sin(i * (2 * Math.PI / Period));
            return table;
        }

        private struct Voice
        {
            private float phase, step, overtone, overtoneStep, level, left, right;
            private int age, length, attack;

            internal void Note(int key, float duration, float gain, float pan, bool soft)
            {
                age = 0;
                length = (int)(duration * Rate);
                attack = soft ? length / 4 : Rate / 140;
                phase = overtone = 0;
                step = (float)(440 * Math.Pow(2, (key - 69) / 12d) * Period / Rate);
                overtoneStep = step * (soft ? 1.003f : 2.002f);
                level = gain;
                left = 1 - pan;
                right = 1 + pan;
            }

            private static float Sample(ref float value, float increment)
            {
                value += increment;
                if (value >= Period) value -= Period;
                int i = (int)value;
                return Wave[i] + (Wave[i + 1] - Wave[i]) * (value - i);
            }

            internal void Add(ref float l, ref float r)
            {
                if (age >= length) return;
                float env = age < attack ? age / (float)attack : (length - age) / (float)(length - attack);
                // Rounded attacks and long, tapering tails leave room for stock engine sounds.
                float sample = (0.77f * Sample(ref phase, step) + 0.23f * Sample(ref overtone, overtoneStep))
                    * level * env * env;
                l += left * sample;
                r += right * sample;
                age++;
            }
        }

        private void Schedule()
        {
            FlightMood mode = (FlightMood)mood;
            bool fast = mode == FlightMood.Climb || mode == FlightMood.Entry;
            bool open = mode == FlightMood.Orbit || mode == FlightMood.Crossing || mode == FlightMood.Eva;
            int planet = body;
            int shift = Transpose[planet % Transpose.Length];
            int position = pulse & 7;
            int bar = ((pulse >> 3) + planet % 8) % 8;
            float beat = fast ? 0.34f : open ? 0.62f : 0.48f;
            untilPulse = (int)(beat * Rate);
            if (position == 0)
            {
                int root = Roots[bar] + shift;
                Note(root, beat * 10, 0.095f, 0, true);
                Note(root + Thirds[bar], beat * 12, 0.060f, -0.35f, true);
                Note(root + Fifths[bar], beat * 11, 0.060f, 0.35f, true);
            }
            if (fast && position % 2 == 0)
                Note(Roots[bar] + shift + 12, beat * 1.7f, 0.078f, 0, false);
            // Change the answer to each phrase across successive orbits.
            if (position == 2 || (open && position == 5) || (fast && position % 2 == 1))
            {
                int slot = ((pulse >> 1) + (pulse >> 6) + (planet & 15) * 3) & 15;
                int key = Treble[slot] + shift + (open ? 12 : 0);
                Note(key, beat * (open ? 6 : 3), 0.053f, slot % 2 == 0 ? 0.28f : -0.28f, false);
            }
            pulse = (pulse + 1) & 1023;
        }

        private void Note(int key, float duration, float level, float pan, bool pad)
        {
            voices[next].Note(key, duration, level, pan, pad);
            next = (next + 1) % voices.Length;
        }

        private void Ring(FlightChime signal)
        {
            int key;
            switch (signal)
            {
                case FlightChime.Silent: return;
                case FlightChime.Count: key = 76; break;
                case FlightChime.Go: key = 83; break;
                case FlightChime.Stage: key = 72; break;
                case FlightChime.Lift: key = 74; break;
                case FlightChime.Entry: key = 57; break;
                case FlightChime.Orbit: key = 81; break;
                case FlightChime.Arrival: key = 79; break;
                case FlightChime.Splash: key = 62; break;
                default: key = 65; break;
            }
            bool tick = signal == FlightChime.Count || signal == FlightChime.Stage;
            bells[bell].Note(key, tick ? 0.16f : 0.92f, 0.24f, 0, false);
            bell = (bell + 1) % bells.Length;
            if (!tick)
            {
                bells[bell].Note(key + 7, 0.64f, 0.115f, -0.12f, false);
                bell = (bell + 1) % bells.Length;
            }
        }

        private float AirNoise()
        {
            random ^= random << 13;
            random ^= random >> 17;
            random ^= random << 5;
            float n = (int)random / 2147483648f;
            hiss += 0.12f * (n - hiss);
            rumble += 0.007f * (hiss - rumble);
            return (hiss - rumble) * 0.36f;
        }

        internal void Render(float[] output)
        {
            Ring((FlightChime)Interlocked.Exchange(ref cue, 0));
            bool exhaust = Engine.BeginBuffer();
            float music = targetScore, air = targetWind, chime = targetCue;
            float maxLeft = 0, maxRight = 0;
            for (int i = 0; i < output.Length - 1; i += 2)
            {
                score += (music - score) * 0.0003f;
                wind += (air - wind) * 0.0007f;
                tone += (chime - tone) * 0.005f;
                float l = 0, r = 0;
                if (score > 0.00001f)
                {
                    if (untilPulse <= 0) Schedule();
                    untilPulse--;
                    for (int v = 0; v < voices.Length; v++) voices[v].Add(ref l, ref r);
                }
                float breeze = wind > 0.00001f ? AirNoise() * wind : 0;
                float cl = 0, cr = 0;
                for (int j = 0; j < bells.Length; j++) bells[j].Add(ref cl, ref cr);
                l = l * score + cl * tone + breeze;
                r = r * score + cr * tone + breeze;
                if (exhaust) Engine.Add(ref l, ref r);
                output[i] = Limit(l);
                output[i + 1] = Limit(r);
                maxLeft = Math.Max(maxLeft, Math.Abs(output[i]));
                maxRight = Math.Max(maxRight, Math.Abs(output[i + 1]));
            }
            if ((output.Length & 1) != 0) output[output.Length - 1] = 0;
            peakLeft = maxLeft;
            peakRight = maxRight;
        }

        private static float Limit(float value) { return value / (1 + Math.Abs(value)); }
    }
}
