using System;

namespace Farbound
{
    // Spherical geometry in planet-fixed coordinates. Range is a ground-track
    // distance, never a line-of-sight range from the spacecraft.
    internal struct SitePosition
    {
        internal readonly double Latitude, Longitude;

        internal SitePosition(double latitude, double longitude)
        {
            Latitude = latitude;
            Longitude = ((longitude + 180) % 360 + 360) % 360 - 180;
        }

        internal double Distance(double latitude, double longitude, double radius, out double bearing)
        {
            bearing = double.NaN;
            if (!(radius > 0) || Math.Abs(latitude) > 90 || Math.Abs(Latitude) > 90) return double.NaN;
            const double rad = Math.PI / 180;
            double p = latitude * rad, q = Latitude * rad, d = (Longitude - longitude) * rad;
            double x = Math.Cos(p) * Math.Sin(q) - Math.Sin(p) * Math.Cos(q) * Math.Cos(d);
            double y = Math.Cos(q) * Math.Sin(d);
            double z = Math.Sin(p) * Math.Sin(q) + Math.Cos(p) * Math.Cos(q) * Math.Cos(d);
            double length = Math.Sqrt(x * x + y * y);
            // A unique course does not exist at the destination or its antipode.
            if (length > 1e-12) bearing = (Math.Atan2(y, x) / rad + 360) % 360;
            return radius * Math.Atan2(length, z);
        }
    }

    internal sealed class FieldSite
    {
        internal readonly string Body, Title, Biome, Question, Finding;
        internal readonly SitePosition Target;
        internal readonly double Range;
        internal bool Geological { get { return Biome.Length > 0; } }

        private FieldSite(string body, string title, string biome, double latitude, double longitude,
            double radiusKm, string question, string finding)
        {
            Body = body;
            Title = title;
            Biome = biome;
            Target = new SitePosition(latitude, longitude);
            Range = radiusKm * 1000;
            Question = question;
            Finding = finding;
        }

