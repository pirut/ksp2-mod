using System;
using System.Collections.Generic;

namespace Farbound
{
    // Body-relative orbital elements, in metres, seconds and radians. Each
    // stellar system has a separate root so an interstellar path cannot be
    // mistaken for an ordinary transfer within a planetary system.
    internal sealed class TripBody
    {
        internal string Name;
        internal TripBody Parent;
        internal double Mu, Radius, Atmosphere, Soi;
        internal double Axis, Eccentricity, Inclination, Period, Longitude, Epoch;
        internal bool Surface, Home;

        internal double Parking => Atmosphere + Math.Max(10000, Math.Min(50000, Radius * .01));

        internal double Motion => Period > 0 ? 2 * Math.PI / Period : 0;

        internal bool SafeOrbit(double height)
        {
            return Parent != null && Radius > 0 && Mu > 0 && height > Atmosphere &&
                (Soi <= 0 || Radius + height < Soi) && TripMath.Finite(Radius + height + Mu);
        }

        internal bool NearCircular => Eccentricity >= 0 && Eccentricity < .15 &&
            Math.Abs(Inclination) <= 10 * Math.PI / 180 && Motion > 0 &&
            TripMath.Finite(Motion + Longitude + Epoch);
    }

    internal sealed class TripStop
    {
        internal readonly TripBody Body;
        internal readonly double Height;
        internal double Ascent, Descent, Stay;
        internal bool OnGround, AtmosphericEntry;

        internal TripStop(TripBody body, double height)
        {
            Body = body;
            Height = height;
        }
    }

    internal sealed class TripLeg
    {
        internal TripStop From, To;
        internal double Depart, Capture, Coast, Wait, Phase, DepartureTime;
        internal bool Window, Rough;
        internal double Burns => Depart + Capture + (From.OnGround ? From.Ascent : 0) +
            (To.OnGround ? To.Descent : 0);
    }

    internal sealed class TripEstimate
    {
        internal readonly List<TripLeg> Legs = new List<TripLeg>();
        internal double Burns, Time, Budget;
        internal string Error;
    }

    internal static class TripMath
    {
        internal const double Day = 21600;
        private const double Tau = 2 * Math.PI;
        internal static bool Finite(double n) => !double.IsNaN(n) && !double.IsInfinity(n);
        private static double Wrap(double angle) => (angle % Tau + Tau) % Tau;

        // The two impulses for a coplanar transfer between circular orbits.
        // At a satellite these are the satellite-relative excess velocities.
        private static double SpeedChange(double mu, double here, double there)
        {
            return Math.Sqrt(mu / here) * Math.Abs(Math.Sqrt(2 * there / (here + there)) - 1);
        }

        private static double LocalBurn(TripStop stop, TripBody primary, double excess)
        {
            if (stop.Body == primary) return excess;
            double speedSquared = stop.Body.Mu / (stop.Body.Radius + stop.Height);
            return Math.Sqrt(excess * excess + 2 * speedSquared) - Math.Sqrt(speedSquared);
        }

        internal static double GroundBurn(TripBody body, double height, bool launch)
        {
            if (!body.Surface || !body.SafeOrbit(height)) return 0;
            // An editable starting allowance for a stock home-world launch or
            // parachute recovery. Other worlds default to powered maneuvers.
            double surface = body.Radius, orbit = surface + height;
            if (body.Home && body.Atmosphere > 0 && Math.Abs(surface - 600000) < 1)
            {
                double low = surface + 80000;
                double extra = orbit > low ? SpeedChange(body.Mu, low, orbit) + SpeedChange(body.Mu, orbit, low) : 0;
                return (launch ? 3400 : 150) + Math.Ceiling(extra);
            }
            double brake = Math.Sqrt(body.Mu / surface) * Math.Sqrt(2 * orbit / (surface + orbit));
            double ideal = brake + SpeedChange(body.Mu, orbit, surface);
            double factor = body.Atmosphere > 0 && launch ? 1.4 : 1.1;
            return Math.Ceiling(ideal * factor / 5) * 5;
        }

        private static List<TripBody> Chain(TripBody body)
        {
            var chain = new List<TripBody>();
            while (body != null)
            {
                if (chain.Contains(body)) return null;
                chain.Add(body);
                body = body.Parent;
            }
            return chain;
        }

