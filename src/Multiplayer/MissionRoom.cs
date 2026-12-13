using System;
using System.Collections.Generic;
using System.IO;

namespace Farbound
{
    internal enum MissionKind : byte { Lobby, Expedition, Race }
    internal enum FlightPhase : byte { Away, Transit, Orbit, Surface }
    internal enum WorkOrder : byte { None, Habitat, Greenhouse, Drill, Foundry, Depot, Shipyard, Kits, Ore, Propellant }

    // Anonymous, bounded telemetry. No strings, arbitrary commands, save nodes, paths or game objects.
    internal sealed class SiteReport
    {
        internal uint Core;
        internal int Body;
        internal bool Orbital, Online, Yard;
        internal ushort Kits, Ore, Fuel;
    }

    internal sealed class MissionPacket
    {
        internal const int MaxBytes = 1024, MaxSites = 24;
        internal uint Room, Pilot, Sequence, Round, First, Second;
        internal int Body = -1, Target = -1;
        internal FlightPhase Phase;
        internal bool Crewed;
        internal MissionKind Mode;
        internal byte Badges;
        internal uint OrderNumber, Core;
        internal WorkOrder Order;
        internal readonly List<SiteReport> Sites = new List<SiteReport>();
        internal readonly Dictionary<uint, uint> Decisions = new Dictionary<uint, uint>();

        internal byte[] Encode()
        {
            using (var stream = new MemoryStream())
            using (var w = new BinaryWriter(stream))
            {
                w.Write((byte)1);
                w.Write(Room); w.Write(Pilot); w.Write(Sequence);
                w.Write(Body); w.Write((byte)Phase); w.Write(Crewed);
                w.Write(Round); w.Write(Badges);
                if (Room == Pilot)
                {
                    w.Write((byte)Mode); w.Write(Target); w.Write(First); w.Write(Second);
                    w.Write((byte)Sites.Count);
                    foreach (SiteReport s in Sites)
                    {
                        w.Write(s.Core); w.Write(s.Body); w.Write(s.Orbital); w.Write(s.Online); w.Write(s.Yard);
                        w.Write(s.Kits); w.Write(s.Ore); w.Write(s.Fuel);
                    }
                    w.Write((byte)Decisions.Count);
                    foreach (var d in Decisions) { w.Write(d.Key); w.Write(d.Value); }
                }
                else
                {
                    w.Write(OrderNumber); w.Write(Core); w.Write((byte)Order);
                }
                return stream.ToArray();
            }
        }

        internal static MissionPacket Decode(byte[] bytes, uint expectedRoom)
        {
            if (bytes == null || bytes.Length > MaxBytes || expectedRoom == 0) return null;
            try
            {
                using (var stream = new MemoryStream(bytes, false))
                using (var r = new BinaryReader(stream))
                {
                    if (r.ReadByte() != 1 || r.ReadUInt32() != expectedRoom) return null;
                    var packet = new MissionPacket
                    {
                        Room = expectedRoom, Pilot = r.ReadUInt32(), Sequence = r.ReadUInt32(),
                        Body = r.ReadInt32(), Phase = (FlightPhase)r.ReadByte(), Crewed = r.ReadBoolean(),
                        Round = r.ReadUInt32(), Badges = r.ReadByte()
                    };
                    if (packet.Pilot == 0 || packet.Sequence == 0 || packet.Badges > 3 ||
                        packet.Phase > FlightPhase.Surface || packet.Body < -1) return null;
                    if (packet.Room == packet.Pilot)
                    {
                        packet.Mode = (MissionKind)r.ReadByte(); packet.Target = r.ReadInt32();
                        packet.First = r.ReadUInt32(); packet.Second = r.ReadUInt32();
                        int count = r.ReadByte();
                        if (count > MaxSites || packet.Mode > MissionKind.Race || packet.Target < -1) return null;
                        for (int i = 0; i < count; i++)
                        {
                            var site = new SiteReport
                            {
                                Core = r.ReadUInt32(), Body = r.ReadInt32(), Orbital = r.ReadBoolean(),
                                Online = r.ReadBoolean(), Yard = r.ReadBoolean(), Kits = r.ReadUInt16(),
                                Ore = r.ReadUInt16(), Fuel = r.ReadUInt16()
                            };
                            if (site.Core == 0 || site.Body < 0 || site.Kits > 480 || site.Ore > 4800 ||
                                site.Fuel > 4800 || packet.Sites.Exists(s => s.Core == site.Core)) return null;
                            packet.Sites.Add(site);
                        }
                        int decisions = r.ReadByte();
                        if (decisions > MissionRoom.MaxGuests) return null;
                        for (int i = 0; i < decisions; i++) packet.Decisions[r.ReadUInt32()] = r.ReadUInt32();
                    }
                    else
                    {
                        packet.OrderNumber = r.ReadUInt32(); packet.Core = r.ReadUInt32(); packet.Order = (WorkOrder)r.ReadByte();
                        if (packet.Order > WorkOrder.Propellant || (packet.Order != WorkOrder.None &&
                            (packet.Core == 0 || packet.OrderNumber == 0 || packet.OrderNumber > int.MaxValue))) return null;
                    }
                    return stream.Position == stream.Length ? packet : null;
                }
            }
            catch (EndOfStreamException) { return null; }
        }
    }

