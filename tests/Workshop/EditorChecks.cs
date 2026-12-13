using Farbound;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

internal static partial class Program
{
    private static void EditorChecks()
    {
        Check(BenchRules.SavedChoice(2, 4, 1) == 3, "Saved launch choice in appended workspace");
        Check(BenchRules.SavedChoice(1, 2, 0) == 1, "Saved launch choice in empty workspace");
        Check(BenchRules.SavedChoice(-1, 2, 3) == 3 && BenchRules.SavedChoice(8, 2, 3) == 3,
            "Older or invalid saved choice selects first incoming card");
        string[] records = { "top, fuelTank_429382451", "bottom,-1", "side, None" };
        Check(!BenchRules.Unoccupied("top", records), "Occupied root socket");
        Check(BenchRules.Unoccupied("bottom", records), "Explicitly free socket");
        Check(BenchRules.Unoccupied("side", records), "Unassigned socket");
        Check(BenchRules.Unoccupied("aux", records), "Unused socket omitted from craft");
        Check(!BenchRules.Unoccupied(null, records), "Missing node id");
        for (int mask = 0; mask < 32; mask++)
            Check(BenchRules.FitsStack(1, (mask & 16) != 0 ? 1 : 2, (mask & 8) != 0,
                (mask & 4) != 0, (mask & 2) != 0, (mask & 1) != 0) == (mask == 31),
                "Only compatible open stack nodes match");
        Check(!BenchRules.FitsStack(-1, -1, true, true, true, true), "Unknown size hides suggestion");

        SurfaceChecks();
        EnvironmentChecks();
    }

