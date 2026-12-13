using System;
using System.Collections.Generic;
using Farbound;

internal static partial class Program
{
    private sealed class TestLights : IFlightLighting
    {
        internal readonly List<string> Log = new List<string>();
        internal string Fail, Raise;

        private bool Call(string method)
        {
            Log.Add(method);
            if (method == Raise) throw new InvalidOperationException(method);
            return method != Fail;
        }
        public bool Initialize() { return Call("init"); }
        public bool Save() { return Call("save"); }
        public bool Set(DeviceColor c) { return Call("set"); }
        public bool Restore() { return Call("restore"); }
        public void Dispose() { Call("dispose"); }
        internal string Calls { get { return string.Join(" ", Log); } }
    }

    private static void DeviceTests()
    {
        if (Environment.OSVersion.Platform != PlatformID.Win32NT)
            using (var provider = new LogitechLighting())
                Verify(!provider.Initialize(), "unsupported platform skips SDK");
        var names = new HashSet<string>();
        var signals = new HashSet<string>();
        foreach (FlightMood mood in Enum.GetValues(typeof(FlightMood)))
        {
            DeviceColor c = DeviceColor.For(mood, 30);
            Verify(!string.IsNullOrWhiteSpace(c.Name) && names.Add(c.Name), "distinct mood label " + mood);
            Verify(signals.Add(c.Red + "/" + c.Green + "/" + c.Blue), "distinct default color " + mood);
            foreach (int brightness in new[] { int.MinValue, -4, 0, 5, 24, 40, 60, 110, int.MaxValue })
            {
                c = DeviceColor.For(mood, brightness);
                int peak = Math.Max(c.Red, Math.Max(c.Green, c.Blue));
                Verify(peak == Math.Max(5, Math.Min(60, brightness)) && Math.Min(c.Red, Math.Min(c.Green, c.Blue)) >= 0,
                    "RGB percentages limited " + mood);
            }
        }
        var session = new FlightLighting();
        DeviceColor pad = DeviceColor.For(FlightMood.Pad, 30);
        DeviceColor ascent = DeviceColor.For(FlightMood.Climb, 30);
        session.Update(pad, 0);
        Verify(!session.Active, "lighting is opt in");
        session.Start(null, 0);
        Verify(!session.Active, "no vendor driver");
        var fake = new TestLights();
        session.Start(fake, 5);
        session.Update(pad, 5.99f);
        Verify(fake.Calls == "init", "nonblocking device connection delay");
        session.Update(pad, 6);
        Verify(fake.Calls == "init save set", "save before first color");
        session.Update(ascent, 6.8f);
        session.Update(pad, 7);
        Verify(fake.Calls == "init save set", "rate limit and duplicate suppression");
        session.Update(ascent, 8);
        session.Update(DeviceColor.For(FlightMood.Climb, 40), 9);
        session.Stop();
        session.Stop();
        session.Update(pad, 10);
        Verify(fake.Calls == "init save set set set restore dispose" && !session.Active, "restore and release exactly once");
        fake = new TestLights();
        session.Start(fake, 0);
        session.Stop();
        Verify(fake.Calls == "init dispose", "release while still connecting");
        foreach (bool raises in new[] { false, true })
        foreach (string failure in new[] { "init", "save", "set", "restore", "dispose" })
        {
            fake = new TestLights { Fail = raises ? null : failure, Raise = raises ? failure : null };
            session.Start(fake, 0);
            session.Update(pad, 2);
            session.Stop();
            string calls = failure == "init" ? "init dispose" : failure == "save" ? "init save dispose" :
                "init save set restore dispose";
            Verify(fake.Calls == calls && !session.Active, "order on provider failure " + failure);
            if (failure == "restore" || (failure == "dispose" && raises))
                Verify(session.Status.Contains("manually"), "hardware recovery notice");
        }
    }