    internal sealed class MissionRoom
    {
        internal const int MaxGuests = 12;
        internal const double Timeout = 15;
        private const uint Declined = 0x80000000;
        internal string Reply { get; private set; }
        internal readonly MissionPacket Self;
        internal readonly Dictionary<uint, MissionPacket> Peers = new Dictionary<uint, MissionPacket>();
        private readonly Dictionary<uint, double> seen = new Dictionary<uint, double>();
        private readonly Dictionary<Guid, byte> previous = new Dictionary<Guid, byte>();
        private readonly List<uint> expired = new List<uint>();
        internal bool Manager { get { return Self.Room == Self.Pilot; } }
        internal MissionPacket Lead
        {
            get
            {
                MissionPacket lead;
                return Manager ? Self : Peers.TryGetValue(Self.Room, out lead) ? lead : null;
            }
        }

        internal MissionRoom(uint pilot, uint room)
        {
            if (pilot == 0 || room == 0) throw new ArgumentOutOfRangeException();
            Self = new MissionPacket { Room = room, Pilot = pilot };
        }

        internal void Start(MissionKind mode, int target)
        {
            if (!Manager || (mode != MissionKind.Lobby && target < 0)) return;
            Self.Round++;
            Self.Mode = mode;
            Self.Target = target;
            Self.First = Self.Second = Self.Badges = 0;
            previous.Clear();
        }

        internal void Observe(Guid vessel, int body, FlightPhase phase, bool crewed)
        {
            Self.Body = body; Self.Phase = phase; Self.Crewed = crewed;
            var lead = Lead;
            if (lead == null || lead.Mode == MissionKind.Lobby || vessel == Guid.Empty) return;
            byte flags = 0;
            if (body == lead.Target)
            {
                if (phase == FlightPhase.Orbit) flags = 1;
                if (phase == FlightPhase.Surface) flags = 2;
            }
            // Switching to an already placed craft never earns an arrival.
            byte before;
            if (previous.TryGetValue(vessel, out before))
                Self.Badges |= (byte)(flags & ~before & (crewed ? 3 : 1));
            if (previous.Count < 256 || previous.ContainsKey(vessel)) previous[vessel] = flags;
            if (Manager) Score();
        }

        internal bool Receive(byte[] bytes, double time)
        {
            MissionPacket p = MissionPacket.Decode(bytes, Self.Room);
            if (p == null || p.Pilot == Self.Pilot) return false;
            MissionPacket old;
            if (Peers.TryGetValue(p.Pilot, out old))
            {
                if (p.Sequence <= old.Sequence) return false;
            }
            else if (p.Pilot != Self.Room && Peers.Count >= MaxGuests) return false;
            Peers[p.Pilot] = p; seen[p.Pilot] = time;
            if (p.Pilot == Self.Room)
            {
                if (Self.Round != p.Round)
                {
                    Self.Round = p.Round;
                    Self.Badges = 0;
                    previous.Clear();
                }
                uint decision;
                if (Self.Order != WorkOrder.None && p.Decisions.TryGetValue(Self.Pilot, out decision)
                    && (decision & ~Declined) == Self.OrderNumber)
                {
                    Reply = (decision & Declined) != 0 ? "The manager declined your request." : "The manager completed your request.";
                    Self.Order = WorkOrder.None;
                }
            }
            if (Manager) Score();
            return true;
        }

        // Only the manager awards finishes. The order of received reports breaks race ties
        // without trusting another player's universal time, which may be in a different subspace.
        private void Score()
        {
            if (Self.Mode == MissionKind.Lobby || Self.First != 0) return;
            if (Self.Mode == MissionKind.Race)
            {
                foreach (MissionPacket p in Pilots())
                    if (p.Round == Self.Round && (p.Badges & 2) != 0) { Self.First = p.Pilot; return; }
            }
            else
            {
                foreach (MissionPacket scout in Pilots())
                    if (scout.Round == Self.Round && (scout.Badges & 1) != 0)
                        foreach (MissionPacket lander in Pilots())
                            if (lander != scout && lander.Round == Self.Round && (lander.Badges & 2) != 0)
                            { Self.First = scout.Pilot; Self.Second = lander.Pilot; return; }
            }
        }

        internal IEnumerable<MissionPacket> Pilots()
        {
            yield return Self;
            foreach (MissionPacket p in Peers.Values) yield return p;
        }

        internal void Expire(double now)
        {
            expired.Clear();
            foreach (var pair in seen) if (now - pair.Value > Timeout) expired.Add(pair.Key);
            foreach (uint id in expired)
            {
                seen.Remove(id);
                Peers.Remove(id);
            }
        }

        internal void Request(uint core, WorkOrder order)
        {
            if (Manager || Lead == null || !Lead.Sites.Exists(s => s.Core == core && s.Online)) return;
            Reply = null;
            Self.OrderNumber++;
            Self.Order = order;
            Self.Core = core;
        }

        internal bool Pending(MissionPacket guest)
        {
            uint previousNumber;
            return Manager && guest.Order != WorkOrder.None && guest.Pilot != Self.Pilot &&
                (!Self.Decisions.TryGetValue(guest.Pilot, out previousNumber) || (previousNumber & ~Declined) < guest.OrderNumber);
        }

        internal bool Decide(MissionPacket guest, Func<uint, WorkOrder, bool> apply)
        {
            MissionPacket current;
            if (!Pending(guest) || !Peers.TryGetValue(guest.Pilot, out current) || current != guest ||
                (Self.Decisions.Count >= MaxGuests && !Self.Decisions.ContainsKey(guest.Pilot))) return false;
            if (apply != null && !apply(guest.Core, guest.Order)) return false;
            Self.Decisions[guest.Pilot] = guest.OrderNumber | (apply == null ? Declined : 0u);
            return true;
        }

        internal byte[] Broadcast()
        {
            Self.Sequence++;
            return Self.Encode();
        }
    }
}
