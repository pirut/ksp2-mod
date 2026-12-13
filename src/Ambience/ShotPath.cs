using System;

namespace Farbound
{
    internal struct Shot
    {
        internal float X, Y, Z, Pitch, Yaw, Roll, Fov;

        internal static float Wrap(float a)
        {
            if (float.IsNaN(a) || float.IsInfinity(a)) return 0;
            a %= 360;
            if (a > 180) a -= 360;
            if (a < -180) a += 360;
            return a;
        }

        internal void Clamp()
        {
            double radius = Math.Sqrt((double)X * X + (double)Y * Y + (double)Z * Z);
            if (double.IsInfinity(radius) || double.IsNaN(radius)) { X = Y = 0; Z = -25; }
            else if (radius > 1500)
            {
                X = (float)(X * 1500 / radius);
                Y = (float)(Y * 1500 / radius);
                Z = (float)(Z * 1500 / radius);
            }
            Pitch = Wrap(Pitch);
            Yaw = Wrap(Yaw);
            Roll = Wrap(Roll);
            Fov = Fov > 0 ? Math.Max(20, Math.Min(110, Fov)) : 60;
        }

        internal static Shot Between(Shot a, Shot b, float t)
        {
            if (!(t > 0)) return a;
            if (t >= 1) return b;
            t = t * t * (3 - 2 * t);
            return new Shot
            {
                X = a.X + (b.X - a.X) * t,
                Y = a.Y + (b.Y - a.Y) * t,
                Z = a.Z + (b.Z - a.Z) * t,
                Pitch = Wrap(a.Pitch + Wrap(b.Pitch - a.Pitch) * t),
                Yaw = Wrap(a.Yaw + Wrap(b.Yaw - a.Yaw) * t),
                Roll = Wrap(a.Roll + Wrap(b.Roll - a.Roll) * t),
                Fov = a.Fov + (b.Fov - a.Fov) * t
            };
        }
    }

    internal sealed class ShotPath
    {
        internal const int Max = 8;
        private readonly Shot[] keys = new Shot[Max];
        internal int Count { get; private set; }
        internal void Clear() { Count = 0; }
        internal void Undo() { if (Count > 0) Count--; }
        internal void Mark(Shot frame)
        {
            if (Count == Max) return;
            frame.Clamp();
            keys[Count++] = frame;
        }

        internal void Arc(float distance, float fov)
        {
            if (Count != 0) return;
            for (int i = -2; i <= 2; ++i)
            {
                int angle = i * 30;
                double radians = angle * Math.PI / 180;
                Mark(new Shot
                {
                    X = distance * (float)Math.Sin(radians), Y = .12f * distance,
                    Z = -distance * (float)Math.Cos(radians), Pitch = 6.84f,
                    Yaw = -angle, Fov = fov
                });
            }
        }

        internal Shot Sample(float progress)
        {
            if (Count < 1) return new Shot { Z = -25, Fov = 60 };
            if (!(progress > 0) || Count == 1) return keys[0];
            if (progress >= 1) return keys[Count - 1];
            float segment = (Count - 1) * progress;
            int index = Math.Min(Count - 2, (int)segment);
            return Shot.Between(keys[index], keys[index + 1], segment - index);
        }
    }

    // Space out captures in real time, even if PNG encoding stalls a frame.
    // A pause, disabled camera or focus loss cancels the remaining requests.
    internal sealed class ShotTimer
    {
        internal const int Burst = 12;
        internal float Start { get; private set; }
        internal float Duration { get; private set; }
        internal int Frames { get; private set; }
        internal int Saved { get; private set; }
        internal bool Active { get; private set; }
        private float earliest;
        internal void Begin(float now, float seconds, bool record)
        {
            Duration = seconds > 0 ? Math.Min(140, Math.Max(1.5f, seconds)) : 0;
            Start = earliest = now + 3;
            Frames = record ? (Duration > 0 ? Burst : 1) : 0;
            Saved = 0;
            Active = Duration > 0 || record;
        }
        internal void Cancel() { Active = false; }
        internal float Progress(float now)
        {
            if (!(Duration > 0 && now > Start)) return 0;
            float cap = Frames > 1 && Saved < Frames ? (float)Saved / (Frames - 1) : 1;
            return Math.Min(cap, (now - Start) / Duration);
        }
        internal bool Due(float now)
        {
            if (!Active || Saved == Frames || now < earliest) return false;
            return Frames == 1 || now >= Start + Duration * Saved / (Frames - 1);
        }
        internal void Commit(float now)
        {
            if (!Due(now)) return;
            Saved++;
            earliest = now + .2f;
            if (Saved == Frames) Cancel();
        }
        internal void CheckEnd(float now)
        {
            if (Frames == 0 && now >= Start + Duration) Cancel();
        }
    }
}
