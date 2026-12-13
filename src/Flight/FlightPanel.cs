using System;
using UnityEngine;
using static Farbound.FlightTelemetry;

namespace Farbound
{
    public static class FlightPanel
    {
        public static bool Planning { get; internal set; }
        private static readonly string[] Pages = { "Orbit", "Maneuver", "Descent", "Parts", "Systems" };
        private static int page, partPage;
        private static string filter = "";
        private static Part selected;
        private const int PageSize = 7;

        public static string Status()
        {
            FarboundFlightDeck deck = FarboundFlightDeck.Instance;
            if (deck == null) return "Flight only";
            if (deck.Counting) return "Launch countdown";
            return deck.Readout ? "Telemetry pinned" : (deck.MapGuides ? "Map guides on" : "Flight instruments");
        }

        public static void Draw()
        {
            FarboundFlightDeck deck = FarboundFlightDeck.Instance;
            Vessel ship = HighLogic.LoadedSceneIsFlight && FlightGlobals.ready ? FlightGlobals.ActiveVessel : null;
            if (deck == null || ship == null || !ship.loaded || ship.orbit == null || ship.mainBody == null)
            {
                GUILayout.Label("Open this panel in flight to pin telemetry and preview a maneuver.");
                return;
            }
            FlightTelemetry sample = deck.Data;
            sample.Refresh(ship, deck.MapGuides && MapView.MapIsEnabled);
            GUILayout.BeginHorizontal();
            deck.Readout = GUILayout.Toggle(deck.Readout, "Pin telemetry");
            deck.MapGuides = GUILayout.Toggle(deck.MapGuides, "Map guides");
            if (deck.Readout && GUILayout.Button(deck.OnRight ? "Move left" : "Move right")) deck.OnRight = !deck.OnRight;
            GUILayout.EndHorizontal();

            page = GUILayout.Toolbar(page, Pages);
            switch (page)
            {
                case 0: OrbitPage(deck); break;
                case 1: Maneuver(sample); break;
                case 2: Landing(sample); break;
                case 3: Parts(ship); break;
                case 4: FlightSystems.Instance?.DrawLive(ship); break;
            }
            if (TimeWarp.CurrentRate > 1 && GUILayout.Button("Return to 1×"))
            {
                TimeWarp.fetch.CancelAutoWarp(0);
                TimeWarp.SetRate(0, true);
            }
        }

        private static void OrbitPage(FarboundFlightDeck deck)
        {
            FlightTelemetry data = deck.Data;
            Vessel ship = data.Ship;
            Orbit orbit = ship.orbit;
            GUILayout.Label(ship.mainBody.bodyName + "    " + Distance(ship.altitude) +
                            "    " + ship.obt_velocity.magnitude.ToString("N1") + " m/s");
            if (ship.situation == Vessel.Situations.PRELAUNCH || ship.LandedOrSplashed)
            {
                if (deck.Counting)
                {
                    if (GUILayout.Button("Skip countdown")) FarboundFlightDeck.CancelCount();
                }
                else if (GUILayout.Button("Start 10-second launch cue")) FarboundFlightDeck.StartCount();
                GUILayout.Label("The cue leaves staging under your control.");
            }
            else
            {
                GUILayout.Label("Inclination " + orbit.inclination.ToString("N2") + "°    Eccentricity " +
                                orbit.eccentricity.ToString("0.0000"));
                EventRow(data, "Apoapsis  " + Distance(orbit.ApA), data.Ap, 60);
                EventRow(data, "Periapsis  " + Distance(orbit.PeA), data.Pe, 60);
                EventRow(data, "Air entry", data.Entry, 120);
                EventRow(data, "SOI  " + data.Destination, data.Crossing, 120);
                EventRow(data, data.HasBurn ? "Ignition" : "Node", data.HasBurn ? data.BurnStart : data.Node, 60);
                if (deck.MapGuides)
                    GUILayout.Label("Map rings    Cyan  atmosphere    Violet  SOI    Gold  thrust");
            }
            GUILayout.Label("Hottest part  " + data.HotPart + "    " + data.Heat.ToString("P0"));
            if (ship.IsControllable && !ship.packed && ship.Autopilot != null && !FlightDriver.Pause &&
                LunaRelay.CanControl(ship))
            {
                GUILayout.BeginHorizontal();
                Sas(ship, "Hold", VesselAutopilot.AutopilotMode.StabilityAssist);
                Sas(ship, "Prograde", VesselAutopilot.AutopilotMode.Prograde);
                Sas(ship, "Retrograde", VesselAutopilot.AutopilotMode.Retrograde);
                Sas(ship, "Node", VesselAutopilot.AutopilotMode.Maneuver);
                if (ship.Autopilot.Enabled && GUILayout.Button("SAS off"))
                    ship.ActionGroups.SetGroup(KSPActionGroup.SAS, false);
                GUILayout.EndHorizontal();
            }
        }

