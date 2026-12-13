using System;
using System.Linq;
using Farbound;

internal static partial class Program
{
    private static void Operations(Expedition log)
    {
        var plane = new FlightReading { Region = Region.Home, Body = "Kerbin", Height = 250, GroundSpeed = 60,
            Atmosphere = 70000, Altitude = 280, VerticalSpeed = 2, Periapsis = -500000 };
        log.PinMission("wings");
        log.Observe(plane);
        Check(!log.Has("wings") && log.PinText(plane).Contains("60"), "Real wing required with speed on pin");
        plane.Winged = true;
        plane.VerticalSpeed = 2.01;
        log.Observe(plane);
        Check(!log.Has("wings"), "Aircraft vertical limit");
        plane.VerticalSpeed = -2;
        plane.Height = 200;
        log.Observe(plane);
        Check(!log.Has("wings"), "Aircraft clears terrain");
        plane.Height = 201;
        log.Observe(plane);
        Check(log.Has("wings") && log.Pinned == null, "Pin cleared after successful survey run");
        log.Docked();
        log.Stations(false, true, false, false);
        Check(log.Has("station") && log.Has("docked") && !log.Has("yard") && !log.Has("line") && !log.Has("hearth"),
            "Settlement achievements independent");
        log.Stations(true, false, true, true);
        int previous = log.PendingScience;
        log.Stations(true, true, true, true);
        log.Docked();
        Check(log.PendingScience == previous, "Operations cannot pay twice");
        Guid comet = Guid.NewGuid();
        Check(!log.Expose(comet, "A", 60, 10000, _ => false) && !log.Sky.Any(), "Charge needed before plate storage");
        Check(log.Expose(comet, "A | one", 60, 10000, n => n == 18), "Take first reading");
        Check(log.Sky.First().Name == "A  one", "Name delimiters disallowed");
        Check(!log.Expose(comet, "A", 659, 10000, _ => throw new Exception()), "Waiting interval before charge debit");
        log.PassObject(comet, 2000, 2);
        Check(!log.Has("close"), "Need a completed pair before approaching");
        Check(log.Expose(comet, "A", 660, 7000, n => n == 18), "Second reading on interval boundary");
        Check(log.Has("plates") && log.Sky.Single().RangeRate == -5 && !log.Discard(comet), "Archive and signed range rate");
        Check(!log.Expose(comet, "A", 1600, 3000, _ => throw new Exception()), "Pair cannot pay twice");
        log.PassObject(Guid.NewGuid(), 100, 10);
        log.PassObject(comet, 2001, 10);
        log.PassObject(comet, 2000, 20);
        Check(!log.Has("close"), "Verify object identity, range and velocity");
        log.PassObject(comet, 2000, 19.999);
        Check(log.Has("close"), "Valid close approach");
    }

