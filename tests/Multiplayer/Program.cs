using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using Farbound;

internal static class Program
{
    private static int count;
    private static void Check(bool result, string name)
    {
        if (!result) throw new Exception(name);
        count++;
    }

    private static void Races()
    {
        var manager = new MissionRoom(50, 50);
        var guest = new MissionRoom(123, 50);
        Guid ship = Guid.NewGuid();
        manager.Receive(guest.Broadcast(), 0);
        manager.Start(MissionKind.Race, 3);
        Check(guest.Receive(manager.Broadcast(), 0), "Room beacon");
        guest.Observe(ship, 3, FlightPhase.Surface, true);
        Check(guest.Self.Badges == 0, "No pre-positioning");
        guest.Observe(ship, 3, FlightPhase.Transit, true);
        guest.Observe(Guid.NewGuid(), 3, FlightPhase.Surface, true);
        Check(guest.Self.Badges == 0, "No credit for switching");
        guest.Observe(ship, 3, FlightPhase.Surface, true);
        Check(guest.Self.Badges == 0, "Returning to an already landed vessel grants no credit");
        guest.Observe(ship, 3, FlightPhase.Transit, true);
        guest.Observe(Guid.Empty, -1, FlightPhase.Away, false);
        guest.Observe(ship, 3, FlightPhase.Surface, true);
        Check(guest.Self.Badges == 0, "Regaining control after a landing grants no credit");
        guest.Observe(ship, 3, FlightPhase.Transit, false);
        guest.Observe(ship, 3, FlightPhase.Surface, false);
        Check(guest.Self.Badges == 0, "Uncrewed landing");
        guest.Observe(ship, 3, FlightPhase.Surface, true);
        Check(guest.Self.Badges == 0, "Boarding is not a landing");
        guest.Observe(ship, 2, FlightPhase.Surface, true);
        Check(guest.Self.Badges == 0, "Wrong destination");
        guest.Observe(ship, 3, FlightPhase.Surface, true);
        byte[] win = guest.Broadcast();
        Check(manager.Receive(win, 1) && manager.Self.First == 123, "First crewed landing wins");
        manager.Observe(ship, 3, FlightPhase.Transit, true);
        manager.Observe(ship, 3, FlightPhase.Surface, true);
        Check(manager.Self.First == 123, "Winner locked");
        manager.Start(MissionKind.Race, 3);
        Check(manager.Receive(guest.Broadcast(), 2) && manager.Self.First == 0, "Old round ignored");
        Check(!manager.Receive(win, 3), "Replay discarded");
        guest.Receive(manager.Broadcast(), 3);
        Check(guest.Self.Badges == 0, "New round clears badges");
        manager.Expire(20);
        Check(manager.Peers.Count == 0, "Timeout");
    }

    private static void Cooperative()
    {
        var m = new MissionRoom(11, 11);
        var g = new MissionRoom(22, 11);
        Guid ship = Guid.NewGuid();
        Check(!m.Start(MissionKind.Expedition, 4), "Solo pilot cannot start a two-pilot expedition");
        g.Receive(m.Broadcast(), 0);
        g.SetTeam(1);
        m.Receive(g.Broadcast(), 0);
        Check(!m.Start(MissionKind.Expedition, 4), "Rivals alone cannot start a joint expedition");
        g.SetTeam(0);
        m.Receive(g.Broadcast(), 0);
        Check(m.Start(MissionKind.Expedition, 4), "Two partners can begin");
        g.Receive(m.Broadcast(), 0);
        m.Observe(ship, 4, FlightPhase.Transit, true);
        m.Observe(ship, 4, FlightPhase.Orbit, true);
        m.Observe(ship, 4, FlightPhase.Surface, true);
        Check(m.Self.First == 0, "Requires two distinct pilots");
        g.Observe(ship, 4, FlightPhase.Transit, true);
        g.Observe(ship, 4, FlightPhase.Surface, true);
        m.Receive(g.Broadcast(), 1);
        Check(m.Self.First == 11 && m.Self.Second == 22, "Team finish");
        g.Receive(m.Broadcast(), 2);
        Check(g.Lead.First == 11 && g.Lead.Second == 22, "Result shared");
    }

