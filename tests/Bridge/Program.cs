using System;
using Farbound;
internal static class Tests
{
    private static int passed;
    private static void Expect(bool ok)
    {
        if (!ok) throw new Exception("Shipyard check failed #" + (passed + 1));
        passed++;
    }
    private static void Reject(Action call)
    {
        try { call(); }
        catch (ArgumentOutOfRangeException) { passed++; return; }
        catch (InvalidOperationException) { passed++; return; }
        throw new Exception("Expected invalid input to stop the build.");
    }
    private static void Main()
    {
        foreach (bool full in new[] { false, true })
        foreach (bool omit in new[] { false, true })
        {
            var catalog = new CatalogReport();
            catalog.Accept("mod ModuleManager 4.2.3");
            if (omit) catalog.Accept("mod Kerbalism 3.0");
            if (full) catalog.Accept("mod Kopernicus 1.12.5");
            catalog.Accept("systems " + (full ? "detected" : "absent"));
            catalog.Accept("instruments " + (omit ? "omitted" : "detected"));
            for (int i = 0; i < (full ? 44 : 43) - (omit ? 9 : 0); ++i) catalog.Accept("part P" + i + " ok");
            for (int i = 0; i < 9; ++i)
            {
                catalog.Accept("resource R" + i + " ok");
                if (!omit) catalog.Accept("experiment E" + i + " ok");
            }
            for (int i = 0; i < (full ? 15 : 2); ++i) catalog.Accept("body B" + i + " ok");
            catalog.Finish(full, "1.12.5");
            Expect(catalog.Problems.Count == 0);
            catalog.Finish(!full, "1.12.5");
            Expect(catalog.Problems.Count == 1);
            catalog.Accept("part P0 ok");
            catalog.Accept("body Sample missing");
            Expect(catalog.Problems.Count == 3);
        }
        var incomplete = new CatalogReport();
        incomplete.Finish(true, "1.10");
        Expect(incomplete.Problems.Count >= 4);
        Expect(YardMath.Price(0.001) == 1);
        Expect(YardMath.Price(11.0) == 110);
        Expect(YardMath.Price(1.501) == 16);
        Expect(YardMath.Price(0.1f) == 1);
        Expect(YardMath.Clearance(10) == 55);
        Expect(YardMath.Clearance(310) == 335);
        Expect(YardMath.LeadTime(140, 70, 100) == 2);
        Reject(() => YardMath.LeadTime(200, 0, 100));
        Reject(() => YardMath.LeadTime(200, 1, 100));
        foreach (double bad in new[] { 0, -1, double.PositiveInfinity, double.NegativeInfinity, double.NaN, 100001 })
        {
            Reject(() => YardMath.Price(bad));
            Reject(() => YardMath.Clearance(bad));
        }
        foreach (double radius in new[] { 45000d, 600000d, 6371000d })
            foreach (double lat in new[] { 0d, -49, 89.999, -89.999, 90, -90 })
                foreach (double lon in new[] { 0d, -179.999, 179.999 })
                    for (int i = 0; i < 360; i += 45)
                    {
                        YardMath.Offset(lat, lon, i, 100, radius, out var a, out var b);
                        Expect(a >= -90 && a <= 90 && b >= -180 && b <= 180);
                        const double toRad = Math.PI / 180;
                        double h = Math.Pow(Math.Sin((a - lat) * toRad * .5), 2)
                            + Math.Cos(lat * toRad) * Math.Cos(a * toRad) * Math.Pow(Math.Sin((b - lon) * toRad * .5), 2);
                        double distance = 2 * radius * Math.Asin(Math.Sqrt(h));
                        Expect(Math.Abs(distance - 100) < .01);
                    }
        var yard = new YardAccount();
        int spent = 0;
        bool released = false;
        Expect(!yard.Fabricate(0, 200, _ => true));
        Expect(!yard.Fabricate(10, -1, _ => true));
        Expect(!yard.Fabricate(20, 50, _ => false) && yard.Banked == 0 && yard.Finish == 0);
        Expect(!yard.Release(0, 25, () => released = true) && !released);
        int cost = YardMath.Price(54.15);
        for (int i = 0; i < 5; ++i)
        {
            int offer = yard.Offer(cost, 120.9);
            Expect(offer == (i == 4 ? 62 : 120));
            Expect(yard.Fabricate(offer, i * 30 + 100, amount => { spent += amount; return true; }));
            Expect(yard.Finish == 100 + 90 * spent);
            Expect(yard.Banked == spent);
            // Round trip between each delivery and the next.
            yard = new YardAccount(yard.Banked, yard.Finish);
        }
        Expect(spent == cost && yard.Offer(cost, 24) == 0);
        Expect(!yard.Release(cost, yard.Finish - 1, () => released = true) && !released);
        Expect(!yard.Release(cost + 1, yard.Finish, () => released = true) && !released);
        Expect(!yard.Release(cost, yard.Finish, () => false) && yard.Banked == cost);
        Reject(() => yard.Release(cost, yard.Finish, () => throw new InvalidOperationException()));
        Expect(yard.Banked == cost);
        Expect(yard.Release(cost, yard.Finish, () => released = true) && released);
        Expect(!yard.Release(cost, yard.Finish, () => true) && yard.Banked == 0);
        Expect(new YardAccount(-1, double.NaN).Banked == 0);
        Expect(new YardAccount(int.MaxValue).Banked == YardMath.MaxKits);
        bool drew = false;
        var token = FarboundExtensions.Register("test", "Report", () => drew = true, () => "Ready");
        var snapshot = FarboundExtensions.Snapshot;
        Expect(snapshot.Length == 1 && snapshot[0].Summary() == "Ready");
        snapshot[0].Draw();
        Expect(drew);
        try { FarboundExtensions.Register("test", "Duplicate", () => {}); Expect(false); }
        catch (ArgumentException) { passed++; }
        try { FarboundExtensions.Register("invalid", "<mark>", () => {}); Expect(false); }
        catch (ArgumentException) { passed++; }
        token.Dispose();
        token.Dispose();
        Expect(FarboundExtensions.Snapshot.Length == 0 && snapshot[0].Disposed);
        using (FarboundExtensions.Register("test", "Reopened", () => {}))
            Expect(FarboundExtensions.Snapshot[0].Title == "Reopened");
        Expect(FarboundExtensions.Snapshot.Length == 0);
        Console.WriteLine("Shipyard and extensions passed " + passed + " checks.");
    }
}
