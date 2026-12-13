using System;
using System.Collections.Generic;
using Farbound;
using P = Farbound.IndustrialProcess;

internal static class Program
{
    private static int count;
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
        ++count;
    }
    private static void Near(double actual, double expected, string label, double tolerance = 1e-7)
    {
        Check(Math.Abs(actual - expected) <= tolerance, label + " expected " + expected + ", got " + actual);
    }

    private static IndustrialGrid Grid(string frame, int mode, double heat = 0, double clock = 0)
    {
        var grid = new IndustrialGrid();
        grid.Add(new IndustrialUnit(frame, mode, heat, clock));
        return grid;
    }

    private static void Conversion()
    {
        var plant = Grid("FBBloom", 1);
        plant.Get(P.Charge).Add(200, 200);
        plant.Get("Ore").Add(1, 2);
        plant.Get(P.Hydrogen).Add(0, 1000);
        plant.Advance(10);
        Near(plant.Get(P.Hydrogen).Stock, 80, "Hydrogen");
        Near(plant.Get(P.Charge).Stock, 0, "Power consumed");
        Near(plant.Get("Ore").Stock, 0, "Ore consumed");
        Near(plant.Heat, 470, "Net heat");

        plant = Grid("FBBloom", 2);
        plant.Get(P.Charge).Add(1000, 1000);
        plant.Get("Ore").Add(4, 10);
        plant.Get(P.Methane).Add(0, 10);
        plant.Advance(10);
        Near(plant.Get("Ore").Stock, 4, "Both methalox outputs required");
        Near(plant.Get(P.Charge).Stock, 1000, "No wasted charge during a blocked process");
        plant.Get("Oxidizer").Add(0, .56);
        plant.Advance(20);
        Near(plant.Get(P.Methane).Stock, 2, "Paired fill");
        Near(plant.Get("Ore").Stock, 3.6, "Exact feedstock debit");
        Near(plant.Get("Oxidizer").Stock, .56, "Oxidizer capacity");

        plant = Grid("FBBloom", 3);
        plant.Add(new IndustrialUnit("FBBloom", 3, 0, 0));
        plant.Get("Ore").Add(.625, 1);
        plant.Get(P.Kits).Add(0, 100);
        plant.Get(P.Charge).Add(200, 200);
        plant.Advance(10);
        Near(plant.Get(P.Kits).Stock, .05, "Competing inputs spent once");
        Near(plant.Get(P.Charge).Stock, 60, "One charge for limited input");
    }

    private static void Conditions()
    {
        var grid = Grid("FBSieve", 2);
        grid.Get(P.Charge).Add(4000, 4000);
        grid.Get(P.Helium).Add(0, 15);
        grid.Site.Ore = .05;
        grid.Site.Landed = true;
        grid.Advance(10);
        Near(grid.Get(P.Helium).Stock, 0, "Home-world exclusion");
        grid.Site.Away = true;
        grid.Site.Landed = false;
        grid.Advance(20);
        Near(grid.Get(P.Helium).Stock, 0, "No mining in orbit");
        grid.Site.Landed = true;
        grid.Advance(30);
        Near(grid.Get(P.Helium).Stock, .04, "Off-world helium-3");
        grid.Site.Ore = .025;
        grid.Advance(40);
        Near(grid.Get(P.Helium).Stock, .06, "Geology scales yield");
        grid.Site.Pressure = .99;
        Near(grid.Site.Factor(P.Source.Atmosphere), 0, "No trace pressure sweep");
        grid.Site.Pressure = 12.5;
        Near(grid.Site.Factor(P.Source.Atmosphere), .5, "Pressure scaling");
        grid.Site.Shade = grid.Site.Water = true;
        grid.Site.Pressure = 101.325;
        Near(grid.Site.Cooling, 2.05, "Immersion, shade and atmosphere");
    }

    private static void Power()
    {
        var grid = Grid("FBPrism", 1);
        grid.Get(P.Cells).Add(1, 1);
        grid.Get(P.Charge).Add(200, 200);
        grid.Advance(10);
        Near(grid.Get(P.Cells).Stock, 1, "Idle reactor fuel");
        Near(grid.Heat, 0, "Idle reactor heat");
        grid.Add(new IndustrialUnit("FBBloom", 1, 0, 10));
        grid.Get("Ore").Add(50, 50);
        grid.Get(P.Hydrogen).Add(0, 1000);
        grid.Advance(20);
        Near(grid.Get(P.Hydrogen).Stock, 80, "Direct power");
        Near(grid.Get(P.Charge).Stock, 200, "Battery held full");
        Near(grid.Get(P.Cells).Stock, 1 - 200.0 / 52 / 21600, "Reactor follows consumption");

        grid = Grid("FBBloom", 1, 5000);
        grid.Get(P.Charge).Add(1000, 1000);
        grid.Get("Ore").Add(10, 10);
        grid.Get(P.Hydrogen).Add(0, 1000);
        grid.Advance(1);
        Near(grid.Get(P.Hydrogen).Stock, 8.0 * 5 / 52, "Thermal throttle with a full heat loop");
        Near(grid.Heat, grid.Capacity, "No overflow");
        grid.Add(new IndustrialUnit("FBLeaf", 0, 1500, 1));
        double before = grid.Get(P.Hydrogen).Stock;
        grid.Advance(2);
        Near(grid.Get(P.Hydrogen).Stock - before, 8, "Radiator restores throughput");
        Near(grid.Heat, grid.Capacity - 103, "Cooling margin");

        grid = Grid("FBCoda", 2, 5000);
        grid.Add(new IndustrialUnit("FBQuartz", 2, 5000, 0));
        grid.Get(P.Helium).Add(1, 1);
        grid.Get(P.Pellets).Add(1, 1);
        grid.Get(P.Hydrogen).Add(100, 100);
        grid.Get(P.Dense).Add(0, 100);
        grid.Advance(10);
        double work = 100.0 / (225 + 95 * 380.0 / 285);
        Near(grid.Get(P.Dense).Stock, .12 * work, "Generator heat included in thermal budget");
        Near(grid.Get(P.Pellets).Stock, 1 - .001 * work * 95 / 285, "No free power");
        Near(grid.Get(P.Charge).Stock, 0, "Batteryless bus");
    }

    private static void ClocksAndTanks()
    {
        var grid = Grid("FBPrism", 1, 0, -1);
        grid.Get(P.Cells).Add(3, 3);
        grid.Get(P.Charge).Add(0, 10000);
        grid.Advance(200);
        Near(grid.Get(P.Charge).Stock, 0, "No launch backfill");
        grid.Advance(210);
        grid.Advance(210);
        Near(grid.Get(P.Charge).Stock, 520, "No duplicate billing");
        grid.Advance(2);
        Near(grid.Get(P.Charge).Stock, 520, "UT rewind");
        grid.Add(new IndustrialUnit("FBLeaf", 0, 0, 9));
        grid.Advance(10);
        Near(grid.Get(P.Charge).Stock, 572, "Docking uses newest timestamp");
        grid.Advance(1e11);
        Near(grid.Get(P.Charge).Stock, 10000, "Long warp capacity cap");

        var bin = new IndustrialGrid.Store();
        bin.Add(0, 100);
        bin.Add(100, 200);
        bin.Stock += 50;
        Near(bin.Distribute(0, 100), 25, "Equal space fill");
        Near(bin.Distribute(100, 200), 125, "Proportional fill");
        bin.Stock = 75;
        Near(bin.Distribute(0, 100), 0, "Empty feed untouched");
        Near(bin.Distribute(100, 200), 75, "Remaining stock debited");
    }

    private static void Audit()
    {
        var densities = new Dictionary<string, double> {
            ["Ore"] = .01, ["Oxidizer"] = .005, ["MonoPropellant"] = .004, ["XenonGas"] = .0001,
            [P.Methane] = .00042, [P.Hydrogen] = .000071, [P.Helium] = .001, [P.Dense] = .001,
            [P.Pellets] = .001, [P.Kits] = .1, [P.Cells] = .005, [P.Pulse] = .002 };
        foreach (P[] options in P.Catalog.Values)
            foreach (P recipe in options)
            {
                double delta = 0;
                foreach (var rate in recipe.Rates) delta += densities[rate.Key] * rate.Value;
                Check(recipe.Site != P.Source.Any || delta <= 0, "Mass created by " + recipe.Name);
            }
        var rng = new Random(904);
        for (int run = 0; run < 300; run++)
        {
            var grid = Grid("FBPrism", 1, rng.NextDouble() * 5000);
            grid.Add(new IndustrialUnit("FBBloom", rng.Next(1, 5), rng.NextDouble() * 5000, 0));
            grid.Add(new IndustrialUnit("FBCoda", rng.Next(1, 3), rng.NextDouble() * 5000, 0));
            grid.Add(new IndustrialUnit("FBQuartz", rng.Next(1, 4), rng.NextDouble() * 5000, 0));
            foreach (string name in densities.Keys) grid.Get(name).Add(rng.NextDouble() * 50, 50);
            grid.Get(P.Charge).Add(rng.NextDouble() * 100, 100);
            grid.Advance(rng.NextDouble() * 3000);
            double massDelta = 0;
            foreach (var entry in grid.Bins)
            {
                var bin = entry.Value;
                Check(bin.Stock >= 0 && bin.Space >= 0, "Negative stock or space");
                Near(bin.Stock + bin.Space, bin.Initial + bin.InitialFree, "Changed tank size");
                if (entry.Key != P.Charge) massDelta += densities[entry.Key] * (bin.Stock - bin.Initial);
            }
            Check(massDelta < 1e-8, "Net matter created");
            Check(grid.Heat >= 0 && grid.Heat <= grid.Capacity, "Unbounded heat");
        }
    }

    public static void Main()
    {
        Conversion();
        Conditions();
        Power();
        ClocksAndTanks();
        var hold = new IndustrialGrid.Store();
        var reserve = hold.Link(25, 100, -10);
        var first = hold.Link(50, 100, 10);
        var other = hold.Link(100, 200, 10);
        hold.Stock = 100;
        hold.Allocate();
        Near(reserve.Distribute(25,100),25,"Reserve preserved");
        Near(first.Distribute(50,100),25,"Highest priority drawn");
        Near(other.Distribute(100,200),50,"Shared draw");
        hold.Stock = 5;
        hold.Allocate();
        Near(reserve.Distribute(25,100),5,"Reserve last");
        hold.Stock = 235;
        hold.Allocate();
        Near(reserve.Distribute(25,100),85,"Reserve filled first");
        Near(first.Distribute(50,100),50,"No net loss on fill");
        hold.Stock = 400;
        hold.Allocate();
        Near(reserve.Distribute(25,100)+first.Distribute(50,100)+other.Distribute(100,200),400,"All full");
        Audit();
        Console.WriteLine("Industry passed. {0} checks including 300 mixed-grid runs.", count);
    }
}