    private static void Supplies()
    {
        var m = new MissionRoom(1, 1);
        var g = new MissionRoom(2, 1);
        m.Self.Sites.Add(new SiteReport { Core = 55, Online = true, Body = 8, Kits = 48, Fuel = 204, Ore = 1200, Yard = true });
        g.Receive(m.Broadcast(), 0);
        SiteReport site = g.Lead.Sites[0];
        Check(site.Online && site.Kits == 48 && site.Fuel == 204 && site.Yard && site.Ore == 1200, "Live stores");
        g.Request(77, WorkOrder.Depot);
        Check(g.Self.Order == WorkOrder.None, "Reject unknown site");
        g.Request(55, WorkOrder.Depot);
        int commands = 0;
        Func<uint, WorkOrder, bool> approve = (core, order) =>
        {
            commands++;
            return core == 55 && order == WorkOrder.Depot;
        };
        m.Receive(g.Broadcast(), 0);
        var pilot = m.Peers[2];
        Check(m.Pending(pilot) && commands == 0, "No remote activation");
        Check(!m.Decide(pilot, (core, order) => false) && m.Pending(pilot), "Failed purchase stays open");
        Check(m.Decide(pilot, approve) && commands == 1, "Explicit consent");
        Check(!m.Decide(pilot, approve) && commands == 1, "No double billing");
        m.Receive(g.Broadcast(), 1);
        Check(!m.Pending(m.Peers[2]), "Retry idempotent");
        g.Receive(m.Broadcast(), 2);
        Check(g.Self.Order == WorkOrder.None && g.Reply.Contains("completed"), "Acknowledged");
        g.Request(55, WorkOrder.Ore);
        m.Receive(g.Broadcast(), 3);
        Check(m.Decide(m.Peers[2], null) && commands == 1, "Decline does not transact");
        g.Receive(m.Broadcast(), 4);
        Check(g.Self.Order == WorkOrder.None && g.Reply.Contains("declined"), "Decline received");
        g.Request(55, WorkOrder.Kits);
        m.Receive(g.Broadcast(), 5);
        pilot = m.Peers[2];
        g.Self.Order = WorkOrder.None;
        m.Receive(g.Broadcast(), 6);
        Check(!m.Decide(pilot, approve) && commands == 1, "No stale approval");
    }

    private static void Transport()
    {
        var host = new MissionRoom(1, 1);
        var guest = new MissionRoom(2, 1);
        for (uint i = 1; i <= MissionPacket.MaxSites; i++)
            host.Self.Sites.Add(new SiteReport { Core = i, Body = 500 + (int)i, Kits = 7920, Fuel = 79200, Ore = 79200, Center = (byte)(i % 4) });
        for (uint i = 2; i < 2 + MissionRoom.MaxGuests; i++) host.Self.Decisions.Add(i, 1);
        for (uint i = 1; i <= MissionPacket.MaxServices; i++)
            host.Self.Services.Add(new ServiceReport { From = i, To = i + 1, Cargo = WorkOrder.Kits, Delivered = 200, Days = 30 });
        byte[] packet = host.Broadcast();
        Check(packet.Length < MissionPacket.MaxBytes && guest.Receive(packet, 0), "Maximum packet");
        Check(guest.Lead.Sites[0].Fuel == 79200 && guest.Lead.Sites[0].Center == 1, "Advanced storage and headquarters");
        Check(!host.Receive(packet, 1) && !new MissionRoom(9, 9).Receive(packet, 1), "Self and other room ignored");
        for (int i = 0; i < packet.Length; i++)
        {
            var truncated = new byte[i];
            Array.Copy(packet, truncated, i);
            if (MissionPacket.Decode(truncated, 1) != null) throw new Exception("Truncated payload accepted");
        }
        Check(MissionPacket.Decode(new byte[MissionPacket.MaxBytes + 1], 1) == null, "Oversized payload");
        host.Self.Sites[0].Kits = 9999;
        Check(!guest.Receive(host.Broadcast(), 2), "Impossible reported stock");
        guest.Self.Order = (WorkOrder)250;
        guest.Self.Core = guest.Self.OrderNumber = 1;
        Check(!host.Receive(guest.Broadcast(), 2), "Unknown order");
        for (uint i = 10; i < 10 + MissionRoom.MaxGuests; i++) host.Receive(new MissionRoom(i, 1).Broadcast(), 3);
        Check(!host.Receive(new MissionRoom(100, 1).Broadcast(), 4), "Bound guest table");
    }

    private static void Publication()
    {
        var send = new List<string> { "OutsideMod" };
        var receive = new List<string> { "OutsideMod" };
        using (var policy = new ScenarioPublication(send, receive))
        {
            Check(send.Count == 6 && receive.Contains("FarboundFlightDeck"), "Guest sends no scenarios");
            Check(policy.Publish() && send.Count == 2 && send.Contains("FarboundFlightDeck"), "Manager whitelist");
            Check(!send.Contains("YardScenario") && !send.Contains("SettlementScenario") &&
                !send.Contains("FarboundExpeditionScenario") && !send.Contains("FarboundAgencyScenario"), "Only known scenarios leave");
            policy.Restrict();
            policy.Restrict();
            Check(send.Count == 6, "Leave restores suppression once");
        }
        Check(send.Count == 1 && receive.Count == 1, "Policies restored on unload");
        send.Add("YardScenario");
        using (var policy = new ScenarioPublication(send, receive))
            Check(!policy.Publish() && send.Count == 6, "External exclusion respected");
        Check(send.Contains("YardScenario"), "External policy preserved");
    }

