using System;
using System.Linq;
using UnityEngine;

namespace Farbound
{
    internal static class AgencyDesk
    {
        private static readonly string[] Names = AgencyCenter.All.Select(c => c.Name).ToArray();
        private static readonly string[] Owners = Names.Concat(new[] { "Common" }).ToArray();
        private static int selected, owner;
        private static uint editing;
        private static bool reveal;
        private static AgencyBook last;

        internal static void Draw(MissionRoom room)
        {
            var scenario = FarboundAgencyScenario.Current;
            if (scenario == null) { GUILayout.Label("Waiting for the agency register."); return; }
            bool solo = room == null;
            var book = solo ? scenario.Book : room.Lead.Book;
            byte team = solo ? book.Active : room.Self.Team;
            if (last != (solo ? book : room.Self.Book))
            {
                last = solo ? book : room.Self.Book;
                selected = AgencyBook.Valid(team) ? team : 0;
                reveal = false;
                editing = 0;
            }

            GUILayout.Label(AgencyBook.Valid(team) ? "Flying for " + AgencyBook.Name(team) : "Choose a home program");
            selected = GUILayout.SelectionGrid(selected, Names, 2);
            byte pick = (byte)selected;
            var center = AgencyCenter.All[selected];
            var state = book.Teams[selected];
            GUILayout.Label(center.Name + "   /   " + state.Score + " points    " + state.Credits + " credits    " +
                state.Wins + " wins    " + state.Contributions + " contributions");
            if (team != pick)
            {
                if (!solo && (room.Lead.Mode != MissionKind.Lobby || room.Self.Order != WorkOrder.None))
                    GUILayout.Label("Change sides in the lobby with no open requests.");
                else if (GUILayout.Button((solo ? "Represent " : "Join ") + center.Name))
                {
                    if (solo || room.SetTeam(pick))
                    {
                        if (solo || room.Manager) book.Active = pick;
                        team = pick;
                    }
                }
            }
            else if (solo && GUILayout.Button("Stand down from the program")) book.Active = AgencyBook.Public;

            GUILayout.Label(center.Pad + "    /    " + center.Specialty + "    " + center.MinTilt + "° to " + center.MaxTilt + "°");
            GUILayout.Label(Mark(state, 1) + "Land within 5 km of headquarters    +2");
            GUILayout.Label(Mark(state, 2) + "Launch from this pad and reach 30 km    +4");
            GUILayout.Label(Mark(state, 4) + "From this pad, enter the specified Kerbin orbit    +8");
            GUILayout.Label(Mark(state, 8) + "From this pad, land a crew on another world    +12");
            GUILayout.Label("Each goal pays once per agency. Earned points also add trade credits.");

            if (!FarboundAgencyScenario.StockHome)
                GUILayout.Label("The four mapped headquarters need stock-size Kerbin. Other destinations still support multiplayer rounds.");
            else
            {
                reveal = GUILayout.Toggle(reveal, "Show pad locations (discovery spoilers)");
                if (reveal)
                {
                    GUILayout.Label(center.Latitude.ToString("0.00") + "° latitude    " + center.Longitude.ToString("0.00") + "° longitude");
                    if (HighLogic.LoadedSceneIsFlight)
                    {
                        GUILayout.BeginHorizontal();
                        if (GUILayout.Button(scenario.Showing ? "Remove four markers" : "Mark four pads"))
                            if (!scenario.Mark()) MultiplayerPanel.Tell("The waypoint service is not ready.");
                        if (scenario.Showing && GUILayout.Button("Toggle navigation"))
                            if (!scenario.Navigate(pick)) MultiplayerPanel.Tell("The navball is unavailable.");
                        GUILayout.EndHorizontal();
                    }
                }
                if (HighLogic.LoadedSceneIsEditor)
                {
                    string pad = FarboundAgencyScenario.EditorPad(pick);
                    if (pad != null && GUILayout.Button("Select " + center.Pad + " for this craft"))
                        MultiplayerPanel.Tell(FarboundAgencyScenario.SelectPad(pick)
                            ? "Pad selected. Verify it in the stock launch menu before liftoff." : "The pad is no longer available.");
                    if (pad == null) GUILayout.Label("Discover this pad and check the stock launch menu. Farbound selects only a site that KSP confirms is open.");
                }
            }
            if (FarboundAgencyScenario.StockHome) Headquarters(room, book, pick, team);
            if (!solo) Diplomacy(room);
        }

