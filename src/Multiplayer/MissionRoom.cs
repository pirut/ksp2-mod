using System;
using System.Collections.Generic;
using System.IO;

namespace Farbound
{
    internal enum MissionKind : byte { Lobby, Expedition, Race, Relay }
    internal enum FlightPhase : byte { Away, Transit, Orbit, Surface }
    internal enum WorkOrder : byte { None, Habitat, Greenhouse, Drill, Foundry, Depot, Shipyard, Kits, Ore, Propellant }

    internal sealed class SiteReport
    {
        internal uint Core;
        internal int Body;
        internal bool Orbital, Online, Yard;
        internal ushort Kits;
        internal int Ore, Fuel;
        internal byte Center = AgencyBook.Public;
    }

    internal sealed class ServiceReport
    {
        internal uint From, To, Pod;
        internal WorkOrder Cargo;
        internal int Days, Delivered;
        internal bool Loaded, Enabled;
    }

    // Anonymous, bounded telemetry. No strings, save nodes, file paths or serialized game objects.
    internal sealed class MissionPacket
    {
        internal const int MaxBytes = 1024, MaxSites = 24, MaxServices = 12;
        internal uint Room, Pilot, Sequence, Round, First, Second;
        internal int Body = -1, Target = -1;
        internal FlightPhase Phase;
        internal bool Crewed, Publishing;
        internal MissionKind Mode;
        internal byte Badges, Team, Objectives, Offer = AgencyBook.Public;
        internal AgencyBook Book = new AgencyBook();
        internal uint OrderNumber, Core;
        internal byte QuotedOwner = AgencyBook.Public, QuotedFee;
        internal WorkOrder Order;
        internal readonly List<SiteReport> Sites = new List<SiteReport>();
        internal readonly List<ServiceReport> Services = new List<ServiceReport>();
        internal readonly Dictionary<uint, uint> Decisions = new Dictionary<uint, uint>();

        internal byte[] Encode()
        {
            using (var stream = new MemoryStream())
            using (var w = new BinaryWriter(stream))
            {
                w.Write((byte)2);
                w.Write(Room); w.Write(Pilot); w.Write(Sequence);
                w.Write(Body); w.Write((byte)Phase); w.Write(Crewed);
                w.Write(Round); w.Write(Badges); w.Write(Team); w.Write(Offer); w.Write(Objectives);
                if (Room == Pilot)
                {
                    w.Write(Publishing); w.Write((byte)Mode); w.Write(Target); w.Write(First); w.Write(Second);
                    w.Write(Book.Agreements);
                    foreach (var team in Book.Teams)
                    {
                        w.Write(team.Score); w.Write(team.Wins); w.Write(team.Contributions);
                        w.Write(team.Credits); w.Write(team.Orders); w.Write(team.Campaign);
                    }
                    w.Write((byte)Sites.Count);
                    foreach (SiteReport s in Sites)
                    {
                        w.Write(s.Core); w.Write(s.Body);
                        w.Write((byte)((s.Orbital ? 1 : 0) | (s.Online ? 2 : 0) | (s.Yard ? 4 : 0) |
                            (s.Center == AgencyBook.Public ? 0 : (s.Center + 1) << 3)));
                        w.Write(s.Kits); w.Write(s.Ore); w.Write(s.Fuel); w.Write(Book.Owner(s.Core));
                    }
                    w.Write((byte)Services.Count);
                    foreach (var svc in Services)
                    {
                        w.Write(svc.From); w.Write(svc.To); w.Write(svc.Pod); w.Write((byte)svc.Cargo);
                        w.Write(svc.Days); w.Write(svc.Delivered); w.Write(svc.Loaded); w.Write(svc.Enabled);
                    }
                    w.Write((byte)Decisions.Count);
                    foreach (var d in Decisions) { w.Write(d.Key); w.Write(d.Value); }
                }
                else
                {
                    w.Write(OrderNumber); w.Write(Core); w.Write((byte)Order); w.Write(QuotedOwner); w.Write(QuotedFee);
                }
                return stream.ToArray();
            }
        }

