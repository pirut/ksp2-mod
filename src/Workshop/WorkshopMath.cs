using System;
using System.Collections.Generic;

namespace Farbound
{
    internal static class BenchRules
    {
        internal static bool Unoccupied(string id, string[] records)
        {
            if (string.IsNullOrEmpty(id)) return false;
            foreach (string record in records)
            {
                if (string.IsNullOrEmpty(record)) continue;
                int split = record.IndexOf(',');
                if (split < 0 || !string.Equals(record.Substring(0, split).Trim(), id, StringComparison.Ordinal)) continue;
                string other = record.Substring(split + 1).Trim();
                if (other.Length > 0 && other != "-1" && other != "None") return false;
            }
            return true;
        }

        internal static int SavedChoice(int source, int incomingCount, int existingCount)
        {
            return source >= 0 && source < incomingCount ? existingCount + source : existingCount;
        }

        internal static bool FitsStack(int hostSize, int candidateSize, bool hostAllowsStack,
            bool candidateStacks, bool hostFree, bool candidateFree)
        {
            return hostSize >= 0 && hostSize == candidateSize && hostAllowsStack && candidateStacks
                && hostFree && candidateFree;
        }

        internal static bool ValidTitle(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || text.Length > 36) return false;
            foreach (char c in text)
                if (!char.IsLetterOrDigit(c) && c != ' ' && c != '-' && c != '_') return false;
            return true;
        }
    }

    internal enum SparRole { Wing, Flap, Tail }

    // Dimensions in metres, in the stock wing's frame. +Y is forward, -X is outboard.
    internal sealed class WingPlan
    {
        internal readonly SparRole Role;
        public readonly float Span, Root, Tip, Setback, Depth;
        public const float MinSpan = 0.5f, MaxSpan = 12f;
        public const float MinRoot = 0.5f, MaxRoot = 8f;
        public const float MinTip = 0.25f, MaxTip = 6f;
        public const float MinSetback = -4f, MaxSetback = 8f;
        public const float MinDepth = 0.06f, MaxDepth = 0.48f;

        public WingPlan(float span, float root, float tip, float setback, float depth, SparRole role = SparRole.Wing)
        {
            Role = role;
            Span = Bound(span, MinSpan, MaxSpan, 4);
            Root = Bound(root, MinRoot, MaxRoot, 2.5f);
            Tip = Bound(tip, MinTip, MaxTip, 1);
            // A flap attaches at the middle of a straight leading edge. Its taper
            // must change only the trailing edge or the hinge would open a gap.
            Setback = role == SparRole.Flap ? (Tip - Root) / 2 : Bound(setback, MinSetback, MaxSetback, 1.5f);
            Depth = Bound(depth, MinDepth, MaxDepth, 0.2f);
        }

        private static float Bound(float value, float low, float high, float fallback)
        {
            return float.IsNaN(value) || float.IsInfinity(value)
                ? fallback : Math.Max(low, Math.Min(value, high));
        }

        public float Area => Span * (Root + Tip) / 2;
        // Integral of station * chord / integral of chord on [0,1].
        public float Balance => (Root + 2 * Tip) / (3 * (Root + Tip));
        internal float OriginX => Role == SparRole.Flap ? Span / 2 : 0;
        internal float OriginY => Role == SparRole.Flap ? -Root / 2 : 0;
        public float CenterX => OriginX - Balance * Span;
        public float CenterY => OriginY - Balance * Setback;
        public float Lift => Area / 3.5f;
        public float Mass => Lift * (0.08f + Depth * 0.1f) + (Role == SparRole.Wing ? 0 : .01f + Area * .004f);
        public int Cost => (Role == SparRole.Wing ? 30 : 110) + (int)Math.Round(Mass * 5500);
        public float Chord(float station) => Root + (Tip - Root) * station;

        // The cap winds counterclockwise in the YZ plane. Each section is a
        // scaled copy so even a strongly swept tip makes a convex collider.
        private static readonly float[] Y = { .5f, .44f, .20f, -.22f, -.5f, -.5f, -.22f, .20f, .44f };
        private static readonly float[] Z = { 0, .32f, .5f, .32f, .05f, -.05f, -.32f, -.5f, -.32f };
        private static readonly float[] Stations = { 0, .055f, .80f, .83f, .86f, .945f, 1 };

        public struct Point
        {
            internal readonly float X, Y, Z;
            internal Point(float x, float y, float z) { X = x; Y = y; Z = z; }
        }

        public struct Triangle
        {
            internal readonly Point A, B, C;
            internal readonly int Paint;
            internal Triangle(Point a, Point b, Point c, int paint)
            {
                A = a; B = b; C = c; Paint = paint;
            }
        }

        private Point Section(float station, int index)
        {
            float chord = Chord(station);
            float thickness = Depth * chord / Math.Max(Root, Tip);
            return new Point(OriginX - station * Span, OriginY - station * Setback + Y[index] * chord, Z[index] * thickness);
        }

        // Flat-shaded panels. Paint indexes are shell, leading edge, spar and stripe.
        internal IEnumerable<Triangle> Skin(bool collider)
        {
            int n = Y.Length;
            int step = collider ? Stations.Length - 1 : 1;
            for (int s = 0; s < Stations.Length - 1; s += step)
            {
                float a = Stations[s], b = Stations[s + step];
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    int paint = i == 0 || i == n - 1 || i == 4 || s == 5 ? 1
                        : s == 0 ? 2 : s == 2 || s == 4 ? 3 : 0;
                    Point p = Section(a, i), q = Section(b, i);
                    Point r = Section(a, j), t = Section(b, j);
                    yield return new Triangle(p, q, r, paint);
                    yield return new Triangle(r, q, t, paint);
                }
            }
            for (int i = 1; i < n - 1; i++)
            {
                yield return new Triangle(Section(0, 0), Section(0, i), Section(0, i + 1), 2);
                yield return new Triangle(Section(1, 0), Section(1, i + 1), Section(1, i), 1);
            }
        }
    }

    // Models inert payload carried through every stage. Scale the stock
    // simulated delta-v by the change in log mass ratio, retaining the stock
    // mix of active engines, staging and atmospheric assumptions.
    internal struct PayloadStage
    {
        public readonly int Number;
        public readonly double Start, End, Vacuum, SeaLevel, LaunchTwr, Seconds;

        public PayloadStage(int number, double start, double end, double vacuum,
            double seaLevel, double launchTwr, double seconds)
        {
            Number = number;
            Start = start;
            End = end;
            Vacuum = vacuum;
            SeaLevel = seaLevel;
            LaunchTwr = launchTwr;
            Seconds = seconds;
        }

        public bool Valid => Start > End && End > 0 && Vacuum >= 0 && SeaLevel >= 0
            && !double.IsInfinity(Start + Vacuum + SeaLevel);

        public double DeltaV(double addedTonnes, bool vacuum)
        {
            if (!Valid || addedTonnes < 0 || double.IsNaN(addedTonnes)) return 0;
            double baseline = vacuum ? Vacuum : SeaLevel;
            if (addedTonnes == 0) return baseline;
            return baseline * Math.Log(1 + (Start - End) / (End + addedTonnes)) / Math.Log(Start / End);
        }

        public double Twr(double addedTonnes)
        {
            return Valid && addedTonnes >= 0 && LaunchTwr > 0
                ? LaunchTwr * Start / (Start + addedTonnes) : 0;
        }

        public static double Total(IList<PayloadStage> stages, double payload, bool vacuum)
        {
            double sum = 0;
            for (int i = 0; i < stages.Count; ++i)
                sum += stages[i].DeltaV(payload, vacuum);
            return sum;
        }

        // A missing result means even an empty launcher misses the goal.
        public static double? Limit(IList<PayloadStage> stages, double target, bool vacuum)
        {
            if (stages.Count == 0 || !(target > 0) || Total(stages, 0, vacuum) < target) return null;
            double lower = 0, upper = 1;
            while (upper < 1e9 && Total(stages, upper, vacuum) >= target) upper *= 2;
            for (int i = 0; i < 55; i++)
            {
                double mid = (lower + upper) / 2;
                if (Total(stages, mid, vacuum) >= target) lower = mid;
                else upper = mid;
            }
            return lower;
        }
    }
}
