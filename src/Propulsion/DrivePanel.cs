using System;
using System.Globalization;
using UnityEngine;

namespace Farbound
{
    /// <summary>Flight controls and estimated interstellar transfer costs.</summary>
    public static class DrivePanel
    {
        private static readonly string[] Modes = { "Manual burn", "Star crossing", "Arrival" };
        private static readonly string[] Headings =
        {
            "Prograde", "Retrograde", "Radial out", "Radial in", "Normal", "Anti-normal"
        };
        private static readonly string[] Destinations = { "Oriven", "Caldris", "Map target" };
        private static readonly string[] Banks = { "Fusion", "Cadence" };
        private static readonly string[] Rhythms = { "Economy · 32 s", "Sprint · 12 s" };

        private static int mode, heading, destination, bank, rhythm;
        private static string pulseCount = "1", pulseLimit = "1000";
        private static string request = "1000", cruise = "500";
        private static bool Number(string text, out double value) =>
            double.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value)
            && value > 0 && DriveMath.Finite(value);

        private static string Distance(double metres)
        {
            if (metres >= 1e12) return (metres / 1e12).ToString("N2") + " Tm";
            if (metres >= 1e9) return (metres / 1e9).ToString("N2") + " Gm";
            if (metres >= 1e6) return (metres / 1e6).ToString("N2") + " Mm";
            return (metres / 1000).ToString("N1") + " km";
        }

        private static string Duration(double seconds)
        {
            if (seconds < 120) return seconds.ToString("N1") + " s";
            if (seconds < 7200) return (seconds / 60).ToString("N1") + " min";
            if (seconds < 216000) return (seconds / 3600).ToString("N1") + " h";
            if (seconds < 9201600) return (seconds / 21600).ToString("N1") + " Kerbin days";
            return (seconds / 9201600).ToString("N2") + " Kerbin years";
        }

        public static string Status()
        {
            FarboundRailPilot pilot = FarboundRailPilot.Instance;
            if (pilot == null) return "Flight only";
            if (pilot.Running && pilot.Pulsed) return "Cadence   " + pilot.BeatsLeft + " left   " +
                pilot.NextPulse.ToString("N1") + " s";
            if (pilot.Running) return "Burning  " + pilot.Remaining.ToString("N0") + " m/s left";
            if (pilot.Armed) return "Armed for warp";
            if (pilot.Watching) return "Braking alert set";
            return "Drive standby";
        }

