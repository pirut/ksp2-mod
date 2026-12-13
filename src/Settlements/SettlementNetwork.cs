using System;
using System.Collections.Generic;

namespace Farbound
{
    internal enum Freight { Kits, Ore, Propellant }
    internal enum Industry { Balanced, Construction, Propellant, Stockpile }
    internal enum Facility { Habitat, Greenhouse, Drill, Foundry, Depot, Shipyard }

    // Units follow the physical cargo. Each kit is 100 kg, each ore or propellant unit is 10 kg.
    internal sealed class Settlement
    {
        internal uint Core;
        internal string Name, Body;
        internal bool Orbital, Online;
        internal double Latitude, Longitude, Yield;
        internal int Residents = 2, Recruits;
        internal double Meals = 24;
        internal Industry Mode;
        internal readonly int[] Buildings = new int[6], Bonuses = new int[6];
        internal readonly double[] Stocks = new double[3];

        internal SitePlan Plan = new SitePlan();
        internal MiningLoop Mining;

        internal string Install(SitePlan draft, bool air)
        {
            if (!Online || draft == null) return "Restore the Hearth before construction.";
            string problem = draft.Problem(Orbital, air);
            if (problem != null) return problem;
            int price = draft.Quote(Plan);
            double kits = Stock(Freight.Kits) - price;
            if (kits < 0) return "Deliver " + Math.Ceiling(-kits) + " more kits.";
            if (4 + 4 * (Level(Facility.Habitat) + draft.Count(Block.Quarters)) < Math.Min(Residents, Beds))
                return "Move residents into permanent housing before recycling quarters.";
            int depots = 1 + Level(Facility.Depot) + draft.Count(Block.Silo);
            if (kits > Math.Max(120 * depots, Stock(Freight.Kits)))
                return "Empty the stores or add space for cargo and recovered kits.";
            if (draft.Count(Block.Silo) < Plan.Count(Block.Silo) &&
                (Stock(Freight.Ore) > 1200 * depots || Stock(Freight.Propellant) > 1200 * depots || kits > 120 * depots))
                return "Use the cargo or add another silo before removal.";
            int globalBeds = 16 + 4 * draft.Count(Block.Quarters);
            if (Residents + Recruits > globalBeds || Meals > globalBeds * 12)
                return "Keep enough quarters for current residents, waiting recruits and meal reserves.";
            Stocks[(int)Freight.Kits] = kits;
            Plan = draft;
            return null;
        }

        internal int Level(Facility facility)
        {
            return Math.Min(facility == Facility.Shipyard ? 1 : 3, Buildings[(int)facility] + Bonuses[(int)facility]);
        }
        internal int Beds { get { return 4 + 4 * (Level(Facility.Habitat) + Plan.Count(Block.Quarters)); } }
        internal int Garden { get { return 2 + 4 * (Level(Facility.Greenhouse) + Plan.Count(Block.Garden)); } }
        internal bool HasYard { get { return Level(Facility.Shipyard) > 0 || Plan.Port >= 0; } }
        internal double Capacity(Freight kind)
        {
            return (kind == Freight.Kits ? 120 : 1200) * (1 + Level(Facility.Depot) + Plan.Count(Block.Silo));
        }
        internal double Stock(Freight kind) { return Stocks[(int)kind]; }
        internal double Space(Freight kind) { return Math.Max(0, Capacity(kind) - Stock(kind)); }
        internal bool Spend(Freight kind, double amount)
        {
            if (!Online || !SettlementNetwork.Positive(amount) || amount > Stock(kind)) return false;
            Stocks[(int)kind] -= amount;
            return true;
        }

        // Positive requests deposit from a vessel, negative ones fill it. A tank may
        // accept only part of the load. Permit no new deposits above a reduced capacity.
        internal double Exchange(Freight kind, double requested, double unitsPerStock, Func<double, double> transfer)
        {
            if (!Online || transfer == null || !SettlementNetwork.Positive(unitsPerStock) ||
                !SettlementNetwork.Positive(Math.Abs(requested))) return 0;
            double limit = requested > 0 ? Space(kind) : Stock(kind);
            double demand = Math.Sign(requested) * Math.Min(Math.Abs(requested), limit * unitsPerStock);
            if (Math.Abs(demand) < 1e-8) return 0;
            double reported = Math.Abs(transfer(demand));
            if (!SettlementNetwork.Positive(reported)) return 0;
            double moved = Math.Min(Math.Abs(demand), reported);
            double remaining = Stock(kind) + Math.Sign(demand) * moved / unitsPerStock;
            Stocks[(int)kind] = Math.Max(0, Math.Min(Math.Max(Stock(kind), Capacity(kind)), remaining));
            return moved;
        }

