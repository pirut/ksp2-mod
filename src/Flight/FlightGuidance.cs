using System;
using System.Collections.Generic;

namespace Farbound
{
    // Combine simultaneous engine demand by propellant. A mixed bank can only
    // hold full thrust until its first required mass-bearing resource runs out.
    internal sealed class MixtureBudget
    {
        private struct Feed { internal double Available, Rate; }
        private readonly Dictionary<string, Feed> feeds = new Dictionary<string, Feed>(StringComparer.Ordinal);
        internal void Clear() => feeds.Clear();

        internal void Demand(string name, double rate)
        {
            if (string.IsNullOrEmpty(name) || !(rate > 0) || !DriveMath.Finite(rate)) return;
            Feed feed;
            feeds.TryGetValue(name, out feed);
            feed.Rate += rate;
            feeds[name] = feed;
        }

        internal void Supply(string name, double mass)
        {
            Feed feed;
            if (!(mass > 0) || !DriveMath.Finite(mass) || !feeds.TryGetValue(name, out feed)) return;
            feed.Available += mass;
            feeds[name] = feed;
        }

        internal double Seconds(out string limiting)
        {
            limiting = null;
            double seconds = double.PositiveInfinity;
            foreach (var item in feeds)
            {
                double end = item.Value.Available / item.Value.Rate;
                if (end >= seconds) continue;
                seconds = end;
                limiting = item.Key;
            }
            return DriveMath.Finite(seconds) ? seconds : 0;
        }
    }

    internal struct DescentPlan
    {
        internal double ImpactTime, BrakeHeight, IgnitionTime;
        internal bool CanBrake;
    }

    internal struct NodeEstimate
    {
        internal double Duration, Lead, Propellant, StartAcceleration, EndAcceleration;
    }

    internal static class FlightGuidance
    {
        // Vertical free fall, followed by a constant net braking acceleration.
        // Stable forms avoid subtracting two similar numbers close to touchdown.
        internal static bool Descent(double altitude, double falling, double gravity, double thrustPerMass,
                                     out DescentPlan plan)
        {
            plan = default(DescentPlan);
            if (!(altitude > 0 && falling >= 0 && gravity > 0 && thrustPerMass >= 0) ||
                !DriveMath.Finite(altitude + falling + gravity + thrustPerMass)) return false;
            double impactSpeed = Math.Sqrt(falling * falling + 2 * gravity * altitude);
            plan.ImpactTime = 2 * altitude / (falling + impactSpeed);
            if (thrustPerMass <= gravity) return true;

            double net = thrustPerMass - gravity;
            double ignitionSpeed = impactSpeed * Math.Sqrt(net / thrustPerMass);
            plan.IgnitionTime = (ignitionSpeed - falling) / gravity;
            plan.BrakeHeight = falling * falling / (2 * net);
            plan.CanBrake = true;
            return true;
        }

        internal static bool Node(DriveProfile engine, double deltaV, out NodeEstimate estimate)
        {
            estimate = default(NodeEstimate);
            if (!engine.Ready || !(deltaV > 0) || !DriveMath.Finite(deltaV)) return false;
            double propellant = engine.FuelFor(deltaV);
            if (propellant >= engine.Mass || !(propellant > 0)) return false;
            estimate = new NodeEstimate
            {
                Duration = propellant / engine.Flow,
                // Align the first moment of thrust with the impulsive node.
                Lead = engine.BrakingDistance(deltaV) / deltaV,
                Propellant = propellant,
                StartAcceleration = engine.Force / engine.Mass,
                EndAcceleration = engine.Force / (engine.Mass - propellant)
            };
            return DriveMath.Finite(estimate.Lead + estimate.Duration + estimate.EndAcceleration);
        }

        internal static bool Preview(RailState initial, DriveVector impulse, DriveProfile drive,
                                     double gravity, double floor, double soi, DriveVector[] track)
        {
            NodeEstimate estimate;
            if (track == null || track.Length < 2 || !Node(drive, impulse.Magnitude, out estimate) ||
                estimate.Propellant > drive.Fuel) return false;
            double dt = estimate.Duration / (track.Length - 1);
            track[0] = initial.Position;
            for (int i = 1; i < track.Length; i++)
            {
                DriveStep segment;
                if (DriveMath.Advance(initial, drive, gravity, floor, soi, DriveHeading.Inertial,
                                      impulse, dt, impulse.Magnitude, out segment) != null) return false;
                initial = segment.State;
                track[i] = initial.Position;
                drive = new DriveProfile(drive.Mass - segment.Fuel, drive.Fuel - segment.Fuel,
                                         drive.Force, drive.Flow);
            }
            return true;
        }

        // The vessel is outside now and inside at the next periapsis. Exactly one
        // inbound crossing lies in this interval, including for an outbound ellipse.
        internal static double Entry(double now, double periapsisUT, double radius, Func<double, double> distance)
        {
            if (!(periapsisUT > now && radius > 0 && distance(now) > radius && distance(periapsisUT) < radius))
                return double.NaN;
            double lo = now, hi = periapsisUT;
            for (int i = 0; i < 48 && hi - lo > 0.001; i++)
            {
                double mid = lo + (hi - lo) * 0.5;
                double r = distance(mid);
                if (!DriveMath.Finite(r)) return double.NaN;
                if (r > radius) lo = mid;
                else hi = mid;
            }
            return hi;
        }

        internal static bool MayWarp(double now, double arrival, double boundary, double entry, double burn) =>
            DriveMath.Finite(now) && DriveMath.Finite(arrival) && arrival > now + 2 &&
            !(boundary > now && boundary <= arrival) && !(entry > now && entry <= arrival) &&
            !(burn > now && burn <= arrival);
    }
}