        public static void Draw()
        {
            FarboundRailPilot pilot = FarboundRailPilot.Instance;
            if (pilot == null || !HighLogic.LoadedSceneIsFlight)
            {
                GUILayout.Label("Pair a Kite or Tern with fusion pellets, or a Cadence with plasma cells.");
                GUILayout.Label("Use this panel in flight for planned burns under standard warp.");
                return;
            }
            Vessel ship = FlightGlobals.ActiveVessel;
            if (pilot.Armed)
            {
                GUILayout.Label(pilot.Mode + (pilot.Running ? "  |  Burning" : "  |  Armed"));
                GUILayout.Label("Delivered " + pilot.Delivered.ToString("N1") +
                                " m/s    Remaining " + pilot.Remaining.ToString("N1") + " m/s");
                if (pilot.Pulsed)
                {
                    GUILayout.Label(pilot.SpentCells + " cells spent    " + pilot.BeatsLeft +
                                    " beats left    Next in " + Duration(pilot.NextPulse));
                    if (pilot.Running)
                        GUILayout.Label("Last pulse in " + Duration(pilot.NextPulse +
                            (pilot.BeatsLeft - 1) * pilot.Pulses.Profile.Interval));
                }
                if (pilot.Running && !pilot.Pulsed && pilot.Bank.Profile.Ready)
                    GUILayout.Label("Cutoff in " + Duration(pilot.Bank.Profile.BurnTime(pilot.Remaining)));
                if (!pilot.Running) GUILayout.Label("Start standard time warp within 60 seconds to engage.");
                if (GUILayout.Button("Cancel burn and stop warp")) pilot.Stop("Program canceled.");
                return;
            }

            if (!string.IsNullOrEmpty(pilot.Message)) GUILayout.Label(pilot.Message);
            if (pilot.Watching && GUILayout.Button("Cancel braking alert")) pilot.CancelWatch();
            string issue = pilot.Bank.Inspect(ship);
            string pulseIssue = pilot.Pulses.Inspect(ship, rhythm == 0);
            if (pilot.Pulses.Installed > 0)
            {
                if (pilot.Bank.Installed > 0) bank = GUILayout.Toolbar(bank, Banks);
                if (pilot.Bank.Installed == 0 || bank == 1)
                {
                    PulseControls(pilot, ship, pulseIssue);
                    return;
                }
            }
            else if (pilot.Bank.Installed == 0)
            {
                GUILayout.Label("Fit a Kite or Tern with fusion pellets, or a Cadence with plasma cells.");
                return;
            }
            if (issue != null)
            {
                GUILayout.Label(issue);
                return;
            }

            DriveProfile drive = pilot.Bank.Profile;
            GUILayout.Label(pilot.Bank.Online + " drives online    " + drive.Force.ToString("N1") +
                            " kN    " + (drive.Force / drive.Mass).ToString("N2") + " m/s²");
            GUILayout.Label((drive.Fuel * 1000).ToString("N1") + " kg available    " +
                            drive.Budget.ToString("N0") + " m/s budget");
            mode = GUILayout.Toolbar(mode, Modes);
            if (mode == 0) Manual(pilot, ship, drive);
            else if (ship.orbit != null && ship.mainBody != null)
            {
                if (mode == 1) Crossing(pilot, ship, drive);
                else Arrival(pilot, ship, drive);
            }
        }

        private static void PulseControls(FarboundRailPilot pilot, Vessel ship, string issue)
        {
            PulseProfile drive = pilot.Pulses.Profile;
            GUILayout.Label("Standby " + drive.Engines + " / " + pilot.Pulses.Installed +
                            "    Unlocked cells " + drive.Cells.ToString("N0"));
            if (ship.IsControllable && !FlightDriver.Pause && LunaRelay.CanControl(ship))
            {
                GUILayout.BeginHorizontal();
                if (!ship.packed && TimeWarp.CurrentRate <= 1 && GUILayout.Button("All to standby"))
                    pilot.Pulses.SelectDrives(true);
                if (GUILayout.Button("Shut down all")) pilot.Pulses.SelectDrives(false);
                GUILayout.EndHorizontal();
            }
            if (issue != null)
            {
                GUILayout.Label(issue);
                return;
            }
            int nextRhythm = GUILayout.Toolbar(rhythm, Rhythms);
            if (nextRhythm != rhythm) { rhythm = nextRhythm; return; }
            GUILayout.Label("Each beat spends " + drive.Engines + " cells. First beat adds " +
                            drive.DeltaV(1).ToString("N2") + " m/s after " + drive.Interval + " s.");
            heading = GUILayout.SelectionGrid(heading, Headings, 3);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Beats");
            GUI.SetNextControlName("FarboundInputPulseBeats");
            pulseCount = GUILayout.TextField(pulseCount, 10, GUILayout.Width(100));
            if (GUILayout.Button("Single")) pulseCount = "1";
            if (GUILayout.Button("Half")) pulseCount = Math.Max(1, drive.Available / 2).ToString(CultureInfo.InvariantCulture);
            if (GUILayout.Button("All")) pulseCount = drive.Available.ToString(CultureInfo.InvariantCulture);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Limit (m/s)");
            GUI.SetNextControlName("FarboundInputPulseLimit");
            pulseLimit = GUILayout.TextField(pulseLimit, 12, GUILayout.Width(100));
            double limit;
            if (GUILayout.Button("Fit beats to limit") && Number(pulseLimit, out limit))
                pulseCount = drive.Within(limit).ToString(CultureInfo.InvariantCulture);
            GUILayout.EndHorizontal();
            int beats;
            if (!int.TryParse(pulseCount, NumberStyles.None, CultureInfo.InvariantCulture, out beats) ||
                beats < 1 || beats > drive.Available)
            {
                GUILayout.Label("Choose 1 to " + drive.Available + " beats. Partial pulses are unavailable.");
                return;
            }
            double deltaV = drive.DeltaV(beats);
            GUILayout.Label(deltaV.ToString("N2") + " m/s    " + Duration(beats * drive.Interval) + "    " +
                (beats * drive.Engines).ToString("N0") + " cells    " + (drive.Cells - beats * drive.Engines) + " left");
            string warning = FarboundRailPilot.CheckFlight(ship);
            if (warning != null) GUILayout.Label(warning);
            else if (heading == 1 && deltaV >= ship.orbit.orbitalSpeed - 1)
                GUILayout.Label("Reduce beats to stay clear of zero orbital speed.");
            else
            {
                GUILayout.Label("Drives shut down on completion or when you leave standard warp.");
                if (GUILayout.Button((ship.packed && TimeWarp.CurrentRate > 1 ?
                    "Start pulses now  |  " : "Arm pulses for warp  |  ") + Headings[heading]))
                    pilot.ArmPulse((DriveHeading)heading, beats, rhythm == 0);
            }
        }

