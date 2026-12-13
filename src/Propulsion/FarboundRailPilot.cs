using System;
using System.Collections.Generic;
using UnityEngine;

namespace Farbound
{
    // Snapshot only active Farbound drives. Re-read resources on every physics tick,
    // since a packed vessel's cached physics mass can lag a resource transfer.
    internal sealed class DriveBank
    {
        internal const string Propellant = "FarboundPellets";
        private readonly List<PartResource> tanks = new List<PartResource>();
        internal DriveProfile Profile { get; private set; }
        internal int Installed { get; private set; }
        internal int Online { get; private set; }

        internal string Inspect(Vessel vessel)
        {
            tanks.Clear();
            Online = Installed = 0;
            Profile = default(DriveProfile);
            if (vessel == null || !vessel.loaded) return "Switch to a loaded vessel in flight.";

            double mass = 0, fuel = 0, force = 0, flow = 0;
            foreach (Part part in vessel.parts)
            {
                mass += (double)part.mass + part.GetResourceMass();
                if (part.Resources.Contains(Propellant))
                {
                    PartResource tank = part.Resources.Get(Propellant);
                    if (tank.flowState && tank.amount > 0)
                    {
                        tanks.Add(tank);
                        fuel += tank.amount * tank.info.density;
                    }
                }

                if (part.partInfo == null || (part.partInfo.name != "FBKite" && part.partInfo.name != "FBTern"))
                    continue;
                Installed++;
                ModuleEngines engine = part.FindModuleImplementing<ModuleEngines>();
                if (engine == null || !engine.EngineIgnited || engine.flameout ||
                    !engine.isEnabled || engine.thrustPercentage <= 0 || part.ShieldedFromAirstream)
                    continue;
                if (engine.propellants.Count != 1 || engine.propellants[0].name != Propellant)
                    return "A modified drive has incompatible propellants.";
                double thrust = engine.maxThrust * (double)engine.thrustPercentage * 0.01;
                double exhaust = engine.atmosphereCurve.Evaluate(0) * PhysicsGlobals.GravitationalAcceleration;
                force += thrust;
                flow += thrust / exhaust;
                Online++;
            }
            Profile = new DriveProfile(mass, fuel, force, flow);
            if (Installed == 0) return "Fit a Kite or Tern drive and a pellet vault in the editor.";
            if (fuel <= 0) return "Refuel or unlock a fusion pellet vault.";
            if (Online == 0) return "Activate an exposed drive and set its thrust limiter above zero.";
            if (!Profile.Ready) return "Check vessel mass, drives and fuel supply.";
            return null;
        }

