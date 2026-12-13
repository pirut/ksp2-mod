using System;
using System.IO;
using Farbound;

internal static class Program
{
    private static int count;
    private static void Check(bool success, string name)
    {
        if (!success) throw new InvalidOperationException(name);
        count++;
    }
    private static void Near(double actual, double expected, string name) =>
        Check(Math.Abs(actual - expected) < 1e-7, name + " got " + actual + ", expected " + expected);

    private static void Services()
    {
        var design = new BaseLayout();
        design.Add("FarboundHearth", null);
        design.Add("FBQuarters", null);
        design.Add("FBServiceDrum", "Greenhouse");
        design.Add("FBHarvester", null);
        design.Add("FBServiceDrum", "Foundry");
        design.Add("FBServiceDrum", "Depot");
        design.Add("FBAssembly", null);
        design.Add("FBMooring", null);
        design.Add("FBSpine", null);
        design.Add("FBPier", null);
        design.Add("stock", "Greenhouse");
        design.Dispatch(true);
        Check(design.Sections == 6, "recognize all connected sections");
        Check(design.Hearths == 1 && design.Ports == 1 && design.Frames == 1 && design.Feet == 1, "structure");
        Check(design.Used == 0 && design.Required == 12, "unpowered");
        Check(design.Bonus("Depot") == 1, "passive storage");
        Check(design.Bonus("Habitat") == 0 && design.Bonus("Shipyard") == 0, "power failure");
        Check(design.Bonus("Invalid") == 0, "unknown");
        design.Add("FBGenerator", null);
        design.Dispatch(true);
        Check(design.Used == 5 && design.Available == 6, "surface power");
        Check(design.Bonus("Habitat") == 1 && design.Bonus("Greenhouse") == 1, "life support priority");
        Check(design.Bonus("Drill") == 1 && design.Bonus("Foundry") == 0, "surface mining priority");
        design.Dispatch(false);
        Check(design.Bonus("Drill") == 0 && design.Bonus("Foundry") == 1, "orbital allocation");
        Check(design.Required == 10 && design.Used == 6, "orbital demand");
        design.Add("FBGenerator", null);
        design.Dispatch(true);
        foreach (string role in BaseLayout.Facilities) Check(design.Bonus(role) == 1, "powered " + role);
        Check(design.Used == 12 && design.Available == 12, "full power");
        design.Add("FBAssembly", null);
        design.Add("FBGenerator", null);
        for (int i = 0; i < 6; i++) design.Add("FBQuarters", null);
        design.Dispatch(true);
        Check(design.Bonus("Shipyard") == 1, "one yard");
        Check(design.Bonus("Habitat") == 3, "facility limit");
        Check(design.Used == 14, "duplicates draw no surplus");
    }

    private static void Supports()
    {
        var one = new Foundation();
        Check(!one.Calculate(), "empty");
        one.AddMass(4, 0, 4, 0);
        Check(!one.Calculate(), "no foot");
        one.AddPier(0, 0, 0);
        Check(one.Calculate(), "single plate");
        Near(one.Margin, 0.6, "single footprint");
        Near(one.Height, 4, "mass center");
        Check(one.Reserve(10) < 0 && one.Reserve(5) > 0, "slope sensitivity");
        Near(one.Tilt, Math.Atan(0.15) * 180 / Math.PI, "overturn angle");
        one.AddMass(4, 2, 4, 0);
        Check(one.Calculate() && one.Margin < 0, "cantilever tips");
        Near(one.Margin, -0.4, "offset");
        one.AddPier(2, 0, 0);
        Check(one.Calculate() && one.Margin > 0, "reinforcement");
        Near(one.Margin, 0.6, "narrowest edge");
        one.AddPier(2, 0, 0);
        Check(one.Calculate() && one.Hull.Count == 4, "coincident plates");
        var four = new Foundation();
        four.AddMass(8, 401, 69, -40);
        four.AddMass(0, -10000, 5000, 1);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2) four.AddPier(401 + 2 * x, 65, -40 + 2 * z);
        Check(four.Calculate() && four.Hull.Count == 4, "four plates");
        Near(four.Margin, 2.6, "translation invariant");
        Near(four.Reserve(four.Tilt), 0, "slope limit");
        Check(four.Tilt > one.Tilt, "wider footing");
        four.AddMass(8, 401, 99, -40);
        Check(four.Calculate() && four.Tilt < 10, "tall structure");
    }

    public static void Main()
    {
        string config = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Sections.cfg"));
        foreach (string name in new[] { "FBQuarters", "FBServiceDrum", "FBAssembly", "FBGenerator",
                                        "FBHarvester", "FBMooring", "FBSpine", "FBPier" })
            Check(config.Contains("@name = " + name), "part definition " + name);
        Check(config.Contains("name = FarboundBay"), "service drum module");
        Services();
        Supports();
        Console.WriteLine("Architecture: " + count + " checks passed.");
    }
}
