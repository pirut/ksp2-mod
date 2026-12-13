using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Farbound;

internal static partial class Program
{
    private static int checks;
    private static void Check(bool success, string detail)
    {
        if (!success) throw new InvalidOperationException(detail);
        checks++;
    }

    private static void Near(double actual, double expected, double tolerance, string label)
    {
        Check(Math.Abs(actual - expected) <= tolerance,
            string.Format("{0} was {1}, expected {2}", label, actual, expected));
    }

    private static Vector3 Point(WingPlan.Point p) => new Vector3(p.X, p.Y, p.Z);

    private static double VerifySkin(WingPlan wing, bool collision)
    {
        // Each directed edge must appear once, with its reverse on an adjacent face.
        var edges = new HashSet<(Vector3, Vector3)>();
        var colors = new HashSet<int>();
        double volume = 0;
        Vector3 center = new Vector3(wing.CenterX, wing.CenterY, 0);
        foreach (WingPlan.Triangle face in wing.Skin(collision))
        {
            Vector3 a = Point(face.A), b = Point(face.B), c = Point(face.C);
            Vector3 normal = Vector3.Cross(b - a, c - a);
            Check(Vector3.Dot(normal, a - center) > 0, "Degenerate or inward triangle");
            Check(edges.Add((a, b)) && edges.Add((b, c)) && edges.Add((c, a)), "Duplicate edge");
            volume += Vector3.Dot(normal, a - center) / 6.0;
            colors.Add(face.Paint);
        }
        Check(edges.All(e => edges.Contains((e.Item2, e.Item1))), "Open hull seam");
        Check(volume > 0 && !double.IsInfinity(volume), "Unbounded mesh");
        if (collision) Check(edges.Count / 3 < 255, "PhysX convex triangle budget exceeded");
        else Check(colors.SetEquals(new[] { 0, 1, 2, 3 }), "Missing surface finish");
        return volume;
    }

    private static void WingChecks()
    {
        var standard = new WingPlan(4, 2.5f, 1, 1.5f, .2f);
        Near(standard.Area, 7, 1e-5, "Area");
        Near(standard.CenterX, -12.0 / 7, 1e-5, "Spar center X");
        Near(standard.CenterY, -4.5 / 7, 1e-5, "Spar center Y");
        Near(standard.Lift, 2, 1e-5, "Lift");
        Near(standard.Mass, .2, 1e-5, "Dry mass");
        Check(standard.Cost == 1130, "Catalog cost differs from starter wing");

        var corrupt = new WingPlan(float.NaN, float.PositiveInfinity, float.NaN, float.NegativeInfinity, float.NaN);
        Near(corrupt.Mass, standard.Mass, 1e-5, "Fallback on corrupt craft");
        var clamped = new WingPlan(-40, 1000, -3, -9, -1);
        Check(clamped.Span == WingPlan.MinSpan && clamped.Root == WingPlan.MaxRoot && clamped.Tip == WingPlan.MinTip
            && clamped.Setback == WingPlan.MinSetback && clamped.Depth == WingPlan.MinDepth, "Safe dimensions");

        foreach (float span in new[] { WingPlan.MinSpan, 4f, WingPlan.MaxSpan })
        foreach (float root in new[] { WingPlan.MinRoot, 2.5f, WingPlan.MaxRoot })
        foreach (float tip in new[] { WingPlan.MinTip, 1f, WingPlan.MaxTip })
        foreach (float setback in new[] { WingPlan.MinSetback, 0f, WingPlan.MaxSetback })
        foreach (float depth in new[] { WingPlan.MinDepth, .2f, WingPlan.MaxDepth })
        {
            var wing = new WingPlan(span, root, tip, setback, depth);
            double shell = VerifySkin(wing, false);
            double hull = VerifySkin(wing, true);
            Near(shell, hull, hull * .00005, "Hull volume");
            Check(wing.CenterX > -span && wing.CenterX < 0, "Center outside wing");
            Check(wing.Mass > 0 && wing.Lift > 0 && wing.Cost > 0, "Non-positive part value");
        }
        var rectangle = new WingPlan(4, 2, 2, -1, .2f);
        Near(rectangle.CenterX, -2, 1e-5, "Constant chord span centroid");
        Near(rectangle.CenterY, .5, 1e-5, "Forward-swept centroid");
        Check(new WingPlan(4, 2, 2, -1, .3f).Cost > rectangle.Cost, "Thicker wing cost");
    }

    private static void PayloadChecks()
    {
        var stage = new PayloadStage(3, 20, 10, 3000 * Math.Log(2), 2800 * Math.Log(2), 1.8, 120);
        Near(stage.DeltaV(0, true), stage.Vacuum, 1e-12, "Baseline vacuum");
        Near(stage.DeltaV(0, false), stage.SeaLevel, 1e-12, "Baseline ASL");
        Near(stage.DeltaV(10, true), 3000 * Math.Log(1.5), 1e-8, "Payload penalty");
        Near(stage.Twr(10), 1.2, 1e-8, "Loaded TWR");
        Check(!new PayloadStage(1, 1, 0, 200, 100, 1, 60).Valid, "Zero end mass");
        Check(!new PayloadStage(1, 1, 2, 200, 100, 1, 60).Valid, "Reversed masses");
        Check(!new PayloadStage(0, double.NaN, 1, 200, 100, 1, 60).Valid, "NaN rejection");
        var stages = new[] { stage, new PayloadStage(1, 6, 2, 2400, 1800, 1.02, 72) };
        foreach (bool vacuum in new[] { false, true })
        {
            double baseline = PayloadStage.Total(stages, 0, vacuum);
            Check(!PayloadStage.Limit(stages, baseline + 1, vacuum).HasValue, "Impossible goal");
            Check(!PayloadStage.Limit(stages, 0, vacuum).HasValue, "Non-positive goal");
            foreach (double payload in new[] { .125, 1, 10, 500, 10000 })
            {
                double goal = PayloadStage.Total(stages, payload, vacuum);
                Check(goal < baseline, "Payload must decrease delta-v");
                Near(PayloadStage.Limit(stages, goal, vacuum).Value, payload, 1e-6, "Inverse payload");
            }
        }
        Check(!PayloadStage.Limit(Array.Empty<PayloadStage>(), 100, true).HasValue, "No engines");
    }

    public static void Main()
    {
        Check(BenchRules.ValidTitle("Survey 3-A"), "Named workspace");
        Check(BenchRules.ValidTitle("Orbiter_1"), "Workspace separator");
        Check(!BenchRules.ValidTitle(" ") && !BenchRules.ValidTitle(null), "Empty workspace");
        Check(!BenchRules.ValidTitle("../test") && !BenchRules.ValidTitle(@"C:\test"), "No path names");
        Check(!BenchRules.ValidTitle(new string('a', 37)), "Workspace length");
        WingChecks();
        PayloadChecks();
        TripChecks();
        EditorChecks();
        Console.WriteLine("Workshop passed. Wings, control surfaces, assembly choices, stage environments, payloads and trips ({0} checks).", checks);
    }
}