        private static void Sas(Vessel ship, string label, VesselAutopilot.AutopilotMode mode)
        {
            if (!ship.Autopilot.CanSetMode(mode)) return;
            if (GUILayout.Button(label))
            {
                ship.ActionGroups.SetGroup(KSPActionGroup.SAS, true);
                ship.Autopilot.SetMode(mode);
            }
        }

        private static void EventRow(FlightTelemetry data, string title, double time, int margin)
        {
            if (!DriveMath.Finite(time) || time > data.Crossing || time > data.Node) return;
            GUILayout.BeginHorizontal();
            GUILayout.Label(title + "    " + TimeLeft(time - data.UT));
            FarboundRailPilot pilot = FarboundRailPilot.Instance;
            Vessel ship = data.Ship;
            double stop = time - margin;
            if ((pilot == null || (!pilot.Armed && !pilot.Watching)) && ship.IsControllable &&
                !FlightDriver.Pause && LunaRelay.CanControl(ship) &&
                ship.altitude > ship.mainBody.atmosphereDepth && TimeWarp.CurrentRate <= 1 &&
                FlightGuidance.MayWarp(Planetarium.GetUniversalTime(), stop, data.Crossing, data.Entry,
                                       data.HasBurn ? data.BurnStart : data.Node) &&
                GUILayout.Button("Warp to −" + margin + " s", GUILayout.Width(142)))
                TimeWarp.fetch.WarpTo(stop);
            GUILayout.EndHorizontal();
        }

        private static void Maneuver(FlightTelemetry data)
        {
            if (!DriveMath.Finite(data.Node))
            {
                GUILayout.Label("Create a future maneuver node on the current orbit patch.");
                return;
            }
            GUILayout.Label("First node    " + data.DeltaV.ToString("N1") + " m/s    in " + TimeLeft(data.Node - data.UT));
            if (data.Limiting != null)
                GUILayout.Label("Full thrust up to " + TimeLeft(data.Sustainable) + "    First shortage  " +
                    (PartResourceLibrary.Instance.GetDefinition(data.Limiting)?.displayName ?? data.Limiting));
            if (!data.HasBurn)
            {
                GUILayout.Label("Activate the intended engines at zero throttle to calculate ignition.");
                return;
            }
            NodeEstimate estimate = data.Estimate;
            EventRow(data, "Ignition", data.BurnStart, 60);
            GUILayout.Label("Duration " + TimeLeft(estimate.Duration) + "    Propellant " +
                            estimate.Propellant.ToString("N3") + " t");
            GUILayout.Label("Acceleration " + estimate.StartAcceleration.ToString("N2") + " to " +
                            estimate.EndAcceleration.ToString("N2") + " m/s²");
            if (estimate.Propellant > data.Engine.Fuel)
                GUILayout.Label("Insufficient accessible propellant mass for one continuous burn.");
            else if (data.HasTrack)
                GUILayout.Label("Gold points trace the predicted powered arc in the map.");
            else
                GUILayout.Label("Preview requires map guides, a future start and a burn within one vacuum patch.");
            GUILayout.Label("Assumes aligned active engines, fixed pressure and full throttle. Check crossfeed, power and staging.");
        }