        internal int Price(Facility facility)
        {
            switch (facility)
            {
                case Facility.Shipyard: return 30;
                case Facility.Foundry: return 18 * (1 + Level(facility));
                case Facility.Drill: return 14 * (1 + Level(facility));
                case Facility.Depot: return 8 * (1 + Level(facility));
                default: return 10 * (1 + Level(facility));
            }
        }

        internal bool CanBuild(Facility facility)
        {
            return !(Orbital && facility == Facility.Drill)
                && Level(facility) < (facility == Facility.Shipyard ? 1 : 3);
        }

        internal bool Build(Facility facility)
        {
            if (!CanBuild(facility) || !Spend(Freight.Kits, Price(facility))) return false;
            Buildings[(int)facility]++;
            return true;
        }

        // A small autonomous garden keeps the first two residents active. Others rest when
        // food runs short. No named KSP crew or roster entries are created or killed.
        internal int Workers { get { return Math.Min(Beds, Math.Min(Residents, (int)Meals + Garden)); } }
        internal double MiningRate(int workers)
        {
            return Orbital ? 0 : Yield * (1 + Level(Facility.Drill) + Plan.Count(Block.Bore))
                * (1 + 0.25 * Plan.Count(Block.Scanner)) * (0.5 + 0.25 * workers);
        }

        internal double ProcessingRate(int workers)
        {
            return Mode == Industry.Stockpile ? 0 : (12 + 6 * workers) * (1 + Level(Facility.Foundry) + Plan.Count(Block.Refinery));
        }

        internal bool Step()
        {
            if (!Online) return false;
            double meals = Meals, kits = Stocks[0], ore = Stocks[1], fuel = Stocks[2];
            int population = Residents;
            WorkDay();
            return Residents != population || Meals != meals || Stocks[0] != kits || Stocks[1] != ore || Stocks[2] != fuel;
        }

        internal void WorkDay()
        {
            if (!Online) return;
            if (Recruits > 0 && Residents < Beds && (Garden > Residents || Meals >= 8 * (Residents + 1)))
            {
                Residents++;
                Recruits--;
            }
            int workers = Workers;
            Meals = Math.Min(Math.Max(Meals, Beds * 12), Meals + Garden - workers);
            Stocks[(int)Freight.Ore] += Math.Min(Space(Freight.Ore), MiningRate(workers));

            double throughput = Math.Min(ProcessingRate(workers), Stock(Freight.Ore));
            if (throughput <= 0) return;
            // One kg of product costs 1.25 kg of ore. Balanced mode shares the budget,
            // then redirects any unused half to the output bin with remaining space.
            double kits = 0, fuel = 0;
            if (Mode != Industry.Propellant)
                kits = Math.Min(Space(Freight.Kits), throughput * (Mode == Industry.Balanced ? 0.04 : 0.08));
            if (Mode != Industry.Construction)
                fuel = Math.Min(Space(Freight.Propellant), Math.Max(0, throughput * 0.8 - kits * 10));
            if (Mode == Industry.Balanced)
                kits = Math.Min(Space(Freight.Kits), Math.Max(0, (throughput * 0.8 - fuel) / 10));
            Stocks[(int)Freight.Kits] += kits;
            Stocks[(int)Freight.Propellant] += fuel;
            Stocks[(int)Freight.Ore] = Math.Max(0, Stock(Freight.Ore) - (kits * 10 + fuel) / 0.8);
        }
    }

    internal sealed class TrialCargo
    {
        internal uint Pod;
        internal Settlement Source;
        internal Freight Kind;
        internal double Departed;
    }

    internal sealed class FreightRoute
    {
        internal Settlement Source, Destination;
        internal Freight Kind;
        internal int TransitDays;
        internal bool Enabled = true, InTransit;
        internal long Due, Delivered;

        internal int Fee
        {
            get
            {
                return 5 + (Source.Orbital != Destination.Orbital ? 5 : 0)
                    + (Source.Body != Destination.Body ? 10 : 0);
            }
        }

        internal string Hold
        {
            get
            {
                if (!Destination.Online) return "destination offline";
                double size = SettlementNetwork.LoadSize(Kind);
                if (Destination.Space(Kind) < size) return "destination full";
                if (InTransit) return null;
                if (!Enabled) return "paused";
                if (!Source.Online) return "origin offline";
                if (Source.Stock(Kind) < size) return "awaiting cargo";
                if (Source.Stock(Freight.Propellant) < Fee + (Kind == Freight.Propellant ? size : 0))
                    return "awaiting fuel";
                return null;
            }
        }

