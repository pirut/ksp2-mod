using System;

namespace Farbound
{
    internal static class BinarySafety
    {
        // Assembly names sampled before each activation. Includes Principia's
        // managed assembly name, which need not contain the word Principia.
        private static readonly string[] ConflictsWith = {
            "principia", "ksp_plugin_adapter", "nbody", "sigmaBinary", "sigma.binary",
            "lmpclient", "lmpcommon", "lunamultiplayer", "darkmultiplayer", "dmpclient"
        };

        public static bool Conflicts(string assembly)
        {
            if (String.IsNullOrWhiteSpace(assembly)) return true;
            foreach (string name in ConflictsWith)
                if (assembly.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }
    }

    // SI units throughout. Keep KSP's orbit axes and Unity's world axes separate.
    // Each calculation below uses one orthonormal frame from start to finish.
    internal readonly struct PairVector
    {
        public readonly double X, Y, Z;
        public PairVector(double x, double y, double z = 0) { X = x; Y = y; Z = z; }
        public static PairVector operator +(PairVector a, PairVector b) =>
            new PairVector(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static PairVector operator -(PairVector a, PairVector b) =>
            new PairVector(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static PairVector operator *(PairVector a, double k) =>
            new PairVector(a.X * k, a.Y * k, a.Z * k);
        public double Dot(PairVector b) => X * b.X + Y * b.Y + Z * b.Z;
        public PairVector Cross(PairVector b) =>
            new PairVector(Y * b.Z - Z * b.Y, Z * b.X - X * b.Z, X * b.Y - Y * b.X);
        public double Length => Math.Sqrt(Dot(this));
    }

    internal readonly struct PairState
    {
        public readonly PairVector Position, Velocity;
        public PairState(PairVector position, PairVector velocity) { Position = position; Velocity = velocity; }
        public PairState Offset(PairState rate, double dt) =>
            new PairState(Position + rate.Position * dt, Velocity + rate.Velocity * dt);
    }

    // The planner assumes prescribed circular motion in an otherwise empty system.
    // In the simulator n²d³ = muA + muB. Flight uses the actual loaded period.
    internal sealed class BinaryPair
    {
        public const double Distance = 1780000, RadiusA = 232000, RadiusB = 176000, SphereB = 670000;
        public const double Clearance = 6000, Limit = 3 * Distance;
        private const double NominalA = .21 * 9.80665 * RadiusA * RadiusA;
        private const double NominalB = .145 * 9.80665 * RadiusB * RadiusB;
        private const double Volume = Distance * Distance * Distance;
        public static readonly BinaryPair Ideal = new BinaryPair(NominalA, NominalB,
            Math.Sqrt((NominalA + NominalB) / Volume));
        public readonly double MuA, MuB, Rate, Period, L1;
        public readonly PairVector A, B;

        private BinaryPair(double muA, double muB, double rate)
        {
            MuA = muA;
            MuB = muB;
            Rate = rate;
            Period = 2 * Math.PI / rate;
            A = new PairVector(-Distance * muB / (muA + muB), 0);
            B = new PairVector(A.X + Distance, 0);
            double lo = A.X + RadiusA, hi = B.X - RadiusB;
            for (int i = 0; i < 60; i++)
            {
                double x = .5 * (lo + hi);
                if (Rate * Rate * x - MuA / Square(x - A.X) + MuB / Square(B.X - x) < 0) lo = x;
                else hi = x;
            }
            L1 = .5 * (lo + hi);
        }

        private static double Square(double x) => x * x;
        private static bool Near(double x, double reference) => Math.Abs(x / reference - 1) < .002;

        // Accept the two common clock conventions (massless satellite or both
        // masses). Refuse re-scaled, eccentric or otherwise unexpected systems.
        public static BinaryPair FromOrbit(double muA, double muB, double radiusA, double radiusB,
            double axis, double eccentricity, double sphereB, double period)
        {
            double n = 2 * Math.PI / period;
            if (!(Near(muA, NominalA) && Near(muB, NominalB) &&
                Math.Abs(radiusA - RadiusA) < 1 && Math.Abs(radiusB - RadiusB) < 1 &&
                Math.Abs(axis - Distance) < 10 && Math.Abs(sphereB - SphereB) < 100 &&
                eccentricity >= 0 && eccentricity < 1e-6 &&
                (Near(n, Math.Sqrt(muA / Volume)) || Near(n, Math.Sqrt((muA + muB) / Volume)))))
                return null;
            return new BinaryPair(muA, muB, n);
        }

        private static PairVector Attraction(PairVector toward, double mu)
        {
            double d = toward.Length;
            return toward * (mu / (d * d * d));
        }

        // The host already applies gravity from the reference body. Add the
        // missing field and subtract the reference body's prescribed acceleration
        // (-n² times its barycentric position). No Coriolis term in world axes.
        public bool Correction(bool aroundB, PairVector lineAB, PairVector vesselFromHost,
            out PairVector acceleration)
        {
            acceleration = default;
            double d = lineAB.Length;
            if (!(Math.Abs(d - Distance) < 100)) return false;
            PairVector axis = lineAB * (1 / d);
            double offset = aroundB ? B.X : A.X;
            PairVector position = axis * offset + vesselFromHost;
            PairVector toA = axis * A.X - position, toB = axis * B.X - position;
            if (!(position.Length < Limit && toA.Length > RadiusA + Clearance &&
                toB.Length > RadiusB + Clearance &&
                (aroundB ? toB.Length <= SphereB + 1000 : toB.Length >= SphereB - 1000))) return false;
            PairVector extra = (aroundB ? Attraction(toA, MuA) : Attraction(toB, MuB))
                + axis * (Rate * Rate * offset);
            if (!(extra.Length < .15)) return false;
            acceleration = extra;
            return true;
        }

        // Convert a local inertial snapshot to axes which turn with the pair.
        // r and v are both relative to the vessel's current reference body.
        public bool Project(bool aroundB, PairVector lineAB, PairVector velocityAB,
            PairVector r, PairVector v, out PairState state)
        {
            state = default;
            double d = lineAB.Length;
            if (!(Math.Abs(d - Distance) < 100)) return false;
            PairVector x = lineAB * (1 / d);
            PairVector normal = x.Cross(velocityAB);
            if (!(normal.Length > 100 && normal.Length < 400 && Math.Abs(velocityAB.Dot(x)) < 1)) return false;
            PairVector z = normal * (1 / normal.Length), y = z.Cross(x);
            PairVector local = new PairVector(r.Dot(x), r.Dot(y), r.Dot(z));
            PairVector position = local + (aroundB ? B : A);
            PairVector velocity = new PairVector(v.Dot(x) + Rate * local.Y, v.Dot(y) - Rate * local.X, v.Dot(z));
            var result = new PairState(position, velocity);
            if (Classify(result) != ArcEnd.Horizon) return false;
            state = result;
            return true;
        }

        public double Jacobi(PairState s)
        {
            var p = s.Position;
            return Square(Rate) * (Square(p.X) + Square(p.Y)) + 2 * MuA / (A - p).Length
                 + 2 * MuB / (B - p).Length - s.Velocity.Dot(s.Velocity);
        }

        // Present a trial impulse in the local orbital basis a pilot sees on
        // the navball. An instantaneous vector needs only a change of basis.
        public bool BurnComponents(PairState start, PairVector impulse, out PairVector burn)
        {
            burn = default;
            PairVector r = start.Position - ((start.Position - B).Length < SphereB ? B : A);
            PairVector v = start.Velocity + new PairVector(-Rate * r.Y, Rate * r.X);
            PairVector h = r.Cross(v);
            if (!(v.Length > .01 && h.Length > .01 * r.Length && impulse.Length < 10000)) return false;
            PairVector forward = v * (1 / v.Length), normal = h * (1 / h.Length);
            PairVector outward = forward.Cross(normal);
            burn = new PairVector(impulse.Dot(forward), impulse.Dot(outward), impulse.Dot(normal));
            return true;
        }

        // First-order form of the circular restricted three-body equations.
        internal PairState Derivative(PairState state)
        {
            var r = state.Position;
            var v = state.Velocity;
            var inertial = Attraction(A - r, MuA) + Attraction(B - r, MuB);
            var rotating = new PairVector(Rate * (Rate * r.X + 2 * v.Y), Rate * (Rate * r.Y - 2 * v.X));
            return new PairState(v, inertial + rotating);
        }

        internal PairState Advance(PairState s, double dt)
        {
            PairState k1 = Derivative(s);
            PairState k2 = Derivative(s.Offset(k1, .5 * dt));
            PairState k3 = Derivative(s.Offset(k2, .5 * dt));
            PairState k4 = Derivative(s.Offset(k3, dt));
            return s.Offset(k1, dt / 6).Offset(k2, dt / 3).Offset(k3, dt / 3).Offset(k4, dt / 6);
        }

        internal ArcEnd Classify(PairState state)
        {
            var r = state.Position;
            if (!(state.Velocity.Length < 10000 && r.Length < double.PositiveInfinity)) return ArcEnd.Invalid;
            if ((r - A).Length <= RadiusA + Clearance) return ArcEnd.Mysa;
            if ((r - B).Length <= RadiusB + Clearance) return ArcEnd.Tirin;
            if (r.Length >= Limit) return ArcEnd.Range;
            return ArcEnd.Horizon;
        }

        public PairState Circular(bool aroundB)
        {
            double r = 80000 + (aroundB ? RadiusB : RadiusA);
            double speed = Math.Sqrt((aroundB ? MuB : MuA) / r) - Rate * r;
            double side = aroundB ? 1 : -1;
            return new PairState((aroundB ? B : A) + new PairVector(side * r, 0), new PairVector(0, side * speed));
        }

        public PairState Saddle => new PairState(new PairVector(L1, 0), new PairVector(1, 0));
    }

    internal enum ArcEnd { Horizon, Mysa, Tirin, Range, Invalid }

    // Limit each RK4 step to about 4 km of travel and at most 1/4096 turn.
    // A reusable buffer bounds per-frame work during interactive burn changes.
    internal sealed class BinaryArc
    {
        private const int Capacity = 8193;
        public readonly PairState[] States = new PairState[Capacity];
        public readonly double[] Times = new double[Capacity];
        public int Last { get; private set; }
        public int ClosestA { get; private set; }
        public int ClosestB { get; private set; }
        public int Transition { get; private set; }
        public ArcEnd End { get; private set; }

        public void Trace(BinaryPair pair, PairState start, PairVector impulse)
        {
            var state = new PairState(start.Position, start.Velocity + impulse);
            Last = ClosestA = ClosestB = 0;
            Transition = -1;
            States[0] = state;
            End = pair.Classify(state);
            double nearA = (state.Position - pair.A).Length, nearB = (state.Position - pair.B).Length;
            bool inside = nearB < BinaryPair.SphereB;
            while (End == ArcEnd.Horizon && Last < Capacity - 1 && Times[Last] < pair.Period)
            {
                double dt = Math.Min(pair.Period / 4096, 4000 / Math.Max(1, state.Velocity.Length));
                dt = Math.Min(dt, pair.Period - Times[Last]);
                state = pair.Advance(state, dt);
                End = pair.Classify(state);
                if (End == ArcEnd.Invalid) break;
                Times[Last + 1] = Times[Last] + dt;
                States[++Last] = state;
                double a = (state.Position - pair.A).Length, b = (state.Position - pair.B).Length;
                if (a < nearA) { nearA = a; ClosestA = Last; }
                if (b < nearB) { nearB = b; ClosestB = Last; }
                if (Transition < 0 && (b < BinaryPair.SphereB) != inside) Transition = Last;
            }
        }
    }
}
