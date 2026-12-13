using System;
using System.Collections.Generic;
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
        manager.Start(MissionKind.Race, 3);
        Check(guest.Receive(manager.Broadcast(), 0), "Room beacon");
        guest.Observe(ship, 3, FlightPhase.Surface, true);
        Check(guest.Self.Badges == 0, "No pre-positioning");
        guest.Observe(ship, 3, FlightPhase.Transit, true);
        guest.Observe(Guid.NewGuid(), 3, FlightPhase.Surface, true);
        Check(guest.Self.Badges == 0, "No credit for switching");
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
        m.Start(MissionKind.Expedition, 4);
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
            host.Self.Sites.Add(new SiteReport { Core = i, Body = 500 + (int)i, Kits = 480, Fuel = 4800, Ore = 4800 });
        for (uint i = 2; i < 2 + MissionRoom.MaxGuests; i++) host.Self.Decisions.Add(i, 1);
        byte[] packet = host.Broadcast();
        Check(packet.Length < MissionPacket.MaxBytes && guest.Receive(packet, 0), "Maximum packet");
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
            Check(send.Count == 5 && receive.Contains("FarboundFlightDeck"), "Guest sends no scenarios");
            Check(policy.Publish() && send.Count == 2 && send.Contains("FarboundFlightDeck"), "Manager whitelist");
            Check(!send.Contains("YardScenario") && !send.Contains("SettlementScenario") &&
                !send.Contains("FarboundExpeditionScenario"), "Only known scenarios leave");
            policy.Restrict();
            policy.Restrict();
            Check(send.Count == 5, "Leave restores suppression once");
        }
        Check(send.Count == 1 && receive.Count == 1, "Policies restored on unload");
        send.Add("YardScenario");
        using (var policy = new ScenarioPublication(send, receive))
            Check(!policy.Publish() && send.Count == 5, "External exclusion respected");
        Check(send.Contains("YardScenario"), "External policy preserved");
    }

    public static void Main()
    {
        Races();
        Cooperative();
        Supplies();
        Transport();
        Publication();
        Console.WriteLine("Multiplayer passed {0} checks and all packet truncations.", count);
    }
}
