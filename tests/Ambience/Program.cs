using System;
using Farbound;

internal static partial class Program
{
    private static int checks;

    private static void Verify(bool value, string name)
    {
        checks++;
        if (!value) throw new Exception(name);
    }

    private static double Power(float[] buffer)
    {
        double sum = 0;
        foreach (float sample in buffer)
        {
            if (float.IsNaN(sample) || Math.Abs(sample) >= 1)
                throw new Exception("Invalid PCM sample");
            sum += sample * sample;
        }
        return Math.Sqrt(sum / buffer.Length);
    }

    private static bool Equal(float[] a, float[] b)
    {
        for (int i = 0; i < a.Length; i++)
            if (a[i] != b[i]) return false;
        return true;
    }

    private static void Countdown()
    {
        var timer = new CountdownTracker();
        Verify(timer.Observe(-1) == FlightChime.Silent, "clock idle");
        Verify(timer.Observe(10) == FlightChime.Count, "start count");
        Verify(timer.Observe(10) == FlightChime.Silent, "no duplicate ticks");
        Verify(timer.Observe(9) == FlightChime.Count, "next integer");
        Verify(timer.Observe(4) == FlightChime.Count, "slow frames");
        Verify(timer.Observe(0) == FlightChime.Go, "ready");
        Verify(timer.Observe(0) == FlightChime.Silent, "go exactly once");
        timer.Observe(10);
        Verify(timer.Observe(-1) == FlightChime.Silent, "canceled count");
    }

    private static void Flight()
    {
        Verify(SoundMap.Air(20, 200) == FlightMood.Climb, "climb");
        Verify(SoundMap.Air(-1, 900) == FlightMood.Air, "cruise");
        Verify(SoundMap.Air(-20, 80) == FlightMood.Descent, "descent");
        Verify(SoundMap.Air(-20, 810) == FlightMood.Entry, "fast descent");
        Verify(SoundMap.Wind(-10) == 0 && SoundMap.Wind(0) == 0, "vacuum");
        Verify(SoundMap.Wind(10) < SoundMap.Wind(40) && SoundMap.Wind(40) < 1, "monotone airflow");
        Verify(SoundMap.Wind(double.NaN) == 0 && SoundMap.Wind(double.PositiveInfinity) == 0, "invalid sensors");
        Verify(SoundMap.Transition(FlightMood.Orbit, FlightMood.Orbit, false) == FlightChime.Silent, "orbit stable");
        Verify(SoundMap.Transition(FlightMood.Coast, FlightMood.Orbit, true) == FlightChime.Arrival, "primary first");
        Verify(SoundMap.Transition(FlightMood.Coast, FlightMood.Orbit, false) == FlightChime.Orbit, "insertion");
        Verify(SoundMap.Transition(FlightMood.Pad, FlightMood.Climb, false) == FlightChime.Lift, "lift");
        Verify(SoundMap.Transition(FlightMood.Descent, FlightMood.Water, false) == FlightChime.Splash, "splash");
        Verify(SoundMap.Transition(FlightMood.Descent, FlightMood.Surface, false) == FlightChime.Land, "landing");
        Verify(SoundMap.Transition(FlightMood.Eva, FlightMood.Surface, false) == FlightChime.Silent, "boarding");
    }

