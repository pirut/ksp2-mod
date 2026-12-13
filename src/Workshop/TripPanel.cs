using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Farbound
{
    public static partial class WorkshopPanel
    {
        private sealed class PlannedVisit
        {
            internal TripBody Body;
            internal string Km, Up, Down, Days;
            internal bool Surface, AtmosphericEntry;

            internal PlannedVisit(TripBody body)
            {
                Body = body;
                Km = (body.Parking / 1000).ToString("0.###", CultureInfo.InvariantCulture);
                Days = "0";
                SetDefaults(body.Parking);
            }

            internal void SetDefaults(double height)
            {
                Up = TripMath.GroundBurn(Body, height, true).ToString("0", CultureInfo.InvariantCulture);
                Down = TripMath.GroundBurn(Body, height, false).ToString("0", CultureInfo.InvariantCulture);
            }
        }

        private static readonly List<PlannedVisit> itinerary = new List<PlannedVisit>();
        private static readonly List<TripBody> destinations = new List<TripBody>();
        private static readonly List<DeltaVStageInfo> tripStages = new List<DeltaVStageInfo>();
        private static string[] destinationNames;
        private static bool returnHome;
        private static int picking = -1;
        private static float tripReserve = 10;

        private static void ResetTrip()
        {
            itinerary.Clear();
            destinations.Clear();
            tripStages.Clear();
            destinationNames = null;
            picking = -1;
            returnHome = false;
            tripReserve = 10;
        }

        private static bool LoadItinerary()
        {
            if (itinerary.Count >= 2) return true;
            if (FlightGlobals.Bodies == null) return false;
            destinations.Clear();
            var bodies = new Dictionary<CelestialBody, TripBody>();
            const double degrees = Math.PI / 180;
            foreach (CelestialBody body in FlightGlobals.Bodies)
            {
                if (body == null || !(body.gravParameter > 0)) continue;
                bodies[body] = new TripBody
                {
                    Name = body.bodyName, Mu = body.gravParameter, Radius = body.Radius,
                    Soi = body.sphereOfInfluence, Atmosphere = body.atmosphere ? body.atmosphereDepth : 0,
                    Surface = body.hasSolidSurface, Home = body.isHomeWorld
                };
            }
            foreach (var pair in bodies)
            {
                if (pair.Key.isStar) continue;
                Orbit orbit = pair.Key.orbit;
                TripBody b = pair.Value;
                if (orbit == null || orbit.referenceBody == null ||
                    !bodies.TryGetValue(orbit.referenceBody, out b.Parent) || b.Parent == b) continue;
                b.Axis = orbit.semiMajorAxis;
                b.Eccentricity = orbit.eccentricity;
                b.Inclination = orbit.inclination * degrees;
                b.Epoch = orbit.epoch;
                b.Longitude = (orbit.LAN + orbit.argumentOfPeriapsis) * degrees + orbit.meanAnomalyAtEpoch;
                b.Period = orbit.period > 0 ? orbit.period :
                    2 * Math.PI * Math.Sqrt(b.Axis * b.Axis * b.Axis / b.Parent.Mu);
                destinations.Add(b);
            }
            if (destinations.Count < 2) return false;
            destinations.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            destinationNames = destinations.ConvertAll(b => b.Name).ToArray();
            TripBody home = destinations.Find(b => b.Home) ?? destinations[0];
            TripBody moon = destinations.Find(b => b.Parent == home && b.Name == "Mun")
                ?? destinations.Find(b => b.Parent == home) ?? destinations.Find(b => b != home);
            itinerary.Add(new PlannedVisit(home));
            itinerary.Add(new PlannedVisit(moon));
            return true;
        }

        private static string FlightTime(double seconds)
        {
            if (seconds >= TripMath.Day) return (seconds / TripMath.Day).ToString("N1") + " d";
            if (seconds >= 3600) return (seconds / 3600).ToString("N1") + " h";
            return (seconds / 60).ToString("N0") + " min";
        }

        private static string RouteField(string key, string value)
        {
            GUI.SetNextControlName("FarboundInputTrip" + key);
            return GUILayout.TextField(value, 10, GUILayout.Width(65));
        }

        private static void VisitControls()
        {
            int remove = -1;
            for (int i = 0; i < itinerary.Count; ++i)
            {
                PlannedVisit visit = itinerary[i];
                GUILayout.BeginVertical(GUI.skin.box);
                GUILayout.BeginHorizontal();
                GUILayout.Label((i + 1).ToString(), GUILayout.Width(26));
                if (GUILayout.Button(visit.Body.Name, GUILayout.MinWidth(110))) picking = picking == i ? -1 : i;
                GUILayout.Label("Orbit km", GUILayout.Width(66));
                visit.Km = RouteField("Height" + i, visit.Km);
                if (visit.Body.Surface)
                {
                    bool surface = GUILayout.Toggle(visit.Surface, "Surface", GUILayout.Width(94));
                    if (surface && !visit.Surface && Number(visit.Km, out double km)) visit.SetDefaults(km * 1000);
                    visit.Surface = surface;
                }
                if (itinerary.Count > 2 && GUILayout.Button("−", GUILayout.Width(29))) remove = i;
                GUILayout.EndHorizontal();
                if (picking == i)
                {
                    int choice = GUILayout.SelectionGrid(-1, destinationNames, 3);
                    if (choice >= 0)
                    {
                        visit = itinerary[i] = new PlannedVisit(destinations[choice]);
                        picking = -1;
                    }
                }
                if (visit.Surface)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label("Up m/s");
                    visit.Up = RouteField("Up" + i, visit.Up);
                    GUILayout.Label("Down m/s");
                    visit.Down = RouteField("Down" + i, visit.Down);
                    if (GUILayout.Button("Estimate") && Number(visit.Km, out double km)) visit.SetDefaults(km * 1000);
                    GUILayout.EndHorizontal();
                    if (visit.Body.Atmosphere > 0 && (i > 0 || returnHome))
                        visit.AtmosphericEntry = GUILayout.Toggle(visit.AtmosphericEntry, "Direct atmospheric entry   /   skip powered capture");
                }
                if (i == 0 || i < itinerary.Count - 1 || returnHome)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(i == 0 ? "Start delay (days)" : "Stay before leaving (days)");
                    visit.Days = RouteField("Stay" + i, visit.Days);
                    GUILayout.EndHorizontal();
                }
                GUILayout.EndVertical();
            }
            if (remove >= 0)
            {
                itinerary.RemoveAt(remove);
                picking = -1;
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+ Stop"))
            {
                TripBody previous = itinerary[itinerary.Count - 1].Body;
                TripBody candidate = destinations.Find(b => b.Parent == previous) ??
                    (previous.Parent != null && destinations.Contains(previous.Parent) ? previous.Parent
                    : destinations.Find(b => b != previous));
                itinerary.Add(new PlannedVisit(candidate));
                picking = itinerary.Count - 1;
            }
            returnHome = GUILayout.Toggle(returnHome, "Return to origin");
            if (GUILayout.Button("Reset")) { ResetTrip(); LoadItinerary(); }
            GUILayout.EndHorizontal();
            tripReserve = Slider("Reserve", tripReserve, 0, 50, 1, "%");
        }

        private static void Trip(ShipConstruct ship)
        {
            if (!LoadItinerary() || HighLogic.CurrentGame == null)
            {
                GUILayout.Label("Waiting for planetary orbits.");
                return;
            }
            GUILayout.Label("Choose each destination and its parking altitude. A day is six hours.");
            VisitControls();
            var stops = new List<TripStop>();
            bool surface = false;
            for (int index = 0; index < itinerary.Count; index++)
            {
                PlannedVisit visit = itinerary[index];
                double altitude, up = 0, down = 0, days = 0;
                if (!Number(visit.Km, out altitude) || !visit.Body.SafeOrbit(altitude * 1000))
                {
                    GUILayout.Label("Check " + visit.Body.Name + ". Use a parking altitude above " +
                        (visit.Body.Atmosphere / 1000).ToString("N1") + " km and within the sphere of influence.");
                    return;
                }
                if ((visit.Surface && (!Number(visit.Up, out up) || !Number(visit.Down, out down))) ||
                    ((index < itinerary.Count - 1 || returnHome) && !Number(visit.Days, out days)))
                {
                    GUILayout.Label("Check " + visit.Body.Name + ". Use non-negative numbers with a decimal point.");
                    return;
                }
                surface |= visit.Surface;
                stops.Add(new TripStop(visit.Body, altitude * 1000)
                {
                    OnGround = visit.Surface, AtmosphericEntry = visit.Surface && visit.AtmosphericEntry,
                    Ascent = up, Descent = down, Stay = days * TripMath.Day
                });
            }
            double now = HighLogic.CurrentGame.UniversalTime;
            TripEstimate trip = TripMath.Plan(stops, returnHome, now, tripReserve / 100.0);
            if (trip.Error != null) { GUILayout.Label(trip.Error); return; }
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label(string.Format("Burns    {0:N0} m/s      With reserve    {1:N0} m/s", trip.Burns, trip.Budget));
            GUILayout.Label("Travel, stays and estimated waits    " + FlightTime(trip.Time));
            VesselDeltaV dv = ship.vesselDeltaV;
            if (ship.Count > 0 && dv != null && dv.IsReady && TripMath.Finite(dv.TotalDeltaVVac))
            {
                GUILayout.Label(string.Format("Craft vacuum    {0:N0} m/s      Margin    {1:+#,##0;-#,##0;0} m/s",
                    dv.TotalDeltaVVac, dv.TotalDeltaVVac - trip.Budget));
                if (Event.current.type == EventType.Layout)
                {
                    tripStages.Clear();
                    if (dv.OperatingStageInfo != null)
                        foreach (DeltaVStageInfo info in dv.OperatingStageInfo)
                            if (info != null && info.deltaVinVac > 0) tripStages.Add(info);
                    tripStages.Sort((a, b) => b.stage.CompareTo(a.stage));
                }
                double deficit = trip.Budget;
                foreach (DeltaVStageInfo info in tripStages)
                {
                    deficit = Math.Max(0, deficit - info.deltaVinVac);
                    GUILayout.Label(string.Format("Stage {0}     {1:N0} m/s     {2:N0} m/s left to cover",
                        info.stage, info.deltaVinVac, deficit));
                }
                if (GUILayout.Button("Use budget in Payload"))
                {
                    goal = Math.Ceiling(trip.Budget).ToString(CultureInfo.InvariantCulture);
                    vacuum = true;
                    local = false;
                    page = 0;
                }
            }
            else GUILayout.Label("Add a powered craft to compare KSP's vacuum stage estimates.");
            GUILayout.EndVertical();

            foreach (TripLeg leg in trip.Legs)
            {
                GUILayout.BeginVertical(GUI.skin.box);
                GUILayout.Label(leg.From.Body.Name + "  →  " + leg.To.Body.Name + "     " + leg.Burns.ToString("N0") + " m/s");
                if (leg.From.OnGround) GUILayout.Label("Ascent allowance    " + leg.From.Ascent.ToString("N0") + " m/s");
                GUILayout.Label(string.Format("Depart {0:N0}    Capture {1:N0} m/s    Coast {2}",
                    leg.Depart, leg.Capture, FlightTime(leg.Coast)));
                if (leg.To.AtmosphericEntry) GUILayout.Label("Atmospheric entry assumed. Verify heat protection and descent thrust.");
                if (leg.To.OnGround) GUILayout.Label("Descent allowance    " + leg.To.Descent.ToString("N0") + " m/s");
                if (leg.Window)
                {
                    GUILayout.Label(string.Format("Wait about {0} for target {1:N1}° {2}",
                        FlightTime(leg.Wait), Math.Abs(leg.Phase), leg.Phase >= 0 ? "ahead" : "behind"));
                    GUILayout.Label("Estimated departure    UT " + leg.DepartureTime.ToString("N0") + " s");
                }
                else if (leg.Rough) GUILayout.Label("Inclined or eccentric orbit. Allow extra delta-v and check timing in the map.");
                else GUILayout.Label("Set the departure point in parking orbit. No window wait included.");
                GUILayout.EndVertical();
            }
            if (surface) GUILayout.Label("Edit surface burns for the actual craft. The stock home return assumes parachutes. Atmospheric losses vary widely.");
            GUILayout.Label("Circular, coplanar transfers with powered captures unless direct entry is selected. Plane changes, burn duration and launch thrust limits are excluded. Vacuum delta-v can overstate performance during ascent.");
        }
    }
}
