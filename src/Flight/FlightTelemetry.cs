using System;
using UnityEngine;

namespace Farbound
{
    // One shared sample for the panel, the pinned readout and the map overlay.
    internal sealed class FlightTelemetry
    {
        internal readonly DriveVector[] Track = new DriveVector[49];
        private readonly MixtureBudget resources = new MixtureBudget();
        internal Vessel Ship;
        internal double UT, Ap, Pe, Entry, Crossing, Node, BurnStart, DeltaV, Gravity, Heat;
        internal string HotPart, Destination, Limiting;
        internal double Sustainable;
        internal DriveProfile Engine;
        internal NodeEstimate Estimate;
        internal DescentPlan Descent;
        internal bool HasBurn, HasTrack, Descending;
        private float refreshAt;
        private int frame = -1;

        internal void Refresh(Vessel vessel, bool plot)
        {
            if (Ship == vessel && (Time.frameCount == frame || Time.realtimeSinceStartup < refreshAt)) return;
            frame = Time.frameCount;
            refreshAt = Time.realtimeSinceStartup + (TimeWarp.CurrentRate > 1 ? 0.05f : 0.2f);
            Ship = vessel;
            UT = Planetarium.GetUniversalTime();
            Ap = Pe = Entry = Crossing = Node = BurnStart = double.NaN;
            HasTrack = HasBurn = Descending = false;
            Orbit orbit = Ship.orbit;
            CelestialBody body = Ship.mainBody;
            double radius = body.Radius + Ship.altitude;
            Gravity = body.gravParameter / (radius * radius);
            SampleEngines();

            double downward = -Ship.verticalSpeed;
            Descending = downward >= 0 && !Ship.LandedOrSplashed &&
                         FlightGuidance.Descent(Ship.radarAltitude, downward, Gravity,
                             Engine.Force / Engine.Mass, out Descent);
            if (Ship.LandedOrSplashed || Ship.situation == Vessel.Situations.PRELAUNCH) return;
            if (orbit.eccentricity < 1 && orbit.timeToAp > 0) Ap = UT + orbit.timeToAp;
            if (orbit.timeToPe > 0) Pe = UT + orbit.timeToPe;

            if (orbit.nextPatch != null && orbit.nextPatch.activePatch && orbit.EndUT > UT &&
                (orbit.patchEndTransition == Orbit.PatchTransitionType.ENCOUNTER ||
                 orbit.patchEndTransition == Orbit.PatchTransitionType.ESCAPE))
            {
                Crossing = orbit.EndUT;
                Destination = orbit.nextPatch.referenceBody == null ? "SOI" : orbit.nextPatch.referenceBody.bodyName;
            }
            if (body.atmosphere && orbit.PeA < body.atmosphereDepth && Ship.altitude > body.atmosphereDepth && Pe > UT)
            {
                Entry = FlightGuidance.Entry(UT, Pe, body.Radius + body.atmosphereDepth,
                    t => orbit.getRelativePositionAtUT(t).magnitude);
                if (Entry > Crossing) Entry = double.NaN;
            }

            PatchedConicSolver solver = Ship.patchedConicSolver;
            if (solver == null || solver.maneuverNodes == null || solver.maneuverNodes.Count == 0) return;
            ManeuverNode node = solver.maneuverNodes[0];
            if (node == null || node.UT <= UT || node.UT > Crossing) return;
            Node = node.UT;
            // GetBurnVector returns world axes. The numerical integrator uses orbital axes.
            Vector3d world = node.GetBurnVector(orbit);
            DriveVector impulse = new DriveVector(world.x, world.z, world.y);
            DeltaV = impulse.Magnitude;
            HasBurn = FlightGuidance.Node(Engine, DeltaV, out Estimate);
            if (!HasBurn) return;
            BurnStart = Node - Estimate.Lead;
            if (!plot || BurnStart < UT || BurnStart + Estimate.Duration > Crossing) return;
            double soi = body.sphereOfInfluence > 0 ? body.sphereOfInfluence : double.PositiveInfinity;
            HasTrack = FlightGuidance.Preview(FarboundRailPilot.Sample(orbit, BurnStart), impulse, Engine,
                body.gravParameter, body.Radius + body.atmosphereDepth, soi, Track);
        }

        private void SampleEngines()
        {
            double mass = 0, thrust = 0, flow = 0;
            float pressure = (float)(Ship.staticPressurekPa / 101.325);
            resources.Clear();
            Heat = 0;
            HotPart = "";
            foreach (Part part in Ship.parts)
            {
                mass += (double)part.mass + part.GetResourceMass();
                double ratio = Math.Max(part.temperature / part.maxTemp, part.skinTemperature / part.skinMaxTemp);
                if (ratio > Heat && part.partInfo != null)
                {
                    Heat = ratio;
                    HotPart = part.partInfo.title;
                }
                foreach (PartModule module in part.Modules)
                {
                    ModuleEngines engine = module as ModuleEngines;
                    if (engine == null || !engine.EngineIgnited || !engine.isEnabled ||
                        engine.flameout || engine.thrustPercentage <= 0 || part.ShieldedFromAirstream) continue;
                    double isp = engine.atmosphereCurve.Evaluate(pressure);
                    double vacuum = engine.atmosphereCurve.Evaluate(0);
                    if (!(isp > 0 && vacuum > 0)) continue;
                    double force = engine.maxThrust * (engine.thrustPercentage * 0.01) * isp / vacuum;
                    double unitMass = 0;
                    foreach (Propellant propellant in engine.propellants)
                        unitMass += Weight(propellant);
                    if (!(unitMass > 0)) continue;
                    double rate = force / (isp * PhysicsGlobals.GravitationalAcceleration);
                    thrust += force;
                    flow += rate;
                    foreach (Propellant propellant in engine.propellants)
                        resources.Demand(propellant.name, rate * Weight(propellant) / unitMass);
                }
            }
            foreach (Part part in Ship.parts)
                foreach (PartResource resource in part.Resources)
                    if (resource.flowState)
                        resources.Supply(resource.resourceName, resource.amount * resource.info.density);

            Sustainable = resources.Seconds(out Limiting);
            Engine = new DriveProfile(mass, Sustainable * flow, thrust, flow);
        }

        private static double Weight(Propellant propellant)
        {
            if (propellant.ignoreForIsp) return 0;
            PartResourceDefinition definition = PartResourceLibrary.Instance.GetDefinition(propellant.name);
            return definition == null ? 0 : (double)propellant.ratio * definition.density;
        }

        internal static string Distance(double metres)
        {
            if (!DriveMath.Finite(metres)) return "—";
            if (Math.Abs(metres) >= 1e12) return (metres / 1e12).ToString("N2") + " Tm";
            if (Math.Abs(metres) >= 1e9) return (metres / 1e9).ToString("N2") + " Gm";
            if (Math.Abs(metres) >= 1e6) return (metres / 1e6).ToString("N2") + " Mm";
            if (Math.Abs(metres) >= 1e3) return (metres / 1000).ToString("N1") + " km";
            return metres.ToString("N0") + " m";
        }

        internal static string TimeLeft(double seconds)
        {
            if (!DriveMath.Finite(seconds)) return "—";
            if (seconds <= 0) return "now";
            if (seconds < 120) return seconds.ToString("N1") + " s";
            if (seconds < 7200) return (seconds / 60).ToString("N1") + " min";
            if (seconds < 216000) return (seconds / 3600).ToString("N1") + " h";
            return (seconds / 21600).ToString("N1") + " Kd";
        }
    }
}
