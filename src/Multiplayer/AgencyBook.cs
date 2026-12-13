using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Farbound
{
    // Stock 1.12 discoverable launch complexes. Approximate fallback positions are
    // replaced with the live spawn point whenever KSP exposes its coordinates.
    internal sealed class AgencyCenter
    {
        internal readonly string Name, Pad, Specialty;
        internal readonly double Latitude, Longitude, MinTilt, MaxTilt;
        internal static readonly AgencyCenter[] All =
        {
            new AgencyCenter("Littoral", "Cove", 3.70, -72.20, 0, 10, "Equatorial relay"),
            new AgencyCenter("Caldera", "Crater", 8.39, -179.68, 145, 180, "Retrograde observer"),
            new AgencyCenter("Aurora", "Glacier Lake", 73.56, 84.27, 85, 95, "Polar survey"),
            new AgencyCenter("Albatross", "Mahi Mahi", -49.80, -120.77, 50, 65, "Southern patrol")
        };

        private AgencyCenter(string name, string pad, double lat, double lon, double low, double high, string specialty)
        {
            Name = name; Pad = pad; Latitude = lat; Longitude = lon;
            MinTilt = low; MaxTilt = high; Specialty = specialty;
        }

        internal bool Matches(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            var letters = new string(name.Where(char.IsLetter).ToArray());
            return letters.IndexOf(Pad.Replace(" ", ""), StringComparison.OrdinalIgnoreCase) >= 0;
        }

        internal double Distance(double lat, double lon, double radius)
        {
            const double rad = Math.PI / 180;
            double x = Math.Sin((lat - Latitude) * rad / 2), y = Math.Sin((lon - Longitude) * rad / 2);
            double h = x * x + Math.Cos(lat * rad) * Math.Cos(Latitude * rad) * y * y;
            return radius * 2 * Math.Asin(Math.Sqrt(Math.Max(0, Math.Min(1, h))));
        }

        internal bool Charter(double inclination)
        {
            return inclination >= MinTilt && inclination <= MaxTilt;
        }
    }

    internal sealed class AgencyStanding
    {
        internal int Score, Wins, Contributions, Credits = 6, Orders;
        internal byte Campaign;
        internal const int Limit = 10000000;

        internal void Award(int points, bool victory)
        {
            Score = Math.Min(Limit, Score + points);
            Credits = Math.Min(Limit, Credits + points);
            if (victory) Wins = Math.Min(Limit, Wins + 1);
            else Contributions = Math.Min(Limit, Contributions + 1);
        }
    }

    internal sealed class AgencyBook
    {
        internal const byte Count = 4, Public = 255, Price = 3;
        internal readonly AgencyStanding[] Teams = Enumerable.Range(0, Count).Select(_ => new AgencyStanding()).ToArray();
        internal readonly Dictionary<uint, byte> Owners = new Dictionary<uint, byte>();
        internal byte Active = Public, Agreements;
        internal const int MaxOwners = 256;

        internal static bool Valid(int team) { return team >= 0 && team < Count; }
        internal static string Name(byte team) { return Valid(team) ? AgencyCenter.All[team].Name : "Common"; }

        // Six unordered pairs share six bits. An alliance doesn't extend to friends of friends.
        private static int Pair(int a, int b)
        {
            int high = Math.Max(a, b);
            return 1 << (high * (high - 1) / 2 + Math.Min(a, b));
        }

        internal bool Allied(byte a, byte b)
        {
            return Valid(a) && Valid(b) && (a == b || (Agreements & Pair(a, b)) != 0);
        }

        internal bool Pact(byte a, byte b, bool enabled)
        {
            if (!Valid(a) || !Valid(b) || a == b) return false;
            int bit = Pair(a, b);
            Agreements = (byte)(enabled ? Agreements | bit : Agreements & ~bit);
            return true;
        }

        internal bool Assign(uint site, byte owner)
        {
            if (site == 0) return false;
            if (owner == Public) { Owners.Remove(site); return true; }
            if (!Valid(owner) || (!Owners.ContainsKey(site) && Owners.Count >= MaxOwners)) return false;
            Owners[site] = owner;
            return true;
        }

        internal byte Owner(uint site)
        {
            byte owner;
            return Owners.TryGetValue(site, out owner) ? owner : Public;
        }

        // A markup applies to cargo only. A rival never has authority to alter facilities.
        internal int Quote(byte team, uint site, WorkOrder order)
        {
            if (!Valid(team) || site == 0 || order < WorkOrder.Habitat || order > WorkOrder.Propellant) return -1;
            byte owner = Owner(site);
            if (owner == Public || Allied(team, owner)) return 0;
            return order < WorkOrder.Kits || Teams[team].Credits < Price ||
                Teams[owner].Credits > AgencyStanding.Limit - Price ? -1 : Price;
        }

        internal bool Fulfil(byte team, uint site, WorkOrder order, byte owner, int quoted, Func<uint, WorkOrder, bool> apply)
        {
            if (apply == null || owner != Owner(site) || quoted < 0 || Quote(team, site, order) != quoted) return false;
            if (!apply(site, order)) return false;
            if (quoted > 0)
            {
                Teams[team].Credits -= quoted;
                Teams[owner].Credits += quoted;
            }
            Teams[team].Orders = Math.Min(AgencyStanding.Limit, Teams[team].Orders + 1);
            return true;
        }

        internal void Record(byte team, byte flags)
        {
            for (byte bit = 1; bit <= 8; bit *= 2) if ((flags & bit) != 0) Accomplish(team, bit);
        }

        internal bool Accomplish(byte team, byte flag)
        {
            if (!Valid(team) || (flag != 1 && flag != 2 && flag != 4 && flag != 8)) return false;
            AgencyStanding record = Teams[team];
            if ((record.Campaign & flag) != 0) return false;
            record.Campaign |= flag;
            record.Award(flag == 1 ? 2 : flag == 2 ? 4 : flag == 4 ? 8 : 12, false);
            return true;
        }

        // Bounded records use invariant integers only. Agency names and agency IDs are fixed.
        // A save never stores the pilot ID, connection, user name, vessel ID or room key.
        internal IEnumerable<string> Save()
        {
            yield return "A," + Active + "," + Agreements;
            for (byte i = 0; i < Count; i++)
            {
                var t = Teams[i];
                yield return string.Format(CultureInfo.InvariantCulture, "S,{0},{1},{2},{3},{4},{5},{6}",
                    i, t.Score, t.Wins, t.Contributions, t.Credits, t.Orders, t.Campaign);
            }
            foreach (var pair in Owners.OrderBy(p => p.Key)) yield return "O," + pair.Key + "," + pair.Value;
        }

        private static bool Number(string text, out int result)
        {
            return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out result) &&
                result >= 0 && result <= AgencyStanding.Limit;
        }

        internal static AgencyBook Load(IEnumerable<string> records)
        {
            var book = new AgencyBook();
            foreach (string line in records.Take(MaxOwners + 1 + Count))
            {
                if (string.IsNullOrEmpty(line) || line.Length > 128) continue;
                string[] f = line.Split(',');
                int key, num;
                if (f.Length == 3 && f[0] == "A" && Number(f[1], out key) && (Valid(key) || key == Public)
                    && Number(f[2], out num) && num < 64)
                { book.Active = (byte)key; book.Agreements = (byte)num; }
                else if (f.Length == 8 && f[0] == "S" && Number(f[1], out key) && Valid(key))
                {
                    var t = new AgencyStanding();
                    if (!Number(f[2], out t.Score) || !Number(f[3], out t.Wins) ||
                        !Number(f[4], out t.Contributions) || !Number(f[5], out t.Credits) ||
                        !Number(f[6], out t.Orders) || !Number(f[7], out num) || num > 15) continue;
                    t.Campaign = (byte)num;
                    book.Teams[key] = t;
                }
                else if (f.Length == 3 && f[0] == "O" && Number(f[2], out num) && Valid(num))
                {
                    uint core;
                    if (uint.TryParse(f[1], NumberStyles.None, CultureInfo.InvariantCulture, out core)) book.Assign(core, (byte)num);
                }
            }
            return book;
        }
    }

    // Advertise a short candidacy before publishing. An existing server manager wins.
    // Two established managers after a network partition both stop publishing.
    internal sealed class ManagerLease
    {
        internal readonly uint Id;
        private readonly double eligible;
        internal bool Published { get; private set; }
        internal bool Conflict { get; private set; }
        internal bool Blocked { get; private set; }
        internal ManagerLease(uint id, double now) { Id = id; eligible = now + 6; }
        internal void Observe(uint remote, bool active)
        {
            if (remote != 0 && remote != Id && (active || (!Published && remote < Id))) Conflict = true;
        }
        internal bool Promote(double now, Func<bool> publish)
        {
            if (Conflict || now < eligible) return false;
            if (!Published) Published = publish();
            if (!Published) Blocked = Conflict = true;
            return Published;
        }
    }
}
