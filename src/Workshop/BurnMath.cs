using System;

namespace Farbound
{
    // Engine inputs are the stock simulation's actual vacuum ratings (including
    // the part limiter) and two samples of its pressure curve. Thrust is in kN,
    // mass flow in tonnes/s and local gravitational acceleration in m/s².
    internal struct BurnMix
    {
        internal const double StandardGravity = 9.80665;
        internal int Engines { get; private set; }
        internal double Thrust { get; private set; }
        private double fullThrust, fullFlow, flow;

        internal double Isp => flow > 0 ? Thrust / (StandardGravity * flow) : 0;

        internal bool Add(double ratedVacuumThrust, double vacuumIsp, double vacuumCurve, double localCurve,
            double throttle, bool locked)
        {
            if (!(ratedVacuumThrust > 0 && vacuumIsp > 0 && vacuumCurve > 0 && localCurve >= 0
                && throttle > 0 && throttle <= 1)
                || double.IsInfinity(ratedVacuumThrust + vacuumIsp + vacuumCurve + localCurve)) return false;
            double fraction = locked ? 1 : throttle;
            double ratedFlow = ratedVacuumThrust / (StandardGravity * vacuumIsp);
            fullThrust += ratedVacuumThrust;
            fullFlow += ratedFlow;
            Thrust += fraction * ratedVacuumThrust * localCurve / vacuumCurve;
            flow += fraction * ratedFlow;
            ++Engines;
            return true;
        }

        internal static double Gravity(double mu, double radius, double height)
        {
            if (!(mu > 0 && radius > 0 && height >= 0) || double.IsInfinity(mu + radius + height)) return 0;
            double distance = radius + height;
            return mu / (distance * distance);
        }

        internal bool Project(PayloadStage source, double gravity, out PayloadStage stage)
        {
            stage = default(PayloadStage);
            if (!source.Valid || !(source.Vacuum > 0 && gravity > 0 && flow > 0 && fullThrust > 0)) return false;
            double seconds = source.Seconds > 0 ? source.Seconds * fullFlow / flow : (source.Start - source.End) / flow;
            // Preserve KSP's simulated staging losses, fuel routing and direction
            // penalties. Change only the ratio of effective exhaust velocities.
            double speed = source.Vacuum * (Thrust / flow) / (fullThrust / fullFlow);
            double twr = Thrust / (source.Start * gravity);
            if (!(seconds > 0 && speed >= 0 && twr >= 0) || double.IsInfinity(seconds + speed + twr + gravity)) return false;
            stage = new PayloadStage(source.Number, source.Start, source.End, speed, speed, twr, seconds);
            return true;
        }
    }
}
