using System;
using System.Globalization;
using UnityEngine;

namespace Farbound
{
    public static class MultiplayerPanel
    {
        private static readonly string[] Sections = { "Mission", "Supplies" };
        private static readonly string[] Types = { "Co-op", "Race" };
        private static readonly string[] Orders =
        {
            "Habitat", "Greenhouse", "Drill", "Foundry", "Depot", "Shipyard", "10 kits", "100 ore", "100 fuel"
        };
        private static string code = "", note = "";
        private static int page, mode, target = -1, action, selected;
        private static bool confirm, leaving;
        private static float noteUntil;

        private static string Tag(uint id) { return id.ToString("X8", CultureInfo.InvariantCulture); }
        private static string Body(int id)
        {
            var b = LunaRelay.Body(id);
            return b != null ? b.bodyName : "Away";
        }

        public static string Status()
        {
            var link = LunaRelay.Current;
            if (link == null || !link.Available) return "Luna Multiplayer optional";
            var room = link.Room;
            if (room == null) return "Join a flight";
            return room.Lead == null ? "Waiting for manager" : (room.Peers.Count + 1) + " pilots";
        }

        public static void Draw()
        {
            var link = LunaRelay.Current;
            if (link == null || !link.Available)
            {
                GUILayout.Label(link == null ? "Luna Multiplayer is optional." : link.State);
                GUILayout.Label("Use matching KSP 1.12.5, Farbound, planet packs and Luna Multiplayer 0.29.2 on a trusted server. Pick one settlement manager.");
                GUILayout.Label("Fly a shared cargo run or race to land on another world. Single-player flight works without Luna.");
                return;
            }
            if (Time.realtimeSinceStartup < noteUntil) GUILayout.Label(note);
            var room = link.Room;
            if (room == null)
            {
                leaving = false;
                GUILayout.Label(link.State);
                GUILayout.Label("Only one manager per Luna server. Everyone else joins with the manager's eight-digit code.");
                GUILayout.Label("The server relays flight status, milestone results and requests. The manager shares site stocks. Codes are visible to other clients.");
                GUILayout.BeginHorizontal();
                GUI.SetNextControlName("FarboundInputRoom");
                code = GUILayout.TextField(code, 8, GUILayout.Width(160)).Trim().ToUpperInvariant();
                if (GUILayout.Button("Join as pilot"))
                {
                    uint id;
                    if (code.Length != 8 || !uint.TryParse(code, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out id) || id == 0)
                        Tell("Enter all eight characters of the manager code.");
                    else if (!link.Join(id)) Tell("Unable to join. Check the Luna connection.");
                    else confirm = false;
                }
                GUILayout.EndHorizontal();
                if (!confirm)
                {
                    if (GUILayout.Button("Manage this expedition")) confirm = true;
                }
                else
                {
                    GUILayout.Label("Luna will back up this client's settlement records and names, exploration progress and complete shipyard designs for this server, including future connections. Use a fresh server save and only publish designs you can share.");
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Publish as sole manager"))
                    {
                        if (!link.Join(0)) Tell("Could not publish. Reconnect after a pilot session.");
                        confirm = false;
                    }
                    if (GUILayout.Button("Cancel")) confirm = false;
                    GUILayout.EndHorizontal();
                }
                return;
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label("Room " + Tag(room.Self.Room) + (room.Manager ? "   /   Manager" : "   /   Pilot " + Tag(room.Self.Pilot)));
            if (GUILayout.Button("Leave", GUILayout.Width(80)))
            {
                if (room.Manager) leaving = true;
                else link.Leave();
            }
            GUILayout.EndHorizontal();
            if (leaving && room.Manager)
            {
                GUILayout.Label("Luna checks server backups about every 30 seconds. Verify the last changes reached the server before leaving or they could be lost.");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Leave now")) { link.Leave(); leaving = false; }
                if (GUILayout.Button("Stay")) leaving = false;
                GUILayout.EndHorizontal();
                return;
            }
            if (room.Lead == null)
            {
                GUILayout.Label("Waiting for the manager's signal. Confirm the room code and server.");
                return;
            }
            page = GUILayout.Toolbar(page, Sections);
            if (page == 0) Mission(room);
            else Supplies(room);
        }

        private static void Tell(string text)
        {
            note = text;
            noteUntil = Time.realtimeSinceStartup + 7f;
        }

        private static void Mission(MissionRoom room)
        {
            var lead = room.Lead;
            if (room.Manager && lead.Mode == MissionKind.Lobby && FlightGlobals.Bodies != null)
            {
                var bodies = FlightGlobals.Bodies.FindAll(b => b != null && !b.isStar);
                if (bodies.Count > 0)
                {
                    if (target < 0 || target >= bodies.Count) target = Math.Max(0, bodies.FindIndex(b => b.bodyName == "Mun"));
                    mode = GUILayout.Toolbar(mode, Types);
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("<", GUILayout.Width(34))) target = (target + bodies.Count - 1) % bodies.Count;
                    GUILayout.Label("Destination   " + bodies[target].bodyName);
                    if (GUILayout.Button(">", GUILayout.Width(34))) target = (target + 1) % bodies.Count;
                    GUILayout.EndHorizontal();
                    if (GUILayout.Button("Start " + Types[mode]))
                        room.Start(mode == 0 ? MissionKind.Expedition : MissionKind.Race, bodies[target].flightGlobalsIndex);
                }
            }
            if (lead.Mode == MissionKind.Lobby)
                GUILayout.Label("Co-op needs two pilots. One enters orbit and another lands a crew. A race rewards the first crewed landing report.");
            else
            {
                GUILayout.Label(lead.Mode + "    /    " + Body(lead.Target) + "    /    Round " + lead.Round);
                if (lead.First != 0)
                    GUILayout.Label(lead.Second == 0 ? "Winner   " + Tag(lead.First) :
                        "Mission complete   " + Tag(lead.First) + " in orbit and " + Tag(lead.Second) + " on the surface");
                else GUILayout.Label(lead.Mode == MissionKind.Race ? "First new crewed landing wins." :
                    "One pilot must enter stable orbit. A different pilot must land a crew.");
                if (room.Manager && GUILayout.Button("Return to lobby")) room.Start(MissionKind.Lobby, -1);
            }

            foreach (var p in room.Pilots())
            {
                string score = "";
                if (p.Round == lead.Round && lead.Mode != MissionKind.Lobby)
                    score = ((p.Badges & 1) != 0 ? "   Orbit earned" : "") + ((p.Badges & 2) != 0 ? "   Landed" : "");
                GUILayout.Label(Tag(p.Pilot) + "   " + (p.Phase == FlightPhase.Away ? "Away" : Body(p.Body) + " " + p.Phase) + score);
            }
            GUILayout.Label("Enter orbit or land after the round starts. Control the same vessel before and after the event. The manager records reports in arrival order.");
        }

