using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Farbound
{
    [KSPScenario(ScenarioCreationOptions.AddToAllGames, GameScenes.FLIGHT, GameScenes.SPACECENTER,
        GameScenes.EDITOR, GameScenes.TRACKSTATION)]
    public sealed class YardScenario : ScenarioModule
    {
        internal static YardScenario Current;
        internal readonly Dictionary<string, YardAccount> Accounts = new Dictionary<string, YardAccount>();
        internal readonly List<Blueprint> Plans = new List<Blueprint>();
        public override void OnLoad(ConfigNode node)
        {
            base.OnLoad(node);
            Current = this;
            Accounts.Clear();
            Plans.Clear();
            foreach (var n in node.GetNodes("FABRICATOR"))
            {
                int stock = 0;
                double finish = 0;
                string site = n.GetValue("site");
                if (string.IsNullOrEmpty(site)) continue;
                int.TryParse(n.GetValue("stock"), out stock);
                double.TryParse(n.GetValue("finish"), NumberStyles.Float, CultureInfo.InvariantCulture, out finish);
                Accounts[site] = new YardAccount(stock, finish);
            }
            foreach (var n in node.GetNodes("DESIGN"))
            {
                double mass;
                var ship = n.GetNode("CRAFT");
                if (ship == null || !double.TryParse(n.GetValue("mass"), NumberStyles.Float,
                    CultureInfo.InvariantCulture, out mass) || !YardMath.Finite(mass) || mass <= 0 ||
                    mass > YardMath.MaxKits / 10 || Plans.Count >= Blueprint.Limit) continue;
                Plans.Add(new Blueprint(n.GetValue("title"), mass, ship));
            }
        }
        public override void OnSave(ConfigNode node)
        {
            base.OnSave(node);
            foreach (var pair in Accounts)
            {
                var n = node.AddNode("FABRICATOR");
                n.AddValue("site", pair.Key);
                n.AddValue("stock", pair.Value.Banked);
                n.AddValue("finish", pair.Value.Finish.ToString("R", CultureInfo.InvariantCulture));
            }
            foreach (var plan in Plans)
            {
                var n = node.AddNode("DESIGN");
                n.AddValue("title", plan.Title);
                n.AddValue("mass", plan.Mass.ToString("R", CultureInfo.InvariantCulture));
                n.AddNode(plan.Ship.CreateCopy());
            }
        }
        private void OnDestroy() { if (Current == this) Current = null; }
    }

    internal sealed class Blueprint
    {
        public const int Limit = 8;
        internal readonly string Title;
        internal readonly double Mass;
        internal readonly ConfigNode Ship;
        internal int Price { get { return YardMath.Price(Mass); } }

        internal Blueprint(string title, double mass, ConfigNode ship)
        {
            Title = string.IsNullOrEmpty(title) ? "Unnamed design" : title;
            Mass = mass;
            Ship = ship.CreateCopy();
            Ship.name = "CRAFT";
        }

        internal static void Validate(ShipConstruct ship)
        {
            if (ship == null || ship.Count == 0 || ship.Count > YardMath.MaxParts || !ship.AreAllPartsConnected())
                throw new InvalidOperationException("Connect all parts on a design of up to 1,200 parts.");
            bool command = false;
            foreach (var part in ship.parts)
            {
                if (part == null || part.partInfo == null) throw new InvalidOperationException("A part is missing.");
                if (part.FindModuleImplementing<LaunchClamp>() != null)
                    throw new InvalidOperationException("Remove launch clamps before sending this design.");
                if (HighLogic.CurrentGame.Mode != Game.Modes.SANDBOX &&
                    (!ResearchAndDevelopment.PartTechAvailable(part.partInfo) ||
                    (HighLogic.CurrentGame.Mode == Game.Modes.CAREER && !ResearchAndDevelopment.PartModelPurchased(part.partInfo))))
                    throw new InvalidOperationException("Unlock " + part.partInfo.title + " before fabrication.");
                if (part.FindModuleImplementing<ModuleCommand>() != null) command = true;
            }
            if (!command) throw new InvalidOperationException("Add a command pod or a probe core to the design.");
            YardMath.Price(ship.GetTotalMass());
        }
    }

    public static class YardPanel
    {
        private static YardScenario last;
        private static int chosen, bearing, subpage;
        private static readonly string[] Modes = { "Fabrication", "Base assembly" };
        private static string message = "", confirm;
        private static readonly string[] PadDirections = { "N", "E", "S", "W", "Colony pad" };
        private static readonly string[] Directions = { "North", "East", "South", "West" };
        public static string Status()
        {
            var state = YardScenario.Current;
            return state == null ? "Loading designs" : state.Plans.Count + " / " + Blueprint.Limit + " designs on file";
        }
        public static void Draw()
        {
            var state = YardScenario.Current;
            if (state == null) { GUILayout.Label("Loading shipyard records."); return; }
            if (state != last) { last = state; chosen = bearing = 0; confirm = null; message = ""; }
            subpage = GUILayout.Toolbar(subpage, Modes);
            if (subpage == 1)
            {
                confirm = null;
                BasePanel.Draw();
                return;
            }
            var plans = state.Plans;
            GUILayout.Label("YARD DESIGNS     /     " + Status());
            if (HighLogic.LoadedSceneIsEditor && EditorLogic.fetch != null)
            {
                if (plans.Count < Blueprint.Limit && GUILayout.Button("File a copy of the current design"))
                {
                    try
                    {
                        var ship = EditorLogic.fetch.ship;
                        Blueprint.Validate(ship);
                        var blueprint = new Blueprint(ship.shipName, ship.GetTotalMass(), ship.SaveShip());
                        plans.Add(blueprint);
                        chosen = plans.Count - 1;
                        message = "Design filed. Visit an upgraded Hearth to begin fabrication.";
                        confirm = null;
                    }
                    catch (Exception ex) { message = ex.Message; }
                }
            }
            else GUILayout.Label("File designs from this tab in the VAB or SPH. Use probe cores for remote control. All new vessels launch empty of crew.");
            if (!string.IsNullOrEmpty(message)) GUILayout.Label(message);
            for (int i = 0; i < plans.Count; ++i)
            {
                var p = plans[i];
                if (GUILayout.Toggle(chosen == i, p.Title + "     /     " + p.Mass.ToString("N2") + " t     /     " + p.Price + " kits", GUI.skin.button)
                    && chosen != i) { chosen = i; message = ""; confirm = null; }
            }
            if (plans.Count == 0) return;
            chosen = Math.Min(chosen, plans.Count - 1);
            var plan = plans[chosen];
            if (HighLogic.LoadedSceneIsEditor)
            {
                if (GUILayout.Button(confirm == "delete" ? "Confirm removal from shipyard records" : "Remove selected copy"))
                {
                    if (confirm == "delete") { plans.RemoveAt(chosen); message = "Removed from shipyard records."; confirm = null; }
                    else confirm = "delete";
                }
                return;
            }
            if (LunaRelay.GuestMode)
            {
                GUILayout.Label("Ask the expedition manager to fabricate and release your vessel.");
                return;
            }
            string id, name;
            double stock;
            var v = HighLogic.LoadedSceneIsFlight && FlightGlobals.ready ? FlightGlobals.ActiveVessel : null;
            if (v == null || v.packed || TimeWarp.CurrentRateIndex != 0 ||
                !SettlementServices.TryGetSite(v, out id, out name, out stock))
            {
                confirm = null;
                GUILayout.Label("Visit a shipyard at 1×. Land within 2 km or rendezvous within 250 m at less than 2 m/s relative speed.");
                return;
            }

            YardAccount account;
            if (!state.Accounts.TryGetValue(id, out account)) account = new YardAccount();
            double now = Planetarium.GetUniversalTime();
            GUILayout.Space(8);
            GUILayout.Label(name + "    /    " + stock.ToString("N1") + " kits in store");
            GUILayout.Label("Fabricated or queued    " + account.Banked + " kits    /    This design needs " + plan.Price);
            int offer = account.Offer(plan.Price, stock);
            if (offer > 0 && GUILayout.Button("Fabricate " + offer + " kits at this site"))
            {
                if (account.Fabricate(offer, now, cost => SettlementServices.TrySpendKits(id, cost)))
                {
                    state.Accounts[id] = account;
                    message = "Work queued. Fabricated kits stay at this yard and can serve any filed design.";
                }
                else message = "Local stock changed. Check the stores.";
                confirm = null;
            }
            if (account.Banked < plan.Price && offer == 0) GUILayout.Label("Deliver or produce more kits. Each tonne of wet mass consumes 10 kits.");
            if (now < account.Finish) GUILayout.Label("Ready in " + Math.Ceiling(account.Finish - now).ToString("N0") + " s   /   90 s per kit");
            if (!account.Ready(plan.Price, now)) return;
            var site = SettlementServices.GetSite(id);
            bool pad = v.Landed && site != null && site.Plan.Port >= 0;
            if (pad)
            {
                GUILayout.Label("Colony pad   /   " + SitePlan.Apron + " m from HQ at " + site.Plan.Heading.ToString("0.0") + "°");
                bearing = GUILayout.Toolbar(bearing, PadDirections);
            }
            else if (v.Landed)
            {
                if (bearing >= Directions.Length) bearing = 0;
                GUILayout.Label("Release direction from the active vessel");
                bearing = GUILayout.Toolbar(bearing, Directions);
            }
            else GUILayout.Label("Release ahead of the active vessel on the same orbit.");
            GUILayout.Label("Preview build. Quicksave first and check for clear, level ground or an empty approach.");
            var launchSite = pad && bearing == 4 ? site : null;
            var key = id + "-" + v.id + "-" + chosen + "-" + bearing + "-" + (launchSite == null ? -1 : launchSite.Plan.Port);
            if (!GUILayout.Button(confirm == key ? "Confirm release and spend " + plan.Price + " kits" : "Prepare release")) return;
            if (confirm != key) { confirm = key; return; }
            confirm = null;
            try
            {
                if (!SettlementServices.TryGetSite(v, out string active, out _, out _) || active != id)
                    throw new InvalidOperationException("Move back into yard range.");
                bool built = account.Release(plan.Price, now, () => YardLaunch.Build(plan, v, bearing * 90, launchSite));
                message = built ? plan.Title + " released. Switch vessels to take command." : "Release failed. Fabricated kits retained.";
            }
            catch (Exception ex)
            {
                message = "Could not release. " + ex.Message;
                Debug.LogWarning("[Farbound] Yard release failed: " + ex);
            }
        }
    }
}
