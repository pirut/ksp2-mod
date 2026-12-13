namespace Farbound
{
    public static partial class FarboundExtensions
    {
        // Copy only the values needed by an overlay. Do not leak the manager's
        // settlement objects, membership or roster through the extension boundary.
        public sealed class SiteInfo
        {
            public readonly uint Core;
            public readonly string Name, Body;
            public readonly bool Orbital, Online, Shipyard;
            public readonly int Residents, Beds, MealsPerDay, DistrictPower;
            public readonly double Ore, Kits, Propellant;
            internal SiteInfo(Settlement s)
            {
                Core = s.Core; Name = s.Name; Body = s.Body; Orbital = s.Orbital;
                Online = s.Online; Shipyard = s.HasYard; Residents = s.Residents;
                Beds = s.Beds; MealsPerDay = s.Garden; DistrictPower = s.Plan.Balance;
                Ore = s.Stock(Freight.Ore); Kits = s.Stock(Freight.Kits); Propellant = s.Stock(Freight.Propellant);
            }
        }
    }
}