        // All active vaults feed together. Retain each vault's share of the remaining fuel.
        internal bool Debit(double tonnes)
        {
            double fuel = 0;
            foreach (PartResource tank in tanks)
            {
                if (!tank.flowState || !(tank.amount > 0)) return false;
                fuel += tank.amount * tank.info.density;
            }
            if (!(tonnes > 0 && tonnes <= fuel && fuel == Profile.Fuel)) return false;
            double fraction = Math.Max(0, 1 - tonnes / Profile.Fuel);
            foreach (PartResource tank in tanks)
                tank.amount *= fraction;
            return true;
        }
    }

    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public sealed class FarboundRailPilot : MonoBehaviour
    {
        internal static FarboundRailPilot Instance { get; private set; }
        internal readonly DriveBank Bank = new DriveBank();
        internal readonly PulseBank Pulses = new PulseBank();
        internal bool Pulsed { get; private set; }
        internal int BeatsLeft { get; private set; }
        internal int SpentCells { get; private set; }
        internal double NextPulse { get; private set; }
        internal string Message { get; private set; }
        internal bool Running { get; private set; }
        internal bool Armed { get; private set; }
        internal bool Watching { get; private set; }
        internal double Remaining { get; private set; }
        internal double Delivered { get; private set; }
        internal string Mode { get; private set; }

        private Vessel vessel;
        private CelestialBody primary;
        private DriveHeading heading;
        private DriveVector direction;
        private double lastUT;
        private float armedAt;
        private Orbit trial;
        private int parts;
        private bool economy;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        internal static RailState Sample(Orbit orbit, double ut)
        {
            Vector3d p = orbit.getRelativePositionAtUT(ut);
            Vector3d v = orbit.getOrbitalVelocityAtUT(ut);
            return new RailState(new DriveVector(p.x, p.y, p.z), new DriveVector(v.x, v.y, v.z));
        }

        private static void Apply(Orbit orbit, RailState state, CelestialBody body, double ut)
        {
            DriveVector p = state.Position, v = state.Velocity;
            orbit.UpdateFromStateVectors(new Vector3d(p.X, p.Y, p.Z), new Vector3d(v.X, v.Y, v.Z), body, ut);
            orbit.UpdateFromUT(ut);
        }

        private static double Floor(CelestialBody body) =>
            body.Radius + Math.Max(15000, body.atmosphereDepth + 5000);

        internal void Watch(Vessel ship)
        {
            if (Armed || ship == null || !LunaRelay.CanControl(ship)) return;
            vessel = ship;
            primary = ship.mainBody;
            Watching = true;
            Message = "Braking alert set for " + primary.bodyName + ".";
        }

        internal void CancelWatch()
        {
            Watching = false;
            Message = null;
        }

        private void CheckWatch()
        {
            if (vessel == null || vessel != FlightGlobals.ActiveVessel || vessel.mainBody != primary ||
                !LunaRelay.CanControl(vessel))
            {
                CancelWatch();
                return;
            }
            RailState s = Sample(vessel.orbit, Planetarium.GetUniversalTime());
            string issue = Bank.Inspect(vessel);
            if (issue == null && s.Velocity.Dot(s.Position) < 0 &&
                s.Position.Magnitude - Floor(primary) > 1.25 * Bank.Profile.BrakingDistance(s.Velocity.Magnitude))
                return;
            Watching = false;
            Message = issue ?? "Braking alert. Review your approach before continuing.";
            if (TimeWarp.CurrentRate > 1 && TimeWarp.WarpMode == TimeWarp.Modes.HIGH)
                EndWarp();
            ScreenMessages.PostScreenMessage("Farbound | " + Message, 6f, ScreenMessageStyle.UPPER_CENTER);
        }

        internal static string CheckFlight(Vessel ship)
        {
            if (FlightDriver.Pause || FlightPanel.Planning) return "Resume flight before arming.";
            if (ship == null || !ship.loaded || !ship.IsControllable || ship.orbit == null ||
                ship.orbit.referenceBody != ship.mainBody || !LunaRelay.CanControl(ship))
                return "Take control of the vessel before arming.";
            if (ship.situation != Vessel.Situations.ORBITING &&
                ship.situation != Vessel.Situations.ESCAPING &&
                ship.situation != Vessel.Situations.SUB_ORBITAL)
                return "Enter space before arming.";
            if (ship.altitude + ship.mainBody.Radius <= Floor(ship.mainBody))
                return "Climb above 15 km and 5 km clear of the atmosphere.";
            if (ship.ctrlState.mainThrottle > 0.0001f)
                return "Cut the stock throttle before arming.";
            if (TimeWarp.CurrentRate > 1 && TimeWarp.WarpMode != TimeWarp.Modes.HIGH)
                return "Use standard warp. Physics warp cannot drive a programmed burn.";
            return null;
        }

        internal void Arm(DriveHeading axis, DriveVector aim, double deltaV, string mode)
        {
            if (Armed) return;
            Vessel active = FlightGlobals.ActiveVessel;
            Message = Bank.Inspect(active) ?? CheckFlight(active);
            if (Message != null) return;
            if (!(deltaV > 0) || deltaV > Bank.Profile.Budget || !DriveMath.Finite(deltaV) ||
                (axis == DriveHeading.Inertial && !(aim.Magnitude > 0 && DriveMath.Finite(aim.Magnitude))))
            {
                Message = "Check the burn direction, delta-v and unlocked fuel.";
                return;
            }

            Pulsed = false;
            StartProgram(active, axis, aim, deltaV, mode);
        }

        internal void ArmPulse(DriveHeading axis, int beats, bool economical)
        {
            if (Armed) return;
            Vessel active = FlightGlobals.ActiveVessel;
            Message = Pulses.Inspect(active, economical) ?? CheckFlight(active);
            if (Message != null) return;
            PulseProfile drive = Pulses.Profile;
            if (axis < DriveHeading.Prograde || axis > DriveHeading.AntiNormal ||
                beats <= 0 || beats > drive.Available)
            {
                Message = "Check the pulse count and unlocked vaults.";
                return;
            }
            Pulses.Capture();
            Pulsed = true;
            BeatsLeft = beats;
            SpentCells = 0;
            NextPulse = drive.Interval;
            economy = economical;
            StartProgram(active, axis, default(DriveVector), drive.DeltaV(beats), "Cadence · " + axis);
        }

        private void StartProgram(Vessel active, DriveHeading axis, DriveVector aim, double deltaV, string mode)
        {
            CancelWatch();
            vessel = active;
            parts = vessel.parts.Count;
            primary = vessel.mainBody;
            heading = axis;
            direction = aim;
            Mode = mode;
            Remaining = deltaV;
            Delivered = 0;
            armedAt = Time.realtimeSinceStartup;
            lastUT = Planetarium.GetUniversalTime();
            Running = vessel.packed && TimeWarp.WarpMode == TimeWarp.Modes.HIGH && TimeWarp.CurrentRate > 1;
            Armed = true;
        }

        internal void Stop(string reason)
        {
            bool stopWarp = Running && FlightGlobals.ActiveVessel == vessel && TimeWarp.CurrentRate > 1;
            bool stopPulses = Armed && Pulsed;
            Armed = Running = false;
            Message = reason + "  Delivered " + Delivered.ToString("N1") + " m/s.";
            if (stopPulses)
            {
                Message += "  " + SpentCells + " cells used.";
                Pulses.SelectDrives(false);
            }
            if (stopWarp) EndWarp();
            ScreenMessages.PostScreenMessage("Farbound | " + Message, 5f, ScreenMessageStyle.UPPER_CENTER);
        }

        private static void EndWarp()
        {
            if (TimeWarp.fetch == null) return;
            // A stock warp-to command can otherwise immediately accelerate again.
            TimeWarp.fetch.CancelAutoWarp(0);
            TimeWarp.SetRate(0, true);
        }

        private void Update()
        {
            if (!Armed || FlightDriver.Pause || FlightPanel.Planning ||
                InputLockManager.IsLocked(ControlTypes.KEYBOARDINPUT)) return;
            if (GameSettings.THROTTLE_CUTOFF.GetKeyDown()) Stop("Throttle cutoff.");
        }

        private void FixedUpdate()
        {
            if ((!Armed && !Watching) || FlightDriver.Pause || FlightPanel.Planning) return;
            try
            {
                if (Watching) CheckWatch();
                else Tick();
            }
            catch (Exception ex)
            {
                Debug.LogError("[Farbound] Rail pilot stopped: " + ex);
                Watching = false;
                Stop("Flight data error. Check the log.");
            }
        }

        private void Tick()
        {
            if (vessel == null || FlightGlobals.ActiveVessel != vessel || vessel.mainBody != primary ||
                vessel.parts.Count != parts)
            {
                Stop("Vessel or sphere of influence changed.");
                return;
            }
            string issue = CheckFlight(vessel) ??
                (Pulsed ? Pulses.Inspect(vessel, economy, true) : Bank.Inspect(vessel));
            if (issue != null)
            {
                Stop(issue);
                return;
            }

            double now = Planetarium.GetUniversalTime();
            double elapsed = now - lastUT;
            if (elapsed < 0)
            {
                Stop("Flight time changed.");
                return;
            }
            if (!vessel.packed || TimeWarp.CurrentRate <= 1 || TimeWarp.WarpMode != TimeWarp.Modes.HIGH)
            {
                if (Running) Stop("Time warp ended.");
                else if (Time.realtimeSinceStartup - armedAt > 60) Stop("Arming timed out.");
                return;
            }
            if (!Running)
            {
                Running = true;
                lastUT = now; // never apply thrust for time spent waiting to pack
                return;
            }
            if (elapsed == 0) return;

            Orbit live = vessel.orbit;
            if (live.nextPatch != null && live.nextPatch.activePatch && live.EndUT > 0 &&
                live.EndUT <= now + elapsed)
            {
                Stop("Orbital patch boundary ahead. Coast through and re-arm.");
                return;
            }
            double soi = primary.sphereOfInfluence;
            if (!(soi > 0)) soi = double.PositiveInfinity;
            DriveStep step;
            PulseStep pulse = default(PulseStep);
            if (Pulsed)
            {
                issue = PulseMath.Advance(Sample(live, lastUT), Pulses.Profile, primary.gravParameter,
                    Floor(primary), soi, heading, elapsed, NextPulse, BeatsLeft, out pulse);
                if (issue == null && pulse.Beats == 0)
                {
                    lastUT = now;
                    NextPulse = pulse.Next;
                    return;
                }
                step = pulse.Burn;
            }
            else
                issue = DriveMath.Advance(Sample(live, lastUT), Bank.Profile, primary.gravParameter,
                    Floor(primary), soi, heading, direction, elapsed, Remaining, out step);
            if (issue != null)
            {
                Stop(issue);
                return;
            }

            // Reject near-singular elements before touching the live conic or any tanks.
            if (trial == null) trial = new Orbit();
            Apply(trial, step.State, primary, now);
            RailState check = Sample(trial, now);
            if (!DriveMath.Finite(trial.eccentricity + trial.semiMajorAxis + trial.inclination) ||
                !((check.Position - step.State.Position).Magnitude <= step.State.Position.Magnitude * 1e-6) ||
                !((check.Velocity - step.State.Velocity).Magnitude <= step.State.Velocity.Magnitude * 1e-6))
            {
                Stop("Unstable orbital elements. Reduce warp.");
                return;
            }
            RailState backup = Sample(live, now);
            try
            {
                Apply(live, step.State, primary, now);
                if (!(Pulsed ? Pulses.Debit(pulse.Cells) : Bank.Debit(step.Fuel)))
                {
                    Apply(live, backup, primary, now);
                    Stop("Fuel supply changed during the step.");
                    return;
                }
            }
            catch
            {
                Apply(live, backup, primary, now);
                throw;
            }
            vessel.resourcesDirty = true;
            Delivered += step.DeltaV;
            Remaining = Math.Max(0, Remaining - step.DeltaV);
            if (Pulsed)
            {
                BeatsLeft -= pulse.Beats;
                SpentCells += pulse.Cells;
                NextPulse = pulse.Next;
            }
            lastUT = now;
            if (vessel.patchedConicSolver != null) vessel.patchedConicSolver.UpdateFlightPlan();
            if (Pulsed ? BeatsLeft == 0 : Remaining < 0.0001) Stop("Program complete.");
            else if (!Pulsed && step.Fuel >= Bank.Profile.Fuel) Stop("Pellets exhausted.");
        }
    }
}
