using System;

namespace Farbound
{
    // KSP's native orbital frame (double precision, no transforms or world-space axes).
    internal readonly struct DriveVector
    {
        internal readonly double X, Y, Z;

        internal DriveVector(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        internal double Magnitude => Math.Sqrt(X * X + Y * Y + Z * Z);
        internal DriveVector Unit => this * (1 / Magnitude);
        internal DriveVector Cross(DriveVector b) =>
            new DriveVector(Y * b.Z - Z * b.Y, Z * b.X - X * b.Z, X * b.Y - Y * b.X);
        internal double Dot(DriveVector b) => X * b.X + Y * b.Y + Z * b.Z;
        public static DriveVector operator +(DriveVector a, DriveVector b) =>
            new DriveVector(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static DriveVector operator -(DriveVector a, DriveVector b) =>
            new DriveVector(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static DriveVector operator *(DriveVector a, double k) =>
            new DriveVector(a.X * k, a.Y * k, a.Z * k);
    }

    // Mass in tonnes, force in kN, distance in metres, time in seconds.
    internal readonly struct DriveProfile
    {
        internal readonly double Mass, Fuel, Force, Flow;

        internal DriveProfile(double mass, double fuel, double force, double flow)
        {
            Mass = mass;
            Fuel = fuel;
            Force = force;
            Flow = flow;
        }

        internal double Exhaust => Force / Flow;
        internal double Budget => DeltaV(Fuel);
        internal bool Ready => Mass > Fuel && Fuel > 0 && Force > 0 && Flow > 0 &&
                               DriveMath.Finite(Mass + Fuel + Force + Flow + Exhaust + Budget);

        // Avoid loss of precision when an engine consumes very little propellant per tick.
        internal double DeltaV(double fuel)
        {
            double x = fuel / Mass;
            return Exhaust * (x < 1e-5 ? x * (1 + x * (0.5 + x / 3)) : -Math.Log(1 - x));
        }

        internal double FuelFor(double deltaV)
        {
            double y = deltaV / Exhaust;
            return Mass * (y < 1e-5 ? y * (1 - y * (0.5 - y / 6)) : 1 - Math.Exp(-y));
        }

        internal double BurnTime(double deltaV) => FuelFor(deltaV) / Flow;

        // Integral of speed during an ideal constant-mass-flow stop from deltaV.
        internal double BrakingDistance(double deltaV)
        {
            double y = deltaV / Exhaust;
            double factor = y < 1e-4 ? y * y * (0.5 - y / 6) : y - (1 - Math.Exp(-y));
            return Mass * Exhaust * factor / Flow;
        }
    }

    internal enum DriveHeading { Prograde, Retrograde, Outward, Inward, Normal, AntiNormal, Inertial }

    internal struct RailState
    {
        internal DriveVector Position, Velocity;

        internal RailState(DriveVector position, DriveVector velocity)
        {
            Position = position;
            Velocity = velocity;
        }

        internal RailState Add(RailState derivative, double dt) =>
            new RailState(Position + derivative.Position * dt, Velocity + derivative.Velocity * dt);
    }

    internal struct DriveStep
    {
        internal RailState State;
        internal double Fuel, DeltaV;
    }

    internal struct Intercept
    {
        internal DriveVector Correction;
        internal double FlightTime, ArrivalSpeed, BrakeRange;
    }

    internal static class DriveMath
    {
        internal static bool Finite(double x) => !double.IsNaN(x) && !double.IsInfinity(x);

        // Recompute the lead and the effective delay of the departure burn together.
        // This is a straight-line navigator, independent of the gravity-aware flight integrator.
        internal static bool TryLead(RailState ship, Func<double, RailState> target,
            DriveProfile drive, double cruiseSpeed, out Intercept result)
        {
            result = default(Intercept);
            if (!drive.Ready || !(cruiseSpeed > 0) || !Finite(cruiseSpeed)) return false;

            double eta = (target(0).Position - ship.Position).Magnitude / cruiseSpeed;
            double lag = 0;
            for (int i = 0; i < 16; i++)
            {
                if (!(eta > 0) || !Finite(eta) || eta > 1e12) return false;
                RailState body = target(eta);
                DriveVector toGo = body.Position - ship.Position - ship.Velocity * lag;
                DriveVector velocity = toGo.Unit * cruiseSpeed;
                DriveVector correction = velocity - ship.Velocity;
                double departure = correction.Magnitude;
                double nextLag = departure > 0 ? drive.BrakingDistance(departure) / departure : 0;
                double nextEta = nextLag + toGo.Magnitude / cruiseSpeed;
                if (Math.Abs(nextEta - eta) <= 1e-13 * eta && Math.Abs(nextLag - lag) <= 1e-13 * eta)
                {
                    if (eta < drive.BurnTime(departure)) return false;
                    double arrival = (velocity - body.Velocity).Magnitude;
                    double remaining = drive.Mass - drive.FuelFor(departure);
                    result = new Intercept
                    {
                        Correction = correction,
                        FlightTime = eta,
                        ArrivalSpeed = arrival,
                        BrakeRange = drive.BrakingDistance(arrival) * remaining / drive.Mass
                    };
                    return Finite(departure + arrival + result.BrakeRange);
                }
                lag = nextLag;
                eta = nextEta;
            }
            return false;
        }

        private static RailState Slope(RailState s, double mu, double acceleration,
            DriveHeading heading, DriveVector inertial)
        {
            double r = s.Position.Magnitude;
            DriveVector gravity = s.Position * (-mu / (r * r * r));
            if (acceleration == 0) return new RailState(s.Velocity, gravity);

            return new RailState(s.Velocity, gravity + Axis(s, heading, inertial) * acceleration);
        }

        internal static DriveVector Axis(RailState s, DriveHeading heading, DriveVector inertial)
        {
            DriveVector axis;
            switch (heading)
            {
                case DriveHeading.Prograde: axis = s.Velocity.Unit; break;
                case DriveHeading.Retrograde: axis = s.Velocity.Unit * -1; break;
                case DriveHeading.Outward: axis = s.Position.Unit; break;
                case DriveHeading.Inward: axis = s.Position.Unit * -1; break;
                case DriveHeading.Normal: axis = s.Position.Cross(s.Velocity).Unit; break;
                case DriveHeading.AntiNormal: axis = s.Position.Cross(s.Velocity).Unit * -1; break;
                default: axis = inertial.Unit; break;
            }
            return axis;
        }

        internal static bool Safe(RailState s, double floor, double soi)
        {
            double radius = s.Position.Magnitude;
            double speed = s.Velocity.Magnitude;
            return radius > floor && radius < soi && speed > 1 &&
                   Finite(radius + speed) && s.Position.Cross(s.Velocity).Magnitude > radius * 0.01;
        }

        // Integrate the active patch only. Work on a copy so a bad step changes neither
        // the orbit nor the tanks. Coast for the rest of a tick if cutoff happens mid-tick.
        internal static string Advance(RailState initial, DriveProfile drive, double mu,
            double floor, double soi, DriveHeading heading, DriveVector inertial,
            double elapsed, double remainingDeltaV, out DriveStep step)
        {
            step = default(DriveStep);
            if (!drive.Ready || !(elapsed > 0 && elapsed <= 5000) || !Finite(remainingDeltaV) ||
                !(remainingDeltaV > 0) || !(mu > 0) || !Finite(mu) || !Safe(initial, floor, soi))
                return "Invalid state or excessive warp. Reduce warp and check the orbit.";

            double fuel = Math.Min(drive.Fuel, Math.Min(drive.Flow * elapsed, drive.FuelFor(remainingDeltaV)));
            double cutoff = Math.Min(elapsed, fuel / drive.Flow);
            double deltaV = drive.DeltaV(fuel);
            if (heading == DriveHeading.Retrograde && deltaV >= initial.Velocity.Magnitude - 1)
                return "Near zero orbital speed. Reduce warp or use a shorter burn.";

            RailState s = initial;
            string issue = Integrate(ref s, drive, mu, floor, soi, heading, inertial, elapsed, cutoff);
            if (issue != null) return issue;
            step = new DriveStep { State = s, DeltaV = deltaV, Fuel = fuel };
            return null;
        }

        internal static string Coast(ref RailState s, double mu, double floor, double soi, double elapsed) =>
            Integrate(ref s, default(DriveProfile), mu, floor, soi, DriveHeading.Prograde, default(DriveVector), elapsed, 0);

        private static string Integrate(ref RailState s, DriveProfile drive, double mu, double floor, double soi,
                                       DriveHeading heading, DriveVector inertial, double elapsed, double cutoff)
        {
            double time = 0;
            for (int i = 0; time < elapsed; i++)
            {
                if (i >= 160) return "Time step too large for the trajectory. Reduce warp.";
                bool firing = time < cutoff;
                double end = firing ? cutoff : elapsed;
                double r = s.Position.Magnitude;
                double v = s.Velocity.Magnitude;
                double mass = drive.Mass - drive.Flow * Math.Min(time, cutoff);
                // Limit angular travel, gravity curvature, fractional mass and thrust turns.
                double limit = 0.02 * Math.Min(r / v, Math.Sqrt(r * r * r / mu));
                if (firing) limit = Math.Min(limit, Math.Min(0.01 * mass / drive.Flow, 0.1 * v * mass / drive.Force));
                double t1 = Math.Min(end, time + limit);
                if (!(t1 > time)) return "No safe integration step. Reduce warp.";
                double h = t1 - time;
                double start = firing ? drive.Force / mass : 0;
                double middle = firing ? drive.Force / (mass - 0.5 * h * drive.Flow) : 0;
                double finish = firing ? drive.Force / (mass - h * drive.Flow) : 0;
                RailState a = Slope(s, mu, start, heading, inertial);
                RailState b = Slope(s.Add(a, 0.5 * h), mu, middle, heading, inertial);
                RailState c = Slope(s.Add(b, 0.5 * h), mu, middle, heading, inertial);
                RailState d = Slope(s.Add(c, h), mu, finish, heading, inertial);
                RailState after = s.Add(a, h / 6).Add(b, h / 3).Add(c, h / 3).Add(d, h / 6);
                if (!Safe(after, floor, soi) || after.Velocity.Dot(s.Velocity) <= 0)
                    return "Approaching a flight boundary. Finish this segment under stock control.";
                s = after;
                time = t1;
            }
            return null;
        }
    }
}
