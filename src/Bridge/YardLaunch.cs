using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Farbound
{
    // Produce KSP's normal PART snapshots from an independent editor construct. Never
    // replace ShipConstruction.ShipConfig or operate on the active vessel's parts.
    internal static class YardLaunch
    {
        internal static bool Build(Blueprint design, Vessel host, int heading, Settlement pad)
        {
            if (host == null || host != FlightGlobals.ActiveVessel || !host.loaded || host.packed ||
                host.isEVA || !host.IsControllable || host.mainBody == null || LunaRelay.GuestMode || !LunaRelay.CanControl(host) || TimeWarp.CurrentRateIndex != 0)
                throw new InvalidOperationException("Return to a stationary yard at normal time.");
            if (!host.Landed && !SettlementScenario.StableOrbit(host))
                throw new InvalidOperationException("Land or stabilize the construction orbit.");

            var ship = new ShipConstruct();
            GameObject shell = null;
            try
            {
                var data = design.Ship.CreateCopy();
                if (!ship.LoadShip(data)) throw new InvalidOperationException("A part is missing. Refile this design.");
                Blueprint.Validate(ship);
                if (ship.Count != data.GetNodes("PART").Length)
                    throw new InvalidOperationException("Part count changed. Refile this design.");
                if (YardMath.Price(ship.GetTotalMass()) > design.Price ||
                    Math.Abs(ship.GetTotalMass() - design.Mass) > Math.Max(0.005, design.Mass * 0.001))
                    throw new InvalidOperationException("The craft mass changed. Refile the current design.");
                var size = ShipConstruction.CalculateCraftSize(ship);
                double clearance = YardMath.Clearance(size.magnitude);
                double now = Planetarium.GetUniversalTime();
                var body = host.mainBody;
                var orbit = new Orbit();
                double lat = 0, lon = 0, alt = 0;
                Vector3d point;
                if (host.Landed)
                {
                    if (body.pqsController == null || host.srfSpeed > 0.5)
                        throw new InvalidOperationException("Stop on a solid surface.");
                    if (pad != null)
                    {
                        if (!pad.Online || pad.Orbital || pad.Plan.Port < 0 || pad.Body != body.bodyName ||
                            !SettlementScenario.Current.InRange(pad, host))
                            throw new InvalidOperationException("The launch control is no longer available.");
                        if (clearance + 80 > SitePlan.Apron)
                            throw new InvalidOperationException("Use a free direction for a ship this large.");
                        YardMath.Offset(pad.Latitude, pad.Longitude, pad.Plan.Heading, SitePlan.Apron, body.Radius, out lat, out lon);
                    }
                    else YardMath.Offset(host.latitude, host.longitude, heading, clearance + 45, body.Radius, out lat, out lon);
                    alt = Terrain(body, lat, lon, size);
                    point = body.GetWorldSurfacePosition(lat, lon, alt);
                    orbit.UpdateFromStateVectors(Swizzle(point - body.position), Swizzle(body.getRFrmVel(point)), body, now);
                }
                else
                {
                    double lead = YardMath.LeadTime(clearance + 90, host.orbit.getOrbitalVelocityAtUT(now).magnitude, host.orbit.period);
                    Vector3d r = host.orbit.getRelativePositionAtUT(now + lead);
                    Vector3d u = host.orbit.getOrbitalVelocityAtUT(now + lead);
                    orbit.UpdateFromStateVectors(r, u, body, now);
                    point = body.position + Swizzle(r);
                    if (!YardMath.Finite(orbit.PeA) || orbit.PeA < Math.Max(1000, body.atmosphereDepth) || orbit.eccentricity >= 1)
                        throw new InvalidOperationException("Increase periapsis before releasing a ship.");
                }
                CheckClear(point, body, clearance);
                shell = new GameObject("Farbound • yard staging");
                shell.SetActive(false);
                var carrier = shell.AddComponent<Vessel>();
                carrier.loaded = false;
                carrier.parts = new List<Part>(ship.parts);
                var pieces = Parts(ship, carrier);
                var node = ProtoVessel.CreateVesselNode(design.Title, VesselType.Ship, orbit, 0, pieces, new ConfigNode[0]);
                if (host.Landed) Land(node, ship, body, lat, lon, alt, size);
                else node.SetValue("sit", "ORBITING", true);
                var spawned = HighLogic.CurrentGame.AddVessel(node);
                if (spawned == null) return false;
                HighLogic.CurrentGame.launchID++;
                return true;
            }
            finally
            {
                foreach (var part in ship.parts)
                    if (part != null)
                    {
                        part.vessel = null;
                        Object.Destroy(part.gameObject);
                    }
                if (shell != null) Object.Destroy(shell);
            }
        }

        private static Vector3d Swizzle(Vector3d r) { return new Vector3d(r.x, r.z, r.y); }

        private static double Terrain(CelestialBody body, double lat, double lon, Vector3 size)
        {
            double alt = body.TerrainAltitude(lat, lon, true);
            double span = Math.Max(3, Math.Max(size.x, size.z) * 0.6);
            if (!YardMath.Finite(alt) || (body.ocean && alt < 0.5))
                throw new InvalidOperationException("The release site is underwater. Try another direction.");
            for (int angle = 0; angle < 360; angle += 45)
            {
                YardMath.Offset(lat, lon, angle, span, body.Radius, out double a, out double b);
                double sample = body.TerrainAltitude(a, b, true);
                if (!YardMath.Finite(sample) || (body.ocean && sample <= 0) || Math.Abs(sample - alt) > Math.Min(0.6, 0.08 * span))
                    throw new InvalidOperationException("Sloping or uneven ground. Try another direction.");
            }
            return alt;
        }

        private static void CheckClear(Vector3d point, CelestialBody body, double clearance)
        {
            if (!YardMath.Finite(point.sqrMagnitude)) throw new InvalidOperationException("No finite release point.");
            foreach (Vessel other in FlightGlobals.Vessels)
            {
                if (other == null || other.mainBody != body) continue;
                if ((other.GetWorldPos3D() - point).magnitude < clearance)
                    throw new InvalidOperationException("Release area occupied by " + other.vesselName + ".");
                if (!other.loaded) continue;
                foreach (var part in other.parts)
                    if (part != null && ((Vector3d)part.transform.position - point).magnitude < clearance)
                        throw new InvalidOperationException("Parts of " + other.vesselName + " obstruct the release area.");
            }
        }

        private static ConfigNode[] Parts(ShipConstruct ship, Vessel carrier)
        {
            var game = HighLogic.CurrentGame;
            var temporary = new ProtoVessel(new ConfigNode("VESSEL"), null);
            temporary.vesselRef = carrier;
            uint mission = BitConverter.ToUInt32(Guid.NewGuid().ToByteArray(), 0);
            var ids = new HashSet<uint>();
            foreach (Part p in ship.parts)
            {
                if (p.protoModuleCrew.Count != 0) throw new InvalidOperationException("Remove crew from the blueprint.");
                p.vessel = carrier;
                for (int attempt = 0; ; attempt++)
                {
                    if (attempt >= 16) throw new InvalidOperationException("Could not allocate an independent part ID.");
                    p.flightID = ShipConstruction.GetUniqueFlightID(game.flightState);
                    if (p.flightID != 0 && ids.Add(p.flightID)) break;
                }
                p.persistentId = FlightGlobals.GetUniquepersistentId();
                p.missionID = mission;
                p.launchID = game.launchID;
                if (string.IsNullOrEmpty(p.flagURL)) p.flagURL = game.flagURL;
                p.temperature = p.skinTemperature = 273.15;
            }
            foreach (Part part in ship.parts)
            {
                var snapshot = new ProtoPartSnapshot(part, temporary, true);
                part.protoPartSnapshot = snapshot;
                temporary.protoPartSnapshots.Add(snapshot);
            }
            var nodes = new ConfigNode[ship.Count];
            for (int i = 0; i < ship.Count; ++i)
            {
                var snapshot = temporary.protoPartSnapshots[i];
                snapshot.storePartRefs();
                nodes[i] = new ConfigNode("PART");
                snapshot.Save(nodes[i]);
            }
            return nodes;
        }

        private static void Land(ConfigNode n, ShipConstruct ship, CelestialBody body, double lat, double lon,
            double alt, Vector3 size)
        {
            // The stored attitude is body-relative. Map the editor's vertical axis onto
            // local up and preserve the root part's attitude (horizontal SPH or vertical VAB).
            Vector3 up = (Vector3)body.GetRelSurfaceNVector(lat, lon);
            Vector3 east = Vector3.Cross(Vector3.up, up);
            if (east.sqrMagnitude < 1e-8f) east = Vector3.right;
            var frame = Quaternion.LookRotation(Vector3.Cross(up, east).normalized, up);
            Quaternion orientation = frame * ship.parts[0].transform.rotation;
            double lowest = double.PositiveInfinity;
            foreach (var p in ship.parts)
                foreach (var c in p.GetComponentsInChildren<Collider>(true))
                    if (c != null && c.enabled && !c.isTrigger && c.bounds.size.sqrMagnitude > 0)
                        lowest = Math.Min(lowest, c.bounds.min.y);
            double height = double.IsInfinity(lowest) ? size.y * 0.5 : ship.parts[0].transform.position.y - lowest;
            n.SetValue("sit", "LANDED", true);
            n.SetValue("landed", "True", true);
            n.SetValue("splashed", "False", true);
            n.SetValue("lat", lat.ToString("R", CultureInfo.InvariantCulture), true);
            n.SetValue("lon", lon.ToString("R", CultureInfo.InvariantCulture), true);
            n.SetValue("alt", alt.ToString("R", CultureInfo.InvariantCulture), true);
            n.SetValue("hgt", (height + 0.25).ToString("R", CultureInfo.InvariantCulture), true);
            n.SetValue("rot", KSPUtil.WriteQuaternion(orientation), true);
            n.SetValue("nrm", KSPUtil.WriteVector(Quaternion.Inverse(orientation) * up), true);
        }
    }
}
