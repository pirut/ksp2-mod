using System;
using Farbound;

internal static class Program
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
        full.Render(a);
        Verify(Power(a) < 0.1, "non-finite input bounded");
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
        Assembly();
        Countdown();
        Flight();
        Score();
        Console.WriteLine("Ambience passed " + checks + " checks.");
    }
}
