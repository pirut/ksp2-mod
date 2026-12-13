using System;
using System.Globalization;
using System.Linq;

namespace Farbound
{
    // Portable save format. References use part persistent IDs, never the GUID of a vessel
    // (which can change on docking). Core presence is sampled anew when flight starts.
    internal static class SettlementSave
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        internal static string CleanName(string name)
        {
            if (String.IsNullOrWhiteSpace(name)) return "Hearth";
            string safe = new string(name.Where(c => Char.IsLetterOrDigit(c) ||
                c == ' ' || c == '-' || c == '.').Take(28).ToArray()).Trim();
            return safe.Length == 0 ? "Hearth" : safe;
        }

        private static void Put(ConfigNode n, string key, double value)
        {
            n.AddValue(key, value.ToString("R", Invariant));
        }
        private static double Number(ConfigNode n, string key, double min, double max, double fallback = 0)
        {
            double value;
            if (!double.TryParse(n.GetValue(key), NumberStyles.Float, Invariant, out value)
                || double.IsNaN(value) || double.IsInfinity(value)) return fallback;
            return Math.Min(max, Math.Max(min, value));
        }
        private static uint Id(ConfigNode n, string key)
        {
            uint value;
            return uint.TryParse(n.GetValue(key), NumberStyles.Integer, Invariant, out value) ? value : 0;
        }
        private static bool Flag(ConfigNode n, string key)
        {
            return String.Equals(n.GetValue(key), "True", StringComparison.OrdinalIgnoreCase);
        }
        private static bool Kind(ConfigNode n, out Freight value)
        {
            return Enum.TryParse(n.GetValue("cargo"), out value) && Enum.IsDefined(typeof(Freight), value);
        }

        internal static void Save(ConfigNode node, SettlementNetwork data)
        {
            node.AddValue("format", 3);
            Put(node, "clock", data.LastUT);
            Put(node, "days", data.Days);
            foreach (string key in data.Firsts) node.AddValue("first", key);
            foreach (Settlement s in data.Sites)
            {
                ConfigNode n = node.AddNode("SITE");
                n.AddValue("core", s.Core);
                n.AddValue("name", s.Name);
                n.AddValue("body", s.Body);
                n.AddValue("orbital", s.Orbital);
                Put(n, "lat", s.Latitude);
                Put(n, "lon", s.Longitude);
                Put(n, "yield", s.Yield);
                if (s.Mining != null)
                {
                    var m = n.AddNode("CIRCUIT");
                    var run = s.Mining;
                    m.AddValue("drill", run.Drill);
                    m.AddValue("stage", run.Stage.ToString());
                    m.AddValue("enabled", run.Enabled);
                    Put(m,"started",run.Started);
                    Put(m,"marked",run.Marked);
                    Put(m,"lat",run.Latitude);
                    Put(m,"lon",run.Longitude);
                    Put(m,"baseline",run.Baseline);
                    Put(m,"paid",run.DeliveredTrial);
                    Put(m,"days",run.Interval);
                    Put(m,"due",run.Due);
                    Put(m,"trips",run.Trips);
                }
                if (s.Plan.HasModules) n.AddValue("district", s.Plan.Encode());
                n.AddValue("residents", s.Residents);
                n.AddValue("recruits", s.Recruits);
                Put(n, "meals", s.Meals);
                n.AddValue("industry", s.Mode.ToString());
                for (int i = 0; i < s.Buildings.Length; i++)
                    n.AddValue(((Facility)i).ToString(), s.Buildings[i]);
                for (int i = 0; i < s.Stocks.Length; i++)
                    Put(n, ((Freight)i).ToString(), s.Stocks[i]);
            }
            foreach (TrialCargo t in data.Trials)
            {
                ConfigNode n = node.AddNode("TRIAL");
                n.AddValue("pod", t.Pod);
                n.AddValue("origin", t.Source.Core);
                n.AddValue("cargo", t.Kind.ToString());
                Put(n, "departed", t.Departed);
            }
            foreach (FreightRoute r in data.Routes)
            {
                ConfigNode n = node.AddNode("ROUTE");
                n.AddValue("origin", r.Source.Core);
                n.AddValue("destination", r.Destination.Core);
                n.AddValue("cargo", r.Kind.ToString());
                n.AddValue("transit", r.TransitDays);
                n.AddValue("enabled", r.Enabled);
                n.AddValue("loaded", r.InTransit);
                Put(n, "due", r.Due);
                Put(n, "delivered", r.Delivered);
            }
        }

