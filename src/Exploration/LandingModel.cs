using System;

namespace Farbound
{
    internal sealed class LandingCourse
    {
        internal readonly string Body, Lesson;
        internal readonly double SurfaceGravity, Radius, Height, Offset, Drift, Sink, Force, Fuel, HalfPad;

        private LandingCourse(string body, string lesson, double gravity, double radius, double height, double offset,
            double drift, double sink, double force, double fuel, double halfPad)
        {
            Body = body;
            Lesson = lesson;
            SurfaceGravity = gravity;
            Radius = radius;
            Height = height;
            Offset = offset;
            Drift = drift;
            Sink = sink;
            Force = force;
            Fuel = fuel;
            HalfPad = halfPad;
        }

        // Training vehicles use different thrust and propellant loads. Planet
        // values are rounded, stock-scale constants independent of planet packs.
        internal static readonly LandingCourse[] Courses =
        {
            new LandingCourse("Minmus", "Start level. Pulse thrust to slow, then use a little less than hover to descend.",
                0.491, 60000, 65, 0, 0, 7, 3000, 8, 20),
            new LandingCourse("Mun", "Drifting right. Tilt left to brake before crossing the target. Level the legs for touchdown.",
                1.63, 200000, 118, -30, 3.5, 12, 6000, 24, 14),
            new LandingCourse("Tylo", "Gravity is strong. Coast briefly, then brake hard. Hovering for long will empty the tank.",
                7.85, 600000, 140, 25, -3, 22, 15300, 54, 10)
        };
    }

    internal enum Touchdown { Flying, Landed, Hard, Skid, Tipped, Missed, Departed, Timeout }

    // A local tangent-plane, airless descent. X is positive to the right.
    // Vertical velocity is positive upward. The training craft has instant
    // attitude control and a throttled, constant-Isp engine. No Unity/KSP state.
    internal sealed class LandingModel
    {
        internal const double DryMass = 1000, ExhaustSpeed = 280 * 9.80665, MaxTilt = 25;
        internal const double VerticalLimit = 2.5, DriftLimit = 1.5, TiltLimit = 8;
        internal readonly LandingCourse Course;
        internal double Height { get; private set; }
        internal double X { get; private set; }
        internal double Vertical { get; private set; }
        internal double Horizontal { get; private set; }
        internal double Remaining { get; private set; }
        internal double Elapsed { get; private set; }
        internal double Tilt { get; private set; }
        internal double Throttle { get; private set; }
        internal Touchdown Result { get; private set; }
        internal bool UsedCoach { get; private set; }
        internal double Mass { get { return DryMass + Remaining; } }
        internal double Gravity
        {
            get
            {
                double k = Course.Radius / (Course.Radius + Height);
                return Course.SurfaceGravity * k * k;
            }
        }

        internal double Hover { get { return Mass * Gravity / Course.Force; } }
        internal double StopHeight
        {
            get
            {
                // Straight up at current mass. This is a cue, not a prediction
                // of a successful landing with the remaining propellant.
                return Vertical >= 0 ? 0 : Vertical * Vertical / (2 * (Course.Force / Mass - Gravity));
            }
        }

        internal LandingModel(LandingCourse course)
        {
            Course = course;
            Height = course.Height;
            X = course.Offset;
            Vertical = -course.Sink;
            Horizontal = course.Drift;
            Remaining = course.Fuel;
        }

        private static double Clamp(double value, double min, double max)
        {
            return double.IsNaN(value) ? 0 : Math.Max(min, Math.Min(max, value));
        }

        internal void Set(double throttle, double degrees)
        {
            if (Result != Touchdown.Flying) return;
            Throttle = Remaining > 0 ? Clamp(throttle, 0, 1) : 0;
            Tilt = Clamp(degrees, -MaxTilt, MaxTilt);
        }

        private void Coach()
        {
            UsedCoach = true;
            // Hold a decreasing sink rate with stopping margin. Approach the
            // centre slowly enough to cancel horizontal drift before touchdown.
            double available = Course.Force / Mass;
            double desiredSink = 0.85 + Math.Min(Height * 0.36, Math.Sqrt(Height * (available - Gravity)));
            double up = Clamp(Gravity + 2.5 * (-desiredSink - Vertical), 0, available);
            double side = (Clamp(-0.30 * X, -4, 4) - Horizontal) * 1.2;
            double degrees = Clamp(Math.Atan2(side, up) * 180 / Math.PI, -MaxTilt, MaxTilt);
            Set(up / (available * Math.Cos(degrees * Math.PI / 180)), degrees);
        }