        // Circularize at intermediate parents. A moon-to-planet transfer that
        // crosses stellar orbits therefore includes both a local and a solar leg.
        private static bool Connect(TripEstimate result, TripStop from, TripStop to, double ut)
        {
            if (from.Body == to.Body)
            {
                result.Error = "Choose different bodies for consecutive stops.";
                return false;
            }
            List<TripBody> a = Chain(from.Body), b = Chain(to.Body);
            if (a == null || b == null || a[a.Count - 1] != b[b.Count - 1])
            {
                result.Error = "Choose stops around one star. Use Drives for interstellar travel.";
                return false;
            }

            int i = a.Count - 1, j = b.Count - 1;
            while (i > 0 && j > 0 && a[i - 1] == b[j - 1]) { --i; --j; }
            var path = new List<TripStop> { from };
            for (int k = 1; k < i; k++) path.Add(new TripStop(a[k], a[k].Parking));
            for (int k = j - 1; k > 0; k--) path.Add(new TripStop(b[k], b[k].Parking));
            path.Add(to);

            for (int k = 1; k < path.Count; k++)
            {
                TripStop start = path[k - 1], end = path[k];
                TripBody x = start.Body, y = end.Body;
                TripBody primary = y.Parent == x ? x : x.Parent;
                if (primary == null || (y != primary && y.Parent != primary) ||
                    !(primary.Mu > 0) || !x.SafeOrbit(start.Height) || !y.SafeOrbit(end.Height))
                {
                    result.Error = "A parking orbit is below the atmosphere, beyond the sphere of influence or unavailable.";
                    return false;
                }
                bool siblings = x != primary && y != primary;
                double r1 = x == primary ? x.Radius + start.Height : x.Axis;
                double r2 = y == primary ? y.Radius + end.Height : y.Axis;
                if (!(r1 > 0 && r2 > 0) || Math.Abs(r1 - r2) < 1 || !Finite(r1 + r2))
                {
                    result.Error = "These orbit sizes do not support a two-burn transfer estimate.";
                    return false;
                }
                double halfAxis = (r1 + r2) / 2;
                var leg = new TripLeg
                {
                    From = start, To = end,
                    Depart = LocalBurn(start, primary, SpeedChange(primary.Mu, r1, r2)),
                    Capture = end.AtmosphericEntry ? 0 : LocalBurn(end, primary, SpeedChange(primary.Mu, r2, r1)),
                    Coast = Math.PI * Math.Sqrt(halfAxis * halfAxis * halfAxis / primary.Mu),
                    Rough = (x != primary && !x.NearCircular) || (y != primary && !y.NearCircular)
                };
                // A parking orbit's phase is under the pilot's control. Only
                // estimate dates for two bodies orbiting the same primary.
                double relativeRate = y.Motion - x.Motion;
                if (siblings && !leg.Rough && Math.Abs(relativeRate) > 1e-15)
                {
                    double time = ut + result.Time;
                    double actual = y.Longitude + y.Motion * (time - y.Epoch)
                        - x.Longitude - x.Motion * (time - x.Epoch);
                    double required = Math.PI - y.Motion * leg.Coast;
                    double sweep = Wrap((required - actual) * Math.Sign(relativeRate));
                    leg.Window = true;
                    leg.Phase = (Wrap(required + Math.PI) - Math.PI) * 180 / Math.PI;
                    leg.Wait = sweep > Tau - 1e-9 || sweep < 1e-9 ? 0 : sweep / Math.Abs(relativeRate);
                }
                leg.DepartureTime = ut + result.Time + leg.Wait;
                if (!Finite(leg.Burns + leg.Coast + leg.Wait + leg.DepartureTime))
                {
                    result.Error = "The orbital elements are unavailable. Select another destination.";
                    return false;
                }
                result.Legs.Add(leg);
                result.Burns += leg.Burns;
                result.Time += leg.Wait + leg.Coast;
            }
            return true;
        }

        internal static TripEstimate Plan(IList<TripStop> stops, bool roundTrip, double ut, double reserve)
        {
            var result = new TripEstimate();
            if (stops == null || stops.Count < 2 || !(reserve >= 0) || !Finite(ut + reserve))
            {
                result.Error = "Select an origin and destination and a non-negative reserve.";
                return result;
            }
            foreach (TripStop stop in stops)
            {
                if (stop == null || stop.Body == null || !stop.Body.SafeOrbit(stop.Height) ||
                    (stop.AtmosphericEntry && (!stop.OnGround || !(stop.Body.Atmosphere > 0))) ||
                    stop.Stay < 0 || (stop.OnGround && (!stop.Body.Surface || stop.Ascent < 0 || stop.Descent < 0)) ||
                    !Finite(stop.Ascent + stop.Descent + stop.Stay))
                {
                    result.Error = "Check altitude, surface availability, burn allowances and stop duration.";
                    return result;
                }
            }
            bool addReturn = roundTrip && stops[0].Body != stops[stops.Count - 1].Body;
            for (int i = 1; i < stops.Count + (addReturn ? 1 : 0); ++i)
            {
                TripStop departure = stops[i - 1], arrival = stops[i % stops.Count];
                result.Time += departure.Stay;
                if (!Connect(result, departure, arrival, ut)) return result;
            }
            result.Budget = result.Burns * (1 + reserve);
            if (!Finite(result.Budget + result.Time)) result.Error = "Check the trip inputs.";
            return result;
        }
    }
}
