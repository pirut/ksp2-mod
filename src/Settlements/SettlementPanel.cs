using System;
using UnityEngine;

namespace Farbound
{
    public static class SettlementPanel
    {
        private static readonly string[] Pages = { "Operations", "Facilities", "Transfer", "Routes", "Plan" };
        private static readonly string[] Modes = { "Balanced", "Kits", "Fuel", "Store ore" };
        private static readonly string[] Sizes = { "10", "100", "1,000", "Max" };
        private static readonly double[] Amounts = { 10, 100, 1000, 1000000 };
        private static readonly string[] Effects =
        {
            "4 more beds", "4 more meals per day", "one more extraction line",
            "one more processing line and pellet refining", "more storage for all three stocks",
            "local vessel construction"
        };
        private static SettlementNetwork last;
        private static uint selected;
        private static string siteName = "", message = "";
        private static int tab, size = 1;
        private static float messageUntil;

        public static string Status()
        {
            var game = SettlementScenario.Current;
            if (LunaRelay.GuestMode) return "Managed through Friends";
            if (game == null || game.Data.Sites.Count == 0) return "No settlements";
            int residents = 0;
            foreach (var site in game.Data.Sites) residents += site.Residents;
            return game.Data.Sites.Count + " sites   /   " + residents + " residents";
        }

        private static void Tell(string text)
        {
            message = text;
            messageUntil = Time.realtimeSinceStartup + 8f;
        }

        public static void Draw()
        {
            var game = SettlementScenario.Current;
            if (LunaRelay.GuestMode)
            {
                GUILayout.Label("Use Friends to join the settlement manager or manage this Luna server. One manager handles inventory and construction.");
                return;
            }
            if (game == null || !HighLogic.LoadedSceneIsFlight)
            {
                GUILayout.Label("Launch a Farbound Hearth with a crewed cabin. Land or reach a stable orbit to establish a site.");
                if (game != null)
                    foreach (Settlement site in game.Data.Sites)
                        GUILayout.Label(site.Name + "  /  " + site.Body + "    " + site.Stock(Freight.Kits).ToString("N1") + " kits");
                return;
            }
            if (!game.Ready || !FlightGlobals.ready)
            {
                GUILayout.Label("Synchronizing settlement shifts with mission time...");
                return;
            }

            var data = game.Data;
            var v = FlightGlobals.ActiveVessel;
            if (last != data)
            {
                last = data;
                selected = 0;
                siteName = message = "";
                tab = 0;
            }
            if (Time.realtimeSinceStartup < messageUntil && message.Length > 0) GUILayout.Label(message);
            Settlement local = game.Nearby(v, false);
            if (local == null && SettlementServices.NewCore(game, v) != null)
            {
                GUILayout.Label("Commission a Hearth   /   uses 10 kits");
                GUILayout.BeginHorizontal();
                if (siteName.Length == 0) siteName = v.mainBody.bodyName + " " + (data.Sites.Count + 1);
                GUI.SetNextControlName("FarboundInputSite");
                siteName = GUILayout.TextField(siteName, 28, GUILayout.Width(228));
                if (GUILayout.Button("Establish site"))
                {
                    uint core;
                    Tell(SettlementServices.Found(game, v, siteName, out core));
                    if (core != 0) { selected = core; siteName = ""; tab = 0; }
                }
                GUILayout.EndHorizontal();
            }
            if (data.Sites.Count == 0)
            {
                GUILayout.Label("Pick a Farbound Hearth in Utility and add a crewed cabin. Land on solid ground off the pad or reach orbit above the atmosphere.");
                GUILayout.Label("Leave the Hearth in place. Its remaining kits go into storage. Surface sites mine ore. Stations need imports.");
                return;
            }

            Settlement siteNow = data.Find(selected) ?? local ?? data.Sites[0];
            selected = siteNow.Core;
            int index = data.Sites.IndexOf(siteNow);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("<", GUILayout.Width(32)))
                selected = data.Sites[(index + data.Sites.Count - 1) % data.Sites.Count].Core;
            GUILayout.Label(siteNow.Name + "   /   " + (index + 1) + " of " + data.Sites.Count);
            if (local != null && local != siteNow && GUILayout.Button("Local", GUILayout.Width(65))) selected = local.Core;
            if (GUILayout.Button(">", GUILayout.Width(32))) selected = data.Sites[(index + 1) % data.Sites.Count].Core;
            GUILayout.EndHorizontal();

