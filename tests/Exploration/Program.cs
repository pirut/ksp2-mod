using System;
using System.Linq;
using System.IO;
using System.Text.RegularExpressions;
using Farbound;

internal static partial class Program
{
    private static int checks;
    private static void Check(bool condition, string message)
    {
        checks++;
        if (!condition) throw new Exception(message);
    }

    private static void LandingTrainer()
    {
        var courses = LandingCourse.Courses;
        Check(courses.Length == 3, "Three powered descent lessons");
        foreach (var course in courses)
        {
            var free = new LandingModel(course);
            free.Advance(0.5, false);
            Check(free.Remaining == course.Fuel && free.Vertical < -course.Sink, course.Body + " free fall uses no fuel");
            free.Advance(120, false);
            Check(free.Result == Touchdown.Hard && free.Height == 0 && free.Elapsed < 20, "Impact intercept");
            double impact = free.Elapsed;
            free.Set(1, 5);
            free.Advance(5, true);
            Check(free.Elapsed == impact && !free.UsedCoach, "No control or time changes after impact");
            var demo = new LandingModel(course);
            demo.Advance(120, true);
            Check(demo.Result == Touchdown.Landed && demo.Remaining > 0 && demo.UsedCoach, course.Body + " coach lands");
            var frames = new LandingModel(course);
            for (int i = 0; i < 240 && frames.Result == Touchdown.Flying; i++) frames.Advance(0.5, true);
            Check(frames.Result == demo.Result && Math.Abs(frames.Remaining - demo.Remaining) < 1e-8 &&
                Math.Abs(frames.Vertical - demo.Vertical) < 1e-8, "Stable fixed-step demonstration");
            var solo = new LandingModel(course);
            int index = Array.IndexOf(courses, course);
            double coast = new[] { 5.0, 4.0, 1.5 }[index];
            double burn = new[] { 3.0, 4.0, 5.0 }[index];
            solo.Advance(coast, false);
            solo.Set(index == 2 ? 0.97 : 1, new[] { 0, -7, 2 }[index]);
            solo.Advance(burn, false);
            solo.Set(solo.Hover, 0);
            solo.Advance(120, false);
            Check(!solo.UsedCoach && solo.Result == Touchdown.Landed && solo.Remaining > 0, course.Body + " flyable using half-second steps");
        }
        var craft = new LandingModel(courses[0]);
        craft.Set(9, -90);
        Check(craft.Throttle == 1 && craft.Tilt == -25, "Control limits");
        craft.Advance(1, false);
        Check(craft.Horizontal < 0 && Math.Abs(craft.Remaining - (craft.Course.Fuel - craft.Course.Force / LandingModel.ExhaustSpeed)) < 1e-8, "Tilt and mass flow");
        craft.Set(1, 0);
        craft.Advance(60, false);
        Check(craft.Remaining == 0 && craft.Throttle == 0 && craft.Result == Touchdown.Departed, "Tank depletion and boundary");
        craft = new LandingModel(courses[0]);
        craft.Set(double.NaN, double.NaN);
        craft.Advance(double.PositiveInfinity, false);
        craft.Advance(-1, false);
        Check(craft.Elapsed == 0 && craft.Tilt == 0 && craft.Throttle == 0, "Reject invalid simulation inputs");
        Check(LandingModel.Classify(-2.5, 1.5, 8, -10, 10) == Touchdown.Landed, "Landing limits inclusive");
        Check(LandingModel.Classify(-2.51, 1, 0, 0, 10) == Touchdown.Hard, "Vertical speed limit");
        Check(LandingModel.Classify(-1, -1.51, 0, 0, 10) == Touchdown.Skid, "Lateral speed limit");
        Check(LandingModel.Classify(-1, 0, -8.01, 0, 10) == Touchdown.Tipped, "Tilt limit");
        Check(LandingModel.Classify(-1, 0, 0, 10.01, 10) == Touchdown.Missed, "Pad limit");
    }

