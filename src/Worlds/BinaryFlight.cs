using System;
using System.Collections.Generic;
using UnityEngine;

namespace Farbound
{
    // A local, opt-in experiment. KSP owns all orbits, time warp and SOI changes.
    // No scenario state or remembered consent. Destroyed when leaving flight.
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public sealed class BinaryFlight : MonoBehaviour
    {
        internal static BinaryFlight Current { get; private set; }
        internal bool Active { get; private set; }
        internal double Applied { get; private set; }
        internal string Status { get; private set; }
        private Vessel ship;
        private Guid vesselId;
        private Part root;
        private int count;
        private BinaryPair pair;
        private CelestialBody a, b;
        private readonly HashSet<Rigidbody> targets = new HashSet<Rigidbody>();

        private void Awake() { Current = this; }
        private void OnDestroy()
        {
            Active = false;
            targets.Clear();
            if (Current == this) Current = null;
        }

        private static PairVector Read(Vector3d v) => new PairVector(v.x, v.y, v.z);

        private static string Locate(Vessel vessel, out CelestialBody first, out CelestialBody second,
            out BinaryPair model)
        {
            first = second = null;
            model = null;
            if (!HighLogic.LoadedSceneIsFlight || !FlightGlobals.ready || vessel == null ||
                vessel.mainBody == null || vessel.orbit == null || vessel.orbit.referenceBody != vessel.mainBody)
                return "Wait for the flight scene and orbit to settle.";
            foreach (CelestialBody body in FlightGlobals.Bodies)
            {
                if (body.bodyName == "Mysa") first = body;
                if (body.bodyName == "Tirin") second = body;
            }
            if (first == null || second == null || first.referenceBody == null ||
                first.referenceBody.bodyName != "Oriven" || second.referenceBody != first || second.orbit == null)
                return "The Farbound pair requires both worlds orbiting in the Oriven system.";
            if (vessel.mainBody != first && vessel.mainBody != second)
                return "Enter the sphere of influence of Mysa or Tirin.";
            Orbit track = second.orbit;
            model = BinaryPair.FromOrbit(first.gravParameter, second.gravParameter,
                first.Radius, second.Radius, track.semiMajorAxis, track.eccentricity,
                second.sphereOfInfluence, track.period);
            if (model == null) return "This installation changes the pair's mass, radius or orbit.";
            // Measure the angular motion independently of Orbit.period. A plugin
            // overriding only one of these makes the projected frame unreliable.
            double ut = Planetarium.GetUniversalTime();
            PairVector r0 = Read(track.getRelativePositionAtUT(ut));
            PairVector r1 = Read(track.getRelativePositionAtUT(ut + 10));
            double expected = 2 * BinaryPair.Distance * Math.Sin(model.Rate * 5);
            if (!(Math.Abs((r1 - r0).Length / expected - 1) < .002))
                return "The actual angular motion disagrees with the loaded period.";
            return null;
        }

        internal string Capture(out BinaryPair model, out PairState state)
        {
            model = null;
            state = default;
            try
            {
                var vessel = FlightGlobals.ActiveVessel;
                string issue = Locate(vessel, out _, out CelestialBody companion, out model);
                if (issue != null) return issue;
                double ut = Planetarium.GetUniversalTime();
                Orbit track = companion.orbit, path = vessel.orbit;
                if (!model.Project(vessel.mainBody == companion, Read(track.getRelativePositionAtUT(ut)),
                    Read(track.getOrbitalVelocityAtUT(ut)), Read(path.getRelativePositionAtUT(ut)),
                    Read(path.getOrbitalVelocityAtUT(ut)), out state))
                    return "Sample above 6 km, near the pair and below 10 km/s.";
                return null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Farbound] Binary snapshot unavailable. " + e.Message);
                return "Unable to sample this orbit.";
            }
        }

