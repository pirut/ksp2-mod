using System;

namespace Farbound
{
    // Close-range inertial approximation in the target's frame. Controls are
    // short RCS impulses. The simulated clock advances only on request.
    internal enum ApproachResult { Free, Captured, Miss, Impact, Drift, Angle, Retreat }

    internal sealed class Approach
    {
        internal double Range { get; private set; } = 12;
        internal double Offset { get; private set; }
        internal double Closing { get; private set; }
        internal double Drift { get; private set; }
        internal int Yaw { get; private set; }
        internal ApproachResult Result { get; private set; }
        internal int Pulses { get; private set; }
        internal double Elapsed { get; private set; }

        internal Approach(bool drifting)
        {
            Offset = drifting ? 1.6 : -1;
            Drift = drifting ? -0.2 : 0;
            Closing = drifting ? 0.7 : 0.4;
            Yaw = drifting ? -15 : 10;
        }

        internal void Pulse(int advance, int lateral, int turn)
        {
            if (Result != ApproachResult.Free || Math.Abs((long)advance) + Math.Abs((long)lateral) + Math.Abs((long)turn) != 1) return;
            Closing = Math.Round(Closing + advance * 0.1, 2);
            Drift = Math.Round(Drift + lateral * 0.1, 2);
            Yaw = Math.Min(90, Math.Max(-90, Yaw + turn * 5));
            Pulses++;
        }

        internal void Step(double seconds)
        {
            if (Result != ApproachResult.Free || !(seconds > 0 && seconds <= 60)) return;
            double dt = seconds;
            if (Closing > 0) dt = Math.Min(dt, Range / Closing);
            if (Closing < 0) dt = Math.Min(dt, (20 - Range) / -Closing);
            if (Drift != 0) dt = Math.Min(dt, (6 - Offset * Math.Sign(Drift)) / Math.Abs(Drift));
            Elapsed += dt;
            Offset += Drift * dt;
            Range -= Closing * dt;
            if (Range >= 20 - 1e-8 || Math.Abs(Offset) >= 6 - 1e-8) Result = ApproachResult.Retreat;
            if (Range > 1e-8) return;
            Range = 0;
            if (Math.Abs(Offset) > 0.25 + 1e-8) Result = ApproachResult.Miss;
            else if (Closing > 0.3) Result = ApproachResult.Impact;
            else if (Math.Abs(Drift) > 0.05) Result = ApproachResult.Drift;
            else if (Math.Abs(Yaw) > 5) Result = ApproachResult.Angle;
            else Result = ApproachResult.Captured;
        }

        internal string Feedback()
        {
            switch (Result)
            {
                case ApproachResult.Captured: return "Soft capture in " + Elapsed.ToString("0.0") + " s with " + Pulses + " pulses. Try using fewer.";
                case ApproachResult.Miss: return "Missed the port. Slide onto the dotted line, then cancel that slide with an opposite pulse.";
                case ApproachResult.Impact: return "Hard contact. Each Brake pulse removes 0.1 m/s of closing speed.";
                case ApproachResult.Drift: return "Slid past the latch. Cancel sideways drift before making contact.";
                case ApproachResult.Angle: return "The faces were tilted apart. Turn to within 5 degrees of parallel.";
                case ApproachResult.Retreat: return "You left the approach corridor. Reduce drift or reverse the retreat before coasting.";
            }
            if (Closing > 0.3) return "Brake to 0.3 m/s or less. Thrust changes velocity. Coasting keeps it.";
            if (Math.Abs(Offset) > 0.25)
                return Offset * Drift < 0 ? "Coast toward the line. At the centre, pulse in the opposite direction to stop sliding." :
                    "Slide " + (Offset < 0 ? "up" : "down") + " toward the dashed approach line.";
            if (Drift != 0) return "Cancel the drift so your nose stays on the approach line.";
            if (Math.Abs(Yaw) > 5) return "Turn until the ports face each other.";
            return Closing <= 0 ? "Pulse forward for a slow approach." : "Aligned. Coast to contact.";
        }
    }

    // A teaching polar for one fictional light aircraft at sea level.
    internal sealed class WingTrim
    {
        internal const double Weight = 3700 * 9.81;
        internal readonly double Lift, Vertical, Drag, Thrust, Load;
        internal readonly bool Stalled;
        internal bool Balanced { get { return !Stalled && Math.Abs(Vertical / Weight - 1) <= 0.05 && Math.Abs(Thrust - Drag) <= 300; } }

        internal WingTrim(double speed, double angle, double bank, double throttle)
        {
            double qS = 0.5 * 1.225 * speed * speed * 20;
            Stalled = angle > 14;
            double coefficient = Stalled ? Math.Max(0.6, 1.46 - 0.12 * (angle - 14)) : 0.2 + 0.09 * angle;
            Lift = qS * coefficient;
            Vertical = Lift * Math.Cos(bank * Math.PI / 180);
            Drag = qS * (0.025 + 0.055 * coefficient * coefficient + (Stalled ? 0.12 : 0));
            Thrust = 12000 * throttle;
            Load = Lift / Weight;
        }

        internal string Feedback()
        {
            if (Stalled) return "The wing has stalled. Lower the nose to bring airflow back onto the wing. Gain airspeed before pulling up again.";
            if (Vertical < 0.95 * Weight) return "Sinking. Raise speed or angle of attack. A bank directs some lift sideways.";
            if (Vertical > 1.05 * Weight) return "Climbing. Lower your angle of attack slightly.";
            if (Math.Abs(Thrust - Drag) > 300) return Thrust > Drag ? "Accelerating. Reduce throttle to hold this speed." : "Slowing. Add throttle to hold this speed.";
            return "Balanced. The vertical lift carries the weight and thrust offsets drag.";
        }
    }

    // Fixed starting point 100 km above a spherical Kerbin. A prograde
    // impulse there changes the height at the opposite end of the ellipse.
    internal sealed class OrbitExercise
    {
        internal const double Radius = 600000, Start = 700000, Mu = 3.5316e12;
        internal static readonly double Circular = Math.Sqrt(Mu / Start);
        internal readonly double Other, SemiMajor, Eccentricity;
        internal OrbitExercise(double velocity)
        {
            SemiMajor = 1 / (2 / Start - velocity * velocity / Mu);
            Other = 2 * SemiMajor - Start;
            Eccentricity = 1 - Start / SemiMajor;
        }

        // Eccentric anomaly measured from the burn point, with signed e to
        // keep that point on the right as it changes from apoapsis to periapsis.
        internal void Position(double mean, out double x, out double y)
        {
            double angle = mean;
            for (int i = 0; i < 6; i++)
                angle -= (angle - Eccentricity * Math.Sin(angle) - mean) / (1 - Eccentricity * Math.Cos(angle));
            x = SemiMajor * (Math.Cos(angle) - Eccentricity);
            y = SemiMajor * Math.Sqrt(1 - Eccentricity * Eccentricity) * Math.Sin(angle);
        }
    }
}
