using System;
using Farbound;

internal static class Program
{
    private static int count;
    private static void Check(bool success, string name)
    {
        if (!success) throw new InvalidOperationException(name);
        count++;
    }
    private static void Near(double actual, double expected, double epsilon, string name) =>
        Check(Math.Abs(actual - expected) < epsilon, name + " got " + actual + ", expected " + expected);

    private static void Landing()
    {
        DescentPlan plan;
        Check(FlightGuidance.Descent(1000, 10, 10, 20, out plan), "descent");
        Check(plan.CanBrake, "engine can brake");
        Near(plan.BrakeHeight, 5, 0.0001, "braking height");
        double v = 10 + plan.IgnitionTime * 10;
        Near(10 * plan.IgnitionTime + 5 * plan.IgnitionTime * plan.IgnitionTime + v * v / 20,
             1000, 1e-6, "height conserved at ignition");
        Near(10 * plan.ImpactTime + 5 * plan.ImpactTime * plan.ImpactTime, 1000, 1e-6, "free fall");
        Check(FlightGuidance.Descent(5, 10, 10, 20, out plan), "boundary");
        Near(plan.IgnitionTime, 0, 1e-6, "immediate ignition");
        Check(FlightGuidance.Descent(4, 10, 10, 20, out plan) && plan.IgnitionTime < 0, "missed window");
        Check(FlightGuidance.Descent(100, 10, 10, 10, out plan) && !plan.CanBrake, "TWR exactly one");
        Check(FlightGuidance.Descent(100, 0, 10, 0, out plan) && !plan.CanBrake, "unpowered apex");
        Check(!FlightGuidance.Descent(-5, 1, 2, 3, out plan), "below ground");
        Check(!FlightGuidance.Descent(100, -1, 2, 3, out plan), "climbing");
        Check(!FlightGuidance.Descent(100, 1, 0, 3, out plan), "invalid gravity");
        Check(!FlightGuidance.Descent(100, 1, 2, double.NaN, out plan), "invalid thrust");
    }

    private static void Nodes()
    {
        DriveProfile drive = new DriveProfile(20, 10, 200, 0.05);
        NodeEstimate estimate;
        Check(FlightGuidance.Node(drive, 400, out estimate), "node");
        Near(estimate.Duration, 400 * (1 - Math.Exp(-0.1)), 1e-8, "duration");
        Near(estimate.StartAcceleration, 10, 1e-8, "acceleration");
        Near(estimate.EndAcceleration, 10 * Math.Exp(0.1), 1e-8, "cutoff acceleration");
        Check(estimate.Lead > estimate.Duration * 0.5 && estimate.Lead < estimate.Duration,
              "fuel burn shifts impulse toward cutoff");
        Check(!FlightGuidance.Node(drive, 0, out estimate), "no maneuver");
        Check(!FlightGuidance.Node(default(DriveProfile), 1, out estimate), "no active engine");
        DriveVector position = new DriveVector(1e8, 0, 0);
        DriveVector velocity = new DriveVector(0, 1000, 0);
        RailState start = new RailState(position, velocity);
        DriveVector[] track = new DriveVector[49];
        Check(FlightGuidance.Preview(start, velocity * 0.40, drive, 1, 10, 2e8, track), "preview");
        Near(track[0].Y, 0, 1e-9, "starts at ship");
        FlightGuidance.Node(drive, 400, out estimate);
        Near(track[48].Y, 1400 * estimate.Duration - 400 * estimate.Lead, 1e-5, "moment of acceleration");
        Check(!FlightGuidance.Preview(start, velocity * 4, drive, 1, 10, 2e8, track), "fuel limited");
        Check(!FlightGuidance.Preview(start, velocity, drive, 1, 10, 1e7, track), "outside SOI");
        Check(!FlightGuidance.Preview(start, velocity, drive, 1, 1e8, 2e8, track), "inside atmosphere");
    }

    private static void Events()
    {
        Func<double, double> r = t => 100 + 50 * Math.Sin(2 * Math.PI * t / 100);
        Near(FlightGuidance.Entry(0, 75, 75, r), 100.0 * 7 / 12, 0.001, "future atmosphere entry");
        Check(double.IsNaN(FlightGuidance.Entry(0, 75, 45, r)), "no entry");
        Check(double.IsNaN(FlightGuidance.Entry(0, -10, 75, r)), "past periapsis");
        Check(double.IsNaN(FlightGuidance.Entry(0, 75, 110, r)), "already in atmosphere");
        Check(FlightGuidance.MayWarp(100, 300, 400, 500, double.NaN), "clear orbit");
        Check(!FlightGuidance.MayWarp(100, 300, 300, 500, double.NaN), "stop at SOI");
        Check(!FlightGuidance.MayWarp(100, 300, 400, 200, double.NaN), "entry before stop");
        Check(!FlightGuidance.MayWarp(100, 300, 400, 500, 275), "burn before stop");
        Check(!FlightGuidance.MayWarp(100, 101, 400, 500, 275), "event too close");
        Check(!FlightGuidance.MayWarp(100, double.NaN, 400, 500, 275), "invalid event");
    }

    public static void Main()
    {
        Landing();
        Nodes();
        Events();
        Console.WriteLine("Flight: " + count + " checks passed.");
    }
}