        private static void Headquarters(MissionRoom room, AgencyBook book, byte pick, byte team)
        {
            // A physical headquarters is a crew-built Hearth within the home pad district.
            // Link it to the same persistent part ID used for stocks and cargo approvals.
            uint core = 0;
            bool yard = false;
            int stock = 0;
            if (room != null)
            {
                foreach (SiteReport s in room.Lead.Sites)
                {
                    if (!s.Online || s.Center != pick) continue;
                    core = s.Core; yard = s.Yard; stock = s.Kits;
                    if (book.Owner(core) == pick) break;
                }
            }
            else if (SettlementScenario.Current != null && SettlementScenario.Current.Ready)
            {
                foreach (var s in SettlementScenario.Current.Data.Sites)
                {
                    if (!s.Online || FarboundAgencyScenario.HomePad(s) != pick) continue;
                    core = s.Core; yard = s.HasYard; stock = (int)s.Stock(Freight.Kits);
                    if (book.Owner(core) == pick) break;
                }
            }
            if (core == 0)
            {
                GUILayout.Label("To open a headquarters, commission a Hearth within 5 km of the pad. Keep the launch path clear.");
                return;
            }
            byte assigned = book.Owner(core);
            if (assigned == pick)
                GUILayout.Label("Hearth " + core + "    /    " + stock + " kits    /    " +
                    (yard ? "Shipyard open" : "Build a shipyard for local dispatch"));
            else if (assigned == AgencyBook.Public && team == pick &&
                (room == null || (room.Manager && room.Self.Mode == MissionKind.Lobby)))
            {
                if (GUILayout.Button("Register Hearth " + core + " as " + AgencyBook.Name(pick) + " headquarters"))
                    MultiplayerPanel.Tell(book.Assign(core, pick) ? "Headquarters registered." : "The agency register is full.");
            }
            else GUILayout.Label("Hearth " + core + "    /    Operator    " + AgencyBook.Name(assigned));
        }

        private static string Mark(AgencyStanding t, int mask) { return (t.Campaign & mask) != 0 ? "Done   " : "Open   "; }

        internal static void Diplomacy(MissionRoom room)
        {
            var book = room.Lead.Book;
            GUILayout.Space(8);
            GUILayout.Label("Agency standings   /   points, wins and credits");
            for (byte i = 0; i < AgencyBook.Count; i++)
            {
                var team = book.Teams[i];
                GUILayout.Label(Names[i] + "    " + team.Score + " pts     " + team.Wins + " wins     " +
                    team.Credits + " cr     " + team.Orders + " orders");
            }
            bool lobby = room.Lead.Mode == MissionKind.Lobby;
            GUILayout.Label("Allied crews can share an orbit and landing and trade without fees.");
            if (lobby)
            {
                GUILayout.Label("Vote for a partner. A majority on both sides lets the manager sign.");
                for (byte i = 0; i < AgencyBook.Count; i++)
                {
                    if (i == room.Self.Team || book.Allied(i, room.Self.Team)) continue;
                    bool voted = room.Self.Offer == i;
                    if (GUILayout.Button((voted ? "Withdraw vote for " : "Support alliance with ") + Names[i]))
                        room.Self.Offer = voted ? AgencyBook.Public : i;
                }
                foreach (var pilot in room.Pilots())
                    if (pilot.Offer != AgencyBook.Public)
                        GUILayout.Label(pilot.Pilot.ToString("X8") + "    " + Names[pilot.Team] + "  >  " + Names[pilot.Offer]);
            }
            for (byte a = 0; a < AgencyBook.Count; a++)
                for (byte b = (byte)(a + 1); b < AgencyBook.Count; b++)
                {
                    bool active = book.Allied(a, b);
                    string pact = Names[a] + " + " + Names[b];
                    if (active) GUILayout.Label("Allied    " + pact);
                    if (room.Manager && lobby && (active || room.CanSign(a, b)) &&
                        GUILayout.Button((active ? "Dissolve " : "Sign ") + pact))
                        room.ChangePact(a, b, !active);
                }
        }

        internal static void Ownership(MissionRoom room, SiteReport site)
        {
            var book = room.Lead.Book;
            byte current = book.Owner(site.Core);
            GUILayout.Label("Operated by " + AgencyBook.Name(current) + "    /    " + (site.Orbital ? "Orbit" : "Ground"));
            if (!room.Manager || room.Self.Mode != MissionKind.Lobby) return;
            if (editing != site.Core)
            {
                editing = site.Core;
                owner = current == AgencyBook.Public ? 4 : current;
            }
            owner = GUILayout.SelectionGrid(owner, Owners, 3);
            byte pick = owner == 4 ? AgencyBook.Public : (byte)owner;
            if (pick != current && GUILayout.Button("Assign to " + AgencyBook.Name(pick)))
                MultiplayerPanel.Tell(book.Assign(site.Core, pick) ? "Operator updated. Review pending quotes." :
                    "Operator register full. Unassign a site before adding one.");
        }

        internal static void ServiceBoard(MissionRoom room)
        {
            var manager = room.Lead;
            GUILayout.Label("Active consignments and regular flights");
            if (manager.Services.Count == 0) GUILayout.Label("No manifests on the manager's latest flight report.");
            foreach (var s in manager.Services)
            {
                if (s.Pod != 0)
                    GUILayout.Label("Courier " + s.Pod + "    /    " + s.Cargo + " from site " + s.From);
                else
                    GUILayout.Label(s.From + "  >  " + s.To + "    " + s.Cargo + "   " + s.Days + " d   " +
                        s.Delivered + " delivered    " + (s.Loaded ? "Inbound" : s.Enabled ? "Active" : "Paused"));
            }
            GUILayout.Label("Transfer control of a Courier through Luna. The manager unloads it at the destination under Colonies. Sealed shipments and routes remain in the manager's server backup.");
        }
    }
}