    private static void FlightSchool()
    {
        var log = new Expedition();
        log.SetPractice(true);
        var f = new FlightReading { Body = "Home", Region = Region.Home, Surface = true, Altitude = 120.75 };
        log.Train(f, 100, true);
        Check(log.Practice == PracticeStep.Armed, "Training needs crew");
        f.Crew = 1;
        log.Train(f, 100, false);
        Check(log.Practice == PracticeStep.Armed, "Training needs a parachute");
        log.Train(f, 100, true);
        Check(log.Practice == PracticeStep.Ready && log.PracticePod == 100, "Crewed pod acquired");
        f.Surface = false;
        f.Altitude = 1050;
        log.Train(f, 100, true);
        Check(log.Practice == PracticeStep.Climb, "Height measured from launch");
        log = Expedition.Restore(log.Save());
        f.Altitude = 1120.75;
        log.Train(f, 100, true);
        Check(log.Practice == PracticeStep.Return, "Training persists through a reload");
        f.Surface = f.Splash = true;
        log.Train(f, 101, true);
        Check(log.Practice == PracticeStep.Return, "Unrelated pod cannot finish practice");
        f.GroundSpeed = 4;
        log.Train(f, 100, true);
        Check(log.Practice == PracticeStep.Return, "Wait until stopped");
        f.GroundSpeed = 0;
        log.Train(f, 100, true);
        Check(log.Practice == PracticeStep.Complete && log.PendingScience == 0, "Splashdown in original pod");
        log.SetPractice(false);
        Check(log.Practice == PracticeStep.Off && log.PracticePod == 0, "Practice resets");
    }

    private static void Instruments()
    {
        string text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Instruments.cfg"));
        Check(text.Count(c => c == '{') == text.Count(c => c == '}'), "Balanced instrument config");
        string[] keys = Regex.Matches(text, @"(?m)^\s*id = (\w+)").Select(m => m.Groups[1].Value).ToArray();
        string[] references = Regex.Matches(text, @"(?m)^\s*@experimentID = (\w+)").Select(m => m.Groups[1].Value).ToArray();
        Check(keys.Length == 9 && keys.Distinct().Count() == 9 && references.SequenceEqual(keys), "Unique paired science definitions");
        Check(Regex.Matches(text, @"(?m)^\s*@name = (\w+)").Select(m => m.Groups[1].Value).Distinct().Count() == 9, "Nine distinct parts");
        Check(Regex.Matches(text, @"(?m)^\+PART\[.+?\]:HAS\[@MODULE\[ModuleScienceExperiment\]\]").Count == 9, "Safe stock template selectors");
        foreach (Match masks in Regex.Matches(text, @"situationMask = (\d+)\s+biomeMask = (\d+)"))
        {
            int situation = int.Parse(masks.Groups[1].Value), biome = int.Parse(masks.Groups[2].Value);
            Check(situation > 0 && situation <= 63 && (situation & biome) == biome, "Valid biome and situation masks");
        }
    }

    private static void FieldSites()
    {
        double bearing;
        double range = new SitePosition(0, 90).Distance(0, 0, 1000, out bearing);
        Check(Math.Abs(range - Math.PI * 500) < 1e-8 && bearing == 90, "Equatorial angle and east bearing");
        range = new SitePosition(0, 179).Distance(0, -179, 1000, out bearing);
        Check(Math.Abs(range - Math.PI * 1000 / 90) < 1e-8 && bearing == 270, "Short way across the date line");
        range = new SitePosition(45, 30).Distance(44, 30, 600000, out bearing);
        Check(Math.Abs(range - Math.PI * 600000 / 180) < 1e-7 && bearing == 0, "North bearing");
        range = new SitePosition(0, 0).Distance(0, 180, 1000, out bearing);
        Check(Math.Abs(range - Math.PI * 1000) < 1e-8 && double.IsNaN(bearing), "Antipode has no unique bearing");
        range = new SitePosition(90, 30).Distance(90, -90, 600000, out bearing);
        Check(range < 1e-7 && double.IsNaN(bearing), "Pole with equivalent longitudes");
        Check(double.IsNaN(new SitePosition(0, 0).Distance(0, 0, 0, out bearing)), "No range from invalid radius");
        Check(FieldSite.Catalog.Length == 17 && FieldSite.Catalog.Count(s => s.Geological) == 10 &&
            FieldSite.Catalog.Select(s => s.Body).Distinct().Count() == 17, "Seven stock and ten optional sites");
        Check(FieldSite.For("Unknown system") == null, "Unknown worlds remain playable");

        var test = FieldSite.For("Nerine");
        var located = test.Locate((lat, lon) => lat == -17 && lon == 131 ? "Harbor Crescent" : "Deep");
        Check(located.HasValue && located.Value.Longitude == 131 && located.Value.Latitude == -17, "Resolve shifted or mirrored foreign biome maps");
        Check(!test.Locate((lat, lon) => "Deep").HasValue && !test.Locate(null).HasValue, "Fail closed without a matching biome");
        foreach (var site in FieldSite.Catalog)
        {
            var log = new Expedition();
            var f = new FlightReading { Body = site.Body, Radius = 600000, BoundOrbit = true, Latitude = site.Target.Latitude,
                Longitude = site.Target.Longitude, Region = site.Geological ? Region.DistantWorld :
                    site.Body == "Kerbin" ? Region.Home : Region.LocalWorld };
            uint[] craft = { 44 };
            Check(!log.Investigate(f, 44, craft, _ => throw new Exception()), site.Body + " requires landing");
            if (site.Body != "Kerbin")
            {
                Check(!log.CanLocate(site, craft), "No mosaic yet");
                log.Collect(f, false, 44, _ => true);
                Check(log.CanLocate(site, craft) && !log.CanLocate(site, new uint[] { 45 }), "Offline mosaic tied to ship");
            }
            f.BoundOrbit = false;
            f.Surface = true;
            f.Longitude += 50;
            Check(!log.Investigate(f, 44, craft, _ => throw new Exception()), site.Body + " wrong zone or biome");
            f.Longitude = site.Target.Longitude;
            f.Biome = site.Biome;
            Check(site.Contains(f) && !log.Investigate(f, 44, craft, _ => false), "Correct site still needs power");
            Check(log.Investigate(f, 44, craft, cost => cost == 10), site.Title + " logged");
            Check(!log.Investigate(f, 44, craft, _ => throw new Exception()), "No duplicate on carrier");
            f.Linked = true;
            log.Deliver(f, craft);
            log = Expedition.Restore(log.Save());
            Check(log.Known(site.Body, Study.Site, 0) && !log.Investigate(f, 45, new uint[] { 45 }, _ => throw new Exception()),
                "One site bonus across saves");
        }
    }