    private static void Research()
    {
        var log = new Expedition();
        Check(log.Earned == 0 && log.Credits == 0 && !log.Research("pulse") && !log.Research("guess"), "Research needs credit and a known project");
        Check(Expedition.Projects.Length == 8 && Enumerable.Range(1, 4).All(t => Expedition.Projects.Count(p => p.Tier == t) == 2),
            "Two projects per research tier");
        log.PinMission("orbit");
        var f = new FlightReading { Region = Region.Home, Body = "Home", Atmosphere = 70000, Altitude = 1600, Periapsis = 30000 };
        log.Observe(f);
        Check(log.PinText(f).Contains("Periapsis") && log.Credits == 1 && log.Research("pulse") && log.Credits == 0,
            "First ascent unlocks one project");
        Check(!log.Research("pulse") && log.Power(Study.Orbit) == 5 && log.Power(Study.Site) == 10 && log.Power(Study.Core) == 12,
            "Pulse sampler excludes coring and site work");
        log = Expedition.Restore(log.Save());
        Check(log.Pinned?.Id == "orbit" && log.Researched("pulse") && log.TierBarrier(2).Length > 0, "Project and pin survive save");
        f.Altitude = 90000;
        f.BoundOrbit = true;
        log.Observe(f);
        Check(log.TierBarrier(2) == "" && log.Pinned == null, "Home orbit milestone releases tier two");
        log.PinMission("orbit");
        Check(log.Pinned == null, "Cannot pin completed mission");
        log.PinMission("moonReturn");
        uint[] carrier = { 23 };
        Check(log.Collect(f, false, 23, n => n == 5) && log.Earned == log.Count, "Offline survey earns no premature points");
        f.Linked = true;
        log.Deliver(f, carrier);
        Check(log.Earned == log.Count + 1 && log.Research("optics") && log.Bonus(Study.Orbit, Region.Home) == 2,
            "Archived mosaic unlocks optics");
        Check(log.Reports.Single().AwardBonus == 0 && log.ExposureCost == 9 && log.TierBarrier(3).Length > 0,
            "No retroactive award and no early tier three");
        f.Region = Region.Satellite;
        f.Body = "Mun";
        f.Surface = true;
        f.BoundOrbit = false;
        log.Observe(f);
        Check(log.Collect(f, true, 23, n => n == 12) && log.PinText(f).Contains("#23"), "Carrier-specific science guidance");
        Check(log.TierBarrier(3).Length > 0 && log.Collect(f, false, 23, n => n == 5), "Unarchived core cannot unlock tier three");
        log.Deliver(f, carrier);
        Check(log.TierBarrier(3) == "" && log.Research("press") && log.TierBarrier(4).Length > 0,
            "Offworld archive releases pilot foundry");
        Check(!log.Claim("press", 17.9, _ => throw new Exception()) && !log.Claim("press", 18, null) &&
            !log.Claim("reserves", 300, _ => throw new Exception()) && !log.Claim("optics", 18, _ => throw new Exception()),
            "No empty deliveries, premature grants or overfill");
        int goods = 0;
        Check(log.Claim("press", 18, n => goods += n) && goods == 18, "Room for full indivisible grant");
        log = Expedition.Restore(log.Save().Reverse());
        Check(log.Claimed("press") && !log.Claim("press", 100, _ => throw new Exception()) && log.Researched("press"),
            "Out-of-order save cannot duplicate goods");
        f.Region = Region.LocalWorld;
        for (int i = 0; i < 27; i++)
        {
            f.Body = "World " + i;
            log.Collect(f, false, 23, n => n == 5);
            log.Deliver(f, carrier);
        }
        Check(log.TierBarrier(4) == "" && !log.CanLocate(FieldSite.For("Tirin"), null), "World mapping enables tier four");
        foreach (var project in Expedition.Projects.Where(p => !log.Researched(p.Id)))
            Check(log.Research(project.Id), "Project " + project.Name + " available");
        Check(log.Power(Study.Core) == 6 && log.Power(Study.Site) == 7 && log.CanLocate(FieldSite.For("Tirin"), null),
            "Lightweight corer and deep survey network");
        Check(log.Credits == log.Earned - Expedition.Projects.Sum(p => p.Cost) && log.Claim("reserves", 200, n => goods += n)
            && goods == 218, "Spend exactly the project budget and receive propellant once");
        f.Region = Region.DistantWorld;
        f.Body = "Tirin";
        f.Biome = "PearlGates";
        Check(log.Collect(f, false, 23, n => n == 5) && log.Investigate(f, 23, carrier, n => n == 7), "Reduced costs apply to actual sampling");
        log.Deliver(f, carrier);
        Check(log.Reports.Single(r => r.Body == "Tirin" && r.Kind == Study.Site).Value == 52 &&
            log.Reports.Single(r => r.Body == "Tirin" && r.Kind == Study.Ground).Value == 24, "Distant awards stack after location multipliers");
        f.Region = Region.Home;
        f.Body = "Home";
        log.Deliver(f, carrier);
        Check(log.Has("moonReturn") && log.Pinned == null && log.Reports.Single(r => r.Kind == Study.Core).Value == 26,
            "Unarchived core receives lab award on delivery");
        int pending = log.PendingScience;
        int credits = log.Credits;
        log = Expedition.Restore(log.Save());
        Check(log.Credits == credits && log.PendingScience == pending && log.Claimed("reserves") &&
            log.Reports.Single(r => r.Body == "Tirin" && r.Kind == Study.Site).AwardBonus == 10 &&
            log.Reports.Single(r => r.Body == "Home").AwardBonus == 0, "Exact research save round trip");
        log = Expedition.Restore(new[] { "1|report|Home|Ground|0|Old", "1|report|Satellite|Air|0|Moon|Plain",
            "1|pin|hidden", "1|project|reserves", "1|project|unknown" });
        Check(log.Reports.Count() == 2 && log.Credits == 2 && log.Pinned == null && !log.Researched("reserves"),
            "Legacy reports survive malformed or premature research records");
    }

    private static void Sky()
    {
        Check(Expedition.Occluded(900, 100, 99, 10) && !Expedition.Occluded(900, 100, 100, 10) &&
            !Expedition.Occluded(900, 901, 99, 10) && !Expedition.Occluded(900, -1, 0, 10),
            "Line-of-sight segment, tangent, behind target and behind observer");
        var log = new Expedition();
        var id = Guid.NewGuid();
        Func<double, bool> noDebit = n => throw new Exception("Unexpected EC debit");
        Check(!log.Expose(Guid.Empty, "A", 0, 10, noDebit) && !log.Expose(id, "A", -1, 10, noDebit) &&
            !log.Expose(id, "A", double.NaN, 10, noDebit) && !log.Expose(id, "A", 10, double.PositiveInfinity, noDebit),
            "Invalid telescope geometry ignored");
        for (int i = 0; i < Expedition.MaxPlates; i++)
            Check(log.Expose(Guid.NewGuid(), "Visitor", 0, 17000, n => n == 18), "Plate " + i);
        Check(!log.Expose(id, "A", 0, 10, noDebit) && log.Discard(log.Sky.First().Id) &&
            log.Expose(id, "", 0, 200, n => n == 18), "Discard only unfinished plates to free capacity");
        log = Expedition.Restore(log.Save());
        Check(log.Expose(id, "A", 600, 800, n => n == 18) && log.Earned == 2 && log.Sky.Single(r => r.Paired).RangeRate == 1,
            "Complete a saved plate at capacity");
        var second = log.Sky.First(r => !r.Paired);
        Check(log.Expose(second.Id, "B", 1200, 800, n => n == 18) && log.Earned == 3 && log.PendingScience == 29,
            "Subsequent pairs pay one science reward and one research point");
        log = Expedition.Restore(log.Save().Concat(log.Save()));
        Check(log.Sky.Count() == Expedition.MaxPlates && log.Sky.Count(p => p.Paired) == 2, "Duplicate plates deduplicated");
        string prefix = "1|plate|" + Guid.NewGuid().ToString("N") + "|Bad|";
        log = Expedition.Restore(new[] { prefix + "12|34|40|0", prefix + "NaN|34|0|0", prefix + "0|0|0|0", prefix + "100|1|700|NaN" });
        Check(!log.Sky.Any(), "Reject malformed plate saves");
    }
}