        internal void Advance(double duration, bool coach)
        {
            if (double.IsNaN(duration) || double.IsInfinity(duration)) return;
            while (duration > 1e-10 && Result == Touchdown.Flying)
            {
                if (coach) Coach();
                double dt = Math.Min(0.01, duration);
                double force = Remaining > 0 ? Throttle * Course.Force : 0;
                double flow = force / ExhaustSpeed;
                if (flow > 0) dt = Math.Min(dt, Remaining / flow);
                double acceleration = force / (Mass - 0.5 * flow * dt);
                double angle = Tilt * Math.PI / 180;
                double ax = acceleration * Math.Sin(angle);
                double ay = acceleration * Math.Cos(angle) - Gravity;
                bool contact = Height + (Vertical + 0.5 * ay * dt) * dt <= 0;
                if (contact)
                {
                    // Solve the constant-acceleration segment for the exact
                    // impact instant. Do not burn fuel after contact.
                    double speed = Math.Sqrt(Math.Max(0, Vertical * Vertical - 2 * ay * Height));
                    dt = Math.Min(dt, 2 * Height / (speed - Vertical));
                }
                X += (Horizontal + 0.5 * ax * dt) * dt;
                Height = contact ? 0 : Height + (Vertical + 0.5 * ay * dt) * dt;
                Vertical += ay * dt;
                Horizontal += ax * dt;
                Remaining = Math.Max(0, Remaining - flow * dt);
                if (Remaining < 1e-10) { Remaining = 0; Throttle = 0; }
                Elapsed += dt;
                duration -= dt;
                if (contact) Result = Classify(Vertical, Horizontal, Tilt, X, Course.HalfPad);
                else if (Height > Course.Height * 1.6 || Math.Abs(X) > 120) Result = Touchdown.Departed;
                else if (Elapsed >= 120) Result = Touchdown.Timeout;
            }
        }

        internal static Touchdown Classify(double vertical, double horizontal, double tilt, double x, double halfPad)
        {
            if (Math.Abs(vertical) > VerticalLimit) return Touchdown.Hard;
            if (Math.Abs(horizontal) > DriftLimit) return Touchdown.Skid;
            if (Math.Abs(tilt) > TiltLimit) return Touchdown.Tipped;
            return Math.Abs(x) > halfPad ? Touchdown.Missed : Touchdown.Landed;
        }

        internal string Feedback()
        {
            switch (Result)
            {
                case Touchdown.Landed: return UsedCoach ? "Soft landing with guidance. Retry and fly it yourself." :
                    "Soft landing on target. Try again with more fuel in reserve.";
                case Touchdown.Hard: return Remaining == 0 ? "Hard impact. Save fuel by coasting before the burn." :
                    "Hard impact. Start braking earlier and keep the engine closer to vertical.";
                case Touchdown.Skid: return "Too much sideways speed. Tilt against the drift while you still have altitude.";
                case Touchdown.Tipped: return "A leg struck first. Return to level before landing.";
                case Touchdown.Missed: return "Soft but off target. Aim toward the pad earlier and brake the drift before crossing it.";
                case Touchdown.Departed: return "Outside the practice area. Reduce thrust or tilt earlier.";
                case Touchdown.Timeout: return "Two minutes elapsed. Try a steady descent below hover thrust.";
            }
            if (Remaining == 0) return "Tank empty. The craft is coasting under gravity.";
            if (Height < 1.25 * StopHeight && Vertical < -VerticalLimit) return "Brake now. Level the craft and increase thrust.";
            if (Height < 10 && Math.Abs(Horizontal) > DriftLimit) return "Brake sideways drift before touchdown.";
            if (Height < 10 && Math.Abs(Tilt) > TiltLimit) return "Level off. Aim for a gentle touchdown.";
            return Course.Lesson;
        }
    }
}