        internal static SettlementNetwork Load(ConfigNode node)
        {
            SettlementNetwork data = new SettlementNetwork
            {
                LastUT = Number(node, "clock", -1, 1e16, -1),
                Days = (long)Number(node, "days", 0, 1e12)
            };
            // Physical sections can detach. Preserve previously earned inventory and residents
            // up to the global limits, even when current capacities have dropped.
            bool districts = node.GetValue("format") == "3";
            bool detachable = districts || node.GetValue("format") == "2";
            foreach (string key in node.GetValues("first"))
                if (!String.IsNullOrWhiteSpace(key)) data.Firsts.Add(key);
            foreach (ConfigNode n in node.GetNodes("SITE"))
            {
                uint core = Id(n, "core");
                string body = n.GetValue("body");
                if (core == 0 || data.Find(core) != null || String.IsNullOrWhiteSpace(body)) continue;
                Settlement s = new Settlement
                {
                    Core = core, Name = CleanName(n.GetValue("name")), Body = body, Orbital = Flag(n, "orbital"),
                    Latitude = Number(n, "lat", -90, 90), Longitude = Number(n, "lon", -360, 360),
                    Yield = Number(n, "yield", 0, 100)
                };
                if (!Enum.TryParse(n.GetValue("industry"), out s.Mode) || !Enum.IsDefined(typeof(Industry), s.Mode))
                    s.Mode = Industry.Balanced;
                for (int i = 0; i < s.Buildings.Length; i++)
                {
                    Facility f = (Facility)i;
                    if (s.CanBuild(f))
                        s.Buildings[i] = (int)Number(n, f.ToString(), 0, f == Facility.Shipyard ? 1 : 3);
                }
                if (districts) s.Plan = SitePlan.Decode(n.GetValue("district"), s.Orbital);
                if (districts && !s.Orbital)
                {
                    foreach (var m in n.GetNodes("CIRCUIT"))
                    {
                        uint drill = Id(m,"drill");
                        RunStage stage;
                        if (drill == 0 || !Enum.TryParse(m.GetValue("stage"), out stage) ||
                            !Enum.IsDefined(typeof(RunStage), stage)) continue;
                        var run = new MiningLoop
                        {
                            Drill = drill, Stage = stage, Enabled = Flag(m,"enabled"),
                            Started = Number(m,"started",0,1e16), Marked = Number(m,"marked",0,1e16),
                            Latitude = Number(m,"lat",-90,90), Longitude = Number(m,"lon",-360,360),
                            Baseline = Number(m,"baseline",0,1e9), DeliveredTrial = Number(m,"paid",0,MiningLoop.Load),
                            Interval = (long)Number(m,"days",0,1e12), Due = (long)Number(m,"due",0,1e12),
                            Trips = (long)Number(m,"trips",0,1e12)
                        };
                        if (stage != RunStage.Outbound && run.Marked < run.Started) continue;
                        if (stage == RunStage.Service && (run.Interval < 1 || run.DeliveredTrial < MiningLoop.Load - 1e-7)) continue;
                        s.Mining = run;
                        break;
                    }
                }
                int population = detachable ? 16 + 4 * s.Plan.Count(Block.Quarters) : s.Beds;
                int stores = 4 + s.Plan.Count(Block.Silo);
                for (int i = 0; i < s.Stocks.Length; i++)
                    s.Stocks[i] = Number(n, ((Freight)i).ToString(), 0, detachable ? (i == 0 ? 120 : 1200) * stores : s.Capacity((Freight)i));
                s.Residents = (int)Number(n, "residents", 2, population, 2);
                s.Recruits = (int)Number(n, "recruits", 0, population - s.Residents);
                s.Meals = Number(n, "meals", 0, (population) * 12);
                data.Sites.Add(s);
            }
            foreach (ConfigNode n in node.GetNodes("TRIAL"))
            {
                Settlement source = data.Find(Id(n, "origin"));
                uint pod = Id(n, "pod");
                Freight kind;
                if (source == null || pod == 0 || data.Manifest(pod) != null || !Kind(n, out kind)) continue;
                data.Trials.Add(new TrialCargo
                {
                    Pod = pod, Kind = kind, Source = source, Departed = Number(n, "departed", 0, 1e16)
                });
            }
            foreach (ConfigNode n in node.GetNodes("ROUTE"))
            {
                Settlement source = data.Find(Id(n, "origin")), destination = data.Find(Id(n, "destination"));
                Freight kind;
                if (source == null || destination == null || source == destination || !Kind(n, out kind)) continue;
                if (data.Routes.Exists(r => r.Source == source && r.Destination == destination && r.Kind == kind)) continue;
                data.Routes.Add(new FreightRoute
                {
                    Source = source, Destination = destination, Kind = kind,
                    TransitDays = (int)Number(n, "transit", 1, int.MaxValue, 1),
                    Enabled = Flag(n, "enabled"), InTransit = Flag(n, "loaded"),
                    Due = (long)Number(n, "due", 0, 1e12), Delivered = (long)Number(n, "delivered", 0, 1e12)
                });
            }
            return data;
        }
    }
}
