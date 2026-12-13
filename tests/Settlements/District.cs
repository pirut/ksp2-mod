using System;
using Farbound;

internal static partial class Program
{
    static void Circuit()
    {
        var n = Sample();
        var s = n.Sites[0];
        s.Yield = 0;
        s.Mode = Industry.Stockpile;
        s.Stocks[2] = 35;
        Check(MiningLoop.Begin(0, 0, 0) == null && MiningLoop.Begin(10, 0, 100) == null, "No preload");
        var run = s.Mining = MiningLoop.Begin(3, 1, 0);
        Check(!run.Mark(2, 120, 0, 0, 2600, 0) && !run.Mark(3, 120, 0, 0, 2000, 0), "Wrong rig or too close");
        Check(run.Mark(3, 120, 0, 0, 2700, 2), "Mark seam");
        Check(!run.FinishMining(3, 500, 80, 300, true) && !run.FinishMining(3, 600, 0, 100, true)
            && !run.FinishMining(3, 27000, 0, 102, false), "Prove extraction at seam");
        Check(run.FinishMining(3,27000,0,102,true), "Mined at least a tonne");
        Check(run.Deliver(3,32000,1,s,q => 30) && run.Stage == RunStage.Returning, "Partial discharge");
        var node = new ConfigNode();
        SettlementSave.Save(node,n);
        n = SettlementSave.Load(node);
        s = n.Sites[0];
        s.Online = true;
        run = s.Mining;
        Check(run.Deliver(3,400000,18,s,q => { Near(70,q); return q; }) && run.Stage == RunStage.Service,
            "Unload balance after reload");
        Check(run.Interval == 19 && run.Due == 37 && s.Stock(Freight.Ore) == 100, "Round trip duration");
        Check(!run.Deliver(3,400001,18,s,q=>q), "No double delivery");
        Check(n.Advance(SettlementNetwork.Day * 4000, 32) && run.Trips == 7, "No missed runs under warp");
        Near(800, s.Stock(Freight.Ore));
        Near(0, s.Stock(Freight.Propellant));
        s.Stocks[2] = 10;
        run.Enabled = false;
        n.Advance(SettlementNetwork.Day * 5000, 1);
        Near(800, s.Stock(Freight.Ore));
        run.Enabled = true;
        s.Stocks[1] = 1120;
        n.Advance(SettlementNetwork.Day * 5020, 1);
        Near(10, s.Stock(Freight.Propellant));
        var end = new ConfigNode();
        SettlementSave.Save(end,n);
        Check(SettlementSave.Load(end).Sites[0].Mining.Trips == 7, "Service persists");
    }

