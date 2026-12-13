using System;
using System.Collections.Generic;

namespace Farbound
{
    internal sealed class BaseLayout
    {
        internal const string Bay = "FBServiceDrum";
        internal const string Foot = "FBPier";
        internal const string Arc = "FBArc";
        internal const int ArcPower = 3;
        internal const int PerBus = 6;
        internal static readonly string[] Facilities = { "Habitat", "Greenhouse", "Drill", "Foundry", "Depot", "Shipyard" };
        internal static readonly string[] Assignments = { "Greenhouse", "Foundry", "Depot" };
        private static readonly int[] Draw = { 1, 2, 2, 3, 0, 4 };
        internal readonly int[] Installed = new int[6], Active = new int[6];
        internal int Reactors, Hearths, Frames, Feet, Ports, Required, Used;
        internal int Arcs, Deployed;
        internal bool Spinning;
        internal int Available => Reactors * PerBus;
        internal int Sections => Installed[0] + Installed[1] + Installed[2] + Installed[3] + Installed[4] + Installed[5] + Arcs;

        // An add-on can contribute one ordinary service or generator per physical part.
        // Native sections always take precedence. Duplicate third-party mappings are
        // disabled to keep order and total power deterministic across players.
        private static readonly Dictionary<string,int> extra = new Dictionary<string,int>(StringComparer.Ordinal);
        internal static void ClearSections() { extra.Clear(); }
        internal static bool Define(string name, string service)
        {
            if (string.IsNullOrWhiteSpace(name) || name.Length > 128 || name.Trim() != name) return false;
            int role = service == "Generator" ? Facilities.Length : Array.IndexOf(Facilities, service);
            if (role < 0) return false;
            switch (name)
            {
                case "FarboundHearth": case "FBQuarters": case "FBHarvester": case "FBAssembly":
                case "FBGenerator": case "FBSpine": case Foot: case "FBMooring": case Arc: case Bay: return false;
            }
            if (extra.ContainsKey(name)) { extra[name] = -1; return false; }
            extra.Add(name, role);
            return true;
        }

        internal void Add(string part, string assignment)
        {
            switch (part)
            {
                case "FarboundHearth": Hearths++; break;
                case "FBQuarters": Installed[0]++; break;
                case "FBHarvester": Installed[2]++; break;
                case "FBAssembly": Installed[5]++; break;
                case "FBGenerator": Reactors++; break;
                case "FBSpine": Frames++; break;
                case Foot: Feet++; break;
                case "FBMooring": Ports++; break;
                case Arc:
                    Arcs++;
                    bool extended;
                    if (bool.TryParse(assignment, out extended) && extended) Deployed++;
                    break;
                case Bay:
                    if (assignment == "Foundry") Installed[3]++;
                    else if (assignment == "Depot") Installed[4]++;
                    else Installed[1]++;
                    break;
                default:
                    int index;
                    if (part != null && extra.TryGetValue(part, out index) && index >= 0)
                    {
                        if (index == Facilities.Length) Reactors++;
                        else Installed[index]++;
                    }
                    break;
            }
        }

        // Priority gives residents and food first claim on the internal power bus.
        // Passive stores stay accessible if the power section disconnects.
        internal void Dispatch(bool surface, bool stableOrbit = false)
        {
            Required = Used = 0;
            for (int i = 0; i < Installed.Length; i++)
            {
                int count = i == 2 && !surface ? 0 : Installed[i];
                count = Math.Min(count, i == 5 ? 1 : 3);
                Required += count * Draw[i];
                Active[i] = Draw[i] == 0 ? count : Math.Min(count, (Available - Used) / Draw[i]);
                Used += Active[i] * Draw[i];
            }
            // A single station circuit runs after all fixed services. Docking two
            // deployed rotors inhibits both until the crew chooses which to stow.
            Spinning = false;
            if (surface || !stableOrbit || Deployed != 1 || Hearths == 0) return;
            Required += ArcPower;
            if (Available - Used < ArcPower) return;
            Used += ArcPower;
            Spinning = true;
        }