    private static void Score()
    {
        var a = new float[FlightSound.Rate * 6];
        var b = new float[a.Length];
        var mixer = new FlightSound();
        mixer.Render(a);
        Verify(Power(a) == 0, "default silence");
        mixer.Set(FlightMood.Orbit, 1, 1, 0, 0);
        mixer.Render(a);
        double rms = Power(a);
        Verify(rms > 0.01 && rms < 0.16, "balanced orbital level");
        Verify(mixer.Left > rms && mixer.Right > rms, "stereo peak meters");
        double stereo = 0;
        for (int i = 0; i < a.Length; i += 2) stereo += Math.Abs(a[i] - a[i + 1]);
        Verify(stereo > 100, "stereo field");

        var repeat = new FlightSound();
        repeat.Set(FlightMood.Orbit, 1, 1, 0, 0);
        var block = new float[512];
        for (int i = 0; i < a.Length; i += block.Length)
        {
            repeat.Render(block);
            Array.Copy(block, 0, b, i, block.Length);
        }
        Verify(Equal(a, b), "identical music across audio buffer sizes");
        var changed = new FlightSound();
        changed.Set(FlightMood.Orbit, 2, 1, 0, 0);
        changed.Render(b);
        Verify(!Equal(a, b), "planet chooses harmony");
        changed = new FlightSound();
        changed.Set(FlightMood.Climb, 1, 1, 0, 0);
        changed.Render(b);
        Verify(!Equal(a, b), "flight chooses tempo and rhythm");
        mixer.Set(FlightMood.Orbit, 1, 0, 0, 0);
        mixer.Render(b);
        mixer.Render(b);
        Verify(Power(b) == 0, "mute after fade");

        var air = new FlightSound();
        air.Set(FlightMood.Air, 0, 0, 1, 0);
        air.Render(a);
        Verify(Power(a) > 0.01, "airflow layer");
        air.Set(FlightMood.Orbit, 0, 0, 0, 0);
        air.Render(b);
        air.Render(b);
        Verify(Power(b) == 0, "wind leaves no sound in vacuum");
        foreach (FlightChime chime in Enum.GetValues(typeof(FlightChime)))
        {
            if (chime == FlightChime.Silent) continue;
            var bells = new FlightSound();
            bells.Set(FlightMood.Surface, 0, 0, 0, 1);
            bells.Cue(chime);
            bells.Render(a);
            Verify(Power(a) > 0.005, "audible " + chime);
            bells.Render(b);
            Verify(Power(b) == 0, "one shot " + chime);
        }
        var full = new FlightSound();
        full.Set(FlightMood.Entry, int.MaxValue, 1, 1, 1);
        full.Engine.Set(1200, 1.23, 1);
        full.Render(a);
        var start = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 12; i++)
        {
            full.Cue(FlightChime.Go);
            full.Render(a);
            Power(a);
        }
        Verify(GC.GetAllocatedBytesForCurrentThread() == start, "no steady-state PCM heap allocations");
        full.Set(FlightMood.Entry, -1, float.NaN, -1, float.PositiveInfinity);
        full.Engine.Set(double.NaN, double.PositiveInfinity, float.NaN);
        full.Render(a);
        Verify(Power(a) < 0.1, "non-finite input bounded");
    }

    private static void PlanetLight()
    {
        double day = Reflection.Intensity(600, 680, .35, 1);
        double half = Reflection.Intensity(600, 680, .35, 0);
        double crescent = Reflection.Intensity(600, 680, .35, -.8);
        Verify(day > half && half > crescent && crescent > 0, "bright side and crescents");
        Verify(Reflection.Intensity(600, 680, .35, -1) == 0, "dark side");
        Verify(Reflection.Intensity(600, 680, .35, -1.000001) == 0, "cosine roundoff dark side");
        Verify(Reflection.Intensity(600, 680, .35, 1.000001) == day, "cosine roundoff day side");
        Verify(Reflection.Intensity(600, 3000, .35, 1) < day, "orbital distance");
        Verify(Reflection.Intensity(200, 680, .35, 1) < day, "apparent radius");
        Verify(Reflection.Intensity(600, 680, .7, 1) > day, "albedo");
        Verify(Reflection.Intensity(600, 580, 2, 1) == Reflection.Maximum, "fill light limit");
        Verify(Reflection.Intensity(600, 12000, .35, 1) > .015, "planet light at a moon");
        Verify(Reflection.Intensity(200, 12000, .10, 1) > .005, "moon light at the planet");
        Verify(Reflection.Intensity(0, 300, 1, 1) == 0 && Reflection.Intensity(200, 0, 1, 1) == 0, "invalid scale");
        Verify(Reflection.Intensity(200, 250, 0, 1) == 0, "black body");
        Verify(Reflection.Intensity(double.NaN, 300, 1, 1) == 0 &&
            Reflection.Intensity(200, 250, double.NaN, 1) == 0 &&
            Reflection.Intensity(200, double.PositiveInfinity, 1, 1) == 0 &&
            Reflection.Intensity(200, 250, 1, double.NaN) == 0, "invalid light inputs");
        Verify(Reflection.Blocked(5, 25, 1, 10), "line through center");
        Verify(Reflection.Blocked(5, 25.8, 1, 10), "line crosses limb");
        Verify(!Reflection.Blocked(5, 26.1, 1, 10), "clear of limb");
        Verify(!Reflection.Blocked(15, 225, 1, 10), "object past source");
        Verify(!Reflection.Blocked(-5, 25, 1, 10), "object behind observer");
    }

    private static void Engines()
    {
        var alert = new EngineNotice();
        Verify(alert.Observe(0, 0) == 0, "no caption on idle pad");
        Verify(alert.Observe(.002, 1) == 1, "low thrust detected");
        Verify(alert.Observe(1300, 2) == 0, "continuous thrust");
        Verify(alert.Observe(0, 2.1f) == 0 && alert.Observe(900, 2.15f) == 0, "short staging gap");
        Verify(alert.Observe(0, 2.5f) == -1 && alert.Observe(0, 4) == 0, "end caption once");
        Verify(alert.Observe(double.NaN, 4) == 0 && alert.Observe(double.PositiveInfinity, 5) == 0,
            "invalid thrust ignored");
        alert.Observe(9, 5);
        alert.Reset();
        Verify(alert.Observe(0, 6) == 0, "no cutoff caption for vessel switch");

        var clip = new float[FlightSound.Rate * 4];
        var sound = new FlightSound();
        sound.Engine.Set(0, 1.2, 1);
        sound.Render(clip);
        Verify(Power(clip) == 0, "no engine sound at idle");
        sound.Engine.Set(500, 1.2, 1);
        sound.Render(clip);
        double atmosphere = Power(clip);
        Verify(atmosphere > .025 && atmosphere < .13, "balanced exhaust level");
        var repeated = new FlightSound();
        repeated.Engine.Set(500, 1.2, 1);
        var block = new float[256];
        var whole = new float[clip.Length];
        for (int i = 0; i < clip.Length; i += block.Length)
        {
            repeated.Render(block);
            Array.Copy(block, 0, whole, i, block.Length);
        }
        Verify(Equal(clip, whole), "exhaust independent of audio buffer size");
        var low = new FlightSound();
        low.Engine.Set(8, 1.2, 1);
        low.Render(whole);
        Verify(Power(whole) < atmosphere / 2 && Power(whole) > 0, "thrust scales rumble");
        var vacuum = new FlightSound();
        vacuum.Engine.Set(500, 0, 1);
        vacuum.Render(whole);
        Verify(Power(whole) > .002 && Power(whole) < atmosphere / 2, "muffled vibration in vacuum");
        sound.Engine.Set(0, 0, 1);
        sound.Render(clip);
        Verify(Power(clip) > 0 && clip[clip.Length - 1] == 0, "tail fades out at cutoff");
        sound.Render(clip);
        Verify(Power(clip) == 0, "idle silence after cutoff");
        sound.Engine.Set(500, 1.2, 0);
        sound.Render(clip);
        Verify(Power(clip) == 0, "mute while firing");
        sound.Engine.Set(double.PositiveInfinity, double.NaN, 1);
        sound.Render(clip);
        Verify(Power(clip) == 0, "bad telemetry produces no engine sound");
    }

    private static void Assembly()
    {
        var feedback = new AssemblySound();
        Verify(feedback.Accept(AssemblyCue.Stack, 0), "first stack click");
        Verify(!feedback.Accept(AssemblyCue.Stack, .01f), "suppress symmetry copy");
        Verify(feedback.Accept(AssemblyCue.Surface, .01f), "new connection type");
        Verify(feedback.Accept(AssemblyCue.Surface, .2f), "successive placement");
        Verify(feedback.Accept(AssemblyCue.Surface, 0), "clock reset");
        var clips = new float[AssemblySound.Labels.Length][];
        foreach (AssemblyCue action in Enum.GetValues(typeof(AssemblyCue)))
        {
            float[] clip = AssemblySound.Make(action);
            Verify(clip.Length == FlightSound.Rate / 5 && clip[0] == 0 && clip[clip.Length-1] == 0, "silence at edges");
            Verify(Power(clip) > .015 && Power(clip) < .12, "construction level " + action);
            for (int i = 0; i < (int)action; ++i)
                Verify(!Equal(clip, clips[i]), "distinct connection sound " + action);
            clips[(int)action] = clip;
        }
    }

    private static void Main()
    {
        DeviceTests();
        CameraTests();
        TrailTests();
        Assembly();
        Engines();
        PlanetLight();
        Countdown();
        Flight();
        Score();
        Console.WriteLine("Ambience passed " + checks + " checks.");
    }
}