        private static bool ReadManager(BinaryReader r, MissionPacket packet)
        {
            packet.Publishing = r.ReadBoolean(); packet.Mode = (MissionKind)r.ReadByte();
            packet.Target = r.ReadInt32(); packet.First = r.ReadUInt32(); packet.Second = r.ReadUInt32();
            packet.Book.Agreements = r.ReadByte();
            if (packet.Book.Agreements >= 64 || packet.Mode > MissionKind.Relay || packet.Target < -1) return false;
            foreach (var team in packet.Book.Teams)
            {
                team.Score = r.ReadInt32(); team.Wins = r.ReadInt32(); team.Contributions = r.ReadInt32();
                team.Credits = r.ReadInt32(); team.Orders = r.ReadInt32(); team.Campaign = r.ReadByte();
                if ((uint)team.Score > AgencyStanding.Limit || (uint)team.Wins > AgencyStanding.Limit ||
                    (uint)team.Contributions > AgencyStanding.Limit || (uint)team.Credits > AgencyStanding.Limit ||
                    (uint)team.Orders > AgencyStanding.Limit || team.Campaign > 15) return false;
            }
            int count = r.ReadByte();
            if (count > MaxSites) return false;
            for (int i = 0; i < count; i++)
            {
                var site = new SiteReport { Core = r.ReadUInt32(), Body = r.ReadInt32() };
                byte flags = r.ReadByte();
                site.Orbital = (flags & 1) != 0; site.Online = (flags & 2) != 0; site.Yard = (flags & 4) != 0;
                if ((flags >> 3) > AgencyBook.Count || (site.Orbital && (flags >> 3) != 0)) return false;
                if ((flags >> 3) != 0) site.Center = (byte)((flags >> 3) - 1);
                site.Kits = r.ReadUInt16(); site.Ore = r.ReadInt32(); site.Fuel = r.ReadInt32();
                // A 9 x 7 plan can store up to 62 additional silos beyond four regular bins.
                if (site.Core == 0 || site.Body < 0 || site.Kits > 7920 || (uint)site.Ore > 79200 ||
                    (uint)site.Fuel > 79200 || packet.Sites.Exists(s => s.Core == site.Core) ||
                    !packet.Book.Assign(site.Core, r.ReadByte())) return false;
                packet.Sites.Add(site);
            }
            count = r.ReadByte();
            if (count > MaxServices) return false;
            for (int i = 0; i < count; i++)
            {
                var service = new ServiceReport
                {
                    From = r.ReadUInt32(), To = r.ReadUInt32(), Pod = r.ReadUInt32(),
                    Cargo = (WorkOrder)r.ReadByte(), Days = r.ReadInt32(), Delivered = r.ReadInt32(),
                    Loaded = r.ReadBoolean(), Enabled = r.ReadBoolean()
                };
                if (service.From == 0 || service.From == service.To || (service.Pod == 0) == (service.To == 0)
                    || service.Cargo < WorkOrder.Kits || service.Cargo > WorkOrder.Propellant ||
                    service.Days < 0 || service.Delivered < 0) return false;
                packet.Services.Add(service);
            }
            int decisions = r.ReadByte();
            if (decisions > MissionRoom.MaxGuests) return false;
            for (int i = 0; i < decisions; i++) packet.Decisions[r.ReadUInt32()] = r.ReadUInt32();
            return true;
        }

