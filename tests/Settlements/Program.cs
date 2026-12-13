using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Farbound;

// Just the repeated-key tree used in the save tests. The shipping serializer itself
// compiles against KSP's ConfigNode. No KSP, Unity or private game DLLs are needed here.
internal sealed class ConfigNode
{
    private readonly List<KeyValuePair<string, string>> values = new List<KeyValuePair<string, string>>();
    private readonly List<KeyValuePair<string, ConfigNode>> children = new List<KeyValuePair<string, ConfigNode>>();
    public void AddValue(string key, object value)
    {
        values.Add(new KeyValuePair<string, string>(key, Convert.ToString(value, CultureInfo.InvariantCulture)));
    }
    public ConfigNode AddNode(string key)
    {
        ConfigNode n = new ConfigNode();
        children.Add(new KeyValuePair<string, ConfigNode>(key, n));
        return n;
    }
    public string[] GetValues(string key) { return values.Where(p => p.Key == key).Select(p => p.Value).ToArray(); }
    public string GetValue(string key) { return GetValues(key).FirstOrDefault(); }
    public ConfigNode[] GetNodes(string key) { return children.Where(p => p.Key == key).Select(p => p.Value).ToArray(); }
}

internal static partial class Program
{
    private static int checks;
    private static void Check(bool ok, string what)
    {
        if (!ok) throw new Exception(what);
        checks++;
    }
    private static void Near(double expected, double actual)
    {
        Check(Math.Abs(expected - actual) < 1e-7, "Expected " + expected + " but saw " + actual);
    }

    private static SettlementNetwork Sample()
    {
        var net = new SettlementNetwork { LastUT = 0 };
        var mine = new Settlement { Core = 5, Body = "Mun", Name = "Mine", Online = true, Yield = 30 };
        var station = new Settlement { Core = 9, Body = "Mun", Orbital = true, Name = "Station", Online = true };
        mine.Stocks[(int)Freight.Kits] = 40;
        net.Sites.Add(mine);
        net.Sites.Add(station);
        return net;
    }

    private static void Economy()
    {
        var net = Sample();
        var a = net.Sites[0];
        var b = net.Sites[1];
        Check(!a.Spend(Freight.Kits, -20) && !a.Spend(Freight.Kits, 400)
            && !a.Spend(Freight.Kits, double.NaN) && !a.Spend(Freight.Kits, double.PositiveInfinity), "Invalid purchase");
        Check(a.Build(Facility.Shipyard) && !a.Build(Facility.Shipyard), "Single yard");
        Near(10, a.Stock(Freight.Kits));
        Check(!b.CanBuild(Facility.Drill), "No orbital mines");
        net.Advance(21600, 1);
        Near(10.96, a.Stock(Freight.Kits));
        Near(9.6, a.Stock(Freight.Propellant));
        Near(6, a.Stock(Freight.Ore));
        Near(0, b.Stock(Freight.Kits));
        a.Mode = Industry.Stockpile;
        net.Advance(43200, 1);
        Near(36, a.Stock(Freight.Ore));
        a.Mode = Industry.Construction;
        net.Advance(64800, 1);
        Near(12.88, a.Stock(Freight.Kits));
        Near(9.6, a.Stock(Freight.Propellant));
        a.Mode = Industry.Propellant;
        net.Advance(86400, 1);
        Near(28.8, a.Stock(Freight.Propellant));
        a.Online = false;
        net.Advance(108000, 1);
        Near(28.8, a.Stock(Freight.Propellant));
        Check(!a.Build(Facility.Habitat), "Offline industry");
        a.Online = true;
        a.Mode = Industry.Balanced;
        net.Advance(21600 * 500.0, 500);
        foreach (Freight kind in Enum.GetValues(typeof(Freight))) Near(a.Capacity(kind), a.Stock(kind));
        Check(a.Build(Facility.Depot), "Expand storage");
        Near(240, a.Capacity(Freight.Kits));
    }