        private static void Supplies(MissionRoom room)
        {
            var sites = room.Lead.Sites;
            if (sites.Count == 0)
            {
                GUILayout.Label("The manager must visit flight with at least one Hearth established.");
                return;
            }
            selected = Math.Max(0, Math.Min(selected, sites.Count - 1));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("<", GUILayout.Width(32))) selected = (selected + sites.Count - 1) % sites.Count;
            var s = sites[selected];
            GUILayout.Label("Site " + s.Core + "   /   " + Body(s.Body) + (s.Orbital ? " orbit" : " surface"));
            if (GUILayout.Button(">", GUILayout.Width(32))) selected = (selected + 1) % sites.Count;
            GUILayout.EndHorizontal();
            GUILayout.Label((s.Online ? "Online" : "Offline") + (s.Yard ? "   Shipyard" : "") +
                "      Kits  " + s.Kits + "      Ore  " + s.Ore + "      Fuel  " + s.Fuel);
            if (room.Manager)
            {
                GUILayout.Label("Changes spend your site stock. For freight, take control of an empty Courier at the requested site. Hand the loaded ship back through Luna.");
                foreach (var guest in room.Peers.Values)
                {
                    if (!room.Pending(guest)) continue;
                    var game = SettlementScenario.Current;
                    Settlement site = game == null ? null : game.Data.Find(guest.Core);
                    string cost = guest.Order >= WorkOrder.Kits ? "load " : "build ";
                    cost += Orders[(int)guest.Order - 1];
                    if (guest.Order < WorkOrder.Kits && site != null)
                        cost += " for " + site.Price((Facility)((int)guest.Order - 1)) + " kits";
                    GUILayout.Label(Tag(guest.Pilot) + "   /   " + (site == null ? "Missing site" : site.Name) + "   /   " + cost);
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Approve"))
                        Tell(room.Decide(guest, LunaRelay.Fulfil) ? "Order completed." :
                            "Check flight, site stock, facility limits and the active Courier.");
                    if (GUILayout.Button("Decline")) { room.Decide(guest, null); Tell("Order declined."); }
                    GUILayout.EndHorizontal();
                }
            }
            else if (room.Self.Order != WorkOrder.None)
            {
                GUILayout.Label("Requested " + Orders[(int)room.Self.Order - 1] + " at site " + room.Self.Core);
                if (GUILayout.Button("Withdraw request")) room.Self.Order = WorkOrder.None;
            }
            else if (s.Online)
            {
                if (!String.IsNullOrEmpty(room.Reply)) GUILayout.Label(room.Reply);
                action = GUILayout.SelectionGrid(action, Orders, 3);
                if (GUILayout.Button("Request " + Orders[action])) room.Request(s.Core, (WorkOrder)(action + 1));
                GUILayout.Label("The manager approves changes. Use Luna to take over a loaded Courier. Return control at the destination for unloading.");
            }
        }
    }
}
