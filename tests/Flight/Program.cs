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

    private static TankState Tank(uint id, double amount, double capacity, string name = "LiquidFuel",
                                  bool open = true, bool editable = true) =>
        new TankState(id, name, amount, capacity, open, editable, editable);

    private static void Systems()
    {
        TankState[] live = {
            Tank(16, 90, 100), Tank(18, 20, 100, open: false), Tank(19, 30, 150),
            Tank(21, 17, 100, "FarboundPulseCell"), Tank(22, 0, 100, "FarboundPulseCell"),
            Tank(23, 25, 100, editable: false), Tank(24, double.NaN, 100)
        };
        SystemsPlan plan = new SystemsPlan(live, false, true);
        SystemOrder op;
        Check(plan.Preview(0, 1, PumpMode.Fill, out op) != null, "locked receiver");
        Check(plan.Preview(0, 0, PumpMode.Fill, out op) != null, "same tank");
        Check(plan.Preview(0, 3, PumpMode.Fill, out op) != null, "mismatched fuel");
        Check(plan.Preview(0, 5, PumpMode.Fill, out op) != null, "sealed resource");
        Check(plan.Preview(0, 6, PumpMode.Fill, out op) != null, "invalid tank");
        Check(plan.Preview(-1, 2, PumpMode.Fill, out op) != null, "missing tank");
        Check(plan.Queue(new SystemOrder(SystemEdit.Flow, false, 5)) != null, "sealed flow lock");
        Check(plan.Queue(new SystemOrder(SystemEdit.Flow, true, 1)) == null, "plan unlock");
        Check(plan.Preview(0, 1, PumpMode.Fill, out op) == null && op.Units == 80, "limited by space");
        Check(plan.Preview(0, 1, PumpMode.Tenth, out op) == null && op.Units == 9, "tenth transfer");
        Check(plan.Preview(0, 1, PumpMode.Half, out op) == null && op.Units == 45 && plan.Queue(op) == null,
              "transfer with projected unlock");
        Check(plan.Tanks[0].Amount == 45 && plan.Tanks[1].Amount == 65 && !live[1].Open &&
              live[0].Amount == 90 && live[1].Amount == 20, "preview never writes live tanks");
        Check(plan.Preview(2, 0, PumpMode.Balance, out op) != null, "no silent reversal");
        Check(plan.Preview(0, 2, PumpMode.Balance, out op) == null && plan.Queue(op) == null, "balance");
        Near(plan.Tanks[0].Amount / 100, plan.Tanks[2].Amount / 150, 1e-9, "capacity weighted fill");
        Near(plan.Tanks[0].Amount + plan.Tanks[1].Amount + plan.Tanks[2].Amount, 140, 1e-9, "conservation");
        Check(plan.Preview(3, 4, PumpMode.Half, out op) == null && op.Units == 8 && plan.Queue(op) == null,
              "complete cells");
        Check(plan.Queue(new SystemOrder(SystemEdit.Transfer, false, 3, 4, 1.5)) != null,
              "reject partial cell replay");
        Check(plan.Queue(new SystemOrder(SystemEdit.Transfer, false, 0, 1, double.NaN)) != null,
              "reject NaN transfer");
        Check(plan.Queue(new SystemOrder(SystemEdit.Transfer, false, 0, 1, 60)) != null,
              "refuse overdraw and overflow");
        Check(plan.Queue(new SystemOrder(SystemEdit.Flow, false, 0)) == null &&
              plan.Preview(0, 1, PumpMode.Fill, out op) != null, "protect reserve");
        Check(plan.Queue(new SystemOrder(SystemEdit.Lights, true)) == null && plan.Lights, "lights on");
        Check(plan.Queue(new SystemOrder(SystemEdit.Rcs, false)) == null && !plan.Rcs, "rcs off");
        Func<int, int, bool> link = (a, b) => true;
        Check(plan.Validate(live, false, true, link) == null, "revalidate as a batch");
        Check(plan.Validate(live, false, true, (a, b) => b != 4) != null, "late crossfeed loss");
        Check(plan.Validate(live, true, true, link) != null, "external action group change");
        Check(plan.Validate(new TankState[0], false, true, link) != null, "missing tanks");
        TankState[] unrelated = (TankState[])live.Clone();
        unrelated[5].Amount = 12;
        Check(plan.Validate(unrelated, false, true, link) == null && !plan.Changed(5),
              "leave unrelated tanks alone");
        plan.Tanks[5].Amount++;
        Check(plan.Validate(live, false, true, link) != null, "reject unqueued projection write");
        plan.Tanks[5] = live[5];
        plan.Tanks[2].Amount++;
        Check(plan.Validate(live, false, true, link) != null, "reject inconsistent projection");
        plan.Tanks[2].Amount--;
        foreach (TankState changed in new[] {
            Tank(16, 89, 100), Tank(17, 90, 100), Tank(16, 90, 101), Tank(16, 90, 100, "Oxidizer"),
            Tank(16, 90, 100, open: false), Tank(16, 90, 100, editable: false) })
        {
            TankState[] stale = (TankState[])live.Clone();
            stale[0] = changed;
            Check(plan.Validate(stale, false, true, link) != null, "changed tank rejected on resume");
        }
        plan.Reset(true);
        Check(plan.Rcs && plan.Lights && plan.Count == 6 && !plan.Tanks[0].Open, "undo last command");
        plan.Reset(false);
        Check(plan.Count == 0 && !plan.Lights && plan.Rcs && !plan.Changed(0) && !plan.Changed(1),
              "discard returns to captured state");
        for (int i = 0; i < 64; ++i) plan.Queue(new SystemOrder(SystemEdit.Lights, !plan.Lights));
        Check(plan.Count == 64 && plan.Queue(new SystemOrder(SystemEdit.Rcs, false)) != null && plan.Rcs,
              "queue cap without side effects");
    }

    private static void Mixtures()
    {
        MixtureBudget mix = new MixtureBudget();
        string limit;
        Check(mix.Seconds(out limit) == 0 && limit == null, "no engine demand");
        mix.Demand("LiquidFuel", 0.09);
        mix.Demand("Oxidizer", 0.11);
        mix.Supply("LiquidFuel", 0.9);
        mix.Supply("FarboundHydrogen", 500);
        Check(mix.Seconds(out limit) == 0 && limit == "Oxidizer", "missing oxidizer");
        mix.Supply("Oxidizer", 0.55);
        Near(mix.Seconds(out limit), 5, 1e-10, "limiting mixture");
        Check(limit == "Oxidizer", "unrelated fuel cannot substitute");
        mix.Supply("Oxidizer", 0.55);
        mix.Demand("LiquidFuel", 0.21);
        Near(mix.Seconds(out limit), 3, 1e-10, "multiple engines share resources");
        Check(limit == "LiquidFuel", "earliest exhaustion");
        mix.Clear();
        mix.Demand("Hydrogen", double.NaN);
        mix.Demand("Hydrogen", 0.02);
        mix.Supply("Hydrogen", double.PositiveInfinity);
        mix.Supply("Hydrogen", -5);
        mix.Supply("Hydrogen", 0.4);
        Near(mix.Seconds(out limit), 20, 1e-10, "invalid samples ignored");
    }

    public static void Main()
    {
        Landing();
        Nodes();
        Events();
        Systems();
        PauseLifecycle();
        VesselFixture.Run(Check);
        Mixtures();
        Console.WriteLine("Flight: " + count + " checks passed.");
    }

    private static void PauseLifecycle()
    {
        foreach (PauseAction request in new[] { PauseAction.Wait, PauseAction.Apply, PauseAction.Discard })
        {
            Check(SystemsPlan.Resolve(true, false, true, request) == request, "explicit choice honored");
            Check(SystemsPlan.Resolve(false, false, true, request) == PauseAction.Relinquish,
                  "external resume cancels edits");
            Check(SystemsPlan.Resolve(true, true, true, request) == PauseAction.Relinquish,
                  "stock pause ownership preserved");
            Check(SystemsPlan.Resolve(true, false, false, request) == PauseAction.Discard,
                  "escape, invalid scene or changed ship overrides Apply");
        }
    }
}
