using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Farbound
{
    internal enum Region { Home, Satellite, LocalStar, LocalWorld, DistantStar, DistantWorld }
    internal enum Study { Ground, Ocean, Air, UpperAir, Orbit, Transit, Core, Site }
    internal enum Track { Expedition, Interstellar, Challenge, Operations }
    internal enum PracticeStep { Off, Armed, Ready, Climb, Return, Complete }

    internal sealed class FlightReading
    {
        internal string Body, Biome = "";
        internal Region Region;
        internal double Altitude, Atmosphere, Latitude, Longitude;
        internal bool Surface, Splash, BoundOrbit, Linked;
        internal double Radius, Inclination, Eccentricity, Period, Day, MissionTime, GroundSpeed, Height;
        internal bool Relay, Lab, Formation, Giant, GiantMoon, Winged;
        internal double Periapsis, VerticalSpeed;
        internal int DrivenWheels;
        internal int Crew;

        internal bool Star { get { return Region == Region.LocalStar || Region == Region.DistantStar; } }
        internal bool Home { get { return Region == Region.Home; } }
        internal bool InSpace { get { return !Surface && Altitude >= Math.Max(Atmosphere, 1000); } }
        internal string SurveyBiome { get { return Band == Study.Ground || Band == Study.Ocean || Band == Study.Air || Band == Study.UpperAir ? Biome : ""; } }
        internal bool CanSample { get { return !Home && !Star && Surface && !Splash; } }
        internal Study Band
        {
            get
            {
                if (Star) return Study.Transit;
                if (Surface) return Splash ? Study.Ocean : Study.Ground;
                if (BoundOrbit && !Star) return Study.Orbit;
                if (Atmosphere > 0 && Altitude < Atmosphere)
                    return Altitude >= 0.5 * Atmosphere ? Study.UpperAir : Study.Air;
                return Study.Transit;
            }
        }
    }

    internal sealed class ExpeditionGoal
    {
        internal readonly Track Track;
        internal readonly string Id, Title, Task;
        internal readonly int Value;

        internal ExpeditionGoal(Track track, string id, int value, string title, string task)
        {
            Track = track;
            Id = id;
            Value = value;
            Title = title;
            Task = task;
        }
    }

    internal sealed class FieldReport
    {
        internal string Body, Biome = "";
        internal Region Region;
        internal Study Kind;
        // Zero means the report is already in the archive.
        internal uint Holder;
        internal int AwardBonus;

        internal string Subject { get { return Kind + "/" + Uri.EscapeDataString(Body) + "/" + Uri.EscapeDataString(Biome); } }
        internal string Title { get { return Body + " / " + Name(Kind) + (Biome.Length == 0 ? "" : " / " + Biome); } }

        internal static string Name(Study kind)
        {
            switch (kind)
            {
                case Study.Ground: return "Surface profile";
                case Study.Ocean: return "Water column";
                case Study.Air: return "Lower air profile";
                case Study.UpperAir: return "Upper air profile";
                case Study.Orbit: return "Orbital mosaic";
                case Study.Core: return "Surface core";
                case Study.Site: return "Field investigation";
                default: return "Transit spectrum";
            }
        }

        internal int Value
        {
            get
            {
                int scale = Region == Region.Home ? 1 : Region == Region.Satellite ? 2 :
                    (Region == Region.DistantStar || Region == Region.DistantWorld) ? 6 : 3;
                return (Kind == Study.Core ? 10 : Kind == Study.Site ? 7 : 3) * scale + AwardBonus;
            }
        }
    }

    // Pure campaign state. Only the active flight feeds observations. Each subject
    // can earn credit once per save even if two probes collect it independently.
    internal sealed partial class Expedition
    {
        internal const double SurveyPower = 8, CorePower = 12, SitePower = 10;
        internal static readonly ExpeditionGoal[] Goals =
        {
            new ExpeditionGoal(Track.Expedition, "lift", 2, "The one kilometre test", "Fly above 1 km at home. Keep the capsule and parachute together when staging."),
            new ExpeditionGoal(Track.Expedition, "space", 3, "Above the air", "Cross the top of the home atmosphere. An up-and-down flight counts."),
            new ExpeditionGoal(Track.Expedition, "orbit", 5, "Close the loop", "Enter orbit at home with periapsis above the atmosphere."),
            new ExpeditionGoal(Track.Expedition, "map", 4, "A map for the return trip", "Archive an orbital mosaic of home using the Field lab."),
            new ExpeditionGoal(Track.Expedition, "moon", 8, "Across the gap", "Enter the sphere of influence of any moon of home."),
            new ExpeditionGoal(Track.Expedition, "moonLand", 12, "Fine dust", "Touch down on a moon of home. A probe works too."),
            new ExpeditionGoal(Track.Expedition, "moonReturn", 15, "Under glass", "Take a core on a moon of home and bring its carrier back to the surface of home."),
            new ExpeditionGoal(Track.Expedition, "escape", 8, "Solar cruise", "Leave home and fly in the gravity of its star."),
            new ExpeditionGoal(Track.Expedition, "planet", 15, "Beyond our neighbourhood", "Orbit a different planet or its moon in the home system, clear of its atmosphere."),
            new ExpeditionGoal(Track.Expedition, "field", 20, "Ground truth", "Archive a surface or water survey of another planet or its moon in the home system."),
            new ExpeditionGoal(Track.Expedition, "return", 35, "The long way back", "Return a core from another planet or its moon in the home system."),
            new ExpeditionGoal(Track.Interstellar, "far", 50, "A second sun", "Reach another star or a world that orbits it."),
            new ExpeditionGoal(Track.Interstellar, "capture", 60, "Stay a while", "Settle into a closed orbit around a world in another star system."),
            new ExpeditionGoal(Track.Interstellar, "farLand", 75, "A new horizon", "Touch down on a world in another star system."),
            new ExpeditionGoal(Track.Interstellar, "farReport", 90, "Postcard from afar", "Archive a survey of a world orbiting another star. Carry the data home if the link falls short."),
            new ExpeditionGoal(Track.Operations, "wings", 6, "Survey run", "Fly a lifting wing at home above 200 m terrain height and at least 60 m/s, within 2 m/s of level flight."),
            new ExpeditionGoal(Track.Operations, "docked", 15, "Join the dots", "Dock two ports in orbit while flying one of the vessels."),
            new ExpeditionGoal(Track.Operations, "plates", 9, "A point that moves", "Photograph a tracked asteroid or comet twice from space, at least ten game minutes apart."),
            new ExpeditionGoal(Track.Operations, "close", 22, "Meet the traveller", "Approach an object with a completed telescope pair to 2 km and less than 20 m/s relative speed."),
            new ExpeditionGoal(Track.Operations, "hearth", 10, "First shift", "Commission a surface settlement with a crewed Hearth and at least ten kits."),
            new ExpeditionGoal(Track.Operations, "station", 12, "Night watch", "Bring a Hearth online in a stable orbit."),
            new ExpeditionGoal(Track.Operations, "yard", 15, "Open for assembly", "Bring a shipyard online at a settlement."),
            new ExpeditionGoal(Track.Operations, "line", 20, "Regular service", "Prove a Courier leg, then let an automated route deliver its first shipment."),
            new ExpeditionGoal(Track.Challenge, "science", 3, "Peer review", "Transmit or recover a stock science experiment for positive science credit."),
            new ExpeditionGoal(Track.Challenge, "splash", 3, "Salt spray", "Archive a water column survey while splashed down."),
            new ExpeditionGoal(Track.Challenge, "polar", 5, "Over the pole", "Pass 80 degrees north or south in a closed orbit around a world."),
            new ExpeditionGoal(Track.Challenge, "crew", 7, "Room for three", "Put at least three crew members in orbit together around any world."),
            new ExpeditionGoal(Track.Challenge, "air", 10, "Foreign skies", "Archive an atmospheric survey while flying away from the home world."),
            new ExpeditionGoal(Track.Challenge, "atlas", 15, "Pocket atlas", "Archive surveys from four different bodies. Core samples do not count."),
            new ExpeditionGoal(Track.Challenge, "cores", 35, "Comparative geology", "Bring cores from three different worlds home."),
            new ExpeditionGoal(Track.Challenge, "highAir", 4, "Thin air", "Collect an atmospheric profile in the upper half of the home atmosphere."),
            new ExpeditionGoal(Track.Challenge, "ice", 6, "Frozen compass", "Land on dry ground at or beyond 60 degrees north or south."),
            new ExpeditionGoal(Track.Challenge, "probe", 4, "Empty seats", "Orbit home without crew and establish a home link."),
            new ExpeditionGoal(Track.Challenge, "sync", 10, "Clockwork", "Orbit home within 2% of its rotation period, below 5 degrees inclination and 0.05 eccentricity."),
            new ExpeditionGoal(Track.Challenge, "reverse", 7, "Against the flow", "Enter a closed orbit around a world with at least 150 degrees inclination."),
            new ExpeditionGoal(Track.Challenge, "relay", 6, "Switchboard", "Fly a relay antenna in a closed orbit around home with a home link."),
            new ExpeditionGoal(Track.Challenge, "lab", 10, "Second shift", "Orbit a world with a mobile science lab and two or more crew aboard."),
            new ExpeditionGoal(Track.Challenge, "meet", 10, "Parallel tracks", "Fly two command vessels within 250 m of one another in orbit with less than 1 m/s relative speed."),
            new ExpeditionGoal(Track.Challenge, "moonCrew", 8, "Room with a view", "Land a crewed vessel on a moon of home."),
            new ExpeditionGoal(Track.Challenge, "contrast", 8, "Across the boundary", "Archive ground profiles from two different biomes on the same world."),
            new ExpeditionGoal(Track.Challenge, "siblings", 10, "Family portrait", "Archive surveys from two different moons of home."),
            new ExpeditionGoal(Track.Challenge, "rover", 12, "Wheel tracks", "Drive at least 2 m/s on dry ground away from home with three or more motorized wheels."),
            new ExpeditionGoal(Track.Challenge, "skim", 8, "Long shadows", "Fly over an airless world below 2 km above terrain with at least 50 m/s surface speed."),
            new ExpeditionGoal(Track.Challenge, "spectrum", 8, "Daylight spectrum", "Archive a transit spectrum while flying in the gravity of the home star."),
            new ExpeditionGoal(Track.Challenge, "lofty", 6, "Tiny blue dot", "Stay in a closed orbit of home at an altitude of at least two home radii."),
            new ExpeditionGoal(Track.Challenge, "giant", 18, "Cloud bands", "Enter a closed orbit around a gas giant, clear of its atmosphere."),
            new ExpeditionGoal(Track.Challenge, "sea", 18, "Strange tides", "Archive a water column survey of a world other than home."),
            new ExpeditionGoal(Track.Challenge, "island", 18, "In the shadow of giants", "Enter a closed orbit around a moon of a gas giant."),
            new ExpeditionGoal(Track.Challenge, "pair", 12, "From above and below", "Archive a ground profile and an orbital mosaic of the same world away from home."),
            new ExpeditionGoal(Track.Challenge, "endurance", 14, "The long watch", "Orbit a world away from home with crew aboard a flight at least 1,000,000 seconds old."),
            new ExpeditionGoal(Track.Challenge, "remote", 10, "Long distance call", "Fly a linked relay antenna in a closed orbit around a world beyond the home planet and its moons."),
            new ExpeditionGoal(Track.Challenge, "instruments", 7, "A full instrument rack", "Return positive science credit from four different experiment types using the game's own instruments."),
            new ExpeditionGoal(Track.Challenge, "grand", 32, "The grand atlas", "Archive surveys of ten different bodies. Include the home star by collecting a transit spectrum.")
        };

        private readonly HashSet<string> completed = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> instruments = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<FieldReport> reports = new List<FieldReport>();
        internal IEnumerable<FieldReport> Reports { get { return reports; } }
        internal int PendingScience { get; private set; }
        internal PracticeStep Practice { get; private set; }
        internal uint PracticePod { get; private set; }
        internal double PracticeStart { get; private set; }
        internal int Count { get { return completed.Count; } }
        internal bool Has(string id) { return completed.Contains(id); }

        internal void SetPractice(bool enabled)
        {
            Practice = enabled ? PracticeStep.Armed : PracticeStep.Off;
            PracticePod = 0;
            PracticeStart = 0;
        }

        // Practice is optional and watches one crew pod. A vessel switch or an
        // unrelated recovery cannot finish the drill. It grants no extra science.
        internal void Train(FlightReading f, uint pod, bool parachute)
        {
            if (!f.Home || f.Crew == 0 || pod == 0) return;
            if (Practice == PracticeStep.Armed && parachute && f.Surface && !f.Splash)
            {
                PracticePod = pod;
                PracticeStart = f.Altitude;
                Practice = PracticeStep.Ready;
            }
            if (pod != PracticePod) return;
            if (Practice == PracticeStep.Ready && !f.Surface) Practice = PracticeStep.Climb;
            if (Practice == PracticeStep.Climb && !f.Surface && f.Altitude >= PracticeStart + 1000)
                Practice = PracticeStep.Return;
            if (f.Surface && f.GroundSpeed < 2)
            {
                if (Practice == PracticeStep.Return) Practice = PracticeStep.Complete;
                else if (Practice == PracticeStep.Climb) Practice = PracticeStep.Ready;
            }
        }

        internal string Progress(string id)
        {
            switch (id)
            {
                case "instruments": return instruments.Count + " / 4 experiment types";
                case "atlas":
                case "grand":
                    int bodies = reports.Where(r => r.Holder == 0 && r.Kind != Study.Core)
                        .Select(r => r.Body).Distinct().Count();
                    return bodies + (id == "atlas" ? " / 4 bodies" : " / 10 bodies   " + (Has("spectrum") ? "Star mapped" : "Star needed"));
                case "cores": return reports.Count(r => r.Holder == 0 && r.Kind == Study.Core) + " / 3 cores";
                case "siblings": return reports.Where(r => r.Holder == 0 && r.Kind != Study.Core && r.Region == Region.Satellite)
                    .Select(r => r.Body).Distinct().Count() + " / 2 moons";
                default: return "";
            }
        }

        private void Complete(string id)
        {
            if (!completed.Add(id)) return;
            if (Pinned != null && Pinned.Id == id) Pinned = null;
            PendingScience += Goals.First(goal => goal.Id == id).Value;
        }

        internal void StockScienceReceived(float amount, string subject = "")
        {
            if (!(amount > 0)) return;
            Complete("science");
            string id = (subject ?? "").Split('@')[0];
            if (id.Length > 0 && id.Length <= 128 && instruments.Count < 4) instruments.Add(id);
            if (instruments.Count == 4) Complete("instruments");
        }

        internal void Observe(FlightReading f)
        {
            if (f.Home)
            {
                if (!f.Surface && f.Altitude >= 1000) Complete("lift");
                if (f.InSpace) Complete("space");
                if (f.BoundOrbit) Complete("orbit");
                if (f.Winged && !f.Surface && f.Altitude < f.Atmosphere && f.Height > 200 &&
                    f.GroundSpeed >= 60 && Math.Abs(f.VerticalSpeed) <= 2) Complete("wings");
            }
            if (f.Region == Region.Satellite)
            {
                Complete("moon");
                if (f.Surface) Complete("moonLand");
                if (f.Surface && f.Crew > 0) Complete("moonCrew");
            }
            if (f.Region == Region.LocalStar) Complete("escape");
            if (f.Region == Region.LocalWorld && f.BoundOrbit) Complete("planet");
            if (f.Region == Region.DistantStar || f.Region == Region.DistantWorld) Complete("far");
            if (f.Region == Region.DistantWorld && f.BoundOrbit) Complete("capture");
            if (f.Region == Region.DistantWorld && f.Surface) Complete("farLand");
            if (!f.Star && f.Surface && !f.Splash && Math.Abs(f.Latitude) >= 60) Complete("ice");
            if (!f.Star && !f.Home && f.Surface && !f.Splash && f.DrivenWheels >= 3 && f.GroundSpeed >= 2) Complete("rover");
            if (!f.Star && !f.Surface && f.Atmosphere == 0 && f.Height > 0 && f.Height < 2000 && f.GroundSpeed >= 50) Complete("skim");
            if (!f.Star && f.BoundOrbit)
            {
                if (f.Home)
                {
                    if (f.Crew == 0 && f.Linked) Complete("probe");
                    if (f.Relay && f.Linked) Complete("relay");
                    if (f.Radius > 0 && f.Altitude >= 2 * f.Radius) Complete("lofty");
                    if (f.Day > 0 && Math.Abs(f.Period - f.Day) <= 0.02 * f.Day &&
                        f.Inclination < 5 && f.Eccentricity < 0.05) Complete("sync");
                }
                if (f.Inclination >= 150) Complete("reverse");
                if (f.Crew >= 2 && f.Lab) Complete("lab");
                if (f.Formation) Complete("meet");
                if (f.Giant) Complete("giant");
                if (f.GiantMoon) Complete("island");
                if (!f.Home && f.Crew > 0 && f.MissionTime >= 1000000) Complete("endurance");
                if ((f.Region == Region.LocalWorld || f.Region == Region.DistantWorld) && f.Relay && f.Linked) Complete("remote");
                if (Math.Abs(f.Latitude) >= 80) Complete("polar");
                if (f.Crew >= 3) Complete("crew");
            }
        }

        internal bool Known(string body, Study kind, uint holder, string biome = "")
        {
            return reports.Any(r => r.Body == body && r.Kind == kind && r.Biome == biome && (r.Holder == 0 || r.Holder == holder));
        }

        // Running a study stores the result in a physical carrier, regardless of
        // signal. Power is requested only after the carrier and subject are valid.
        internal bool Collect(FlightReading f, bool core, uint holder, Func<double, bool> spendPower)
        {
            var kind = core ? Study.Core : f.Band;
            var biome = core ? "" : f.SurveyBiome;
            if (holder == 0 || string.IsNullOrEmpty(f.Body) || (core && !f.CanSample) ||
                Known(f.Body, kind, holder, biome) || !spendPower(Power(kind))) return false;
            reports.Add(new FieldReport { Body = f.Body, Region = f.Region, Kind = kind, Holder = holder, Biome = biome });
            if (kind == Study.UpperAir && f.Home) Complete("highAir");
            return true;
        }

        internal bool CanLocate(FieldSite site, ICollection<uint> aboard)
        {
            if (site == null) return false;
            return site.Body == "Kerbin" || Researched("atlas") || reports.Any(r => r.Body == site.Body && r.Kind == Study.Orbit &&
                (r.Holder == 0 || (aboard != null && aboard.Contains(r.Holder))));
        }

        internal bool Investigate(FlightReading f, uint holder, ICollection<uint> aboard, Func<double, bool> spendPower)
        {
            FieldSite site = FieldSite.For(f.Body);
            if (holder == 0 || aboard == null || !aboard.Contains(holder) || !CanLocate(site, aboard) ||
                !site.Contains(f) || Known(f.Body, Study.Site, holder) || !spendPower(Power(Study.Site))) return false;
            reports.Add(new FieldReport { Body = f.Body, Region = f.Region, Kind = Study.Site, Holder = holder });
            return true;
        }

        internal void Transfer(ICollection<uint> aboard, uint target)
        {
            if (target == 0 || !aboard.Contains(target)) return;
            var moved = new HashSet<string>();
            reports.RemoveAll(r =>
            {
                if (r.Holder == 0 || !aboard.Contains(r.Holder)) return false;
                r.Holder = target;
                return !moved.Add(r.Subject);
            });
        }

        internal int Deliver(FlightReading f, ICollection<uint> aboard)
        {
            int count = 0;
            foreach (var r in reports.ToArray())
            {
                if (r.Holder == 0 || !aboard.Contains(r.Holder)) continue;
                if (!(f.Home && f.Surface) && (!f.Linked || r.Kind == Study.Core)) continue;
                if (Known(r.Body, r.Kind, 0, r.Biome)) continue;
                r.Holder = 0;
                r.AwardBonus = Bonus(r.Kind, r.Region);
                PendingScience += r.Value;
                count++;
                bool core = r.Kind == Study.Core;
                if (core && r.Region == Region.Satellite) Complete("moonReturn");
                if (core && r.Region == Region.LocalWorld) Complete("return");
                if (r.Kind == Study.Orbit && r.Region == Region.Home) Complete("map");
                if ((r.Kind == Study.Ground || r.Kind == Study.Ocean) && r.Region == Region.LocalWorld) Complete("field");
                if (!core && r.Region == Region.DistantWorld) Complete("farReport");
                if (r.Kind == Study.Ocean) Complete("splash");
                if (r.Kind == Study.Ocean && r.Region != Region.Home) Complete("sea");
                if (r.Kind == Study.Transit && r.Region == Region.LocalStar) Complete("spectrum");
                if ((r.Kind == Study.Air || r.Kind == Study.UpperAir) && r.Region != Region.Home) Complete("air");
            }
            if (count == 0) return 0;
            // Once archived, no outstanding copy can generate another payment.
            var archive = reports.Where(r => r.Holder == 0).ToList();
            var keys = new HashSet<string>(archive.Select(r => r.Subject));
            reports.RemoveAll(r => r.Holder != 0 && keys.Contains(r.Subject));
            if (archive.Count(r => r.Kind == Study.Core) >= 3) Complete("cores");
            var surveys = archive.Where(r => r.Kind != Study.Core).ToList();
            var byBody = surveys.GroupBy(r => r.Body).ToList();
            if (byBody.Count >= 4) Complete("atlas");
            if (byBody.Count >= 10 && Has("spectrum")) Complete("grand");
            if (surveys.Where(r => r.Region == Region.Satellite).Select(r => r.Body).Distinct().Count() >= 2) Complete("siblings");
            if (byBody.Any(g => g.Count(r => r.Kind == Study.Ground && r.Biome != "") >= 2)) Complete("contrast");
            if (byBody.Any(g => g.First().Region != Region.Home && g.Any(r => r.Kind == Study.Orbit) &&
                g.Any(r => r.Kind == Study.Ground))) Complete("pair");
            return count;
        }

        internal void Debrief(Action<int> award)
        {
            int amount = PendingScience;
            if (amount <= 0) return;
            // Clear before invoking the game. A science callback may itself
            // complete another objective or request an immediate save.
            PendingScience = 0;
            award(amount);
        }

        // Store independent, versioned lines. Body names are escaped so even
        // third-party names with punctuation round-trip through a ConfigNode.
        internal IEnumerable<string> Save()
        {
            yield return "1|pending|" + PendingScience.ToString(CultureInfo.InvariantCulture);
            if (Practice != PracticeStep.Off)
                yield return "1|practice|" + Practice + "|" + PracticePod.ToString(CultureInfo.InvariantCulture) + "|" +
                    PracticeStart.ToString("R", CultureInfo.InvariantCulture);
            foreach (var goal in Goals)
                if (Has(goal.Id)) yield return "1|goal|" + goal.Id;
            foreach (string id in instruments)
                yield return "1|instrument|" + Uri.EscapeDataString(id);
            foreach (string row in SaveCampaign()) yield return row;
            foreach (var report in reports)
                yield return "1|report|" + report.Region + "|" + report.Kind + "|" +
                    report.Holder.ToString(CultureInfo.InvariantCulture) + "|" + Uri.EscapeDataString(report.Body) + "|" + Uri.EscapeDataString(report.Biome) + "|" + report.AwardBonus.ToString(CultureInfo.InvariantCulture);
        }

        internal static Expedition Restore(IEnumerable<string> rows)
        {
            var result = new Expedition();
            var projects = new HashSet<string>();
            string pin = null;
            foreach (string row in rows)
            {
                if (string.IsNullOrEmpty(row)) continue;
                string[] fields = row.Split('|');
                if (fields.Length < 3 || fields[0] != "1") continue;
                if (fields[1] == "project") projects.Add(fields[2]);
                if (fields[1] == "pin") pin = fields[2];
                if (fields[1] == "grant" && Projects.Any(p => p.Id == fields[2] && p.Grant > 0))
                    result.grants.Add(fields[2]);
                if (fields[1] == "plate") result.LoadPlate(fields);
                int pending;
                if (fields[1] == "pending" && int.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out pending) &&
                    pending >= 0 && pending <= 1000000) result.PendingScience = pending;
                if (fields[1] == "goal" && Goals.Any(g => g.Id == fields[2])) result.completed.Add(fields[2]);
                if (fields[1] == "instrument" && fields[2].Length > 0 && fields[2].Length < 1024 && result.instruments.Count < 4)
                    result.instruments.Add(Uri.UnescapeDataString(fields[2]));
                uint holder;
                double launchHeight;
                if (fields[1] == "practice" && fields.Length == 5 && Enum.IsDefined(typeof(PracticeStep), fields[2]) &&
                    uint.TryParse(fields[3], NumberStyles.None, CultureInfo.InvariantCulture, out holder) &&
                    double.TryParse(fields[4], NumberStyles.Float, CultureInfo.InvariantCulture, out launchHeight) &&
                    !double.IsInfinity(launchHeight) && !double.IsNaN(launchHeight))
                {
                    result.Practice = (PracticeStep)Enum.Parse(typeof(PracticeStep), fields[2]);
                    result.PracticePod = holder;
                    result.PracticeStart = launchHeight;
                }
                if (fields[1] != "report" || fields.Length < 6 || fields.Length > 8 || !Enum.IsDefined(typeof(Region), fields[2]) ||
                    !Enum.IsDefined(typeof(Study), fields[3]) || !uint.TryParse(fields[4], NumberStyles.None, CultureInfo.InvariantCulture, out holder) ||
                    fields[5].Length == 0 || fields[5].Length > 1024) continue;
                var report = new FieldReport
                {
                    Region = (Region)Enum.Parse(typeof(Region), fields[2]),
                    Kind = (Study)Enum.Parse(typeof(Study), fields[3]),
                    Body = Uri.UnescapeDataString(fields[5]),
                    Biome = fields.Length >= 7 ? Uri.UnescapeDataString(fields[6]) : "",
                    Holder = holder
                };
                int bonus;
                if (fields.Length == 8 && holder == 0 && int.TryParse(fields[7], NumberStyles.None,
                    CultureInfo.InvariantCulture, out bonus) && bonus <= 10) report.AwardBonus = bonus;
                if (!result.Known(report.Body, report.Kind, holder, report.Biome)) result.reports.Add(report);
            }
            foreach (var project in Projects) if (projects.Contains(project.Id)) result.Research(project.Id);
            result.PinMission(pin);
            return result;
        }
    }
}