        private static void Manual(FarboundRailPilot pilot, Vessel ship, DriveProfile drive)
        {
            heading = GUILayout.SelectionGrid(heading, Headings, 3);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Burn (m/s)");
            GUI.SetNextControlName("FarboundInputDriveBurn");
            request = GUILayout.TextField(request, 12, GUILayout.Width(128));
            if (GUILayout.Button("10%")) request = Math.Floor(drive.Budget * 0.10).ToString(CultureInfo.InvariantCulture);
            if (GUILayout.Button("45%")) request = Math.Floor(drive.Budget * 0.45).ToString(CultureInfo.InvariantCulture);
            GUILayout.EndHorizontal();
            double deltaV;
            if (!Number(request, out deltaV))
            {
                GUILayout.Label("Enter a positive speed change in m/s.");
                return;
            }
            if (heading == 1 && ship.orbit != null && deltaV >= ship.orbit.orbitalSpeed - 1)
                GUILayout.Label("Caution. This burn may reach zero speed before cutoff.");
            Offer(pilot, ship, drive, (DriveHeading)heading, default(DriveVector), deltaV, Headings[heading]);
        }

        private static void Crossing(FarboundRailPilot pilot, Vessel ship, DriveProfile drive)
        {
            destination = GUILayout.SelectionGrid(destination, Destinations, 3);
            CelestialBody target = null;
            if (destination == 2) target = FlightGlobals.fetch.VesselTarget as CelestialBody;
            else foreach (CelestialBody body in FlightGlobals.Bodies)
                if (body.bodyName == Destinations[destination]) { target = body; break; }

            if (target == null || target.orbit == null || target.orbit.referenceBody == null)
            {
                GUILayout.Label("Select a body on the map or install Farbound's star systems.");
                return;
            }
            if (target.orbit.referenceBody != ship.mainBody)
            {
                GUILayout.Label("Begin from an orbit around " + target.orbit.referenceBody.bodyName + ".");
                return;
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label("Cruise (km/s)");
            GUI.SetNextControlName("FarboundInputCruiseSpeed");
            cruise = GUILayout.TextField(cruise, 8, GUILayout.Width(100));
            if (GUILayout.Button("100")) cruise = "100";
            if (GUILayout.Button("500")) cruise = "500";
            GUILayout.EndHorizontal();
            double kmps;
            if (!Number(cruise, out kmps) || kmps > 10000)
            {
                GUILayout.Label("Choose a cruise speed between 0 and 10,000 km/s.");
                return;
            }

            double ut = Planetarium.GetUniversalTime();
            RailState start = FarboundRailPilot.Sample(ship.orbit, ut);
            double range = (FarboundRailPilot.Sample(target.orbit, ut).Position - start.Position).Magnitude;
            Intercept plan;
            if (!DriveMath.TryLead(start, t => FarboundRailPilot.Sample(target.orbit, ut + t),
                drive, kmps * 1000, out plan))
            {
                GUILayout.Label("No straight-line solution. Change cruise speed or use a manual burn.");
                return;
            }
            double deltaV = plan.Correction.Magnitude;
            GUILayout.Label(target.bodyName + "    " + Distance(range) + "    " + Duration(plan.FlightTime));
            GUILayout.Label("Arrival reserve " + plan.ArrivalSpeed.ToString("N0") +
                            " m/s    Brake over " + Distance(plan.BrakeRange));
            GUILayout.Label("Estimate ignores gravity and arrival braking time. Recheck the map after cutoff.");
            if (deltaV + plan.ArrivalSpeed > drive.Budget)
            {
                GUILayout.Label("Short of fuel for arrival. Reduce cruise speed or unlock more pellets.");
                return;
            }
            Offer(pilot, ship, drive, DriveHeading.Inertial, plan.Correction, deltaV, "Lead " + target.bodyName);
        }

        private static void Arrival(FarboundRailPilot pilot, Vessel ship, DriveProfile drive)
        {
            RailState state = FarboundRailPilot.Sample(ship.orbit, Planetarium.GetUniversalTime());
            double r = state.Position.Magnitude;
            double speed = state.Velocity.Magnitude;
            double stopping = drive.BrakingDistance(speed);
            GUILayout.Label(ship.mainBody.bodyName + "    Altitude " + Distance(r - ship.mainBody.Radius));
            GUILayout.Label("Orbital speed " + speed.ToString("N1") + " m/s    Stop in " + Distance(stopping));
            if (state.Velocity.Dot(state.Position) < 0 && !pilot.Watching)
            {
                GUILayout.Label("The alert stops standard warp with 25% extra braking distance.");
                if (GUILayout.Button("Set braking alert")) pilot.Watch(ship);
            }
            DriveVector tangent = state.Position.Cross(state.Velocity).Cross(state.Position).Unit;
            DriveVector correction = tangent * Math.Sqrt(ship.mainBody.gravParameter / r) - state.Velocity;
            GUILayout.Label("An instantaneous circularization estimate. Watch periapsis during the burn.");
            Offer(pilot, ship, drive, DriveHeading.Inertial, correction, correction.Magnitude, "Circularize");
        }

        private static void Offer(FarboundRailPilot pilot, Vessel ship, DriveProfile drive, DriveHeading axis,
            DriveVector aim, double deltaV, string label)
        {
            if (!DriveMath.Finite(deltaV) || deltaV < 0.01)
            {
                GUILayout.Label("No usable correction needed.");
                return;
            }
            if (deltaV > drive.Budget)
            {
                GUILayout.Label("Short by " + (deltaV - drive.Budget).ToString("N1") + " m/s.");
                return;
            }
            GUILayout.Label("Burn " + deltaV.ToString("N1") + " m/s    " +
                            (drive.FuelFor(deltaV) * 1000).ToString("N2") + " kg    " +
                            Duration(drive.BurnTime(deltaV)));
            string issue = FarboundRailPilot.CheckFlight(ship);
            if (issue != null) GUILayout.Label(issue);
            else
            {
                GUILayout.Label("Guidance steers automatically. Leaving warp cancels the burn.");
                if (GUILayout.Button((ship.packed && TimeWarp.CurrentRate > 1 ?
                    "Start now  |  " : "Arm for standard warp  |  ") + label))
                    pilot.Arm(axis, aim, deltaV, label);
            }
        }
    }
}