        private static string Incompatible()
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                string name = assembly.GetName().Name;
                if (BinarySafety.Conflicts(name)) return "Local gravity disabled with " + name + ".";
            }
            return null;
        }

        internal void EnableHere()
        {
            if (Active) return;
            try
            {
                ship = FlightGlobals.ActiveVessel;
                string issue = Incompatible() ?? Locate(ship, out a, out b, out pair);
                if (issue != null) { Stop(issue); return; }
                vesselId = ship.id;
                root = ship.rootPart;
                count = ship.parts.Count;
                issue = Check(out _);
                if (issue != null) { Stop(issue); return; }
                Active = true;
                Status = null;
                ScreenMessages.PostScreenMessage("Farbound | Local binary gravity ON at 1x", 5f,
                    ScreenMessageStyle.UPPER_CENTER);
            }
            catch (Exception e) { Fail(e); }
        }

        internal void Stop(string reason)
        {
            bool wasActive = Active;
            Active = false;
            Applied = 0;
            targets.Clear();
            root = null;
            ship = null;
            a = b = null;
            pair = null;
            Status = reason;
            if (wasActive)
                ScreenMessages.PostScreenMessage("Farbound | Local gravity off. " + reason, 6f,
                    ScreenMessageStyle.UPPER_CENTER);
        }

        private void Fail(Exception e)
        {
            Stop("Unable to verify local physics.");
            Debug.LogWarning("[Farbound] Local binary gravity disabled. " + e);
        }

        private string Check(out PairVector extra)
        {
            extra = default;
            targets.Clear();
            if (!HighLogic.LoadedSceneIsFlight || !FlightGlobals.ready || FlightDriver.Pause ||
                FlightPanel.Planning || TimeWarp.CurrentRateIndex != 0 || TimeWarp.CurrentRate != 1f)
                return "Resume normal 1x flight.";
            if (ship == null || ship != FlightGlobals.ActiveVessel || !ship.loaded || ship.packed ||
                ship.isEVA || !ship.IsControllable || ship.id != vesselId || ship.rootPart == null ||
                ship.rootPart != root || ship.parts.Count != count)
                return "Take control of one unpacked, unchanged craft.";
            if (ship.situation != Vessel.Situations.ORBITING && ship.situation != Vessel.Situations.ESCAPING &&
                ship.situation != Vessel.Situations.SUB_ORBITAL)
                return "Use an orbital, suborbital or escape trajectory.";
            var pilot = FarboundRailPilot.Instance;
            if (pilot != null && (pilot.Armed || pilot.Running))
                return "Disarm the rail pilot before using local gravity.";
            if (a == null || b == null || ship.orbit == null || ship.orbit.referenceBody != ship.mainBody ||
                (ship.mainBody != a && ship.mainBody != b) || b.referenceBody != a || b.orbit == null ||
                !(Math.Abs(b.orbit.period / pair.Period - 1) < .0001))
                return "The reference orbit has changed.";
            if (!(ship.obt_velocity.magnitude < 10000)) return "Slow below 10 km/s.";
            foreach (Vessel other in FlightGlobals.VesselsLoaded)
                if (other != null && other != ship && !other.packed)
                    return "Separate from nearby craft before using local gravity.";
            if (!pair.Correction(ship.mainBody == b, Read(b.position - a.position),
                    Read(ship.CoMD - ship.mainBody.position), out extra))
                return "Outside the verified envelope. Stay above 6 km and near the pair.";
            // A physicsless part can share its ancestor's rigidbody. Deduplicate
            // before applying anything, including any moving robotic elements.
            foreach (Part part in ship.parts)
            {
                if (part == null || part.packed || part.vessel != ship)
                    return "The vessel is changing.";
                Rigidbody body = part.Rigidbody;
                if (body == null && part.PhysicsSignificance != 1)
                    return "Part physics unavailable.";
                if (body != null) targets.Add(body);
                if (part.servoRb != null) targets.Add(part.servoRb);
            }
            if (targets.Count == 0) return "No active physics bodies.";
            foreach (Rigidbody body in targets)
                if (body == null || body.isKinematic || !body.gameObject.activeInHierarchy)
                    return "Part physics suspended.";
            return null;
        }

        private void FixedUpdate()
        {
            if (!Active) return;
            try
            {
                string issue = Check(out PairVector extra);
                if (issue != null) { Stop(issue); return; }
                var acceleration = new Vector3((float)extra.X, (float)extra.Y, (float)extra.Z);
                foreach (Rigidbody body in targets) body.AddForce(acceleration, ForceMode.Acceleration);
                Applied = extra.Length;
            }
            catch (Exception e) { Fail(e); }
        }

        // FixedUpdate may be suspended during pause or a warp transition.
        private void Update()
        {
            if (!Active) return;
            if (FlightDriver.Pause || FlightPanel.Planning || TimeWarp.CurrentRateIndex != 0 ||
                TimeWarp.CurrentRate != 1f || ship == null || ship != FlightGlobals.ActiveVessel ||
                !ship.loaded || ship.packed)
                Stop("Flight state changed.");
        }
    }
}