    private static void Residents()
    {
        var n = Sample();
        var s = n.Sites[0];
        n.RecordFirst("land-Mun");
        n.RecordFirst("land-Mun");
        Check(s.Recruits == 1, "Milestone replay");
        n.Advance(21600 * 25, 25);
        Check(s.Residents == 3 && s.Workers == 2, "Low rations");
        Check(s.Build(Facility.Greenhouse), "Grow more meals");
        n.RecordFirst("land-Duna");
        n.RecordFirst("land-Ike");
        n.Advance(21600 * 28, 3);
        Check(s.Residents == 4 && s.Workers == 4 && s.Recruits == 1, "Beds gate growth");
        Check(s.Build(Facility.Habitat), "Housing");
        n.Advance(21600 * 29, 1);
        Check(s.Residents == 5 && s.Recruits == 0, "Fifth resident");
    }

    private static void Cargo()
    {
        var n = Sample();
        var a = n.Sites[0];
        var b = n.Sites[1];
        a.Mode = b.Mode = Industry.Stockpile;
        Check(!n.LoadTrial(1, a, Freight.Ore, 0), "No free ore");
        Check(n.LoadTrial(1, a, Freight.Kits, 0), "Test flight");
        Check(!n.LoadTrial(1, a, Freight.Kits, 0), "No duplicate pod");
        Near(30, a.Stock(Freight.Kits));
        Check(!n.UnloadTrial(1, b, 0) && n.UnloadTrial(1, a, 100), "Cancel at origin");
        Near(40, a.Stock(Freight.Kits));
        Check(n.Routes.Count == 0, "No same-site route");
        Check(n.LoadTrial(1, a, Freight.Kits, 100), "Second trial");
        n.Advance(41200, 5);
        Check(n.UnloadTrial(1, b, 41200), "Deliver");
        Check(!n.UnloadTrial(1, b, 41200), "No replay");
        var r = n.Routes.Single();
        Near(2, r.TransitDays);
        Near(10, b.Stock(Freight.Kits));
        n.Advance(43200, 1);
        Check(!r.InTransit && r.Hold == "awaiting fuel", "Fuel required");
        a.Stocks[(int)Freight.Propellant] = 100;
        n.Advance(64800, 1);
        Check(r.InTransit && r.Due == 5, "Outbound");
        Near(20, a.Stock(Freight.Kits));
        Near(90, a.Stock(Freight.Propellant));
        r.Enabled = false;
        b.Stocks[(int)Freight.Kits] = 115;
        n.Advance(108000, 2);
        Check(r.InTransit && r.Hold == "destination full", "Full destination");
        b.Stocks[(int)Freight.Kits] = 10;
        n.Advance(172800, 3);
        Check(!r.InTransit && r.Delivered == 1, "Finish outstanding shipment while paused");
        Near(20, b.Stock(Freight.Kits));
        Near(20, a.Stock(Freight.Kits));
        a.Stocks[(int)Freight.Propellant] = 200;
        Check(n.LoadTrial(1, a, Freight.Propellant, 172800) && n.UnloadTrial(1, b, 172801), "Fuel route");
        n.Advance(194400, 1);
        Near(100, a.Stock(Freight.Propellant)); // 100 cargo, 10 fee. No overdraft.
        Check(!n.Routes.Last().InTransit, "Shared cargo and fee");
    }