    private static void CameraTests()
    {
        var path = new ShotPath();
        Verify(path.Count == 0 && path.Sample(.5f).Fov == 60, "empty path safe");
        var start = new Shot { X = -4, Y = 5, Z = -3, Pitch = 10, Yaw = 175, Roll = -170, Fov = 30 };
        var end = new Shot { X = 4, Y = -3, Z = -1, Pitch = -10, Yaw = -175, Roll = 170, Fov = 90 };
        path.Mark(start);
        Verify(path.Sample(1).X == -4, "single camera pose");
        path.Mark(end);
        Shot middle = path.Sample(.5f);
        Verify(middle.X == 0 && middle.Y == 1 && middle.Z == -2 && middle.Fov == 60, "interpolate all translations and zoom");
        Verify(Math.Abs(middle.Yaw) == 180 && Math.Abs(middle.Roll) == 180 && middle.Pitch == 0, "short arc across wrap");
        Verify(path.Sample(-1).X == -4 && path.Sample(99).X == 4, "outside path range");
        Verify(path.Sample(float.NaN).X == -4 && path.Sample(.1f).X < -3.6f, "safe initial easing");
        for (int i = 0; i < 17; ++i) path.Mark(end);
        Verify(path.Count == 8, "bounded camera path");
        path.Undo();
        Verify(path.Count == 7, "remove last key");
        path.Arc(80, 60);
        Verify(path.Count == 7, "preset preserves custom marks");
        path.Clear();
        path.Undo();
        path.Arc(80, 60);
        Verify(path.Count == 5 && path.Sample(0).X < 0 && path.Sample(1).X > 0 && path.Sample(.5f).Z == -80,
            "prefilled arc geometry");
        for (int i = 0; i <= 40; ++i)
        {
            Shot s = path.Sample(i / 40f);
            double r = Math.Sqrt(s.X * s.X + s.Z * s.Z);
            Verify(r > 76 && r < 80.01, "arc clears subject");
        }
        var weird = new Shot { X = float.PositiveInfinity, Y = float.NaN, Z = 2,
            Yaw = float.NaN, Roll = -740, Pitch = 361, Fov = -12 };
        weird.Clamp();
        Verify(weird.X == 0 && weird.Y == 0 && weird.Z == -25 && weird.Yaw == 0 &&
            weird.Roll == -20 && weird.Pitch == 1 && weird.Fov == 60, "invalid camera data");
        var large = new Shot { X = 3000, Z = 4000, Fov = 180 };
        large.Clamp();
        Verify(large.X == 900 && large.Z == 1200 && large.Fov == 110, "camera bounds");
        var timer = new ShotTimer();
        timer.Begin(5, 0, true);
        Verify(!timer.Due(7.99f) && timer.Due(8), "photo delay");
        timer.Commit(8);
        Verify(timer.Saved == 1 && !timer.Active && !timer.Due(9), "one screenshot");
        timer.Begin(5, 7, false);
        Verify(timer.Progress(6) == 0 && timer.Progress(11.5f) == .5f && timer.Progress(15) == 1,
            "playback progress");
        Verify(!timer.Due(13), "playback never writes by default");
        timer.CheckEnd(15);
        Verify(!timer.Active, "playback stops");
        timer.Begin(0, 5, true);
        Verify(timer.Frames == 12 && !timer.Due(2.9f), "bounded frame sequence");
        for (int i = 0; i < 12; ++i)
        {
            float now = 5 + i;
            Verify(timer.Due(now) && Math.Abs(timer.Progress(now) - i / 11f) < 1e-5f, "delayed frames preserve spacing");
            timer.Commit(now);
            Verify(!timer.Due(now + .1f), "no frame pileup");
        }
        Verify(timer.Saved == 12 && !timer.Active, "sequence ends");
        timer.Begin(0, 1, true);
        timer.Cancel();
        timer.Commit(10);
        Verify(!timer.Due(10) && timer.Saved == 0, "canceled take");
    }

    private static void TrailTests()
    {
        Verify(FlowModel.Atmosphere(1000, 0).Air == 0 && FlowModel.Atmosphere(10, 15).Air == 0, "vacuum and pad");
        FlowModel low = FlowModel.Atmosphere(200, 10);
        FlowModel fast = FlowModel.Atmosphere(2000, 10);
        Verify(low.Air > 0 && low.Glow == 0 && fast.Glow > 0 && fast.Length > low.Length, "different entry and flight visuals");
        Verify(FlowModel.Atmosphere(9000, .08).Glow < fast.Glow, "thin high altitude flow");
        Verify(FlowModel.Nozzle(0, 10).Opacity == 0, "no trail when idle");
        FlowModel air = FlowModel.Nozzle(300, 100);
        FlowModel space = FlowModel.Nozzle(300, 0);
        Verify(space.Spread > air.Spread && space.Length > air.Length, "plume expansion");
        Verify(FlowModel.Nozzle(1000, 100).Width > air.Width, "nozzle response to thrust");
        foreach (double scale in new[] { -1, 0, 1e-6, .02, 10, 180, 2000, double.MaxValue, double.NaN, double.PositiveInfinity })
        foreach (double density in new[] { -1, 0, 20, 200, double.MaxValue, double.NaN, double.PositiveInfinity })
        {
            FlowModel nozzles = FlowModel.Nozzle(scale, density);
            FlowModel entry = FlowModel.Atmosphere(scale, density);
            Verify(nozzles.Length >= 0 && nozzles.Length <= 15 && nozzles.Spread >= 0 && nozzles.Spread <= 3 &&
                nozzles.Opacity >= 0 && nozzles.Opacity <= 1, "bounded exhaust");
            Verify(entry.Air >= 0 && entry.Air <= 1 && entry.Glow >= 0 && entry.Glow <= 1 &&
                entry.Opacity >= 0 && entry.Opacity <= 1, "bounded flow");
        }
    }
}
