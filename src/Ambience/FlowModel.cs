using System;

namespace Farbound
{
    // Values are visual cues only. Never feed them into thermal or flight physics.
    internal struct FlowModel
    {
        internal const int NozzleLimit = 12;
        internal float Air, Glow, Length, Width, Spread, Opacity;

        private static float Unit(double value)
        {
            return value > 0 && !double.IsInfinity(value) ? (float)Math.Min(1, value) : 0;
        }

        internal static FlowModel Atmosphere(double speed, double dynamicPressure)
        {
            if (!(speed > 35 && dynamicPressure > 0.01) ||
                double.IsInfinity(speed) || double.IsInfinity(dynamicPressure)) return default(FlowModel);
            float air = (float)Math.Sqrt(dynamicPressure / (dynamicPressure + 12));
            // Weight the plasma cue toward high speed, including thin-air entry.
            float hot = Unit((speed - 900) / 1400) * Unit(Math.Sqrt(dynamicPressure / 2.5));
            return new FlowModel
            {
                Air = air * Unit((speed - 35) / 70),
                Glow = hot,
                Length = 2 + 5 * air + 4 * hot,
                Opacity = 0.38f * air + 0.42f * hot
            };
        }

        internal static FlowModel Nozzle(double thrust, double pressure)
        {
            if (!(thrust > 0) || double.IsInfinity(thrust)) return default(FlowModel);
            float force = (float)Math.Sqrt(thrust / (thrust + 180));
            float atmosphere = pressure > 0 ? Unit(pressure / (pressure + 35)) : 0;
            return new FlowModel
            {
                Length = (0.4f + 11 * force) * (1.25f - 0.45f * atmosphere),
                Width = 0.035f + 0.58f * force,
                Spread = 2.9f - 1.95f * atmosphere,
                Opacity = force * 0.64f
            };
        }
    }
}
