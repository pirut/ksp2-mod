using System;
using System.Collections.Generic;

namespace Farbound
{
    // Catch-up uses the same stock balance and coolant calculations as live flight.
    // Inputs are negative and outputs positive in KSP resource units per second.
    internal sealed class IndustrialProcess
    {
        internal const string Charge = "ElectricCharge", Hydrogen = "FarboundHydrogen",
            Methane = "FarboundMethane", Helium = "FarboundHelium", Dense = "FarboundMetal",
            Pulse = "FarboundPulseCell", Cells = "FarboundCartridge", Kits = "FarboundKits", Pellets = "FarboundPellets";
        internal readonly string Name;
        internal readonly double Draw, Heat;
        internal readonly Dictionary<string, double> Rates = new Dictionary<string, double>();
        internal readonly Source Site;

        internal enum Source { Any, Terrain, DistantSoil, Atmosphere }
        private IndustrialProcess(string label, double power, double heat, Source source = Source.Any)
        {
            Name = label; Draw = power; Heat = heat; Site = source;
        }
        private IndustrialProcess Rate(string name, double units)
        {
            Rates.Add(name, units);
            return this;
        }

        internal static readonly Dictionary<string, IndustrialProcess[]> Catalog = new Dictionary<string, IndustrialProcess[]>
        {
            ["FBSieve"] = new[]
            {
                new IndustrialProcess("Rock drill", 12, 24, Source.Terrain).Rate("Ore", .1),
                new IndustrialProcess("Helium-3 sift", 36, 80, Source.DistantSoil).Rate(Helium, .004),
                new IndustrialProcess("Xenon scoop", 20, 45, Source.Atmosphere).Rate("XenonGas", .4),
                new IndustrialProcess("Hydrogen scoop", 18, 42, Source.Atmosphere).Rate(Hydrogen, 3)
            },
            ["FBBloom"] = new[]
            {
                new IndustrialProcess("Cryolysis", 20, 52).Rate("Ore", -.1).Rate(Hydrogen, 8),
                new IndustrialProcess("Methalox", 24, 62).Rate("Ore", -.2).Rate(Methane, 1).Rate("Oxidizer", .28),
                new IndustrialProcess("Kit press", 28, 90).Rate("Ore", -.125).Rate(Kits, .01),
                new IndustrialProcess("Monopropellant", 12, 30).Rate("Ore", -.1).Rate("MonoPropellant", .2)
            },
            ["FBQuartz"] = new[]
            {
                new IndustrialProcess("Pellet press", 46, 105).Rate(Helium, -.002).Rate(Hydrogen, -1).Rate(Pellets, .06),
                new IndustrialProcess("Metallic hydrogen", 95, 225).Rate(Helium, -.001).Rate(Hydrogen, -2).Rate(Dense, .12),
                new IndustrialProcess("Plasma cell press", 66, 138).Rate(Pellets, -.03).Rate("Ore", -.01).Rate(Pulse, .05)
            },
            ["FBPrism"] = new[]
            {
                new IndustrialProcess("Fission", -52, 72).Rate(Cells, -1.0 / 21600)
            },
            ["FBCoda"] = new[]
            {
                new IndustrialProcess("Helium fusion", -220, 275).Rate(Helium, -.0002),
                new IndustrialProcess("Pellet fusion", -285, 380).Rate(Pellets, -.001)
            },
            ["FBLeaf"] = new IndustrialProcess[0],
            ["FBGrove"] = new IndustrialProcess[0]
        };

        internal static string Label(string name)
        {
            switch (name)
            {
                case Charge: return "EC";
                case Hydrogen: return "hydrogen";
                case Helium: return "helium-3";
                case Methane: return "methane";
                case Dense: return "metallic H";
                case Cells: return "cartridges";
                case Pellets: return "pellets";
                case Pulse: return "pulse cells";
                case Kits: return "kits";
                case "MonoPropellant": return "monopropellant";
                case "XenonGas": return "xenon";
                default: return name;
            }
        }
    }

    internal sealed class IndustrialSite
    {
        internal bool Landed, Away, Shade, Water;
        internal double Pressure, Ore;
        internal double Cooling => (Shade ? 1.1 : 1) + Math.Min(1, Pressure / 101.325) * .35 + (Water ? .6 : 0);

