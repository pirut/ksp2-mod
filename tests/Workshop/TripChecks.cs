using System;
using Farbound;

internal static partial class Program
{
    private static TripBody Body(string name, double mu, double radius, double atmo, TripBody parent, double axis)
    {
        return new TripBody
        {
            Name = name, Mu = mu, Radius = radius, Atmosphere = atmo, Home = name == "Kerbin",
            Parent = parent, Axis = axis, Surface = parent != null, Soi = 8e7, Epoch = 0,
            Inclination = 0, Eccentricity = 0, Longitude = 0,
            Period = parent == null ? 0 : 2 * Math.PI * Math.Sqrt(axis * axis * axis / parent.Mu)
        };
    }

    private static TripStop Park(TripBody b) => new TripStop(b, b.Parking);
    private static TripEstimate Route(params TripBody[] bodies) =>
        TripMath.Plan(Array.ConvertAll(bodies, Park), false, 0, 0);

    private static void TripChecks()
    {
        var sun = Body("Sun", 1.1723328e18, 261600000, 0, null, 0);
        var kerbin = Body("Kerbin", 3.5316e12, 600000, 70000, sun, 13599840256);
        var mun = Body("Mun", 6.5138398e10, 200000, 0, kerbin, 12e6);
        var minmus = Body("Minmus", 1.7658e9, 60000, 0, kerbin, 47e6);
        var duna = Body("Duna", 3.0136321e11, 320000, 50000, sun, 20726155264);
        var ike = Body("Ike", 1.85684e10, 130000, 0, duna, 3200000);
        Near(kerbin.Parking, 80000, .1, "Kerbin altitude");
        Near(mun.Parking, 10000, .1, "Airless altitude");
        Near(TripMath.GroundBurn(kerbin, kerbin.Parking, true), 3400, 0, "Kerbin ascent");
        Near(TripMath.GroundBurn(kerbin, kerbin.Parking, false), 150, 0, "Parachute budget");
        double descent = TripMath.GroundBurn(mun, mun.Parking, false);
        Check(descent > 600 && descent < 700, "Mun powered landing allowance");

        TripEstimate local = Route(kerbin, mun);
        Check(local.Error == null && local.Legs.Count == 1, "Direct moon route");
        Near(local.Legs[0].Depart, 856, 2, "Kerbin to Mun ejection");
        Near(local.Legs[0].Capture, 311, 2, "Mun capture");
        Near(local.Time, 26687, 10, "Mun transit");
        Check(!local.Legs[0].Window, "No fixed parking orbit window");
        TripEstimate reverse = Route(mun, kerbin);
        Near(reverse.Legs[0].Depart, local.Legs[0].Capture, 1e-6, "Departure and capture symmetry");
        Near(reverse.Legs[0].Capture, local.Legs[0].Depart, 1e-6, "Reverse capture");
        Near(Route(mun, minmus).Burns, 330, 2, "Sibling moon route");

        TripEstimate planets = Route(kerbin, duna);
        TripLeg transfer = planets.Legs[0];
        Check(transfer.Window && !transfer.Rough && transfer.Wait > 0, "Sibling planet window");
        Near(transfer.Depart, 1072, 2, "Duna departure");
        Near(transfer.Capture, 616, 2, "Duna powered capture");
        Near(transfer.Coast / TripMath.Day, 302, 1, "Circular transfer time");
        Near(transfer.Phase, 44.36, .1, "Duna lead angle");
        double synodic = 2 * Math.PI / Math.Abs(duna.Motion - kerbin.Motion);
        Check(transfer.Wait < synodic, "Wait is inside a synodic cycle");
        double phaseError = (duna.Motion - kerbin.Motion) * transfer.Wait + duna.Motion * transfer.Coast - Math.PI;
        Near(Math.IEEERemainder(phaseError, 2 * Math.PI), 0, 1e-8, "Arrival alignment");

        duna.Epoch = 8333;
        duna.Longitude = transfer.Phase * Math.PI / 180 + duna.Epoch * duna.Motion;
        Near(Route(kerbin, duna).Legs[0].Wait, 0, 1e-4, "Aligned phase at a nonzero orbit epoch");
        var outbound = Park(kerbin);
        var visitor = Park(duna);
        visitor.Stay = 10000;
        TripEstimate round = TripMath.Plan(new[] { outbound, visitor }, true, 0, .1);
        Near(round.Budget, 2.2 * planets.Burns, 1e-5, "Round trip and reserve");
        Check(round.Legs.Count == 2 && round.Legs[1].Phase < 0, "Return phase behind");
        double leave = transfer.Coast + visitor.Stay + round.Legs[1].Wait;
        double returnError = kerbin.Motion * (leave + transfer.Coast)
            - duna.Longitude - duna.Motion * (leave - duna.Epoch) - Math.PI;
        Near(Math.IEEERemainder(returnError, 2 * Math.PI), 0, 1e-8, "Wait evolves through coast and stay");
        Near(round.Time, leave + transfer.Coast, 1e-5, "Stay charged exactly once");
        Near(round.Legs[1].DepartureTime, leave, 1e-5, "Return departure timestamp");
        Check(TripMath.GroundBurn(kerbin, 500000, true) > 3400, "Higher launch target includes extra burns");
        var shifted = TripMath.Plan(new[] { outbound, visitor }, false, 30, 0);
        Near(shifted.Legs[0].DepartureTime, synodic, 1e-5, "Missed departure uses next alignment");

        var start = Park(kerbin);
        var end = Park(mun);
        start.OnGround = end.OnGround = true;
        start.Ascent = 3400; start.Descent = 150;
        end.Ascent = 600; end.Descent = 615;
        start.Stay = 120; end.Stay = 970;
        var lunar = TripMath.Plan(new[] { start, end }, true, 1e6, 0);
        Near(lunar.Burns, 2 * local.Burns + 4765, 1e-5, "Each surface burn counted exactly once");
        Near(lunar.Time, 2 * local.Time + 1090, 1e-5, "Dwell and delay");
        var closed = TripMath.Plan(new[] { start, end, start }, true, 1e6, 0);
        Near(closed.Burns, lunar.Burns, 1e-5, "Manual return does not create another leg");
        start.AtmosphericEntry = true;
        var direct = TripMath.Plan(new[] { start, end }, true, 1e6, 0);
        Near(direct.Burns, lunar.Burns - reverse.Legs[0].Capture, 1e-5, "Direct entry skips capture only");
        start.AtmosphericEntry = false;
        end.AtmosphericEntry = true;
        Check(TripMath.Plan(new[] { start, end }, false, 0, 0).Error != null, "No direct entry on airless body");
        end.AtmosphericEntry = false;

        TripEstimate moons = Route(mun, ike);
        Check(moons.Legs.Count == 3 && moons.Legs[1].From.Body == kerbin && moons.Legs[1].To.Body == duna,
            "Intermediate parking orbits included");
        Near(moons.Burns, local.Burns + planets.Burns + Route(duna, ike).Burns, 1e-5, "Interplanetary moon chain");
        Near(Route(mun, kerbin, duna, ike).Burns, moons.Burns, 1e-5, "Explicit vs implicit parking");
        Check(Route(mun, mun).Error != null, "Reject duplicate stops");
        Check(TripMath.Plan(new[] { start }, false, 0, 0).Error != null, "Reject missing destination");
        Check(TripMath.Plan(new[] { new TripStop(kerbin, 70000), end }, false, 0, 0).Error != null,
            "Reject atmosphere grazing");
        Check(TripMath.Plan(new[] { start, new TripStop(mun, mun.Soi) }, false, 0, 0).Error != null,
            "Reject orbit beyond influence");
        Check(TripMath.Plan(new[] { start, end }, false, double.NaN, 0).Error != null, "Reject invalid UT");
        Check(TripMath.Plan(new[] { start, end }, false, 0, -1).Error != null, "Reject negative reserve");
        duna.Eccentricity = .25;
        Check(Route(kerbin, duna).Legs[0].Rough && !Route(kerbin, duna).Legs[0].Window, "No eccentric window");
        duna.Eccentricity = 0;
        duna.Inclination = Math.PI / 3;
        Check(!Route(kerbin, duna).Legs[0].Window, "No inclined window");
        duna.Surface = false;
        visitor.OnGround = true;
        Check(TripMath.Plan(new[] { start, visitor }, false, 0, 0).Error != null, "No gas-giant landing");
        var star = Body("Far", 1e18, 2e8, 0, null, 0);
        var alien = Body("Alien", 3.5e12, 600000, 0, star, 12e9);
        Check(Route(kerbin, alien).Error != null, "No interstellar Hohmann");
        alien.Parent = alien;
        Check(Route(kerbin, alien).Error != null, "Invalid parent cycle");
    }
}
