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

    private static double AreaSquared(ArcPoint a, ArcPoint b, ArcPoint c)
    {
        double x = b.X - a.X, y = b.Y - a.Y, z = b.Z - a.Z;
        double u = c.X - a.X, v = c.Y - a.Y, w = c.Z - a.Z;
        double i = y * w - z * v, j = z * u - x * w, k = x * v - y * u;
        return i * i + j * j + k * k;
    }

    private static void Centrifuge()
    {
        var build = new BaseLayout();
        build.Add("FarboundHearth", null);
        build.Add("FBGenerator", null);
        build.Add("FBArc", "false");
        build.Dispatch(false, true);
        Check(build.Arcs == 1 && build.Deployed == 0 && !build.Spinning, "stowed at launch");
        Check(build.Bonus("Habitat") == 0 && build.Used == 0, "stowed draws no power");
        var orbit = new BaseLayout();
        orbit.Add("FBArc", "True");
        orbit.Add("FBGenerator", null);
        orbit.Dispatch(false, true);
        Check(!orbit.Spinning, "no Hearth");
        orbit.Add("FarboundHearth", null);
        orbit.Dispatch(true, true);
        Check(!orbit.Spinning && orbit.Bonus("Habitat") == 0, "surface interlock");
        orbit.Dispatch(false, false);
        Check(!orbit.Spinning, "unbound orbit");
        orbit.Dispatch(false, true);
        Check(orbit.Spinning && orbit.Used == 3 && orbit.Required == 3, "bus allocation");
        Check(orbit.Bonus("Habitat") == 2 && orbit.Bonus("Greenhouse") == 1, "resident benefits");
        orbit.Add("FBAssembly", null);
        orbit.Dispatch(false, true);
        Check(orbit.Required == 7 && orbit.Used == 4 && !orbit.Spinning, "fixed loads priority");
        Check(orbit.Bonus("Habitat") == 0 && orbit.Bonus("Greenhouse") == 0, "no phantom power");
        orbit.Add("FBGenerator", null);
        orbit.Add("FBQuarters", null);
        orbit.Add("FBQuarters", null);
        orbit.Dispatch(false, true);
        Check(orbit.Spinning && orbit.Bonus("Habitat") == 3, "restored power with level cap");
        orbit.Add("FBArc", "true");
        orbit.Dispatch(false, true);
        Check(!orbit.Spinning && orbit.Bonus("Habitat") == 2, "docked dual rotor interlock");
        Check(ArcGeometry.Overlaps(5, 0, 0, .2, .2, .2), "spoke clearance");
        Check(ArcGeometry.Overlaps(8.4, .8, 0, .3, .1, .1), "grazing rim");
        Check(!ArcGeometry.Overlaps(6, 2, 1, .2, .5, .4), "axial clearance");
        Check(!ArcGeometry.Overlaps(0, 0, 0, .3, .3, .3), "inside hub");
        Check(!ArcGeometry.Overlaps(8, 0, 8, .4, .4, .4), "outside disk");
        var mesh = ArcGeometry.Build();
        bool envelope = true, nonzero = true;
        int paints = 0;
        foreach (ArcFace face in mesh)
        {
            paints |= 1 << face.Paint;
            nonzero &= AreaSquared(face.A, face.B, face.C) > 1e-12 && AreaSquared(face.A, face.C, face.D) > 1e-12;
            foreach (ArcPoint p in new[] { face.A, face.B, face.C, face.D })
                envelope &= ArcGeometry.Overlaps(p.X, p.Y, p.Z, 0, 0, 0);
        }
        Check(mesh.Count > 1000 && mesh.Count * 4 < 65536, "renderable mesh");
        Check(nonzero, "nondegenerate geometry");
        Check(envelope, "clearance contains all vertices");
        Check(paints == 63, "palette coverage");
    }

    public static void Main()
    {
        string config = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Sections.cfg"));
        foreach (string name in new[] { "FBQuarters", "FBServiceDrum", "FBAssembly", "FBGenerator",
                                        "FBHarvester", "FBMooring", "FBSpine", "FBPier", "FBArc" })
            Check(config.Contains("@name = " + name), "part definition " + name);
        Check(config.Contains("name = FarboundBay"), "service drum module");
        Check(config.Contains("name = FarboundCentrifuge") && config.Contains("deployed = false"), "stowed prefab");
        Check(!BaseLayout.Define("FarboundHearth", "Shipyard"), "Native roles protected");
        Check(!BaseLayout.Define(null, "Generator") && !BaseLayout.Define("pilot", "Other"), "Invalid keys");
        Check(BaseLayout.Define("HabPod", "Habitat") && BaseLayout.Define("Power", "Generator"), "Third party parts");
        var third = new BaseLayout();
        third.Add("HabPod", null);
        third.Dispatch(false, true);
        Check(third.Bonus("Habitat") == 0, "No power");
        third.Add("Power", null);
        third.Dispatch(false, true);
        Check(third.Bonus("Habitat") == 1 && third.Used == 1, "Section power");
        Check(!BaseLayout.Define("HabPod", "Foundry"), "Reject conflicting mappings");
        third.Add("HabPod", null);
        Check(third.Sections == 1, "Duplicate disabled");
        BaseLayout.ClearSections();
        Services();
        Supports();
        Centrifuge();
        Console.WriteLine("Architecture: " + count + " checks passed.");
    }
}