    private static void SurfaceChecks()
    {
        foreach (var role in new[] { SparRole.Flap, SparRole.Tail })
        foreach (float span in new[] { WingPlan.MinSpan, 2f, WingPlan.MaxSpan })
        foreach (float root in new[] { WingPlan.MinRoot, 1f, WingPlan.MaxRoot })
        foreach (float tip in new[] { WingPlan.MinTip, .75f, WingPlan.MaxTip })
        {
            var plan = new WingPlan(span, root, tip, 1, .12f, role);
            double shell = VerifySkin(plan, false);
            Near(VerifySkin(plan, true), shell, shell * .00005, "Moving hull volume");
            Check(plan.Mass > new WingPlan(span, root, tip, 1, .12f).Mass, "Actuator mass");
            Near(plan.Lift, span * (root + tip) / 7, .00001, "Control lift");
            if (role == SparRole.Flap)
            {
                var points = plan.Skin(true).SelectMany(t => new[] { t.A, t.B, t.C }).ToArray();
                Near(points.Max(p => p.X), span / 2, 1e-5, "Starboard hinge");
                Near(points.Min(p => p.X), -span / 2, 1e-5, "Port hinge");
                Near(points.Where(p => p.X < 0).Max(p => p.Y), 0, 1e-5, "Tip reaches hinge");
                Near(points.Where(p => p.X > 0).Max(p => p.Y), 0, 1e-5, "Root reaches hinge");
                Near(points.Where(p => p.X < 0).Min(p => p.Y), -tip, 1e-5, "Tip chord");
                Near(points.Where(p => p.X > 0).Min(p => p.Y), -root, 1e-5, "Root chord");
                Near(plan.CenterY, -(tip * tip + tip * root + root * root) / (3 * (tip + root)), 1e-5,
                    "Tapered control centroid");
            }
            else
            {
                Near(plan.OriginX, 0, 0, "Tail mounts at the root");
                Near(plan.Setback, 1, 0, "Tail retains sweep");
            }
        }
        string catalog = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "SparControls.cfg"));
        string[] parts = Regex.Split(catalog, @"(?m)^PART\s*\{");
        Check(parts.Length == 3, "Two control surface parts");
        foreach (string cfg in parts.Skip(1))
        {
            string Field(string key) => Regex.Match(cfg, @"(?m)^\s*" + key + @"\s*=\s*([^\r\n]+)").Groups[1].Value.Trim();
            float Value(string key) => float.Parse(Field(key), CultureInfo.InvariantCulture);
            var role = (SparRole)(int)Value("section");
            var plan = new WingPlan(Value("span"), Value("rootChord"), Value("tipChord"), Value("setback"),
                Value("depth"), role);
            Check(Field("name") == (role == SparRole.Flap ? "farboundSparControl" : "farboundSparTail"),
                "Catalog part role");
            Check(cfg.Contains("name = ModuleControlSurface") && Field("transformName") == "Elevon1" &&
                Field("model") == "Squad/Parts/Aero/wings/elevon1", "Stock actuator reference");
            Near(plan.Mass, Value("mass"), .00001, "Catalog mass");
            Near(plan.Lift, Value("deflectionLiftCoeff"), .00001, "Catalog lift");
            Near(plan.Cost, Value("cost"), 0, "Catalog cost");
            foreach (string field in new[] { "CoMOffset", "CoLOffset", "CoPOffset" })
            {
                float[] center = Field(field).Split(',').Select(v => float.Parse(v, CultureInfo.InvariantCulture)).ToArray();
                Near(plan.CenterX, center[0], .00001, "Catalog center X");
                Near(plan.CenterY, center[1], .00001, "Catalog center Y");
            }
        }
    }

    private static void EnvironmentChecks()
    {
        double g = BurnMix.StandardGravity;
        Near(BurnMix.Gravity(4e12, 1e6, 0), 4, 1e-12, "Surface gravity");
        Near(BurnMix.Gravity(4e12, 1e6, 1e6), 1, 1e-12, "Gravity at altitude");
        Near(BurnMix.Gravity(double.NaN, 1e6, 1e6), 0, 0, "Invalid gravity input");
        var stage = new PayloadStage(2, 20, 10, 3000, 2400, 1, 60);
        var mix = new BurnMix();
        PayloadStage result;
        Check(!mix.Project(stage, 10, out result), "Empty mix");
        Check(!mix.Add(100, 0, 300, 240, 1, false) && !mix.Add(100, 300, 300, double.NaN, 1, false)
            && !mix.Add(100, 300, 300, 240, 0, false), "Reject invalid ratings");
        Check(mix.Add(300, 300, 300, 240, .5, false) && mix.Project(stage, 10, out result), "Throttle projection");
        Near(result.Vacuum, 2400, 1e-9, "Delta-v follows pressure ratio");
        Near(mix.Thrust, 120, 1e-9, "Reduced thrust");
        Near(mix.Isp, 240, 1e-9, "Sampled effective Isp");
        Near(result.Seconds, 120, 1e-9, "Half-throttle duration");
        Near(result.Twr(0), .6, 1e-9, "Local TWR");
        Near(result.Twr(10), .4, 1e-9, "Local TWR plus payload");
        Check(mix.Add(150, 150, 150, 150, .5, true) && mix.Project(stage, 10, out result), "Solid booster");
        Near(mix.Thrust, 270, 1e-9, "Locked engine ignores throttle");
        Near(mix.Isp, 180, 1e-9, "Flow-weighted Isp");
        Near(result.Seconds, 80, 1e-9, "Mixed throttle duration");
        Near(result.Vacuum, 2400, 1e-9, "Effective exhaust ratio");
        Check(!mix.Project(stage, 0, out result), "Unknown gravity");

        var vacuum = new BurnMix();
        var untimed = new PayloadStage(0, 10, 5, 1550, 990, 1, 0);
        Check(vacuum.Add(g * 200, 200, 200, 200, 1, false) && vacuum.Project(untimed, g, out result),
            "Fuel flow fallback");
        Near(result.Vacuum, untimed.Vacuum, 1e-9, "Stock vacuum recovered");
        Near(result.Seconds, 5, 1e-9, "Fallback duration");
        var blocked = new BurnMix();
        Check(blocked.Add(50, 200, 200, 0, 1, false) && blocked.Project(stage, g, out result),
            "Pressure exceeds engine limit");
        Near(result.Twr(0) + result.Vacuum, 0, 1e-9, "Zero thrust and delta-v");
    }
}
