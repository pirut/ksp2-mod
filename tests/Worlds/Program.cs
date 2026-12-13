using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using Farbound;

internal static class Program
{
    private static int count;
    private static readonly BinaryPair P = BinaryPair.Ideal;
    private static readonly PairVector Line = P.B - P.A;
    private static readonly PairVector Bad = new PairVector(double.NaN, 0);

    private static void Check(bool ok, string name)
    {
        if (!ok) throw new InvalidOperationException(name);
        count++;
    }
    private static void Close(double actual, double expected, double tolerance, string name) =>
        Check(Math.Abs(actual - expected) <= tolerance, name + " expected " + expected + ", got " + actual);

    private static double Field(string config, string key)
    {
        var value = Regex.Match(config, @"(?m)^\s*" + key + @"\s*=\s*([0-9.]+)\s*$");
        Check(value.Success, "missing " + key);
        return double.Parse(value.Groups[1].Value, CultureInfo.InvariantCulture);
    }

    private static void Catalog()
    {
        var cfg = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Oriven.cfg"));
        string mysa = cfg.Substring(cfg.IndexOf("identifier = Farbound/Mysa", StringComparison.Ordinal));
        string tirin = mysa.Substring(mysa.IndexOf("identifier = Farbound/Tirin", StringComparison.Ordinal));
        double a = Field(mysa, "radius"), b = Field(tirin, "radius");
        Close(Field(tirin, "semiMajorAxis"), BinaryPair.Distance, 0, "separation");
        Close(Field(tirin, "sphereOfInfluence"), BinaryPair.SphereB, 0, "companion SOI");
        Close(a, BinaryPair.RadiusA, 0, "Mysa radius");
        Close(b, BinaryPair.RadiusB, 0, "Tirin radius");
        Close(Field(mysa, "geeASL") * 9.80665 * a * a, P.MuA, .001, "Mysa mu");
        Close(Field(tirin, "geeASL") * 9.80665 * b * b, P.MuB, .001, "Tirin mu");
        Check(P.A.X < -a && P.B.X > b, "exterior barycenter");
        Close(P.MuA * P.A.X + P.MuB * P.B.X, 0, 12, "mass balance");
        Close(P.Period, 37913.665, .001, "mutual Kepler period");
        Close(P.L1, 550420.677, .001, "equilibrium location");
        var saddle = new PairState(new PairVector(P.L1, 0), default);
        Close(P.Derivative(saddle).Velocity.Length, 0, 1e-12, "L1 residual");
        Close((saddle.Position - P.Advance(saddle, 60).Position).Length, 0, 1e-6, "L1 stationarity");
        // The triangular equilibrium is a separate independent test of n²d³.
        var l4 = new PairVector((P.A.X + P.B.X) / 2, Line.X * Math.Sqrt(.75));
        Close(P.Derivative(new PairState(l4, default)).Velocity.Length, 0, 1e-12, "L4 residual");
    }

    private static void FlightGuard()
    {
        foreach (string name in new[] { "Principia", "ksp_plugin_adapter", "LocalNBody_Gravity",
                 "LmpClient", "LmpCommon", "DarkMultiPlayer", "DMPClient", "Sigma.Binary", " ", null })
            Check(BinarySafety.Conflicts(name), "must block " + name);
        foreach (string name in new[] { "Kopernicus", "Farbound", "FlightIntegrator", "UnityEngine" })
            Check(!BinarySafety.Conflicts(name), "false positive " + name);
        Check(BinaryPair.FromOrbit(P.MuA, P.MuB, 232000, 176000, 1780000, 0, 670000, P.Period) != null,
            "nominal orbit accepted");
        foreach (double bad in new[] { .1, double.NaN, -1, double.PositiveInfinity })
        {
            Check(BinaryPair.FromOrbit(P.MuA, P.MuB, 232000, 176000, 1780000, bad, 670000, P.Period) == null,
                "reject eccentricity");
            Check(BinaryPair.FromOrbit(P.MuA, P.MuB, 232000, 176000, 1780000, 0, 670000, bad) == null,
                "reject bad period");
        }
        Check(BinaryPair.FromOrbit(P.MuA * 1.1, P.MuB, 232000, 176000, 1780000, 0, 670000, P.Period) == null,
            "reject rescaled gravity");
        Check(BinaryPair.FromOrbit(P.MuA, P.MuB, 232000, 176000, 1780000, 0, 765000, P.Period) == null,
            "reject rescaled sphere");
        foreach (bool onB in new[] { false, true })
        {
            Check(!P.Correction(onB, Line, default, out _), "singular center");
            Check(!P.Correction(onB, Bad, new PairVector(0, 310000), out _), "invalid axis");
            Check(!P.Correction(onB, Line, Bad, out _), "invalid vessel position");
            Check(!P.Correction(onB, Line, new PairVector(0, BinaryPair.Limit * 2), out _), "out of range");
            Check(!P.Correction(onB, Line, new PairVector(0, (onB ? 176000 : 232000) + 5999), out _), "below cutoff");
        }
        Check(!P.Correction(true, Line, new PairVector(0, 680000), out _), "late SOI switch");
        Check(!P.Correction(false, Line, Line - new PairVector(660000, 0), out _), "early SOI switch");
    }

    private static PairVector FieldAt(PairVector source, PairVector p, double mu)
    {
        PairVector r = source - p;
        return r * (mu / Math.Pow(r.Length, 3));
    }