            bool here = game.InRange(siteNow, v);
            string link = here ? "In range" : siteNow.Online ? "Remote" : "Offline";
            GUILayout.Label(siteNow.Body + (siteNow.Orbital ? " orbit" : " surface") + "   /   " + link +
                "    " + siteNow.Residents + " residents    " + siteNow.Recruits + " waiting");
            GUILayout.Label("Kits  " + Display(siteNow, Freight.Kits) + "      Ore  " + Display(siteNow, Freight.Ore)
                + "      Fuel  " + Display(siteNow, Freight.Propellant));
            tab = GUILayout.Toolbar(tab, Pages);
            if (!siteNow.Online)
                GUILayout.Label("Hearth missing or out of position. Restore it to the original body and orbit or within 2 km of the landing site.");
            if (tab == 0) Operations(siteNow, data);
            else if (tab == 1) Facilities(siteNow);
            else if (tab == 2)
            {
                if (here && !v.packed) Transfer(game, siteNow, v);
                else Contact(siteNow);
            }
            else if (tab == 4) PlanPanel.Draw(siteNow);
            else Routes(game, siteNow, v, here && !v.packed);
        }

        private static string Display(Settlement s, Freight kind)
        {
            return s.Stock(kind).ToString("0.#") + "/" + s.Capacity(kind).ToString("0");
        }

        private static void Operations(Settlement s, SettlementNetwork data)
        {
            double remaining = Math.Max(0, data.LastUT + SettlementNetwork.Day - Planetarium.GetUniversalTime());
            GUILayout.Label("Next shift in " + TimeSpan.FromSeconds(Math.Min(remaining, SettlementNetwork.Day)).ToString(@"h\:mm\:ss"));
            if (s.Orbital) GUILayout.Label("Bring ore by ship or arrange regular deliveries.");
            else GUILayout.Label("Surface mine   /   " + s.MiningRate(s.Workers).ToString("N1") +
                " ore per day     " + s.Latitude.ToString("0.000") + "°, " + s.Longitude.ToString("0.000") + "°");
            GUILayout.Label("Processing capacity   /   " + s.ProcessingRate(s.Workers).ToString("N0") + " ore per day");
            s.Mode = (Industry)GUILayout.Toolbar((int)s.Mode, Modes);
            GUILayout.Label("Each 12.5 ore yields 1 kit or 10 fuel. Balanced mode shares output until a bin fills.");
            GUILayout.Label("Housing   " + s.Residents + "/" + s.Beds + "      Meals per day   " + s.Garden +
                "      Reserve   " + s.Meals.ToString("N0"));
            if (s.Residents > s.Beds)
                GUILayout.Label("Reconnect accommodation or add a habitat to bring all residents back on shift.");
            else if (s.Garden < s.Residents)
                GUILayout.Label("Meals are running low. Build a greenhouse to keep every resident working.");
            else if (s.Recruits > 0 && (s.Beds <= s.Residents || (s.Garden <= s.Residents && s.Meals < 8 * (s.Residents + 1))))
                GUILayout.Label("Build " + (s.Beds <= s.Residents ? "a habitat" : "a greenhouse") + " to admit waiting residents.");
            else GUILayout.Label("First off-world orbits, landings and new types of settlement draw recruits. Each new worker increases output.");
            GUILayout.Label(s.HasYard ? "Shipyard online. Bring a vessel into range to build." : "Open Plan to place a dock or pad for 30 kits. Facilities also offers a basic shipyard.");
        }

        private static void Facilities(Settlement site)
        {
            for (int i = 0; i < site.Buildings.Length; i++)
            {
                Facility f = (Facility)i;
                if (site.Orbital && f == Facility.Drill) continue;
                int cost = site.Price(f);
                GUILayout.BeginHorizontal();
                GUILayout.Label(f + "  " + site.Level(f) + (site.Bonuses[i] > 0 ? "  *" : "") + "   /   " + Effects[i]);
                if (site.CanBuild(f) && GUILayout.Button("Add  " + cost + " kits", GUILayout.Width(118)))
                    Tell(site.Build(f) ? f + " installed." : "Check the Hearth and available kits.");
                GUILayout.EndHorizontal();
            }
            GUILayout.Label("* Powered physical section. Upgrades use local stock. All but the shipyard accept three levels.");
        }

        private static void Contact(Settlement site)
        {
            GUILayout.Label(site.Orbital ? "At normal speed, dock or approach within 250 m at 2 m/s relative speed or less."
                : "Land within 2 km of the Hearth and stop time warp.");
        }