    private static void Persistence()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
        var n = Sample();
        var a = n.Sites[0];
        var b = n.Sites[1];
        n.RecordFirst("land-Mun");
        a.Latitude = -31.23456789;
        a.Build(Facility.Habitat);
        n.LoadTrial(25, a, Freight.Kits, 0);
        n.UnloadTrial(25, b, 300);
        n.LoadTrial(26, a, Freight.Kits, 300);
        n.Advance(21600, 1);
        Check(n.Routes[0].InTransit, "Save in transit");
        var root = new ConfigNode();
        SettlementSave.Save(root, n);
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        var loaded = SettlementSave.Load(root);
        Near(a.Latitude, loaded.Find(a.Core).Latitude);
        Near(a.Stock(Freight.Kits), loaded.Find(a.Core).Stock(Freight.Kits));
        Near(n.LastUT, loaded.LastUT);
        Check(loaded.Sites[0].Beds == 8 && loaded.Firsts.SetEquals(n.Firsts), "Population, expansion and firsts");
        Check(loaded.Trials.Single().Source == loaded.Sites[0] && loaded.Manifest(26).Departed == 300, "Manifest");
        Check(loaded.Routes.Single().InTransit && !loaded.Sites[0].Online, "Refresh anchor on reload");
        foreach (var site in loaded.Sites) site.Online = true;
        double now = 21600.0 * 42500 + 5;
        Check(!loaded.Advance(now, 1), "Bounded catch-up");
        while (!loaded.Advance(now, 512)) { }
        n.Advance(now, 50000);
        Check(n.Days == loaded.Days && n.Routes[0].Delivered == loaded.Routes[0].Delivered, "Warp deterministic");
        for (int i = 0; i < 2; i++)
            for (int j = 0; j < 3; j++) Near(n.Sites[i].Stocks[j], loaded.Sites[i].Stocks[j]);
        Check(!loaded.Advance(0, 5) && !loaded.Advance(double.NaN, 5), "Stale and invalid UT");
        Check(loaded.Advance(now, 5) && loaded.Days == n.Days, "Idempotent update");
        var malformed = root.AddNode("SITE");
        malformed.AddValue("core", "19");
        malformed.AddValue("body", "Kerbin");
        malformed.AddValue("Kits", "NaN");
        malformed.AddValue("Ore", "-1");
        malformed.AddValue("residents", "99999");
        malformed.AddValue("name", "bad\nname = } ///");
        root.AddNode("ROUTE").AddValue("origin", 12345);
        var sanitized = SettlementSave.Load(root);
        Near(0, sanitized.Find(19).Stock(Freight.Kits));
        Near(0, sanitized.Find(19).Stock(Freight.Ore));
        Check(sanitized.Find(19).Residents == 16 && sanitized.Find(19).Name == "badname"
            && sanitized.Routes.Count == 1, "Bad input isolated");
    }

    private static void Transfer()
    {
        var site = Sample().Sites[0];
        Near(5, site.Exchange(Freight.Kits, 200, 1, amount => { Near(80, amount); return 5; }));
        Near(45, site.Stock(Freight.Kits));
        Near(0, site.Exchange(Freight.Kits, double.NaN, 1, amount => { throw new Exception(); }));
        site.Stocks[(int)Freight.Propellant] = 7;
        Near(9, site.Exchange(Freight.Propellant, -100, 2, amount => { Near(-14, amount); return -9; }));
        Near(2.5, site.Stock(Freight.Propellant));
        Near(250, site.Exchange(Freight.Propellant, -10000, 100, amount => Math.Abs(amount)));
        Near(0, site.Stock(Freight.Propellant));
        site.Stocks[(int)Freight.Kits] = 210;
        Near(0, site.Exchange(Freight.Kits, 15, 1, amount => { throw new Exception(); }));
        Near(10, site.Exchange(Freight.Kits, -10, 1, amount => amount));
        Near(200, site.Stock(Freight.Kits));
    }

    private static void DetachSections()
    {
        SettlementNetwork n = Sample();
        var a = n.Sites[0];
        a.Bonuses[(int)Facility.Habitat] = 2;
        a.Bonuses[(int)Facility.Depot] = 1;
        a.Bonuses[(int)Facility.Shipyard] = 1;
        Check(a.Beds == 12 && a.HasYard && a.Capacity(Freight.Kits) == 240, "Physical sections");
        a.Residents = 10;
        a.Meals = 80;
        a.Stocks[(int)Freight.Kits] = 195;
        Array.Clear(a.Bonuses, 0, a.Bonuses.Length);
        Check(a.Workers == 4 && !a.HasYard && a.Space(Freight.Kits) == 0, "Lost capacity puts workers and intake on hold");
        a.WorkDay();
        var root = new ConfigNode();
        SettlementSave.Save(root, n);
        var restored = SettlementSave.Load(root).Sites[0];
        Check(restored.Residents == 10 && restored.Meals == 78 && restored.Stock(Freight.Kits) == 195,
            "Detaching rooms and depots preserves earned stock and all residents");
    }

    public static void Main()
    {
        Circuit();
        District();
        FastForward();
        Economy();
        Residents();
        Cargo();
        Persistence();
        DetachSections();
        Transfer();
        Console.WriteLine("Settlements passed {0} checks.", checks);
    }
}