    private static void Continuity(BinaryPair model)
    {
        // At an SOI change, compare recovered inertial acceleration and the
        // projected 3D state on both sides, with an arbitrary rotated frame.
        PairVector x = new PairVector(.6, .8), y = new PairVector(0, 0, 1), z = x.Cross(y);
        PairVector ab = x * BinaryPair.Distance, motion = y * (model.Rate * BinaryPair.Distance);
        PairVector a = x * model.A.X, b = x * model.B.X;
        PairVector position = b + (x * -.6 + z * .8) * BinaryPair.SphereB;
        PairVector velocity = new PairVector(-327, 34, 155);
        PairVector full = FieldAt(a, position, model.MuA) + FieldAt(b, position, model.MuB);
        foreach (bool onB in new[] { false, true })
        {
            PairVector host = onB ? b : a;
            double mu = onB ? model.MuB : model.MuA;
            Check(model.Correction(onB, ab, position - host, out PairVector extra), "allowed near boundary");
            PairVector inertial = FieldAt(host, position, mu) + extra - host * (model.Rate * model.Rate);
            Close((inertial - full).Length, 0, 1e-12, "SOI physical continuity");
            PairVector localV = velocity - y * ((onB ? model.B.X : model.A.X) * model.Rate);
            Check(model.Project(onB, ab, motion, position - host, localV, out PairState result), "project");
            PairVector expectedR = new PairVector(position.Dot(x), position.Dot(y), position.Dot(z));
            PairVector expectedV = new PairVector(velocity.Dot(x) + model.Rate * expectedR.Y,
                velocity.Dot(y) - model.Rate * expectedR.X, velocity.Dot(z));
            Close((result.Position - expectedR).Length, 0, 1e-8, "SOI position continuity");
            Close((result.Velocity - expectedV).Length, 0, 1e-10, "SOI velocity continuity");
        }
        Check(!model.Project(false, ab, ab, position, velocity, out _), "singular orbit plane");
        Check(!model.Project(false, ab, motion, position, Bad, out _), "invalid velocity");
    }

    private static void Propagate()
    {
        var arc = new BinaryArc();
        foreach (PairState start in new[] { P.Circular(false), P.Circular(true) })
        {
            arc.Trace(P, start, default);
            Check(arc.Last >= 4096 && arc.Last < 8193 && arc.End == ArcEnd.Horizon, "bounded trace");
            Close(arc.Times[arc.Last], P.Period, 1e-6, "full period sampled");
            Check(arc.Transition < 0, "local orbit stays local");
            Close(P.Jacobi(arc.States[arc.Last]) / P.Jacobi(start), 1, 2e-8, "Jacobi conservation");
        }
        arc.Trace(P, P.Saddle, default);
        Check(arc.End == ArcEnd.Tirin && arc.Transition > 0, "L1 instability");
        arc.Trace(P, P.Saddle, new PairVector(-2, 0));
        Check(arc.States[100].Position.X < P.L1, "L1 drift toward Mysa");
        Check(P.BurnComponents(P.Circular(false), new PairVector(30, -160, 5), out PairVector burn),
            "project flyby burn");
        Close((burn - new PairVector(160, -30, 5)).Length, 0, 1e-9, "Mysa burn signs");
        Check(P.BurnComponents(P.Circular(true), new PairVector(10, -20, 30), out burn),
            "project companion burn");
        Close((burn - new PairVector(-20, 10, 30)).Length, 0, 1e-9, "Tirin burn signs");
        Check(!P.BurnComponents(new PairState(P.A, default), default, out _), "singular burn basis");
        arc.Trace(P, P.Circular(false), new PairVector(30, -160));
        Check(arc.Transition > 0 && arc.Transition < arc.ClosestB && arc.End == ArcEnd.Horizon, "transfer");
        Close(arc.Times[arc.Transition], 17828, 10, "first entry time");
        Close((arc.States[arc.ClosestB].Position - P.B).Length - BinaryPair.RadiusB,
            75612, 30, "flyby altitude");
        Close(arc.Times[arc.ClosestB], 20063, 10, "flyby time");
        PairState via = arc.States[arc.ClosestB];
        arc.Trace(P, via, new PairVector(0, 0, 10));
        Close(arc.States[0].Velocity.Z, 10, .001, "out of plane burn");
        Check(arc.States[1].Position.Z > 0, "propagate out of plane");
        Close(P.Jacobi(arc.States[arc.Last]) / P.Jacobi(arc.States[0]), 1, 2e-7, "inclined Jacobi");
        arc.Trace(P, new PairState(P.A, default), default);
        Check(arc.End == ArcEnd.Mysa && arc.Last == 0, "inside surface");
        arc.Trace(P, P.Circular(false), new PairVector(-3200, 0));
        Check(arc.End == ArcEnd.Range, "escape");
        arc.Trace(P, P.Circular(false), Bad);
        Check(arc.End == ArcEnd.Invalid && arc.Last == 0, "invalid impulse");
    }

    public static void Main()
    {
        Catalog();
        FlightGuard();
        Continuity(P);
        double centralPeriod = 2 * Math.PI * Math.Sqrt(Math.Pow(BinaryPair.Distance, 3) / P.MuA);
        var prescribed = BinaryPair.FromOrbit(P.MuA, P.MuB, 232000, 176000, 1780000, 0, 670000, centralPeriod);
        Check(prescribed != null, "accept primary-only period");
        Continuity(prescribed);
        Propagate();
        Console.WriteLine("Worlds passed " + count + " checks of the catalog, gravity, frame projection and trajectory.");
    }
}