        private static void Transfer(SettlementScenario game, Settlement s, Vessel v)
        {
            GUILayout.Label("Move up to this many vessel resource units");
            size = GUILayout.Toolbar(size, Sizes);
            GUILayout.BeginHorizontal();
            Exchange(game, s, v, Freight.Kits, SettlementServices.KitResource, 1, "Deposit kits", true);
            Exchange(game, s, v, Freight.Kits, SettlementServices.KitResource, 1, "Load kits");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            Exchange(game, s, v, Freight.Ore, "Ore", 1, "Deposit ore", true);
            Exchange(game, s, v, Freight.Ore, "Ore", 1, "Load ore");
            GUILayout.EndHorizontal();
            GUILayout.Label("Fill unlocked tanks from the fuel reserve");
            GUILayout.BeginHorizontal();
            Exchange(game, s, v, Freight.Propellant, "LiquidFuel", 2, "Liquid fuel");
            Exchange(game, s, v, Freight.Propellant, "Oxidizer", 2, "Oxidizer");
            Exchange(game, s, v, Freight.Propellant, "MonoPropellant", 2.5, "Monopropellant");
            GUILayout.EndHorizontal();
            if (PartResourceLibrary.Instance.GetDefinition("FarboundHydrogen") != null)
                Exchange(game, s, v, Freight.Propellant, "FarboundHydrogen", 100, "Load liquid hydrogen");
            if (s.Level(Facility.Foundry) == 0 && s.Plan.Count(Block.Refinery) == 0) GUILayout.Label("Add a foundry to refine fusion pellets.");
            else if (PartResourceLibrary.Instance.GetDefinition("FarboundPellets") != null)
                Exchange(game, s, v, Freight.Propellant, "FarboundPellets", 2, "Load fusion pellets");
            if ((s.Level(Facility.Foundry) > 0 || s.Plan.Count(Block.Refinery) > 0) &&
                PartResourceLibrary.Instance.GetDefinition("FarboundPulseCell") != null)
                Exchange(game, s, v, Freight.Propellant, "FarboundPulseCell", 5, "Load pulse cells");
        }

        private static void Exchange(SettlementScenario game, Settlement site, Vessel v, Freight kind,
            string resource, double ratio, string text, bool deposit = false)
        {
            if (!GUILayout.Button(text)) return;
            double moved = SettlementServices.Transfer(game, site, v, kind, resource,
                deposit ? Amounts[size] : -Amounts[size], ratio);
            Tell(moved > 0 ? text + "   /   " + moved.ToString("N2") + " units" :
                "No transfer. Check stock, free space and unlocked tanks.");
        }

        private static void Routes(SettlementScenario game, Settlement site, Vessel v, bool here)
        {
            var data = game.Data;
            MiningPanel.Draw(game, site, v, here);
            GUILayout.Space(7);
            GUILayout.Label("COURIER SERVICE");
            GUILayout.Label("Prove a route by flying a sealed tonne to a second site. The return trip takes just as long. Dispatches use fuel and stock.");
            bool hasPod = false;
            if (!here) Contact(site);
            else foreach (Part p in v.parts)
            {
                if (!SettlementServices.Named(p, SettlementServices.PodPart)) continue;
                hasPod = true;
                TrialCargo trial = data.Manifest(p.persistentId);
                if (trial == null)
                {
                    GUILayout.Label("Seal a tonne in Courier " + p.persistentId);
                    GUILayout.BeginHorizontal();
                    for (int i = 0; i < 3; i++)
                    {
                        Freight kind = (Freight)i;
                        if (GUILayout.Button(SettlementNetwork.LoadSize(kind) + " " + kind))
                            Tell(SettlementServices.Courier(game, site, v, p, kind)
                                ? "Cargo locked. Fly this pod to the destination." : "Check the pod and local stock.");
                    }
                    GUILayout.EndHorizontal();
                }
                else
                {
                    bool cancel = trial.Source == site;
                    GUILayout.Label("Courier " + p.persistentId + "   /   " + trial.Kind + " from " + trial.Source.Name);
                    if (GUILayout.Button(cancel ? "Return cargo" : "Deliver cargo and open route"))
                        Tell(SettlementServices.Courier(game, site, v, p, trial.Kind)
                            ? (cancel ? "Cargo returned." : "Delivered. Repeating service available.")
                            : "Check destination storage and the cargo seal.");
                }
            }
            if (here && !hasPod) GUILayout.Label("Attach a Farbound Courier to carry the first load.");
            for (int i = data.Routes.Count - 1; i >= 0; i--)
            {
                FreightRoute r = data.Routes[i];
                if (r.Source != site && r.Destination != site) continue;
                GUILayout.Label(r.Source.Name + "  >  " + r.Destination.Name + "   /   " + r.Kind +
                    "    " + r.TransitDays + " d per leg    " + r.Fee + " fuel");
                string state = r.Due > data.Days
                    ? (r.InTransit ? "Inbound" : "Returning") + " in " + (r.Due - data.Days) + " d"
                    : r.Hold ?? "Ready";
                GUILayout.BeginHorizontal();
                GUILayout.Label(state + "   /   " + r.Delivered + " auto deliveries");
                if (GUILayout.Button(r.Enabled ? "Pause" : "Resume", GUILayout.Width(82))) r.Enabled = !r.Enabled;
                if (!r.Enabled && !r.InTransit && GUILayout.Button("Remove", GUILayout.Width(82))) data.Routes.RemoveAt(i);
                GUILayout.EndHorizontal();
            }
        }
    }
}