        internal double Factor(IndustrialProcess.Source source)
        {
            if (source == IndustrialProcess.Source.Any) return 1;
            if (source == IndustrialProcess.Source.Atmosphere)
                return Away && Pressure >= 1 ? Math.Min(1, Math.Sqrt(Pressure / 50)) : 0;
            if (!Landed || (source == IndustrialProcess.Source.DistantSoil && !Away)) return 0;
            return Math.Min(2, Math.Max(0, Ore) / .05);
        }

        internal string Report(IndustrialProcess.Source source)
        {
            if (source == IndustrialProcess.Source.Atmosphere) return "Needs an alien atmosphere of at least 1 kPa";
            if (source == IndustrialProcess.Source.DistantSoil && !Away) return "Needs off-world terrain";
            return !Landed ? "Land on solid ground" : "No local ore";
        }
    }

    internal sealed class IndustrialUnit
    {
        internal readonly IndustrialProcess[] Options;
        internal readonly double Cooling, Capacity;
        internal int Mode;
        internal double Heat, Clock, Seconds, Duty;
        internal string State;

        internal IndustrialUnit(string name, int mode, double heat, double clock)
        {
            Options = IndustrialProcess.Catalog[name];
            Mode = mode > 0 && mode <= Options.Length ? mode : 0;
            Cooling = name == "FBGrove" ? 540 : name == "FBLeaf" ? 150 : 5;
            Capacity = Options.Length == 0 ? 1500 : 5000;
            Heat = heat >= 0 && heat <= Capacity ? heat : 0;
            Clock = clock >= 0 && !double.IsInfinity(clock) ? clock : -1;
            State = Options.Length == 0 ? "Cooling" : Mode == 0 ? "Off" : "Ready";
        }

        internal IndustrialProcess Active => Mode == 0 ? null : Options[Mode - 1];
    }

    internal sealed class IndustrialGrid
    {
        internal sealed class Store
        {
            internal double Stock, Space, Input, Output, Initial, InitialFree;
            internal void Add(double amount, double capacity)
            {
                Stock += amount;
                Initial += amount;
                Space += capacity - amount;
                InitialFree += capacity - amount;
            }

            // Keep the stock priority offset on both live and packed tanks. For a
            // withdrawal start at the highest priority. For a deposit fill the
            // lowest priority first. Distribute within one group proportionally.
            private SortedDictionary<int, Store> groups;
            internal Store Link(double amount, double capacity, int priority)
            {
                Add(amount, capacity);
                if (groups == null) groups = new SortedDictionary<int, Store>();
                Store group;
                if (!groups.TryGetValue(priority, out group)) groups.Add(priority, group = new Store());
                group.Add(amount, capacity);
                return group;
            }

            internal void Allocate()
            {
                if (groups == null) return;
                // Compute the remaining stock of every group in ascending order.
                // Retain the lowest priority reserves for as long as possible.
                double delta = Stock - Initial;
                double remaining = delta >= 0 ? delta : Stock;
                foreach (var group in groups.Values)
                {
                    double share = Math.Max(0, Math.Min(remaining, delta >= 0 ? group.InitialFree : group.Initial));
                    group.Stock = delta >= 0 ? group.Initial + share : share;
                    remaining -= share;
                }
            }

            internal double Distribute(double amount, double capacity)
            {
                double delta = Stock - Initial;
                if (delta == 0) return amount;
                double free = delta > 0 ? InitialFree : Initial;
                if (!(free > 0)) return amount;
                double share = (delta > 0 ? capacity - amount : amount) / free;
                return Math.Max(0, Math.Min(capacity, amount + delta * share));
            }
        }

        internal readonly Dictionary<string, Store> Bins = new Dictionary<string, Store>();
        internal readonly List<IndustrialUnit> Units = new List<IndustrialUnit>();
        internal readonly IndustrialSite Site = new IndustrialSite();
        internal double Cooling, Capacity, Heat, Demand, Supply, FullHeat;

        internal void Add(IndustrialUnit item)
        {
            Units.Add(item);
            Cooling += item.Cooling;
            Capacity += item.Capacity;
            Heat += item.Heat;
            if (item.Active == null) return;
            FullHeat += item.Active.Heat;
            Demand += Math.Max(0, item.Active.Draw);
            Supply += Math.Max(0, -item.Active.Draw);
            foreach (string resource in item.Active.Rates.Keys) Get(resource);
        }

        internal Store Get(string name)
        {
            Store store;
            if (!Bins.TryGetValue(name, out store)) Bins.Add(name, store = new Store());
            return store;
        }