        internal static MissionPacket Decode(byte[] bytes, uint expectedRoom)
        {
            if (bytes == null || bytes.Length > MaxBytes) return null;
            try
            {
                using (var stream = new MemoryStream(bytes, false))
                using (var r = new BinaryReader(stream))
                {
                    if (r.ReadByte() != 2) return null;
                    uint room = r.ReadUInt32();
                    if (room == 0 || (expectedRoom != 0 && room != expectedRoom)) return null;
                    var packet = new MissionPacket
                    {
                        Room = room, Pilot = r.ReadUInt32(), Sequence = r.ReadUInt32(),
                        Body = r.ReadInt32(), Phase = (FlightPhase)r.ReadByte(), Crewed = r.ReadBoolean(),
                        Round = r.ReadUInt32(), Badges = r.ReadByte(), Team = r.ReadByte(), Offer = r.ReadByte(), Objectives = r.ReadByte()
                    };
                    if (packet.Pilot == 0 || packet.Sequence == 0 || packet.Badges > 3 || packet.Objectives > 15 ||
                        packet.Phase > FlightPhase.Surface || packet.Body < -1 || !AgencyBook.Valid(packet.Team) ||
                        (packet.Offer != AgencyBook.Public && (!AgencyBook.Valid(packet.Offer) || packet.Offer == packet.Team))) return null;
                    if (packet.Room == packet.Pilot)
                    {
                        if (!ReadManager(r, packet)) return null;
                    }
                    else
                    {
                        packet.OrderNumber = r.ReadUInt32(); packet.Core = r.ReadUInt32(); packet.Order = (WorkOrder)r.ReadByte();
                        packet.QuotedOwner = r.ReadByte(); packet.QuotedFee = r.ReadByte();
                        if ((packet.QuotedOwner != AgencyBook.Public && !AgencyBook.Valid(packet.QuotedOwner)) ||
                            (packet.QuotedFee != 0 && packet.QuotedFee != AgencyBook.Price) ||
                            packet.Order > WorkOrder.Propellant || (packet.Order != WorkOrder.None &&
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
        private readonly Dictionary<uint, uint> highest = new Dictionary<uint, uint>();
        private Guid previousVessel;
        private byte previousFlags;
        private readonly List<uint> expired = new List<uint>();
        private readonly Dictionary<uint, byte> roster = new Dictionary<uint, byte>();
        private readonly Dictionary<uint, byte> credited = new Dictionary<uint, byte>();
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

        internal bool SetTeam(byte team)
        {
            if (Lead == null || Lead.Mode != MissionKind.Lobby || Self.Order != WorkOrder.None || !AgencyBook.Valid(team))
                return false;
            Self.Team = team;
            Self.Offer = AgencyBook.Public;
            Self.Objectives = 0;
            return true;
        }

        private bool Majority(byte team, byte with)
        {
            int votes = 0, members = 0;
            foreach (var p in Pilots()) if (p.Team == team) { members++; if (p.Offer == with) votes++; }
            return votes * 2 > members;
        }

        internal bool CanSign(byte a, byte b)
        {
            return Manager && a != b && Self.Mode == MissionKind.Lobby && Majority(a, b) && Majority(b, a);
        }

        internal bool ChangePact(byte a, byte b, bool enabled)
        {
            if (!Manager || Self.Mode != MissionKind.Lobby || (enabled && !CanSign(a, b))) return false;
            if (!Self.Book.Pact(a, b, enabled)) return false;
            if (Self.Book.Allied(Self.Team, Self.Offer)) Self.Offer = AgencyBook.Public;
            return true;
        }

        internal bool Start(MissionKind mode, int target)
        {
            if (!Manager || (mode != MissionKind.Lobby && target < 0) || mode > MissionKind.Relay) return false;
            if (mode == MissionKind.Expedition && !CooperatingPair()) return false;
            if (mode == MissionKind.Relay && !CompetingPairs()) return false;
            Self.Round++;
            Self.Mode = mode;
            Self.Target = target;
            Self.First = Self.Second = Self.Badges = 0;
            previousVessel = Guid.Empty; roster.Clear(); credited.Clear();
            foreach (var p in Pilots()) roster[p.Pilot] = p.Team;
            return true;
        }

        private bool CooperatingPair()
        {
            foreach (var a in Pilots())
            foreach (var b in Pilots())
                if (a != b && Self.Book.Allied(a.Team, b.Team)) return true;
            return false;
        }

        private bool CompetingPairs()
        {
            var pilots = new List<MissionPacket>(Pilots());
            if (pilots.Count < 4) return false;
            var book = Self.Book;
            foreach (var a in pilots)
            foreach (var b in pilots)
            {
                if (a == b || !book.Allied(a.Team, b.Team)) continue;
                foreach (var c in pilots)
                foreach (var d in pilots)
                {
                    if (c == d || !book.Allied(c.Team, d.Team)) continue;
                    if (!book.Allied(a.Team, c.Team) && !book.Allied(a.Team, d.Team) &&
                        !book.Allied(b.Team, c.Team) && !book.Allied(b.Team, d.Team)) return true;
                }
            }
            return false;
        }

        internal void Observe(Guid vessel, int body, FlightPhase phase, bool crewed)
        {
            Self.Body = body; Self.Phase = phase; Self.Crewed = crewed;
            var lead = Lead;
            if (lead == null || lead.Mode == MissionKind.Lobby || vessel == Guid.Empty)
            {
                previousVessel = Guid.Empty;
                return;
            }
            byte flags = 0;
            if (body == lead.Target)
            {
                if (phase == FlightPhase.Orbit) flags = 1;
                if (phase == FlightPhase.Surface) flags = 2;
            }
            // A pilot must hold the control lock on consecutive samples across the transition.
            if (previousVessel == vessel)
                Self.Badges |= (byte)(flags & ~previousFlags & (crewed ? 3 : 1));
            previousVessel = vessel;
            previousFlags = flags;
            if (Manager) Score();
        }

        internal bool Receive(byte[] bytes, double time)
        {
            return Receive(MissionPacket.Decode(bytes, Self.Room), time);
        }

        internal bool Receive(MissionPacket p, double time)
        {
            if (p == null || p.Room != Self.Room || p.Pilot == Self.Pilot) return false;
            uint sequence;
            if (highest.TryGetValue(p.Pilot, out sequence))
            {
                if (p.Sequence <= sequence) return false;
            }
            else if (highest.Count >= 128) return false;
            if (!Peers.ContainsKey(p.Pilot) && p.Pilot != Self.Room && Peers.Count >= MaxGuests) return false;
            Peers[p.Pilot] = p; seen[p.Pilot] = time; highest[p.Pilot] = p.Sequence;
            if (p.Pilot == Self.Room)
            {
                if (p.Book.Allied(Self.Team, Self.Offer)) Self.Offer = AgencyBook.Public;
                if (Self.Round != p.Round)
                {
                    Self.Round = p.Round;
                    Self.Badges = 0;
                    previousVessel = Guid.Empty;
                }
                uint decision;
                if (Self.Order != WorkOrder.None && p.Decisions.TryGetValue(Self.Pilot, out decision)
                    && (decision & ~Declined) == Self.OrderNumber)
                {
                    Reply = (decision & Declined) != 0 ? "The manager declined your request." : "The manager completed your request.";
                    Self.Order = WorkOrder.None;
                }
            }
            if (Manager)
            {
                if (Self.Mode == MissionKind.Lobby || Eligible(p)) Self.Book.Record(p.Team, p.Objectives);
                Score();
            }
            return true;
        }

        private bool Eligible(MissionPacket p)
        {
            byte team;
            return p.Round == Self.Round && roster.TryGetValue(p.Pilot, out team) && team == p.Team;
        }

        // The manager records reports in arrival order. Each role earns credit only once
        // per round, even when retransmitted or when a pilot temporarily drops off the board.
        private void Score()
        {
            if (Self.Mode == MissionKind.Lobby || Self.First != 0) return;
            foreach (var p in Pilots())
            {
                if (!Eligible(p)) continue;
                byte before;
                credited.TryGetValue(p.Pilot, out before);
                int newFlags = p.Badges & ~before;
                if (newFlags == 0) continue;
                if ((newFlags & 1) != 0) Self.Book.Teams[p.Team].Award(2, false);
                if ((newFlags & 2) != 0) Self.Book.Teams[p.Team].Award(4, false);
                credited[p.Pilot] = (byte)(before | p.Badges);
            }
            if (Self.Mode == MissionKind.Race)
            {
                foreach (MissionPacket p in Pilots())
                    if (Eligible(p) && (p.Badges & 2) != 0)
                    {
                        Self.First = p.Pilot;
                        Self.Book.Teams[p.Team].Award(10, true);
                        return;
                    }
                return;
            }
            foreach (MissionPacket scout in Pilots())
            {
                if (!Eligible(scout) || (scout.Badges & 1) == 0) continue;
                foreach (MissionPacket lander in Pilots())
                {
                    if (lander == scout || !Eligible(lander) || (lander.Badges & 2) == 0 ||
                        !Self.Book.Allied(scout.Team, lander.Team)) continue;
                    Self.First = scout.Pilot; Self.Second = lander.Pilot;
                    bool same = scout.Team == lander.Team;
                    Self.Book.Teams[scout.Team].Award(same ? 10 : 5, true);
                    if (!same) Self.Book.Teams[lander.Team].Award(5, true);
                    return;
                }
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

        internal bool Request(uint core, WorkOrder order)
        {
            var lead = Lead;
            if (Manager || lead == null || !lead.Sites.Exists(s => s.Core == core && s.Online) ||
                Self.Order != WorkOrder.None || Self.OrderNumber >= int.MaxValue) return false;
            int fee = lead.Book.Quote(Self.Team, core, order);
            if (fee < 0) return false;
            Reply = null;
            Self.OrderNumber++;
            Self.Order = order;
            Self.Core = core;
            Self.QuotedOwner = lead.Book.Owner(core);
            Self.QuotedFee = (byte)fee;
            return true;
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
            if (apply != null && ((Self.Mode != MissionKind.Lobby && !Eligible(guest)) || !Self.Sites.Exists(s => s.Core == guest.Core && s.Online) ||
                !Self.Book.Fulfil(guest.Team, guest.Core, guest.Order, guest.QuotedOwner, guest.QuotedFee, apply))) return false;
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
