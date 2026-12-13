using System;

namespace Farbound
{
    internal enum AssemblyCue { Stack, Surface, Root, Detach }

    internal sealed class AssemblySound
    {
        internal static readonly string[] Labels =
            { "Stack connection", "Surface connection", "New root", "Disconnected" };

        private AssemblyCue last;
        private float previous = float.NegativeInfinity;

        // A single click on a mirrored assembly can report several connections.
        internal bool Accept(AssemblyCue action, float now)
        {
            if (action == last && now >= previous && now - previous < 0.14f) return false;
            previous = now;
            last = action;
            return true;
        }

        // Four short, original percussive sounds. Make each mono clip once per
        // editor scene, only when first used. Both endpoints taper to silence.
        internal static float[] Make(AssemblyCue action)
        {
            const int length = FlightSound.Rate / 5;
            var samples = new float[length];
            double key = action == AssemblyCue.Stack ? 210 : action == AssemblyCue.Surface ? 328 :
                action == AssemblyCue.Root ? 440 : 143;
            double pitch = action == AssemblyCue.Detach ? -0.85 : 0.22;
            double phase = 0;
            uint noise = 0x51de13;
            for (int i = 0; i < length; ++i)
            {
                double time = i / (double)FlightSound.Rate;
                double attack = Math.Min(1, i / 70d);
                double tail = 1 - i / (length - 1d);
                phase += 2 * Math.PI * key * (1 + pitch * time) / FlightSound.Rate;
                noise ^= noise << 13;
                noise ^= noise >> 17;
                noise ^= noise << 5;
                double strike = ((int)noise / 2147483648d) * Math.Exp(-150 * time);
                double ring = 0.20 * Math.Sin(phase) + 0.08 * Math.Sin(2.71 * phase);
                samples[i] = (float)(attack * tail * tail * (0.23 * strike + ring * Math.Exp(-15 * time)));
            }
            return samples;
        }
    }
}
