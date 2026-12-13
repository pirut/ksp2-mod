using System;
using Farbound;

internal static partial class Program
{
    private static void FlightExercises()
    {
        var sim = new Approach(false);
        sim.Step(double.NaN);
        sim.Step(-2);
        sim.Pulse(1, 1, 1);
        Check(sim.Elapsed == 0 && sim.Pulses == 0 && sim.Range == 12, "Ignore invalid trainer inputs");
        sim.Step(60);
        Check(sim.Result == ApproachResult.Miss && sim.Elapsed == 30, "Miss stops at port crossing");
        sim.Pulse(-1, 0, 0);
        sim.Step(5);
        Check(sim.Pulses == 0 && sim.Elapsed == 30, "No post-flight inputs");
        sim = new Approach(false);
        sim.Pulse(0, 1, 0);
        sim.Step(10);
        sim.Pulse(0, -1, 0);
        sim.Step(40);
        Check(sim.Result == ApproachResult.Impact, "Hard contact");
        sim = new Approach(false);
        sim.Pulse(-1, 0, 0);
        sim.Step(30);
        sim.Pulse(0, 1, 0);
        sim.Step(20);
        Check(sim.Result == ApproachResult.Drift, "Offset correct but side speed remains");
        sim = new Approach(false);
        sim.Pulse(-1, 0, 0);
        sim.Pulse(0, 1, 0);
        sim.Step(10);
        sim.Pulse(0, -1, 0);
        sim.Step(40);
        Check(sim.Result == ApproachResult.Angle && sim.Feedback().Contains("tilted"), "Nose alignment required");
        foreach (bool drifting in new[] { false, true })
        {
            sim = new Approach(drifting);
            for (int i = 0; i < (drifting ? 4 : 1); i++) sim.Pulse(-1, 0, 0);
            if (drifting)
            {
                sim.Pulse(0, 0, 1);
                sim.Pulse(0, 0, 1);
                sim.Step(8);
                sim.Pulse(0, 1, 0);
                sim.Pulse(0, 1, 0);
            }
            else
            {
                sim.Pulse(0, 0, -1);
                sim.Pulse(0, 1, 0);
                sim.Step(10);
                sim.Pulse(0, -1, 0);
            }
            for (int i = 0; i < 8; i++) sim.Step(5);
            Check(sim.Result == ApproachResult.Captured && Math.Abs(sim.Elapsed - 40) < 1e-6 &&
                sim.Feedback().Contains("capture"), "Both docking approaches solvable with on-screen controls");
        }
        sim = new Approach(false);
        for (int i = 0; i < 6; i++) sim.Pulse(-1, 0, 0);
        sim.Step(60);
        Check(sim.Result == ApproachResult.Retreat && sim.Elapsed == 40, "Excess braking retreats");
        var level = new WingTrim(90, 2, 0, 0.27);
        var bank = new WingTrim(90, 2, 45, 0.27);
        var turn = new WingTrim(90, 3.5, 45, 0.33);
        Check(level.Balanced && !bank.Balanced && turn.Balanced && bank.Feedback().Contains("Sinking"), "Bank needs more lift");
        Check(Math.Abs(new WingTrim(45, 2, 0, 0.27).Lift * 4 - level.Lift) < 1e-6, "Lift proportional to speed squared");
        var stall = new WingTrim(51, 20, 0, 0.45);
        Check(stall.Stalled && !stall.Balanced && stall.Lift < new WingTrim(51, 14, 0, 0.45).Lift, "Stall reduces lift");
        Check(!new WingTrim(90, 2, 0, 0.7).Balanced && new WingTrim(90, 2, 0, 0.05).Feedback().Contains("Slowing"),
            "Throttle must balance drag");
        Check(Math.Abs(new OrbitExercise(OrbitExercise.Circular).Other - OrbitExercise.Start) < 1e-6,
            "Circularization raises opposite side to same height");
        double last = 0;
        foreach (int speed in new[] { 2050, 2110, 2250, 2350 })
        {
            var path = new OrbitExercise(speed);
            double x, y;
            path.Position(0, out x, out y);
            Check(Math.Abs(x - OrbitExercise.Start) < 1e-6 && y == 0, "Burn point fixed");
            path.Position(Math.PI, out x, out y);
            Check(Math.Abs(-x - path.Other) < 1e-6 && Math.Abs(y) < 1e-6 && path.Other > last, "Far side rises with speed");
            last = path.Other;
        }
        Check(new OrbitExercise(2050).Other < OrbitExercise.Radius && last > 770000, "Orbit lesson spans collision and clear atmosphere");
    }
}