        internal void RunDay(long day)
        {
            if (day < Due || Hold != null) return;
            double size = SettlementNetwork.LoadSize(Kind);
            if (InTransit)
            {
                Destination.Stocks[(int)Kind] += size;
                Delivered++;
            }
            else
            {
                Source.Stocks[(int)Kind] -= size;
                Source.Stocks[(int)Freight.Propellant] -= Fee;
            }
            InTransit = !InTransit;
            Due = day + TransitDays;  // the return leg costs just as much time
        }
    }

    internal sealed class SettlementNetwork
    {
        internal const double Day = 21600;
        internal readonly List<Settlement> Sites = new List<Settlement>();
        internal readonly List<FreightRoute> Routes = new List<FreightRoute>();
        internal readonly List<TrialCargo> Trials = new List<TrialCargo>();
        internal readonly HashSet<string> Firsts = new HashSet<string>(StringComparer.Ordinal);
        internal long Days;
        internal double LastUT = -1;

        internal static bool Positive(double n) { return n > 0 && !double.IsInfinity(n); }
        internal static int LoadSize(Freight kind) { return kind == Freight.Kits ? 10 : 100; }

        internal Settlement Find(uint core) { return Sites.Find(s => s.Core == core); }
        internal TrialCargo Manifest(uint pod) { return Trials.Find(t => t.Pod == pod); }

        internal void RecordFirst(string key)
        {
            if (!Firsts.Add(key)) return;
            foreach (Settlement s in Sites)
                if (s.Online) s.Recruits = Math.Min(16 + 4 * s.Plan.Count(Block.Quarters) - s.Residents,
                    s.Recruits + 1 + s.Plan.Count(Block.Nursery));
        }

        internal bool LoadTrial(uint pod, Settlement source, Freight kind, double now)
        {
            if (pod == 0 || source == null || !Sites.Contains(source) || Manifest(pod) != null
                || !(now >= 0) || double.IsInfinity(now) || !source.Spend(kind, LoadSize(kind))) return false;
            Trials.Add(new TrialCargo { Pod = pod, Kind = kind, Source = source, Departed = now });
            return true;
        }

        internal bool UnloadTrial(uint pod, Settlement destination, double now)
        {
            TrialCargo t = Manifest(pod);
            if (t == null || destination == null || !destination.Online || !Sites.Contains(destination)
                || destination.Space(t.Kind) < LoadSize(t.Kind) || !(now >= t.Departed)
                || double.IsInfinity(now)) return false;
            if (t.Source != destination && now == t.Departed) return false;
            destination.Stocks[(int)t.Kind] += LoadSize(t.Kind);
            Trials.Remove(t);
            if (t.Source != destination && !Routes.Exists(r =>
                r.Source == t.Source && r.Destination == destination && r.Kind == t.Kind))
            {
                Routes.Add(new FreightRoute
                {
                    Source = t.Source, Destination = destination, Kind = t.Kind,
                    TransitDays = (int)Math.Max(1, Math.Min(int.MaxValue, Math.Ceiling((now - t.Departed) / Day))),
                    Due = Days + 1
                });
            }
            return true;
        }

        // Bounded, deterministic catch-up. Never discard time after long interstellar warps.
        // Returns false while there are still whole shifts to process before player actions.
        internal bool Advance(double now, int budget)
        {
            if (!(now >= 0) || double.IsInfinity(now)) return false;
            if (LastUT < 0 || Sites.Count == 0) LastUT = now;
            if (now < LastUT) return false; // stale scene or a revert while saves switch
            while (now - LastUT >= Day && budget-- > 0)
            {
                Days++;
                LastUT += Day;
                bool changed = false;
                foreach (Settlement s in Sites)
                {
                    changed |= s.Step();
                    if (s.Mining != null) changed |= s.Mining.Step(s, Days);
                }
                foreach (FreightRoute r in Routes)
                {
                    bool loaded = r.InTransit;
                    r.RunDay(Days);
                    changed |= r.InTransit != loaded;
                }
                // With no change this shift, the same inputs will produce exactly the
                // same outputs until the next eligible delivery or departure. Stop
                // one day early so the normal ordering still applies on the event.
                if (changed || now - LastUT < Day || now > 1e16) continue;
                long skip = (long)Math.Floor((now - LastUT) / Day);
                foreach (FreightRoute r in Routes)
                    if (r.Due > Days && r.Hold == null) skip = Math.Min(skip, r.Due - Days - 1);
                foreach (Settlement s in Sites)
                    if (s.Mining != null && s.Mining.Due > Days && s.Mining.Available(s))
                        skip = Math.Min(skip, s.Mining.Due - Days - 1);
                if (skip <= 0) continue;
                Days += skip;
                LastUT += Day * skip;
            }
            return now - LastUT < Day;
        }
    }
}
