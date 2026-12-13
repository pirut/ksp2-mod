using System;

namespace Farbound
{
    internal static class Reflection
    {
        // This is a local visual cue. Compress the reflected flux so that a
        // sunlit moon remains visible, with a hard ceiling on the fill light.
        internal const float Maximum = 0.22f;

        internal static float Intensity(double radius, double distance, double albedo, double cosine)
        {
            if (!(radius > 0 && distance > 0 && albedo > 0) ||
                double.IsInfinity(radius) || double.IsInfinity(albedo) ||
                double.IsNaN(cosine) || double.IsInfinity(cosine) || cosine <= -1) return 0;
            double size = Math.Min(1, radius / distance);
            double phase = Math.Acos(Math.Min(1, cosine));
            double diffuse = (Math.Sin(phase) + (Math.PI - phase) * Math.Cos(phase)) / Math.PI;
            double flux = size * size * Math.Min(1, albedo) * Math.Max(0, diffuse);
            return Maximum * (float)Math.Sqrt(Math.Sqrt(Math.Min(1, flux)));
        }

        // 'along' is the projected distance from the observer to the occluder
        // on a unit ray. Ignore objects behind the observer and past the target.
        internal static bool Blocked(double along, double centerSquared, double radius, double distance)
        {
            return along > 0 && along < distance && radius > 0 &&
                centerSquared - along * along < radius * radius;
        }
    }

    internal sealed class EngineNotice
    {
        private bool firing;
        private float lastFiring;

        // Suppress brief gaps such as an immediate stage change.
        internal int Observe(double kilonewtons, float seconds)
        {
            if (kilonewtons > 0.001 && !double.IsInfinity(kilonewtons))
            {
                lastFiring = seconds;
                if (firing) return 0;
                firing = true;
                return 1;
            }
            if (!firing || (seconds >= lastFiring && seconds - lastFiring < 0.25f)) return 0;
            firing = false;
            return -1;
        }

        internal void Reset() { firing = false; }
    }

    // Vessel vibration occupies a narrow bass band in vacuum. Denser air adds
    // a separate, broader burst of exhaust noise with slightly different stereo channels.
    internal sealed class Exhaust
    {
        private uint random = 0x719de2a5;
        private float bass, floor, blast, spray, gain, thickness;
        private volatile float targetGain, targetThickness;
        private float goal, air;

        private static float Response(double value, double scale)
        {
            return value > 0 && !double.IsInfinity(value) ?
                (float)Math.Sqrt(value / (value + scale)) : 0;
        }

        internal void Set(double thrust, double density, float volume)
        {
            targetThickness = Response(density, 0.35);
            targetGain = volume > 0 ? Math.Min(1, volume) * Response(thrust, 160) : 0;
        }

        internal bool BeginBuffer()
        {
            goal = targetGain;
            air = targetThickness;
            return goal > 0 || gain > 0.00001f;
        }

        private float Noise()
        {
            random ^= random << 13;
            random ^= random >> 17;
            random ^= random << 5;
            return unchecked((int)random) / 2147483648f;
        }

        internal void Add(ref float left, ref float right)
        {
            gain += (goal - gain) * (goal > gain ? 0.0012f : 0.00055f);
            if (gain < 0.00001f && goal == 0) { gain = 0; return; }
            thickness += (air - thickness) * 0.00035f;
            float n = Noise();
            bass += 0.034f * (n - bass);
            floor += 0.006f * (bass - floor);
            blast += 0.32f * (n - blast);
            spray += 0.32f * (Noise() - spray);
            float low = (bass - floor) * (0.23f + 0.52f * thickness);
            float plume = (blast - bass) * 0.25f * thickness;
            float side = spray * 0.045f * thickness;
            left += gain * (low + plume + side);
            right += gain * (low + plume - side);
        }
    }
}
