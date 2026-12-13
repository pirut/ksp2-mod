using System;
using System.IO;
using Farbound;

internal static class Program
{
    private const double Gravity = 9.80665;
    private const double MuKerbin = 3.5316e12;
    private const double Radius = 800000;
    private const double Exhaust = 245000 * Gravity;
    private static readonly DriveProfile Drive = new DriveProfile(35.5, 16, 180, 180 / Exhaust);
    private static readonly DriveVector Ahead = new DriveVector(0, 1, 0);
    private static readonly RailState Circular = new RailState(new DriveVector(Radius, 0, 0),
        Ahead * Math.Sqrt(MuKerbin / Radius));
    private static readonly RailState Distant = new RailState(new DriveVector(1e12, 0, 0), Ahead * 100000);
    private static int count;

    private static void Check(bool value, string name)
    {
        if (!value) throw new InvalidOperationException(name);
        count++;
    }

    private static void Near(double actual, double expected, double tolerance, string name)
    {
        Check(Math.Abs(actual - expected) <= tolerance, name + " got " + actual + ", expected " + expected);
    }

    private static DriveStep Fire(RailState ship, DriveProfile drive, double gravity, DriveHeading heading,
                                  double elapsed, double request, DriveVector axis = default(DriveVector))
    {
        DriveStep result;
        string issue = DriveMath.Advance(ship, drive, gravity, 700000, double.PositiveInfinity,
            heading, axis, elapsed, request, out result);
        if (issue != null) throw new InvalidOperationException(issue);
        return result;
    }

    private static void Performance()
    {
        Check(Drive.Ready, "Tern online");
        Near(Drive.Budget, Exhaust * Math.Log(35.5 / 19.5), 1e-8, "rocket equation");
        foreach (double change in new[] { 1e-6, 0.1, 1, 1000, 500000, Drive.Budget })
            Near(Drive.DeltaV(Drive.FuelFor(change)), change, Math.Max(change * 1e-10, 1e-14), "inverse");
        Check(!new DriveProfile(4, 4, 1, 1).Ready, "no dry mass");
        Check(!new DriveProfile(4, 0, 1, 1).Ready, "empty");
        Check(!new DriveProfile(4, 1, 0, 1).Ready, "engine off");
        Check(!new DriveProfile(4, 1, 1, double.NaN).Ready, "invalid flow");

        DriveProfile mixed = new DriveProfile(40, 16, 220, 180 / Exhaust + 40 / (55000 * Gravity));
        Check(mixed.Exhaust > 55000 * Gravity && mixed.Exhaust < Exhaust, "flow-weighted exhaust");
        Near(Drive.BrakingDistance(0.1), 0.01 * Drive.Mass / (2 * Drive.Force), 1e-10, "low-speed stop");

        // A cutoff in the middle of a long warp tick must carry through the coast segment.
        DriveStep cut = Fire(Distant, Drive, 1, DriveHeading.Inertial, 2000, 500, Ahead);
        Near(cut.Fuel, Drive.FuelFor(500), 1e-13, "cutoff propellant");
        Near(cut.DeltaV, 500, 1e-8, "cutoff delta-v");
        Near(cut.State.Velocity.Y, 100500, 1e-6, "cutoff velocity");
        Near(cut.State.Position.Y, 100500 * 2000 - Drive.BrakingDistance(500), 0.01, "cutoff coast");

        DriveProfile empty = new DriveProfile(35.5, 0.001, 180, 180 / Exhaust);
        DriveStep burnOut = Fire(Distant, empty, 1, DriveHeading.Prograde, 500, 10000);
        Near(burnOut.Fuel, empty.Fuel, 1e-15, "finite fuel");
        Near(burnOut.State.Velocity.Y, 100000 + empty.Budget, 1e-6, "fuel-limited velocity");
    }

    private static void WarpedOrbit()
    {
        // A negligible impulse followed by a full circular coast checks gravity and phase.
        double period = 2 * Math.PI * Radius / Circular.Velocity.Magnitude;
        DriveStep first = Fire(Circular, Drive, MuKerbin, DriveHeading.Prograde, period / 2, 1e-6);
        DriveStep second = Fire(first.State, Drive, MuKerbin, DriveHeading.Prograde, period / 2, 1e-6);
        Near((second.State.Position - Circular.Position).Magnitude, 0, 0.15, "one orbit drift");
        Near((second.State.Velocity - Circular.Velocity).Magnitude, 0, 0.001, "one orbit velocity");

        foreach (DriveHeading heading in Enum.GetValues(typeof(DriveHeading)))
        {
            DriveStep one = Fire(Circular, Drive, MuKerbin, heading, 30, 3000, Ahead);
            DriveStep a = Fire(Circular, Drive, MuKerbin, heading, 13, 3000, Ahead);
            DriveProfile lighter = new DriveProfile(Drive.Mass - a.Fuel, Drive.Fuel - a.Fuel, 180, Drive.Flow);
            DriveStep b = Fire(a.State, lighter, MuKerbin, heading, 17, 3000 - a.DeltaV, Ahead);
            Near((one.State.Position - b.State.Position).Magnitude, 0, 0.02, heading + " tick partition");
            Near(one.DeltaV, a.DeltaV + b.DeltaV, 1e-7, heading + " mass changes");
            Near(one.Fuel, a.Fuel + b.Fuel, 1e-12, heading + " fuel");
        }
    }

