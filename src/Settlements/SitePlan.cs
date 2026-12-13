using System;

namespace Farbound
{
    // The same plan is used to quote, transact, simulate and render a district.
    // Drafts are copies. A failed connection, cost or power check cannot partly build a site.
    internal enum Block { Empty, Hearth, Link, Array, Quarters, Garden, Nursery, Silo,
        Refinery, Bore, Scanner, Turbine, Thermal, Port }

    internal sealed class SitePlan
    {
        internal const int Width = 9, Height = 7, Size = Width * Height, Center = Size / 2;
        internal const double Pitch = 14, Apron = 165;
        internal static readonly int[] Prices = { 0, 0, 1, 6, 10, 8, 12, 8, 18, 14, 12, 4, 12, 30 };
        internal static readonly int[] Power = { 0, 4, 0, 6, -2, -2, -2, -1, -4, -3, -2, 4, 12, -4 };
        internal static readonly string[] Codes = { "", "HQ", "+", "PV", "Hab", "Bio", "Nur", "Bin", "Ref", "Ore", "Scan", "Air", "Geo", "Yrd" };

        private readonly Block[] cells;
        private readonly int[] counts = new int[Prices.Length];
        internal int Balance { get; private set; }
        internal int Port { get; private set; } = -1;
        internal bool HasModules { get { return counts[0] < Size - 1; } }
        internal Block this[int i] { get { return cells[i]; } }
        internal int Count(Block kind) { return counts[(int)kind]; }
        internal static int East(int i) { return i % Width - Width / 2; }
        internal static int North(int i) { return Height / 2 - i / Width; }
        internal double Heading { get { return Port < 0 ? 0 : (Math.Atan2(East(Port), North(Port)) * 180 / Math.PI + 360) % 360; } }

        internal SitePlan() : this(new Block[Size]) { }
        private SitePlan(Block[] blocks)
        {
            cells = blocks;
            cells[Center] = Block.Hearth;
            for (int i = 0; i < Size; ++i)
            {
                counts[(int)cells[i]]++;
                Balance += Power[(int)cells[i]];
                if (cells[i] == Block.Port) Port = i;
            }
        }

        internal static bool Allowed(Block block, bool orbital, bool air)
        {
            if ((uint)block >= (uint)Prices.Length || block == Block.Hearth) return false;
            if (block == Block.Turbine && !air) return false;
            return !orbital || (block != Block.Bore && block != Block.Scanner &&
                block != Block.Turbine && block != Block.Thermal);
        }

        internal SitePlan Paint(int i, Block block)
        {
            if (i < 0 || i >= Size || i == Center || (uint)block >= (uint)Prices.Length ||
                block == Block.Hearth || cells[i] == block) return this;
            var copy = (Block[])cells.Clone();
            copy[i] = block;
            return new SitePlan(copy);
        }

        internal int Quote(SitePlan installed)
        {
            int price = 0;
            for (int i = 2; i < counts.Length; ++i)
            {
                int change = counts[i] - installed.counts[i];
                price += change * (change > 0 ? Prices[i] : Prices[i] / 2);
            }
            return price;
        }

        // Breadth first search. Diagonals and wrapping at the edges do not connect.
        internal string Problem(bool orbital, bool air)
        {
            if (Balance < 0) return "Add power or remove a load. Short by " + -Balance + " units.";
            if (Count(Block.Port) > 1) return "Keep one launch control or orbital dock per plan.";
            if (Count(Block.Nursery) > 1 || Count(Block.Scanner) > 1)
                return "One nursery and one scanner can serve the whole site.";
            for (int i = 2; i < counts.Length; ++i)
                if (counts[i] > 0 && !Allowed((Block)i, orbital, air))
                    return "This site cannot support " + (Block)i + ".";
            var queue = new int[Size];
            var visited = new bool[Size];
            queue[0] = Center;
            visited[Center] = true;
            int used = 1;
            for (int i = 0; i < used; ++i)
            {
                int p = queue[i];
                if (p % Width != 0) Visit(p - 1, queue, visited, ref used);
                if (p % Width < Width - 1) Visit(p + 1, queue, visited, ref used);
                if (p >= Width) Visit(p - Width, queue, visited, ref used);
                if (p < Size - Width) Visit(p + Width, queue, visited, ref used);
            }
            return used + counts[0] == Size ? null : "Join every block to HQ along an edge. Fill gaps with links.";
        }
        private void Visit(int p, int[] queue, bool[] visited, ref int used)
        {
            if (visited[p] || cells[p] == Block.Empty) return;
            queue[used++] = p;
            visited[p] = true;
        }

        internal string Encode()
        {
            char[] letters = new char[Size];
            for (int i = 0; i < Size; ++i) letters[i] = (char)('A' + cells[i]);
            return new string(letters);
        }

        internal static SitePlan Decode(string encoded, bool orbital)
        {
            if (encoded == null || encoded.Length != Size || encoded[Center] != 'B') return new SitePlan();
            var blocks = new Block[Size];
            for (int i = 0; i < Size; ++i)
            {
                var block = (Block)(encoded[i] - 'A');
                if (i != Center && !Allowed(block, orbital, true)) return new SitePlan();
                blocks[i] = block;
            }
            var plan = new SitePlan(blocks);
            return plan.Problem(orbital, true) == null ? plan : new SitePlan();
        }
    }
}