        private static void Landing(FlightTelemetry data)
        {
            Vessel ship = data.Ship;
            GUILayout.Label("Radar " + Distance(ship.radarAltitude) + "    Vertical " +
                            ship.verticalSpeed.ToString("N1") + " m/s");
            GUILayout.Label("Horizontal " + ship.horizontalSrfSpeed.ToString("N1") +
                            " m/s    Local gravity " + data.Gravity.ToString("N2") + " m/s²");
            double twr = data.Engine.Force / (data.Engine.Mass * data.Gravity);
            GUILayout.Label("Active TWR " + twr.ToString("N2") +
                            (twr >= 1 ? "    Hover " + (1 / twr).ToString("P0") : "    Cannot hover"));
            if (data.Limiting != null) GUILayout.Label("Full thrust up to " + TimeLeft(data.Sustainable));
            if (!data.Descending) GUILayout.Label("Descent cues appear while falling above terrain.");
            else
            {
                DescentPlan plan = data.Descent;
                GUILayout.Label("Free-fall impact in " + TimeLeft(plan.ImpactTime));
                if (!plan.CanBrake) GUILayout.Label("Activate more thrust to slow descent.");
                else
                {
                    GUILayout.Label("Braking distance at current speed    " + Distance(plan.BrakeHeight));
                    GUILayout.Label(plan.IgnitionTime <= 0 ? "Estimated braking window passed" :
                        "Latest ideal ignition in " + TimeLeft(plan.IgnitionTime));
                }
            }
            GUILayout.Label("Start early. The estimate assumes vertical thrust, level ground, no drag and instant response.");
        }

        private static void Parts(Vessel ship)
        {
            if (selected == null || selected.vessel != ship) selected = null;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Find a part");
            GUI.SetNextControlName("FarboundInputPartSearch");
            string next = GUILayout.TextField(filter, 48, GUILayout.Width(220));
            if (GUILayout.Button("Clear")) next = "";
            GUILayout.EndHorizontal();
            if (filter != next)
            {
                filter = next;
                partPage = 0;
                selected = null;
            }

            int count = 0;
            foreach (Part part in ship.parts)
            {
                if (part.partInfo == null ||
                    part.partInfo.title.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (count++ / PageSize != partPage) continue;
                if (GUILayout.Button(part.partInfo.title + "   #" + part.flightID)) selected = part;
            }
            int last = Math.Max(0, (count - 1) / PageSize);
            partPage = Math.Min(partPage, last);
            GUILayout.BeginHorizontal();
            if (partPage > 0 && GUILayout.Button("Previous")) partPage--;
            GUILayout.Label(count + " matches    Page " + (partPage + 1) + " / " + (last + 1));
            if (partPage < last && GUILayout.Button("Next")) partPage++;
            GUILayout.EndHorizontal();

            if (selected == null || selected.partInfo == null) return;
            GUILayout.Label(selected.partInfo.title + "    #" + selected.flightID);
            GUILayout.Label("Core " + selected.temperature.ToString("N0") + " K    Skin " +
                            selected.skinTemperature.ToString("N0") + " K");
            if (!ship.packed && UIPartActionController.Instance != null &&
                GUILayout.Button("Open stock part controls"))
                UIPartActionController.Instance.SpawnPartActionWindow(selected, true);
            foreach (PartResource resource in selected.Resources)
            {
                if (!resource.info.isVisible) continue;
                GUILayout.Label(resource.info.displayName + "   " + resource.amount.ToString("N1") +
                                " / " + resource.maxAmount.ToString("N1") + (resource.flowState ? "" : "   Locked"));
            }
        }
    }
}