    private static void Boundaries()
    {
        DriveStep bad;
        foreach (double invalid in new[] { -1, 0, double.PositiveInfinity, double.NaN, 6000 })
        {
            Check(DriveMath.Advance(Circular, Drive, MuKerbin, 700000, 8e7, DriveHeading.Prograde,
                Ahead, invalid, 1000, out bad) != null && bad.Fuel == 0, "bad warp step");
        }
        Check(DriveMath.Advance(Circular, Drive, MuKerbin, 700000, 8e7, DriveHeading.Retrograde,
            Ahead, 1000, 100000, out bad) != null && bad.Fuel == 0, "avoid reversal");
        Check(DriveMath.Advance(Circular, Drive, MuKerbin, 700000, 8e7, DriveHeading.Inertial,
            default(DriveVector), 5, 10, out bad) != null && bad.Fuel == 0, "no direction");
        RailState diving = new RailState(new DriveVector(701000, 0, 0), new DriveVector(-1000, 100, 0));
        Check(DriveMath.Advance(diving, Drive, MuKerbin, 700000, 8e7, DriveHeading.Prograde,
            Ahead, 3, 100, out bad) != null && bad.Fuel == 0, "atmosphere");
        RailState outbound = new RailState(new DriveVector(79999000, 0, 0), new DriveVector(1000, 100, 0));
        Check(DriveMath.Advance(outbound, Drive, MuKerbin, 700000, 8e7, DriveHeading.Prograde,
            Ahead, 3, 100, out bad) != null && bad.Fuel == 0, "sphere crossing");
    }

    private static void Navigation()
    {
        Intercept plan;
        foreach (double range in new[] { 18.4e12, 42.6e12 })
        {
            double rate = Math.Sqrt(1.1723328e18 / (range * range * range));
            Func<double, RailState> star = t => new RailState(
                new DriveVector(range * Math.Cos(rate * t), range * Math.Sin(rate * t), 0),
                new DriveVector(-range * rate * Math.Sin(rate * t), range * rate * Math.Cos(rate * t), 0));
            RailState ship = new RailState(new DriveVector(1.36e10, 0, 0), Ahead * 9300);
            Check(DriveMath.TryLead(ship, star, Drive, 500000, out plan), "solve crossing");
            double depart = plan.Correction.Magnitude;
            Check(depart + plan.ArrivalSpeed < Drive.Budget, "reserve");
            Check(plan.BrakeRange > 0 && plan.BrakeRange < range * 0.01, "braking margin");
            DriveVector arrival = ship.Position + (ship.Velocity + plan.Correction) * plan.FlightTime
                                  - plan.Correction.Unit * Drive.BrakingDistance(depart);
            Near((arrival - star(plan.FlightTime).Position).Magnitude, 0, 10, "finite thrust lead");

            double mass = Drive.Mass, fuel = Drive.Fuel, remaining = depart;
            RailState flight = ship;
            double elapsed = 0;
            for (int i = 0; i < 200 && remaining > 0.0001; i++)
            {
                DriveProfile running = new DriveProfile(mass, fuel, Drive.Force, Drive.Flow);
                DriveStep step = Fire(flight, running, 1.1723328e18, DriveHeading.Inertial,
                    2000, remaining, plan.Correction);
                remaining -= step.DeltaV;
                mass -= step.Fuel;
                fuel -= step.Fuel;
                elapsed += 2000;
                flight = step.State;
            }
            Check(remaining < 0.0001, "complete long burn");
            Near(Drive.Fuel - fuel, Drive.FuelFor(depart), 1e-9, "long burn propellant");
            Check(elapsed - Drive.BurnTime(depart) < 2000, "long burn duration");
            Check((flight.Velocity - ship.Velocity).Magnitude > 490000, "long burn speed");
        }
        Check(!DriveMath.TryLead(Distant, t => Distant, Drive, 500000, out plan), "already arrived");
        Check(!DriveMath.TryLead(Circular, t => Distant, Drive, 0, out plan), "zero cruise");
    }

    public static void Main()
    {
        string config = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Drives.cfg"));
        foreach (string key in new[] { "@name = FBTern", "@name = FBKite", "name = FarboundPellets",
                                      "density = 0.001", "key = 0 245000", "key = 0 55000",
                                      "@maxThrust = 180", "@maxThrust = 40", "maxAmount = 16000" })
            Check(config.Contains(key), "part configuration " + key);
        Performance();
        WarpedOrbit();
        Boundaries();
        Navigation();
        Console.WriteLine("Propulsion: " + count + " checks passed.");
    }
}