        internal int Bonus(string facility)
        {
            int index = Array.IndexOf(Facilities, facility);
            if (Spinning && index == 0) return Math.Min(3, Active[0] + 2);
            if (Spinning && index == 1) return Math.Min(3, Active[1] + 1);
            return index >= 0 ? Active[index] : 0;
        }
    }

    internal readonly struct FoundationPoint
    {
        internal readonly double X, Z;
        internal FoundationPoint(double x, double z) { X = x; Z = z; }
        internal static double Area(FoundationPoint a, FoundationPoint b, FoundationPoint c) =>
            (b.X - a.X) * (c.Z - a.Z) - (b.Z - a.Z) * (c.X - a.X);
    }

    // Conservative footprint of horizontal pier plates, projected onto the local ground.
    internal sealed class Foundation
    {
        private const double HalfWidth = 0.60;
        private readonly List<FoundationPoint> corners = new List<FoundationPoint>();
        internal readonly List<FoundationPoint> Hull = new List<FoundationPoint>();
        private double mx, my, mz, footHeight;
        internal double Mass { get; private set; }
        internal double Height => Math.Max(0, my / Mass - footHeight);
        internal FoundationPoint Center => new FoundationPoint(mx / Mass, mz / Mass);
        internal double Margin { get; private set; }
        internal double Tilt => Margin <= 0 ? 0 : Math.Atan2(Margin, Height) * 180 / Math.PI;
        internal double Reserve(double slopeDegrees) => Margin - Height * Math.Tan(slopeDegrees * Math.PI / 180);

        internal void AddMass(double mass, double x, double y, double z)
        {
            if (!(mass > 0) || double.IsInfinity(mass)) return;
            Mass += mass;
            mx += mass * x;
            my += mass * y;
            mz += mass * z;
        }

        internal void AddPier(double x, double y, double z)
        {
            if (corners.Count == 0 || y < footHeight) footHeight = y;
            corners.Add(new FoundationPoint(x - HalfWidth, z - HalfWidth));
            corners.Add(new FoundationPoint(x - HalfWidth, z + HalfWidth));
            corners.Add(new FoundationPoint(x + HalfWidth, z - HalfWidth));
            corners.Add(new FoundationPoint(x + HalfWidth, z + HalfWidth));
        }

        internal bool Calculate()
        {
            Hull.Clear();
            if (!(Mass > 0) || corners.Count == 0) return false;
            corners.Sort((a, b) => a.X == b.X ? a.Z.CompareTo(b.Z) : a.X.CompareTo(b.X));
            for (int i = 0; i < corners.Count; i++) Push(corners[i], 0);
            int split = Hull.Count - 1;
            for (int i = corners.Count - 2; i >= 0; i--) Push(corners[i], split);
            Hull.RemoveAt(Hull.Count - 1);
            if (Hull.Count < 3) return false;
            Margin = double.PositiveInfinity;
            for (int i = 0; i < Hull.Count; i++)
            {
                FoundationPoint a = Hull[i], b = Hull[(i + 1) % Hull.Count];
                double dx = b.X - a.X, dz = b.Z - a.Z;
                double length = Math.Sqrt(dx * dx + dz * dz);
                if (length > 0) Margin = Math.Min(Margin, FoundationPoint.Area(a, b, Center) / length);
            }
            return !double.IsNaN(Margin) && !double.IsInfinity(Margin);
        }

        private void Push(FoundationPoint point, int first)
        {
            while (Hull.Count >= first + 2 &&
                   FoundationPoint.Area(Hull[Hull.Count - 2], Hull[Hull.Count - 1], point) <= 0)
                Hull.RemoveAt(Hull.Count - 1);
            Hull.Add(point);
        }
    }
}