    static void Main()
    {
        FlightExercises();
        Sky();
        Research();
        FieldSites();
        LandingTrainer();
        FlightSchool();
        Instruments();
        var log = new Expedition();
        var home = new FlightReading { Body = "Home", Surface = true, Region = Region.Home, Atmosphere = 70000, Altitude = 1500 };
        var carrier = new uint[] { 19 };
        log.Observe(home);
        Check(log.Count == 0, "Mountain launch pad is not a flight");
        home.Surface = false;
        log.Observe(home);
        Check(log.Count == 1 && log.Has("lift") && home.Band == Study.Air, "Atmospheric climb");
        home.Altitude = 70000;
        log.Observe(home);
        Check(log.Has("space") && !log.Has("orbit") && home.Band == Study.Transit, "Suborbital flight");
        home.BoundOrbit = true;
        home.Crew = 3;
        home.Latitude = -80;
        log.Observe(home);
        log.Observe(home);
        Check(log.Has("orbit") && log.Has("crew") && log.Has("polar"), "Orbit, crew and latitude");
        Check(log.PendingScience == 22, "No multiple rewards for idling in orbit");
        Check(!log.Collect(home, true, 19, _ => throw new Exception()), "No core at home");
        Check(!log.Collect(home, false, 0, _ => throw new Exception()), "No invalid carrier");
        Check(!log.Collect(home, false, 19, _ => false), "Insufficient charge");
        Check(log.Collect(home, false, 19, cost => cost == 8), "Orbital survey");
        Check(!log.Collect(home, false, 19, _ => throw new Exception()), "Do not charge twice");
        Check(log.Deliver(home, carrier) == 0 && !log.Has("map"), "No downlink");
        int before = log.PendingScience;
        var saved = log.Save().ToArray();
        log = Expedition.Restore(saved);
        Check(log.PendingScience == before && log.Save().SequenceEqual(saved), "Save round trip");
        home.Linked = true;
        Check(log.Deliver(home, new uint[] { 22 }) == 0, "Docked part separation");
        Check(log.Deliver(home, carrier) == 1 && log.Has("map") && log.PendingScience == before + 7, "Radio returns");
        Check(!log.Collect(home, false, 88, _ => throw new Exception()), "Once per subject regardless of ship");
        var sat = new FlightReading { Body = "Luna X + / | % 碧", Region = Region.Satellite, Surface = true, Linked = true };
        log.Observe(sat);
        Check(log.Has("moon") && log.Has("moonLand") && !log.Has("moonReturn"), "Moon touchdown");
        Check(log.Collect(sat, true, 19, cost => cost == 12), "Core collection");
        Check(log.Deliver(sat, carrier) == 0 && log.Deliver(home, carrier) == 0, "No core transmission or credit from orbit");
        log = Expedition.Restore(log.Save());
        Check(log.Known(sat.Body, Study.Core, 19), "Third-party body name round trip");
        Check(log.Collect(sat, true, 21, _ => true), "Backup if a craft is lost");
        log.Transfer(new uint[] { 19 }, 7);
        Check(log.Known(sat.Body, Study.Core, 19), "No off-vessel transfers");
        log.Transfer(new uint[] { 19, 21, 22 }, 22);
        Check(!log.Known(sat.Body, Study.Core, 19) && log.Reports.Count(r => r.Holder == 22) == 1, "Combine duplicated samples");
        home.BoundOrbit = false;
        home.Surface = home.Splash = true;
        home.Linked = false;
        Check(log.Deliver(home, carrier) == 0, "Staging away the carrier");
        Check(log.Deliver(home, new uint[] { 22 }) == 1 && log.Has("moonReturn"), "Sample return with no signal");
        Check(log.Collect(home, false, 19, _ => true) && log.Deliver(home, carrier) == 1 && log.Has("splash"), "Ocean data");
        var sky = new FlightReading { Body = "Outer", Region = Region.LocalWorld, Linked = true, Atmosphere = 50000 };
        Check(log.Collect(sky, false, 19, _ => true) && log.Deliver(sky, carrier) == 1 && log.Has("air"), "Foreign skies");
        sky.BoundOrbit = true;
        log.Observe(sky);
        Check(log.Has("planet"), "Foreign planet captured");
        sky.BoundOrbit = false;
        sky.Surface = true;
        Check(log.Collect(sky, false, 19, _ => true) && log.Deliver(sky, carrier) == 1 && log.Has("field"), "Surface profile");
        Check(log.Collect(sky, true, 19, _ => true) && log.Deliver(home, carrier) == 1 && log.Has("return"), "Foreign core returned");
        sky.Region = Region.LocalStar;
        sky.Body = "Primary";
        sky.Surface = false;
        sky.BoundOrbit = true;
        log.Observe(sky);
        Check(sky.Band == Study.Transit && log.Has("escape"), "Solar cruise");
        Check(log.Collect(sky, false, 19, _ => true) && log.Deliver(sky, carrier) == 1 && !log.Has("atlas"), "Count bodies, not subjects");
        sky.Region = Region.DistantStar;
        sky.Body = "Farstar";
        log.Observe(sky);
        Check(log.Has("far") && !log.Has("capture"), "New star, no world yet");
        sky.Region = Region.DistantWorld;
        sky.Body = "Blue";
        log.Observe(sky);
        Check(log.Has("capture"), "Interstellar orbit");
        sky.Surface = true;
        sky.BoundOrbit = false;
        log.Observe(sky);
        Check(log.Has("farLand"), "Interstellar landing");
        Check(log.Collect(sky, false, 19, _ => true) && log.Deliver(sky, carrier) == 1 && log.Has("farReport") && log.Has("atlas"), "Interstellar survey");
        Check(log.Collect(sky, true, 19, _ => true) && log.Collect(sky, true, 32, _ => true), "Independent cores");
        Check(log.Deliver(home, carrier) == 1 && log.Has("cores") && log.Deliver(home, new uint[] { 32 }) == 0, "Three distinct cores and no double reward");
        var stratosphere = new FlightReading { Body = "Home", Region = Region.Home, Atmosphere = 70000, Altitude = 35000, Linked = true };
        Check(stratosphere.Band == Study.UpperAir && log.Collect(stratosphere, false, 19, _ => true) &&
            log.Deliver(stratosphere, carrier) == 1 && log.Has("highAir"), "Upper atmosphere");
        var relay = new FlightReading { Body = "Home", Region = Region.Home, BoundOrbit = true, Linked = true, Relay = true,
            Day = 21600, Period = 21600, Eccentricity = 0.05, Inclination = 0, Radius = 600000, Altitude = 1200000 };
        log.Observe(relay);
        Check(log.Has("probe") && log.Has("relay") && log.Has("lofty") && !log.Has("sync"), "Relay probe and eccentricity limit");
        relay.Eccentricity = 0.04;
        relay.Inclination = 5;
        log.Observe(relay);
        Check(!log.Has("sync"), "Inclination limit");
        relay.Inclination = 4.9;
        relay.Period *= 1.03;
        log.Observe(relay);
        Check(!log.Has("sync"), "Period limit");
        relay.Period = 21600;
        log.Observe(relay);
        Check(log.Has("sync"), "Synchronous orbit");
        relay.Inclination = 150;
        relay.Crew = 2;
        relay.Lab = relay.Formation = true;
        log.Observe(relay);
        Check(log.Has("reverse") && log.Has("lab") && log.Has("meet"), "Retrograde laboratory rendezvous");
        sat.Crew = 1;
        sat.Latitude = -60;
        sat.DrivenWheels = 3;
        sat.GroundSpeed = 1.99;
        log.Observe(sat);
        Check(log.Has("ice") && log.Has("moonCrew") && !log.Has("rover"), "Crewed polar landing");
        sat.GroundSpeed = 2;
        log.Observe(sat);
        Check(log.Has("rover"), "Rover on the move");
        sat.Biome = "Frozen highlands | 100%";
        Check(log.Collect(sat, false, 19, _ => true) && log.Deliver(sat, carrier) == 1, "Survey first biome");
        log = Expedition.Restore(log.Save());
        Check(!log.Collect(sat, false, 19, _ => throw new Exception()) && !log.Has("contrast"), "Biome deduplication after restore");
        sat.Biome = "Salt flats";
        Check(log.Collect(sat, false, 19, _ => true) && log.Deliver(sat, carrier) == 1 && log.Has("contrast"), "Two distinct biomes");
        sat.Surface = false;
        sat.Height = -1;
        sat.GroundSpeed = 500;
        log.Observe(sat);
        Check(!log.Has("skim"), "Missing terrain readings do not count");
        sat.Height = 1980;
        sat.BoundOrbit = true;
        log.Observe(sat);
        Check(log.Has("skim"), "Airless low pass");
        Check(log.Collect(sat, false, 19, _ => true) && log.Deliver(sat, carrier) == 1 && log.Has("pair"), "Orbital and ground mapping");
        sat.Biome = "Equator";
        Check(!log.Collect(sat, false, 19, _ => throw new Exception()), "An orbital survey covers the whole world");
        sat.Body = "The other moon";
        Check(log.Collect(sat, false, 19, _ => true) && log.Deliver(sat, carrier) == 1 && log.Has("siblings"), "Sister moons");
        Check(log.Has("spectrum"), "Solar transit spectrum");
        relay.Region = Region.LocalWorld;
        relay.Giant = true;
        relay.MissionTime = 1000000;
        log.Observe(relay);
        Check(log.Has("giant") && log.Has("remote") && log.Has("endurance"), "Long-lived remote relay");
        relay.Giant = false;
        relay.GiantMoon = true;
        log.Observe(relay);
        Check(log.Has("island"), "Moon of a giant");
        sky.Splash = true;
        Check(log.Collect(sky, false, 19, _ => true) && log.Deliver(sky, carrier) == 1 && log.Has("sea"), "Distant sea");
        for (int i = 1; i <= 4; i++)
        {
            sky.Body = "Lake " + i;
            Check(log.Collect(sky, false, 19, _ => true) && log.Deliver(sky, carrier) == 1, "Atlas section " + i);
        }
        Check(log.Has("grand") && log.Progress("grand").Contains("10 / 10"), "Grand atlas");
        log.StockScienceReceived(0);
        Check(!log.Has("science"), "No credit for zero");
        int paid = 0;
        log.Debrief(value => { paid += value; log.StockScienceReceived(1); });
        Check(log.PendingScience == 3, "Reward callback safe");
        log.StockScienceReceived(1, "crewReport@Home");
        log.StockScienceReceived(1, "crewReport@Outer");
        log.StockScienceReceived(1, "temperatureScan@Home");
        log.StockScienceReceived(1, "seismicScan@Home");
        log = Expedition.Restore(log.Save());
        Check(!log.Has("instruments") && log.Progress("instruments").Contains("3 / 4"), "Unique experiment IDs survive reload");
        log.StockScienceReceived(1, "pressureScan@Outer");
        Check(log.Has("instruments"), "Four distinct stock experiments");
        Operations(log);
        Check(Expedition.Goals.Count(g => g.Track == Track.Operations) == 8 &&
            Expedition.Goals.Count(g => g.Track == Track.Challenge) == 30 &&
            Expedition.Goals.Count(g => g.Track == Track.Expedition) == 11 &&
            Expedition.Goals.Count(g => g.Track == Track.Interstellar) == 4, "Mission inventory");
        log.Debrief(value => paid += value);
        Check(log.PendingScience == 0 && log.Count == Expedition.Goals.Length, "All goals reachable");
        Check(paid == Expedition.Goals.Sum(g => g.Value) + log.Reports.Sum(r => r.Value) + 10, "Exact science total");
        log = Expedition.Restore(log.Save().Concat(new[] { "", "2|goal|x", "1|pending|-9", "1|report|X|Y|32|a", "1|goal|unknown" }));
        log.Debrief(_ => throw new Exception("Already paid"));
        Check(log.PendingScience == 0 && log.Count == Expedition.Goals.Length, "Unknown and malformed rows ignored");
        Console.WriteLine("Exploration passed " + checks + " checks across " + Expedition.Goals.Length + " goals.");
    }
}