    private static MissionRoom Pilot(MissionRoom manager, uint id, byte team)
    {
        var guest = new MissionRoom(id, manager.Self.Pilot);
        guest.Receive(manager.Broadcast(), 0);
        guest.SetTeam(team);
        manager.Receive(guest.Broadcast(), 0);
        return guest;
    }

    private static void Centers()
    {
        Check(AgencyCenter.All.Select(x => x.Pad).Distinct().Count() == 4, "Four mapped headquarters");
        foreach (var center in AgencyCenter.All)
        {
            Check(center.Distance(center.Latitude, center.Longitude, 600000) < 1, "Launch pad point");
            Check(center.Distance(center.Latitude, center.Longitude + 360, 600000) < 1, "Longitude wraps");
            Check(center.Matches("LaunchSite_" + center.Pad.Replace(" ", "")), "Stock key recognized");
            Check(center.Charter((center.MinTilt + center.MaxTilt) / 2) && !center.Charter(190), "Flight profile");
        }
        var book = new AgencyBook();
        Check(!book.Assign(0, 0) && !book.Assign(1, 4), "Invalid assignments blocked");
        book.Active = 3;
        book.Record(3, 15);
        book.Record(3, 15);
        var alt = book.Teams[3];
        Check(alt.Score == 26 && alt.Credits == 32 && alt.Contributions == 4, "All one-time agency challenges");
        book.Pact(0, 1, true);
        book.Pact(1, 2, true);
        Check(!book.Allied(0, 2) && book.Allied(1, 0), "Bilateral alliances only");
        book.Assign(uint.MaxValue, 2);
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
        string[] data = book.Save().ToArray();
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        var loaded = AgencyBook.Load(data);
        Check(loaded.Active == 3 && loaded.Teams[3].Campaign == 15 && loaded.Teams[3].Score == 26 &&
            loaded.Owner(uint.MaxValue) == 2 && loaded.Allied(1, 0), "Persistent leadership, economy and alliance");
        Check(data.SequenceEqual(loaded.Save()), "Cross-culture save round trip");
        var bad = AgencyBook.Load(new[] { "A,7,200", "O,1,6", "O,0,1", "S,0,100,0,0,100000000,0,0", null });
        Check(bad.Active == AgencyBook.Public && bad.Owners.Count == 0 && bad.Teams[0].Score == 0, "Bad save fields");
    }

    private static void Alliances()
    {
        var m = new MissionRoom(10, 10);
        var g = Pilot(m, 20, 1);
        var h = Pilot(m, 30, 1);
        m.Self.Offer = 1;
        g.Self.Offer = 0; m.Receive(g.Broadcast(), 0);
        Check(!m.ChangePact(0, 1, true), "Tie is not majority");
        h.Self.Offer = 0; m.Receive(h.Broadcast(), 0);
        Check(m.ChangePact(0, 1, true) && m.Self.Book.Allied(1, 0), "Mutual majority and manager signature");
        Check(!g.ChangePact(0, 1, false), "Pilot cannot revoke");
        Check(!m.Start(MissionKind.Relay, 3), "Competing pairs required");
        var x = Pilot(m, 40, 2);
        var y = Pilot(m, 50, 2);
        Check(m.Start(MissionKind.Relay, 3), "Competing pairs established");
        Check(!m.ChangePact(0, 1, false) && !m.SetTeam(2), "Freeze diplomacy and sides in a round");
        g.Receive(m.Broadcast(), 1);
        Check(m.Self.Offer == AgencyBook.Public && g.Self.Offer == AgencyBook.Public, "Signing clears matching votes");
        x.Receive(m.Broadcast(), 1);
        y.Receive(m.Broadcast(), 1);
        Guid scout = Guid.NewGuid(), lander = Guid.NewGuid();
        m.Observe(scout, 3, FlightPhase.Transit, false);
        m.Observe(scout, 3, FlightPhase.Orbit, false);
        x.Observe(lander, 3, FlightPhase.Transit, true);
        x.Observe(lander, 3, FlightPhase.Surface, true);
        m.Receive(x.Broadcast(), 2);
        Check(m.Self.First == 0 && m.Self.Book.Teams[2].Score == 4, "Rivals cannot complete each other's pair");
        m.Receive(x.Broadcast(), 2);
        Check(m.Self.Book.Teams[2].Score == 4, "No repeated contribution credit");
        g.Observe(lander, 3, FlightPhase.Transit, true);
        g.Observe(lander, 3, FlightPhase.Surface, true);
        m.Receive(g.Broadcast(), 3);
        Check(m.Self.First == 10 && m.Self.Second == 20, "Allied pair wins");
        Check(m.Self.Book.Teams[0].Score == 7 && m.Self.Book.Teams[1].Score == 9 &&
            m.Self.Book.Teams[0].Wins == 1 && m.Self.Book.Teams[1].Wins == 1, "Shared victory bonus");
        g.Receive(m.Broadcast(), 4);
        Check(g.Lead.Book.Allied(0, 1) && g.Lead.Book.Teams[1].Score == 9, "Guest standings");
        m.Start(MissionKind.Lobby, -1);
        Check(m.ChangePact(0, 1, false) && !m.Self.Book.Allied(0, 1), "Break pact in lobby");
    }