        // Stock locations are virtual research zones. No new terrain is placed.
        // Geological targets correspond to the Farbound biome masks.
        // Aim at the western arm of Harbor Crescent rather than its lagoon.
        internal static readonly FieldSite[] Catalog =
        {
            new FieldSite("Kerbin", "Coastal baseline", "", 0, -72, 9,
                "Can a short trip reveal the curvature of your home planet?",
                "A 600 km radius gives about 10.47 km per degree at the equator. Compare your ground track to the longitude change from the launch site."),
            new FieldSite("Mun", "The short horizon", "", 3, 31, 8,
                "How far away can a rover on level terrain still see the lander?",
                "For eye height h and radius R, the horizon lies about sqrt(2Rh) away. At two metres on this moon that is under a kilometre. A relay can see beyond it."),
            new FieldSite("Minmus", "Pendulum station", "", -8, 98, 4,
                "What happens to a pendulum when local gravity is weak?",
                "The period scales with the inverse square root of surface gravity. The same laboratory pendulum ticks much more slowly here than at home."),
            new FieldSite("Duna", "Red canopy", "", -24, -57, 12,
                "Why can a wide parachute still leave a lander descending quickly?",
                "For fixed mass, drag coefficient and canopy area, terminal speed scales as the square root of gravity divided by air density. Thin air can outweigh the benefit of weak gravity."),
            new FieldSite("Eve", "Pressure line", "", 14, 75, 18,
                "Why does a high launch site save more than the climb itself?",
                "An engine draws less thrust from a nozzle when the outside pressure is high. Starting above the dense lower air can improve both thrust and drag losses."),
            new FieldSite("Laythe", "Island sounding", "", 12, -142, 16,
                "What makes a craft float higher when it burns propellant?",
                "The hull displaces a mass of liquid equal to its own mass. Less fuel means less submerged volume. A changing centre of mass can still roll the craft."),
            new FieldSite("Eeloo", "Pale meridian", "", 71, 139, 10,
                "Why do meridians look crowded on the polar approach?",
                "The distance per degree of longitude shrinks with the cosine of latitude. At 71 degrees it is about a third of its equatorial value. Trust the ground range."),
            new FieldSite("Silex", "Triplet Vents", "TripletVents", -28, 24, 0,
                "Do the three pits share a buried source?",
                "A mass deficit connecting several pits would support a shared cavity. Compare orbital gravity over the saddle and the outer rims before assigning a single origin."),
            new FieldSite("Nerine", "Harbor Crescent", "HarborCrescent", 17, -41.5, 0,
                "How can a pebble stay afloat in the sheltered lagoon?",
                "Trapped gas lowers the bulk density of porous rock. Water entering connected pores can make it sink. The buoyancy of a fresh specimen may change on the journey home."),
            new FieldSite("Spindle", "Nine Steps", "NineSteps", 22, 107, 0,
                "Can several terraces preserve a record of repeated uplift?",
                "A distinct sand layer repeated along several ledges makes a useful marker. Compare its height on both sides of each step to test whether the ground moved as a unit."),
            new FieldSite("Orisca", "Compass Pan", "CompassPan", -28, -68, 0,
                "What can a dry salt bed tell us about past water?",
                "A gravel layer records flow strong enough to move stones. Salt above it suggests a later quiet basin where evaporation concentrated dissolved minerals."),
            new FieldSite("Ravel", "Frost Star", "FrostStar", -43, -23, 0,
                "Are the six bright rays ridges or a thin cover of fresh ice?",
                "A smooth gravity profile below a bright ray favours a thin surface layer. Check whether the brightest grains spread outward from the same impact centre."),
            new FieldSite("Kest", "Twin Chimneys", "TwinChimneys", 27, -128, 0,
                "Did the two peaks grow upward, or did their surroundings wear away?",
                "A harder vein can outlast the softer material surrounding it. Matching dense cores in both peaks would help explain why these two columns survived."),
            new FieldSite("Ferrune", "Anvil Steps", "AnvilSteps", 18, 56, 0,
                "Why are the dark plates on the sunny slope split into blocks?",
                "A hot surface expands against a cooler interior. Repeated heating and cooling can propagate small cracks across metal-rich rock, even on an airless world."),
            new FieldSite("Cairndel", "Mirror Fan", "MirrorFan", -35, -66, 0,
                "How could ejecta collect so close to the rim?",
                "A fragment leaving level ground at 45 degrees travels roughly speed squared divided by gravity. The same small impact spreads material over a much shorter distance in this strong gravity."),
            new FieldSite("Mysa", "Broken Loom", "BrokenLoom", -12, 117, 0,
                "Can the companion stretch the ground along a preferred direction?",
                "Tidal acceleration across a world scales with the companion's mass divided by separation cubed. Compare the fracture directions with the line joining the two centres."),
            new FieldSite("Tirin", "Pearl Gates", "PearlGates", 24, -134, 0,
                "Why might frost survive under the arching rims?",
                "A wall can interrupt direct sunlight. A cool shaded floor loses volatile molecules more slowly than the exposed rim. Compare the brightness of slopes facing opposite directions.")
        };

        internal static FieldSite For(string body)
        {
            return Array.Find(Catalog, site => site.Body == body);
        }

        private bool Matches(string biome)
        {
            return Geological && string.Equals((biome ?? "").Replace(" ", ""), Biome, StringComparison.OrdinalIgnoreCase);
        }

        internal bool Contains(FlightReading f)
        {
            if (!f.Surface || f.Body != Body) return false;
            if (Geological) return !f.Splash && Matches(f.Biome);
            double bearing;
            return Target.Distance(f.Latitude, f.Longitude, f.Radius, out bearing) <= Range;
        }

        internal SitePosition? Locate(Func<double, double, string> biomeAt)
        {
            if (!Geological) return Target;
            // Kopernicus and other providers can rotate or mirror equirectangular
            // maps. Resolve once, on demand, using the game's own science lookup.
            // Never advertise a pin that does not actually have the target biome.
            if (biomeAt == null) return null;
            for (int flip = 0; flip < 2; flip++)
            {
                double lat = flip == 0 ? Target.Latitude : -Target.Latitude;
                for (int quarter = 0; quarter < 4; quarter++)
                {
                    for (int sign = 1; sign >= -1; sign -= 2)
                    {
                        var position = new SitePosition(lat, sign * Target.Longitude + quarter * 90);
                        if (Matches(biomeAt(lat, position.Longitude))) return position;
                    }
                }
                // A coarse sweep covers arbitrary prime meridians. Never use
                // this as a per-frame operation. The narrowest arc is > 2 deg.
                for (int lon = -180; lon < 180; lon++)
                {
                    if (!Matches(biomeAt(lat, lon))) continue;
                    int right = lon;
                    while (right < lon + 16 && Matches(biomeAt(lat, new SitePosition(lat, right + 1).Longitude))) right++;
                    return new SitePosition(lat, (lon + right) / 2);
                }
            }
            return null;
        }
    }
}
