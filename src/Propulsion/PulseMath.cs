using System;
using System.Collections.Generic;

namespace Farbound
{
    internal readonly struct PulseProfile
    {
        internal const double CellMass = 0.002;
        internal readonly double Mass;
        internal readonly int Cells, Engines;
        internal readonly bool Economy;
        internal double Interval => Economy ? 32 : 12;
        internal double Exhaust => Economy ? 1500000 : 900000;
        internal int Available => Engines > 0 ? Cells / Engines : 0;
        internal bool Ready => Available > 0 && DriveMath.Finite(Mass) && Mass > Cells * CellMass;

        internal PulseProfile(double mass, int cells, int engines, bool economy)
        {
            Mass = mass;
            Cells = cells;
            Engines = engines;
            Economy = economy;
        }

        internal double Cost(int beats) => CellMass * Engines * beats;
        internal double DeltaV(int beats) => Exhaust * Math.Log(Mass / (Mass - Cost(beats)));
        internal int Within(double budget)
        {
            if (!Ready || !(budget > 0) || !DriveMath.Finite(budget)) return 0;
            // Integer search keeps the advertised delta-v a strict upper bound.
            int low = 0, high = Available;
            while (low < high)
            {
                int mid = high - (high - low) / 2;
                if (DeltaV(mid) <= budget) low = mid;
                else high = mid - 1;
            }
            return low;
        }
    }

    internal struct PulseStep
    {
        internal DriveStep Burn;
        internal int Beats, Cells;
        internal double Next;
    }

    internal static class PulseMath
    {
        // Reject a shortage before changing any balance. Fractional contents are
        // carried as dead mass and cannot combine across different vaults.
        internal static bool Withdraw(List<double> vaults, int required)
        {
            if (required <= 0) return false;
            int available = 0;
            foreach (double amount in vaults)
            {
                if (!(amount >= 0 && amount <= int.MaxValue - available)) return false;
                available += (int)Math.Floor(amount);
            }
            if (required > available) return false;
            for (int i = 0; i < vaults.Count && required > 0; i++)
            {
                int taken = Math.Min(required, (int)Math.Floor(vaults[i]));
                vaults[i] -= taken;
                required -= taken;
            }
            return true;
        }

        // A packed tick can contain zero, one, or several discrete events. Integrate
        // the coast to each event, change velocity at that epoch, then coast to now.
        internal static string Advance(RailState state, PulseProfile drive, double mu, double floor, double soi,
            DriveHeading heading, double elapsed, double wait, int remaining, out PulseStep step)
        {
            step = default(PulseStep);
            if (!drive.Ready || remaining <= 0 || remaining > drive.Available)
                return "Insufficient complete cells. Check the unlocked vaults.";
            if (!(elapsed > 0 && elapsed <= 5000) || !(wait > 0 && wait <= drive.Interval) ||
                !(mu > 0) || !DriveMath.Finite(mu) || heading < DriveHeading.Prograde ||
                heading > DriveHeading.AntiNormal || !DriveMath.Safe(state, floor, soi))
                return "Unsafe pulse state. Check the orbit and reduce warp.";
            if (elapsed < wait)
            {
                step.Next = wait - elapsed;
                return null; // stock KSP already propagated this unpowered interval
            }

            int beats = Math.Min(remaining, 1 + (int)Math.Floor((elapsed - wait) / drive.Interval));
            double t = 0;
            for (int i = 0; i < beats; i++)
            {
                double eventTime = wait + i * drive.Interval;
                string issue = DriveMath.Coast(ref state, mu, floor, soi, eventTime - t);
                if (issue != null) return issue;
                double deltaV = drive.DeltaV(i + 1) - drive.DeltaV(i);
                DriveVector axis = DriveMath.Axis(state, heading, default(DriveVector));
                DriveVector before = state.Velocity;
                state.Velocity += axis * deltaV;
                if (!DriveMath.Safe(state, floor, soi) || state.Velocity.Dot(before) <= 0)
                    return "Pulse would reverse orbital motion or cross a flight boundary.";
                t = eventTime;
            }
            string finalIssue = DriveMath.Coast(ref state, mu, floor, soi, elapsed - t);
            if (finalIssue != null) return finalIssue;
            step = new PulseStep
            {
                Beats = beats,
                Cells = beats * drive.Engines,
                Next = beats == remaining ? 0 : drive.Interval - (elapsed - t),
                Burn = new DriveStep { State = state, Fuel = drive.Cost(beats), DeltaV = drive.DeltaV(beats) }
            };
            return null;
        }
    }
}
