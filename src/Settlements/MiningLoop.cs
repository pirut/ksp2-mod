using System;

namespace Farbound
{
    // Learn a repeatable round trip with one designated drill. The player carries
    // the first tonne in ordinary vessel tanks. Only later shifts use virtual crews.
    internal enum RunStage { Outbound, Extracting, Returning, Service }

    internal sealed class MiningLoop
    {
        internal uint Drill;
        internal RunStage Stage;
        internal double Started, Marked, Latitude, Longitude, Baseline, DeliveredTrial;
        internal long Interval, Due, Trips;
        internal bool Enabled;
        internal const int Load = 100, Fuel = 5;

        internal static MiningLoop Begin(uint id, double now, double ore)
        {
            if (id == 0 || !(now >= 0 && now < 1e16) || !(ore >= 0 && ore < .001)) return null;
            return new MiningLoop { Drill = id, Started = now };
        }

        internal bool Mark(uint id, double now, double lat, double lon, double distance, double ore)
        {
            if (Stage != RunStage.Outbound || Drill != id || !(now > Started && now < 1e16) ||
                !(distance >= 2500) || !(Math.Abs(lat) <= 90 && Math.Abs(lon) <= 360) ||
                !(ore >= 0 && ore < 1e9)) return false;
            Latitude = lat;
            Longitude = lon;
            Baseline = ore;
            Marked = now;
            Stage = RunStage.Extracting;
            return true;
        }

        internal bool FinishMining(uint id, double now, double distance, double ore, bool active)
        {
            if (Drill != id || Stage != RunStage.Extracting || !active || !(now > Marked && now < 1e16) ||
                !(distance >= 0 && distance <= 75) || !(ore - Baseline >= Load && ore < 1e9)) return false;
            Stage = RunStage.Returning;
            Marked = now;
            return true;
        }

        internal bool Deliver(uint id, double now, long day, Settlement site, Func<double,double> take)
        {
            if (id != Drill || site == null || !site.Online || site.Orbital || Stage != RunStage.Returning ||
                !(now > Marked && now < 1e16)) return false;
            double moved = site.Exchange(Freight.Ore, Load - DeliveredTrial, 1, take);
            if (moved <= 0) return false;
            DeliveredTrial += moved;
            if (DeliveredTrial < Load - 1e-7) return true;
            Interval = Math.Max(1, (long)Math.Ceiling((now - Started) / SettlementNetwork.Day));
            Due = day + Interval;
            Stage = RunStage.Service;
            Enabled = true;
            return true;
        }

        internal bool Available(Settlement site)
        {
            return Enabled && Stage == RunStage.Service && site.Online && !site.Orbital &&
                site.Space(Freight.Ore) >= Load && site.Stock(Freight.Propellant) >= Fuel;
        }

        internal bool Step(Settlement site, long day)
        {
            if (day < Due || !Available(site) || !site.Spend(Freight.Propellant, Fuel)) return false;
            site.Stocks[(int)Freight.Ore] += Load;
            Due = day + Interval;
            Trips++;
            return true;
        }
    }
}