        internal void Advance(double now)
        {
            if (Units.Count == 0 || now < 0 || double.IsNaN(now) || double.IsInfinity(now)) return;
            double elapsed = now;
            foreach (IndustrialUnit item in Units)
            {
                // Never backfill the time before a new docked machine existed.
                if (item.Clock < 0 || item.Clock > now) elapsed = 0;
                else elapsed = Math.Min(elapsed, now - item.Clock);
                item.Clock = now;
            }
            if (elapsed <= 0) return;
            // Intermediate products become available on the next slice. Bound
            // total work after long interstellar trips and tracking-station warp.
            int steps = (int)Math.Min(64, Math.Ceiling(elapsed / 30));
            for (int step = 0; step < steps; step++) Tick(elapsed / steps);
            foreach (IndustrialUnit item in Units) item.Heat = item.Capacity * Heat / Capacity;
        }

        private void Tick(double seconds)
        {
            Store battery = Get(IndustrialProcess.Charge);
            foreach (Store store in Bins.Values)
            {
                store.Input = store.Stock;
                store.Output = store.Space;
            }

            // Reserve independently from initial stock and free capacity. This
            // prevents double spending and closed material loops within a tick.
            double draw = 0, supply = 0, loadHeat = 0, sourceHeat = 0;
            foreach (IndustrialUnit item in Units)
            {
                IndustrialProcess p = item.Active;
                if (p == null) continue;
                item.Duty = 0;
                double factor = Site.Factor(p.Site);
                item.Seconds = seconds * factor;
                if (!(item.Seconds > 0))
                {
                    item.State = Site.Report(p.Site);
                    continue;
                }
                foreach (var rate in p.Rates)
                {
                    Store store = Get(rate.Key);
                    double possible = rate.Value < 0 ? store.Input / -rate.Value : store.Output / rate.Value;
                    if (possible >= item.Seconds) continue;
                    item.Seconds = Math.Max(0, possible);
                    item.State = (rate.Value < 0 ? "Needs " : "No space for ") + IndustrialProcess.Label(rate.Key);
                }
                if (item.Seconds <= 0) continue;
                foreach (var rate in p.Rates)
                {
                    Store store = Get(rate.Key);
                    if (rate.Value < 0) store.Input += rate.Value * item.Seconds;
                    else store.Output -= rate.Value * item.Seconds;
                }
                if (p.Draw > 0)
                {
                    draw += p.Draw * item.Seconds;
                    loadHeat += p.Heat * item.Seconds;
                }
                else
                {
                    supply -= p.Draw * item.Seconds;
                    sourceHeat += p.Heat * item.Seconds;
                }
            }

            // Solve the paired power and heat constraints. Processors share a
            // throttle. Reactors supply direct demand first, then refill cells.
            double cooling = Cooling * Site.Cooling * seconds;
            double budget = Math.Max(0, Capacity - Heat + cooling);
            double powerLimit = draw > 0 ? Math.Min(1, (battery.Stock + supply) / draw) : 1;
            double service = loadHeat > 0 ? Math.Min(powerLimit, budget / loadHeat) : powerLimit;
            if (supply > 0 && service * draw > battery.Stock)
            {
                double overhead = sourceHeat / supply;
                service = Math.Min(service, (budget + battery.Stock * overhead) / (loadHeat + draw * overhead));
            }
            double charge = supply > 0 ? Math.Min(1, (battery.Space + draw * service) / supply) : 0;
            if (sourceHeat > 0) charge = Math.Min(charge, Math.Max(0, budget - loadHeat * service) / sourceHeat);
            Change(battery, supply * charge - draw * service);
            Heat = Math.Min(Capacity, Math.Max(0, Heat + loadHeat * service + sourceHeat * charge - cooling));
            foreach (IndustrialUnit item in Units)
            {
                IndustrialProcess p = item.Active;
                if (p == null || item.Seconds <= 0) continue;
                double used = item.Seconds * (p.Draw > 0 ? service : charge);
                item.Duty = used / seconds;
                foreach (var rate in p.Rates) Change(Get(rate.Key), rate.Value * used);
                item.State = item.Duty >= .999 ? "Running" : Heat >= Capacity - .01 ? "Cooling limited"
                    : p.Draw < 0 ? "Load following" : powerLimit < .999 ? "Power limited" : "Supply limited";
            }
        }

        private static void Change(Store store, double value)
        {
            double capacity = store.Stock + store.Space;
            store.Stock = Math.Min(capacity, Math.Max(0, store.Stock + value));
            store.Space = capacity - store.Stock;
        }
    }
}
