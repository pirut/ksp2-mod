using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Farbound
{
    internal sealed class FieldProject
    {
        internal readonly string Id, Name, Description;
        internal readonly int Tier, Cost, Grant;

        internal FieldProject(string id, int tier, int cost, string name, string description, int grant = 0)
        {
            Id = id;
            Tier = tier;
            Cost = cost;
            Name = name;
            Description = description;
            Grant = grant;
        }
    }

    internal sealed class SkyRecord
    {
        internal Guid Id;
        internal string Name;
        internal double Start, Range, End, FinalRange;
        internal bool Paired { get { return End > Start; } }
        internal double RangeRate { get { return Paired ? (FinalRange - Range) / (End - Start) : 0; } }
    }

    internal sealed partial class Expedition
    {
        internal static readonly FieldProject[] Projects =
        {
            new FieldProject("pulse", 1, 1, "Pulse sampler", "Run a field survey on 5 EC instead of 8."),
            new FieldProject("reference", 1, 2, "Calibration tables", "Earn 2 extra base science for every new air, ground or water report."),
            new FieldProject("corer", 2, 3, "Lightweight corer", "Take a core on 6 EC and investigate a field site on 7 EC."),
            new FieldProject("optics", 2, 3, "Long exposure", "Reduce a telescope exposure to 9 EC. Earn 2 extra base science per new orbital mosaic."),
            new FieldProject("press", 3, 4, "Pilot foundry", "Claim 18 construction kits at one nearby online settlement. Enough to build a first foundry.", 18),
            new FieldProject("lab", 3, 5, "Petrology lab", "Earn 6 extra base science for each newly archived field site or returned core."),
            new FieldProject("reserves", 4, 6, "Depot reserve", "Claim 200 propellant units at one nearby online settlement. Put them into route service.", 200),
            new FieldProject("atlas", 4, 7, "Deep survey network", "Locate field sites before arriving in orbit. Gain 4 extra base science on new distant-system reports.")
        };

        private readonly HashSet<string> research = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> grants = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<SkyRecord> sky = new List<SkyRecord>();
        internal const int MaxPlates = 8;
        internal const double ExposureInterval = 600;
        internal ExpeditionGoal Pinned { get; private set; }
        internal IEnumerable<SkyRecord> Sky { get { return sky; } }
        internal int Earned { get { return Count + reports.Count(r => r.Holder == 0) + sky.Count(r => r.Paired); } }
        internal int Credits { get { return Earned - Projects.Where(p => Researched(p.Id)).Sum(p => p.Cost); } }
        internal bool Researched(string id) { return research.Contains(id); }
        internal bool Claimed(string id) { return grants.Contains(id); }

        internal string TierBarrier(int tier)
        {
            if (tier <= 1) return "";
            if (!Projects.Any(p => p.Tier == tier - 1 && Researched(p.Id)))
                return "Complete one project in tier " + (tier - 1) + ".";
            if (tier == 2 && !Has("orbit")) return "Put a vessel in a stable orbit around home.";
            if (tier == 3 && !reports.Any(r => r.Holder == 0 && r.Region != Region.Home && r.Kind != Study.Core))
                return "Archive a survey beyond home. A moon works.";
            if (tier == 4 && !Has("atlas") && !Has("planet") && !Has("far"))
                return "Map four bodies, orbit another planet or reach another star.";
            return "";
        }

        internal bool Research(string id)
        {
            var project = Array.Find(Projects, p => p.Id == id);
            return project != null && !Researched(id) && TierBarrier(project.Tier) == "" &&
                Credits >= project.Cost && research.Add(id);
        }

        // Each grant is a single indivisible delivery. Only the local game
        // adapter can supply a destination, after checking active vessel rights.
        internal bool Claim(string id, double room, Action<int> deliver)
        {
            var project = Array.Find(Projects, p => p.Id == id);
            if (project == null || project.Grant <= 0 || !Researched(id) || !(room >= project.Grant) ||
                deliver == null || !grants.Add(id)) return false;
            deliver(project.Grant);
            return true;
        }

        internal double Power(Study kind)
        {
            if (kind == Study.Site) return Researched("corer") ? 7 : SitePower;
            if (kind == Study.Core) return Researched("corer") ? 6 : CorePower;
            return Researched("pulse") ? 5 : SurveyPower;
        }

        internal int Bonus(Study kind, Region region)
        {
            int points = Researched("atlas") && (region == Region.DistantStar || region == Region.DistantWorld) ? 4 : 0;
            if (Researched("reference") && (kind == Study.Air || kind == Study.UpperAir || kind == Study.Ground || kind == Study.Ocean))
                points += 2;
            if (Researched("optics") && kind == Study.Orbit) points += 2;
            if (Researched("lab") && (kind == Study.Core || kind == Study.Site)) points += 6;
            return points;
        }

        internal void PinMission(string id)
        {
            Pinned = Array.Find(Goals, g => g.Id == id && !Has(id));
        }

        internal string PinText(FlightReading f)
        {
            if (Pinned == null) return "";
            string progress = Progress(Pinned.Id);
            if (progress.Length != 0 || f == null) return progress.Length == 0 ? Pinned.Task : progress;
            switch (Pinned.Id)
            {
                case "lift": return "Altitude " + f.Altitude.ToString("N0") + " / 1,000 m above sea level";
                case "space": return "Climb another " + Math.Max(0, Math.Max(1000, f.Atmosphere) - f.Altitude).ToString("N0") + " m above home.";
                case "orbit":
                case "planet":
                case "capture":
                    if (f.Star) return "Set the next world as your target in Atlas.";
                    if (f.Surface) return "Launch and raise apoapsis above the atmosphere.";
                    return f.Body + "   /   Periapsis " + (f.Periapsis / 1000).ToString("N1") +
                           " km. Clear " + (f.Atmosphere / 1000).ToString("N1") + " km in a closed orbit.";
                case "map": return !f.Home || !f.BoundOrbit ? "Reach a closed orbit over home." :
                    f.Linked ? "Collect an orbital mosaic in Field lab." : "Store the mosaic, then restore the home link.";
                case "moonReturn":
                case "return":
                    var origin = Pinned.Id == "moonReturn" ? Region.Satellite : Region.LocalWorld;
                    var sample = reports.Find(r => r.Holder > 0 && r.Region == origin && r.Kind == Study.Core);
                    if (sample != null) return "Return the " + sample.Body + " core in part #" + sample.Holder + " to home.";
                    return f.Region != origin ? Pinned.Task : f.CanSample ? "Take a core in Field lab." : "Land on dry ground.";
                case "polar": return "Current latitude " + f.Latitude.ToString("0.0") + " deg. Cross either 80 deg parallel in orbit.";
                case "crew": return f.Crew + " / 3 crew   /   " + (f.BoundOrbit ? "In orbit" : "Reach a stable orbit");
                case "sync": return "Period " + f.Period.ToString("N0") + " / " + f.Day.ToString("N0") + " s, tilt " + f.Inclination.ToString("0.0") + " deg, e " + f.Eccentricity.ToString("0.000");
                case "wings": return "Winged flight   /   " + f.GroundSpeed.ToString("0") + " m/s   /   " + f.VerticalSpeed.ToString("+0.0;-0.0;0.0") + " m/s vertical";
                case "close": return "Photograph a tracked object, then approach to 2 km at less than 20 m/s.";
                case "plates": return sky.Count == 0 ? "Fly a Ruler or Sentinel in orbit. Open the Telescope tab." :
                    "Return to Telescope for a second reading of " + sky[0].Name + ".";
                default: return Pinned.Task;
            }
        }

        internal void Docked() { Complete("docked"); }

        internal void Stations(bool surface, bool orbit, bool yard, bool delivered)
        {
            if (surface) Complete("hearth");
            if (orbit) Complete("station");
            if (yard) Complete("yard");
            if (delivered) Complete("line");
        }

        internal int ExposureCost { get { return Researched("optics") ? 9 : 18; } }

        internal bool Expose(Guid id, string name, double ut, double distance, Func<double, bool> debit)
        {
            if (id == Guid.Empty || !(ut >= 0 && ut < 1e16 && distance > 0 && distance < 1e25)) return false;
            var plate = sky.Find(r => r.Id == id);
            if (plate == null)
            {
                if (sky.Count >= MaxPlates || !debit(ExposureCost)) return false;
                string key = new string((name ?? "").Where(c => char.IsLetterOrDigit(c) || c == ' ' || c == '-').Take(52).ToArray()).Trim();
                sky.Add(new SkyRecord { Id = id, Name = key == "" ? "Moving object" : key, Start = ut, Range = distance });
                return true;
            }
            if (plate.Paired || ut < plate.Start + ExposureInterval || !debit(ExposureCost)) return false;
            plate.End = ut;
            plate.FinalRange = distance;
            PendingScience += 10;
            Complete("plates");
            return true;
        }

        internal bool Discard(Guid id) { return sky.RemoveAll(r => r.Id == id && !r.Paired) == 1; }

        internal void PassObject(Guid id, double distance, double relativeSpeed)
        {
            if (distance >= 0 && distance <= 2000 && relativeSpeed >= 0 && relativeSpeed < 20 &&
                sky.Any(r => r.Paired && r.Id == id)) Complete("close");
        }

        internal static bool Occluded(double separation, double axial, double perpendicularSquared, double radius)
        {
            return axial > 0 && axial < separation && perpendicularSquared < radius * radius;
        }

        private IEnumerable<string> SaveCampaign()
        {
            if (Pinned != null) yield return "1|pin|" + Pinned.Id;
            foreach (var p in Projects)
            {
                if (Researched(p.Id)) yield return "1|project|" + p.Id;
                if (Claimed(p.Id)) yield return "1|grant|" + p.Id;
            }
            foreach (var plate in sky)
                yield return string.Join("|", "1", "plate", plate.Id.ToString("N"), Uri.EscapeDataString(plate.Name),
                    plate.Start.ToString("R", CultureInfo.InvariantCulture), plate.Range.ToString("R", CultureInfo.InvariantCulture),
                    plate.End.ToString("R", CultureInfo.InvariantCulture), plate.FinalRange.ToString("R", CultureInfo.InvariantCulture));
        }

        private void LoadPlate(string[] data)
        {
            Guid id;
            double start, range, end, final;
            var culture = CultureInfo.InvariantCulture;
            if (sky.Count >= MaxPlates || data.Length != 8 || !Guid.TryParseExact(data[2], "N", out id) ||
                id == Guid.Empty || sky.Any(r => r.Id == id) || data[3].Length > 1024 ||
                !double.TryParse(data[4], NumberStyles.Float, culture, out start) || !(start >= 0 && start < 1e16) ||
                !double.TryParse(data[5], NumberStyles.Float, culture, out range) || !(range > 0 && range < 1e25) ||
                !double.TryParse(data[6], NumberStyles.Float, culture, out end) ||
                !double.TryParse(data[7], NumberStyles.Float, culture, out final) ||
                !(end == 0 && final == 0 || end >= start + ExposureInterval && end < 1e16 && final > 0 && final < 1e25)) return;
            sky.Add(new SkyRecord { Id = id, Name = Uri.UnescapeDataString(data[3]), Start = start, Range = range, End = end, FinalRange = final });
        }
    }
}