    static void District()
    {
        int center = SitePlan.Center, w = SitePlan.Width;
        var n = Sample();
        var s = n.Sites[0];
        var empty = s.Plan;
        var dock = empty.Paint(center + 1, Block.Port);
        Check(empty.Paint(center, Block.Empty) == empty && empty.Paint(-1, Block.Array) == empty, "No HQ removal");
        Check(dock.Heading == 90 && dock.Quote(empty) == 30 && dock.Balance == 0, "East pad");
        Check(s.Install(dock.Paint(center - 1, Block.Quarters), true) != null && s.Plan == empty, "Insufficient power");
        Check(s.Install(dock.Paint(center - 2, Block.Array), true) != null, "Stranded panels");
        Check(s.Install(dock.Paint(center - w - 1, Block.Array), true) != null, "No diagonal");
        Check(s.Install(dock, false) == null && s.HasYard, "Pad enables yard");
        Near(10, s.Stock(Freight.Kits));
        var report = new FarboundExtensions.SiteInfo(s);
        var shifted = empty.Paint(center - w, Block.Port);
        Check(s.Install(shifted, false) == null && shifted.Heading == 0, "Move installed pad free");
        Near(10, s.Stock(Freight.Kits));
        Check(s.Install(empty, false) == null && !s.HasYard, "Salvage");
        Near(25, s.Stock(Freight.Kits));
        Check(report.Kits == 10 && report.Shipyard && report.DistrictPower == 0 && report.Name == "Mine",
            "Overlay snapshot is independent of later changes");
        var combo = empty.Paint(center + 1, Block.Turbine).Paint(center + 2, Block.Nursery).Paint(center - 1, Block.Garden);
        Check(s.Install(combo, false) != null, "Turbine in vacuum");
        Check(s.Install(combo, true) == null && s.Garden == 6, "Wind power and food");
        n.RecordFirst("research-1");
        n.RecordFirst("research-1");
        Check(s.Recruits == 2 && n.Sites[1].Recruits == 1, "Nursery from unique milestones");
        var expanded = combo.Paint(center - w, Block.Quarters).Paint(center - 2, Block.Silo);
        Check(s.Install(expanded, true) != null && s.Plan == combo, "No partial build");
        Near(1, s.Stock(Freight.Kits));
        s.Stocks[0] = 120;
        Check(s.Install(expanded, true) == null && s.Beds == 8, "Quarters and depot");
        s.Stocks[0] = 201;
        Check(s.Install(combo, true) != null, "No storage loss on removal");
        var mine = expanded.Paint(center + w, Block.Thermal).Paint(center + w + 1, Block.Bore)
            .Paint(center + w + 2, Block.Refinery).Paint(center + w + 3, Block.Scanner);
        Check(s.Install(mine, true) == null, "Develop mining");
        Near(75, s.MiningRate(2));
        Near(48, s.ProcessingRate(2));
        var station = n.Sites[1];
        station.Stocks[0] = 120;
        Check(station.Install(mine, true) != null && station.Install(dock, false) == null, "Orbital restrictions");
        var cfg = new ConfigNode();
        SettlementSave.Save(cfg, n);
        var copy = SettlementSave.Load(cfg);
        Check(copy.Sites[0].Plan.Encode() == mine.Encode() && copy.Sites[1].Plan.Port == center + 1, "Plan persistence");
        Check(!SitePlan.Decode("0", false).HasModules && !SitePlan.Decode(new string('B', SitePlan.Size), true).HasModules &&
            !SitePlan.Decode(empty.Paint(0, Block.Link).Encode(), false).HasModules, "Invalid layout isolated");
        var wrapped = empty;
        for (int i = center; i <= center + w / 2 + 1; i++) wrapped = wrapped.Paint(i, Block.Link);
        Check(wrapped.Problem(false, false) != null, "No row wrap");
        var old = new ConfigNode();
        old.AddValue("format", 2);
        var node = old.AddNode("SITE");
        node.AddValue("body", "Duna");
        node.AddValue("core", 42);
        node.AddValue("Kits", 460);
        node.AddValue("Habitat", 2);
        var migrated = SettlementSave.Load(old).Find(42);
        Check(!migrated.Plan.HasModules && migrated.Beds == 12 && migrated.Stock(Freight.Kits) == 460, "v2 import");
    }

    static void FastForward()
    {
        var rand = new Random(861);
        for (int seed = 0; seed < 100; ++seed)
        {
            var a = Sample();
            a.Sites[0].Yield = rand.Next(100);
            a.Sites[0].Mode = (Industry)rand.Next(4);
            a.Sites[0].Stocks[2] = rand.Next(1200);
            a.Sites[0].Residents = rand.Next(2,5);
            a.Sites[0].Recruits = 3;
            for (int k = 0; k < 3; k++)
                a.Routes.Add(new FreightRoute { Kind = (Freight)k, Source = a.Sites[0], Destination = a.Sites[1],
                    Due = rand.Next(1001), TransitDays = rand.Next(1,400), Enabled = rand.Next(4) != 0, InTransit = rand.Next(2) == 0 });
            var cfg = new ConfigNode();
            SettlementSave.Save(cfg, a);
            var b = SettlementSave.Load(cfg);
            foreach (var site in b.Sites) site.Online = true;
            int days = rand.Next(1200, 5000);
            for (int day = 1; day <= days; day++)
            {
                foreach (var site in a.Sites) site.WorkDay();
                foreach (var route in a.Routes) route.RunDay(day);
            }
            while (!b.Advance(days * SettlementNetwork.Day + .1, 23)) { }
            Check(b.Days == days && b.LastUT == days * SettlementNetwork.Day, "Correct clock");
            for (int i = 0; i < 2; ++i)
            {
                var x = a.Sites[i]; var y = b.Sites[i];
                Check(x.Residents == y.Residents && x.Recruits == y.Recruits && x.Meals == y.Meals, "Steady population");
                Check(x.Stocks[0] == y.Stocks[0] && x.Stocks[1] == y.Stocks[1] && x.Stocks[2] == y.Stocks[2], "Exact cargo");
            }
            for (int i = 0; i < 3; ++i)
            {
                var x = a.Routes[i]; var y = b.Routes[i];
                Check(x.Due == y.Due && x.InTransit == y.InTransit && x.Delivered == y.Delivered, "Route missed a departure");
            }
        }
        var workload = new SettlementNetwork { LastUT = 0 };
        for (uint id = 1; id <= 2000; id++)
            workload.Sites.Add(new Settlement { Core = id, Online = true, Orbital = true });
        Check(workload.Advance(SettlementNetwork.Day * 1000000, 1) && workload.Days == 1000000,
            "A million days for 2000 idle stations in a single shift");
    }
}
