using System;

namespace Farbound
{
    internal static class YardMath
    {
        public const int MaxParts = 1200;
        public const int MaxKits = 1000000;
        public static bool Finite(double value) { return !double.IsNaN(value) && !double.IsInfinity(value); }
        public static int Price(double tonnes)
        {
            if (!Finite(tonnes) || tonnes <= 0 || tonnes > MaxKits / 10.0)
                throw new ArgumentOutOfRangeException(nameof(tonnes));
            return Math.Max(1, (int)Math.Ceiling(tonnes * 10 - 1e-5));
        }

        // Project onto the sphere rather than dividing by cos(latitude) at the poles.
        public static void Offset(double latitude, double longitude, double heading, double distance,
            double radius, out double lat, out double lon)
        {
            const double rad = Math.PI / 180;
            if (!Finite(latitude) || !Finite(longitude) || !Finite(heading) || !Finite(distance) ||
                !Finite(radius) || Math.Abs(latitude) > 90 || radius <= distance || distance < 0)
                throw new ArgumentOutOfRangeException();
            double a = latitude * rad, b = heading * rad, d = distance / radius;
            double y = Math.Sin(a) * Math.Cos(d) + Math.Cos(a) * Math.Sin(d) * Math.Cos(b);
            lat = Math.Asin(Math.Max(-1, Math.Min(1, y))) / rad;
            double east = Math.Sin(b) * Math.Sin(d);
            double north = Math.Cos(a) * Math.Cos(d) - Math.Sin(a) * Math.Sin(d) * Math.Cos(b);
            lon = (longitude + Math.Atan2(east, north) / rad + 540) % 360 - 180;
        }

        // A nearby point on the same orbit, with exactly the velocity at that phase.
        public static double LeadTime(double distance, double speed, double period)
        {
            if (!Finite(distance) || !Finite(speed) || !Finite(period) || speed <= 0 ||
                distance <= 0 || period <= 0 || distance / speed >= period / 8)
                throw new InvalidOperationException("Choose a less eccentric, higher construction orbit.");
            return distance / speed;
        }

        public static double Clearance(double diagonal)
        {
            if (!Finite(diagonal) || diagonal <= 0 || diagonal > 800)
                throw new ArgumentOutOfRangeException(nameof(diagonal), "Invalid size or craft longer than 800 m.");
            return Math.Max(55, 25 + diagonal);
        }
    }

    // Kits paid into the fabrication line can only be spent at this yard. Splitting deliveries
    // permits ships larger than one warehouse. Unused work remains available for another design.
    internal sealed class YardAccount
    {
        public int Banked { get; private set; }
        public double Finish { get; private set; }
        public YardAccount(int kits = 0, double finish = 0)
        {
            Banked = Math.Max(0, Math.Min(kits, YardMath.MaxKits));
            Finish = YardMath.Finite(finish) && finish > 0 ? finish : 0;
        }
        public int Offer(int price, double stock)
        {
            if (price < 1 || price > YardMath.MaxKits || !YardMath.Finite(stock) || stock < 1) return 0;
            return Math.Max(0, Math.Min(price - Banked, (int)Math.Floor(Math.Min(stock, YardMath.MaxKits))));
        }
        public bool Fabricate(int amount, double now, Func<int, bool> debit)
        {
            if (amount <= 0 || amount > YardMath.MaxKits - Banked || !YardMath.Finite(now) || now < 0) return false;
            double end = Math.Max(now, Finish) + amount * 90.0;
            if (!YardMath.Finite(end) || !debit(amount)) return false;
            Finish = end;
            Banked += amount;
            return true;
        }
        public bool Ready(int price, double now)
        {
            return price > 0 && Banked >= price && YardMath.Finite(now) && now >= Finish;
        }
        public bool Release(int price, double now, Func<bool> deploy)
        {
            if (!Ready(price, now) || !deploy()) return false;
            Banked -= price;
            return true;
        }
    }
}
