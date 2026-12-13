using System;

namespace Farbound
{
    // Values sent to the SDK are integers in percent, not byte components.
    internal struct DeviceColor
    {
        internal readonly int Red, Green, Blue;
        internal readonly string Name;

        private DeviceColor(string name, int r, int g, int b, int level)
        {
            Name = name;
            int scale = Math.Max(5, Math.Min(60, level));
            Red = (r * scale + 50) / 100;
            Green = (g * scale + 50) / 100;
            Blue = (b * scale + 50) / 100;
        }

        internal bool Same(DeviceColor other)
        {
            return Red == other.Red && Green == other.Green && Blue == other.Blue;
        }

        internal static DeviceColor For(FlightMood mood, int level)
        {
            switch (mood)
            {
                case FlightMood.Pad: return new DeviceColor("Launch pad", 100, 63, 10, level);
                case FlightMood.Climb: return new DeviceColor("Ascent", 100, 36, 6, level);
                case FlightMood.Air: return new DeviceColor("Atmospheric flight", 35, 83, 100, level);
                case FlightMood.Descent: return new DeviceColor("Descent", 100, 55, 42, level);
                case FlightMood.Entry: return new DeviceColor("Fast descent", 100, 14, 7, level);
                case FlightMood.Orbit: return new DeviceColor("Orbit", 15, 100, 84, level);
                case FlightMood.Crossing: return new DeviceColor("Deep space", 58, 30, 100, level);
                case FlightMood.Surface: return new DeviceColor("Landed", 42, 100, 21, level);
                case FlightMood.Water: return new DeviceColor("Afloat", 12, 45, 100, level);
                case FlightMood.Eva: return new DeviceColor("EVA", 93, 93, 100, level);
                default: return new DeviceColor("Coasting", 39, 49, 100, level);
            }
        }
    }

    internal interface IFlightLighting : IDisposable
    {
        bool Initialize();
        bool Save();
        bool Set(DeviceColor color);
        bool Restore();
    }

    // A short, explicitly requested lighting session. The adapter is always
    // released, including when the provider fails during a restore operation.
    internal sealed class FlightLighting
    {
        private IFlightLighting device;
        private DeviceColor last;
        private bool saved, sent;
        private float due;
        internal bool Active { get { return device != null; } }
        internal string Status { get; private set; } = "Device lighting off";

        internal void Start(IFlightLighting provider, float now)
        {
            if (Active) throw new InvalidOperationException("Lighting is already active.");
            if (provider == null) { Status = "No supported Logitech LED SDK found."; return; }
            device = provider;
            try
            {
                if (!device.Initialize())
                {
                    Stop("The LED SDK could not start. Check G HUB.");
                    return;
                }
                // Let the vendor application finish opening its channel without
                // blocking KSP's main thread.
                due = now + 1f;
                Status = "Connecting to the LED SDK";
            }
            catch (Exception) { Stop("LED SDK unavailable. Check G HUB and the installed SDK."); }
        }

        internal void Update(DeviceColor color, float now)
        {
            if (!Active || now < due) return;
            due = now + 1f;
            try
            {
                if (!saved && !(saved = device.Save()))
                {
                    Stop("The SDK could not save the current colors. No color was sent.");
                    return;
                }
                if (sent && last.Same(color)) return;
                if (!device.Set(color))
                {
                    Stop("The SDK rejected the color change.");
                    return;
                }
                sent = true;
                last = color;
                Status = "Sent to the SDK   " + color.Name;
            }
            catch (Exception) { Stop("The device stopped responding."); }
        }

        internal void Stop(string message = "Device lighting off")
        {
            if (!Active) return;
            var current = device;
            device = null;
            bool clean = true;
            try { if (saved) clean = current.Restore(); }
            catch (Exception) { clean = false; }
            try { current.Dispose(); }
            catch (Exception) { clean = false; }
            saved = sent = false;
            Status = clean ? message : "Lighting may need restoring manually in G HUB.";
        }
    }
}