    private static void Orders()
    {
        var m = new MissionRoom(10, 10);
        var b = m.Self.Book;
        b.Assign(999, 0);
        m.Self.Sites.Add(new SiteReport { Core = 999, Online = true, Body = 1 });
        var g = Pilot(m, 20, 1);
        Check(!g.Request(999, WorkOrder.Shipyard), "Rival cannot install facilities");
        Check(g.Request(999, WorkOrder.Ore) && g.Self.QuotedFee == 3, "Rival acknowledges tariff");
        Check(!g.SetTeam(0), "Cannot change paying agency");
        m.Receive(g.Broadcast(), 1);
        int transactions = 0;
        Func<uint, WorkOrder, bool> approval = (core, order) => { transactions++; return true; };
        b.Assign(999, 3);
        Check(!m.Decide(m.Peers[20], approval) && transactions == 0, "Reject changed operator");
        b.Assign(999, 0);
        b.Pact(0, 1, true);
        Check(!m.Decide(m.Peers[20], approval) && transactions == 0, "Reject changed tariff");
        b.Pact(0, 1, false);
        Check(!m.Decide(m.Peers[20], (core, order) => false) && b.Teams[1].Credits == 6, "No charge on failed load");
        Check(m.Decide(m.Peers[20], approval) && b.Teams[1].Credits == 3 && b.Teams[0].Credits == 9 &&
            b.Teams[1].Orders == 1 && transactions == 1, "Exactly one settled trade");
        Check(!m.Decide(m.Peers[20], approval) && transactions == 1, "No duplicate trade");
        b.Teams[1].Credits = 2;
        g.Receive(m.Broadcast(), 2);
        Check(!g.Request(999, WorkOrder.Ore), "Insufficient credits");
        b.Pact(0, 1, true);
        g.Receive(m.Broadcast(), 3);
        Check(g.Request(999, WorkOrder.Foundry) && g.Self.QuotedFee == 0, "Allied changes by request");
        m.Self.Services.Add(new ServiceReport { From = 999, Pod = 12543, Cargo = WorkOrder.Ore, Loaded = true });
        g.Receive(m.Broadcast(), 4);
        Check(g.Lead.Services[0].Pod == 12543 && g.Lead.Services[0].Loaded, "Sealed flight reported");
    }

    private static void Conflicts()
    {
        int calls = 0;
        Func<bool> publish = () => { calls++; return true; };
        var lease = new ManagerLease(100, 2);
        var blocked = new ManagerLease(105, 2);
        Check(!blocked.Promote(10, () => false) && blocked.Blocked && blocked.Conflict,
            "Preexisting scenario exclusions cancel candidacy");
        Check(!lease.Promote(7, publish) && calls == 0, "Publication withheld during election");
        lease.Observe(101, false);
        Check(lease.Promote(8, publish) && lease.Promote(9, publish) && calls == 1, "One deterministic publisher");
        var competitor = new ManagerLease(101, 2);
        competitor.Observe(100, false);
        Check(!competitor.Promote(8, publish) && competitor.Conflict, "Competing candidacy blocked");
        lease.Observe(13, false);
        Check(!lease.Conflict, "Active manager retains priority");
        lease.Observe(13, true);
        Check(lease.Conflict && !lease.Promote(9, publish), "Stop on conflicting publication");
        var m = new MissionRoom(10, 10);
        var g = Pilot(m, 100, 0);
        byte[] stale = g.Broadcast();
        m.Receive(stale, 1);
        m.Expire(17);
        Check(!m.Receive(stale, 18), "Replayed heartbeat cannot revive pilot");
        m.Start(MissionKind.Race, 2);
        g.Receive(m.Broadcast(), 19);
        g.Self.Badges = 2;
        m.Receive(g.Broadcast(), 19);
        Check(m.Self.First == 0, "Unregistered arrival cannot win");
        byte[] legacy = g.Broadcast(); legacy[0] = 1;
        Check(!m.Receive(legacy, 20), "Legacy packet ignored");
    }

    public static void Main()
    {
        Races();
        Cooperative();
        Supplies();
        Transport();
        Publication();
        Centers();
        Alliances();
        Orders();
        Conflicts();
        Console.WriteLine("Multiplayer passed {0} checks and all packet truncations.", count);
    }
}
