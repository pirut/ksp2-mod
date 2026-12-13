using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Farbound
{
    // Off unless requested. Observe live catalogs and KSP lifecycle events only.
    // Avoid recording paths, save data, pilot/vessel names and multiplayer traffic.
    [KSPAddon(KSPAddon.Startup.MainMenu, true)]
    public sealed class FarboundSmoke : MonoBehaviour
    {
        private const string Prefix = "[FarboundSmoke] ";
        private bool listening;

        private static bool Requested()
        {
            foreach (string arg in Environment.GetCommandLineArgs())
                if (arg == "-farbound-smoke") return true;
            if (GameDatabase.Instance == null) return false;
            foreach (ConfigNode node in GameDatabase.Instance.GetConfigNodes("FARBOUND_DIAGNOSTICS"))
                if (string.Equals(node.GetValue("enabled"), "true", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static void Note(string text) => Debug.Log(Prefix + text);
        private static void Fault(string stage, Exception e) => Note("fault " + stage + " " + e.GetType().Name);

        private void Start()
        {
            try
            {
                if (!Requested()) return;
                DontDestroyOnLoad(gameObject);
                Note(string.Format(CultureInfo.InvariantCulture, "begin 1 {0}.{1}.{2} {3}",
                    Versioning.version_major, Versioning.version_minor, Versioning.Revision,
                    typeof(FarboundSmoke).Assembly.GetName().Version));
                listening = true;
                GameEvents.onLevelWasLoaded.Add(Scene);
                GameEvents.onFlightReady.Add(FlightReady);
                GameEvents.onGameStateSaved.Add(Saved);
                GameEvents.onGameStatePostLoad.Add(Loaded);
                GameEvents.onVesselSOIChanged.Add(Crossing);
                Catalog(Note);
                Note("catalog end");
            }
            catch (Exception e) { Fault("catalog", e); }
        }

        private void OnDestroy()
        {
            if (!listening) return;
            GameEvents.onLevelWasLoaded.Remove(Scene);
            GameEvents.onFlightReady.Remove(FlightReady);
            GameEvents.onGameStateSaved.Remove(Saved);
            GameEvents.onGameStatePostLoad.Remove(Loaded);
            GameEvents.onVesselSOIChanged.Remove(Crossing);
            listening = false;
        }

        private static void Scene(GameScenes scene) => Note("scene " + scene);
        private static void Saved(Game game) { if (game != null) Note("state saved"); }
        private static void Loaded(ConfigNode data) { if (data != null) Note("state loaded"); }
        private static void Crossing(GameEvents.HostedFromToAction<Vessel, CelestialBody> change)
        {
            if (change.host == null || change.host != FlightGlobals.ActiveVessel ||
                change.from == null || change.to == null) return;
            Note("crossing " + Label(change.from) + " " + Label(change.to));
        }

        private static string Label(CelestialBody body)
        {
            string name = body.bodyName;
            return name != null && (name == "Kerbin" || name == "Sun" || Parents.ContainsKey(name)) ? name : "other";
        }

        private void FlightReady() => StartCoroutine(ObserveFlight());
        private static IEnumerator ObserveFlight()
        {
            // Some flight callbacks precede vessel unpacking. Bound the wait and
            // never manufacture a ready event when there is no loaded vessel.
            float deadline = Time.realtimeSinceStartup + 12;
            do
            {
                yield return null;
                if (!HighLogic.LoadedSceneIsFlight) yield break;
                var vessel = FlightGlobals.ActiveVessel;
                if (FlightGlobals.ready && vessel != null && vessel.loaded && vessel.mainBody != null)
                {
                    Note("flight active " + Label(vessel.mainBody));
                    yield break;
                }
            } while (Time.realtimeSinceStartup < deadline);
            Note("flight waiting");
        }

        private static readonly Dictionary<string, string> Parents = new Dictionary<string, string>
        {
            {"Oriven", "Sun"}, {"Silex", "Oriven"}, {"Nerine", "Oriven"}, {"Spindle", "Nerine"},
            {"Caldris", "Sun"}, {"Orisca", "Caldris"}, {"Pelago", "Caldris"}, {"Ravel", "Pelago"},
            {"Kest", "Pelago"}, {"Ferrune", "Oriven"}, {"Cairndel", "Caldris"}, {"Mysa", "Oriven"},
            {"Tirin", "Mysa"}
        };
        private static readonly Dictionary<string, string> Instruments = new Dictionary<string, string>
        {
            {"fbDaybreak", "fbRadiantFlux"}, {"fbSounding", "fbWaveTrain"}, {"fbKnock", "fbEchoDelay"},
            {"fbLoom", "fbGravityRipple"}, {"fbStrainer", "fbAerosols"}, {"fbFirefly", "fbDustTrail"},
            {"fbPatina", "fbWeathering"}, {"fbHarp", "fbPlasmaNoise"}, {"fbRuler", "fbParallax"}
        };

        internal static void Catalog(Action<string> report)
        {
            // Assembly presence is evidence of loading only, not a successful
            // connection, working visuals, patch execution or API compatibility.
            var modules = new Dictionary<string, Version>(StringComparer.OrdinalIgnoreCase);
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var name = assembly.GetName();
                modules[name.Name] = name.Version;
            }
            foreach (string name in new[] { "ModuleManager", "Kopernicus", "Kerbalism", "EVEManager", "LmpClient" })
            {
                Version version;
                report("mod " + name + " " + (modules.TryGetValue(name, out version) ? version.ToString() : "absent"));
            }

            var parts = PartLoader.LoadedPartsList;
            var bodies = FlightGlobals.Bodies;
            if (parts == null || parts.Count == 0 || bodies == null || bodies.Count == 0 ||
                PartResourceLibrary.Instance == null || GameDatabase.Instance == null)
                throw new InvalidOperationException("KSP catalog not ready");

            foreach (string name in new[] { "FarboundKits", "FarboundManifest", "FarboundPellets", "FarboundHydrogen",
                "FarboundMethane", "FarboundHelium", "FarboundMetal", "FarboundCartridge", "FarboundPulseCell" })
            {
                PartResourceDefinition def = PartResourceLibrary.Instance.GetDefinition(name);
                report("resource " + name + (def == null ? " missing" : def.density > 0 ? " ok" : " density"));
            }

            foreach (string name in new[] { "farboundSparWing", "farboundSparControl", "farboundSparTail",
                "FBCadence", "FBPulseVault", "FarboundHearth", "FarboundCourier",
                "FBKite", "FBTern", "FBVault3", "FBVault16", "FBRook", "FBHydrogen16", "FBHydrogen72",
                "FBSieve", "FBBloom", "FBQuartz", "FBPrism", "FBCoda", "FBLeaf", "FBGrove",
                "FBDuplex", "FBClimb", "FBIngot", "FBWisp", "FBQuarters", "FBServiceDrum", "FBGenerator",
                "FBHarvester", "FBAssembly", "FBSpine", "FBPier", "FBMooring", "FBArc" })
                CheckPart(report, parts, name);

            if (modules.ContainsKey("Kerbalism") && !parts.Exists(p => p != null && p.name != null && Instruments.ContainsKey(p.name)))
                report("instruments omitted");
            else
            {
                report("instruments detected");
                var defs = GameDatabase.Instance.GetConfigNodes("EXPERIMENT_DEFINITION");
                foreach (var item in Instruments)
                {
                    CheckPart(report, parts, item.Key);
                    int count = 0;
                    foreach (var def in defs) if (def.GetValue("id") == item.Value) count++;
                    report("experiment " + item.Value + (count == 1 ? " ok" : count == 0 ? " missing" : " duplicate"));
                }
            }

            CheckBody(report, bodies, "Sun", null);
            CheckBody(report, bodies, "Kerbin", "Sun");
            bool systems = bodies.Exists(b => b != null && b.bodyName != null && Parents.ContainsKey(b.bodyName)) ||
                           parts.Exists(p => p != null && p.name == "farboundLongwave");
            report("systems " + (systems ? "detected" : "absent"));
            if (!systems) return;
            CheckPart(report, parts, "farboundLongwave");
            foreach (var item in Parents) CheckBody(report, bodies, item.Key, item.Value);
        }

        private static void CheckPart(Action<string> report, List<AvailablePart> parts, string name)
        {
            var hits = parts.FindAll(p => p != null && p.name == name);
            string result = hits.Count == 0 ? "missing" : hits.Count > 1 ? "duplicate" : CheckPrefab(name, hits[0].partPrefab);
            report("part " + name + " " + result);
        }

        private static string CheckPrefab(string name, Part p)
        {
            if (p == null || p.Modules == null || p.Resources == null) return "prefab";
            string id;
            if (Instruments.TryGetValue(name, out id))
            {
                foreach (PartModule m in p.Modules)
                    if (m is ModuleScienceExperiment science && science.experimentID == id) return "ok";
                return "experiment";
            }
            switch (name)
            {
                case "FBCadence": return p.Modules.Contains("FarboundPulseDrive") ? "ok" : "module";
                case "FBPulseVault": return Tank(p, "FarboundPulseCell");
                case "farboundSparControl": case "farboundSparTail":
                    return p.Modules.Contains("FarboundWing") && p.Modules.Contains("FarboundFinish") &&
                           p.Modules.Contains("ModuleControlSurface") ? "ok" : "module";
                case "farboundSparWing":
                    return p.Modules.Contains("FarboundWing") && p.Modules.Contains("FarboundFinish") &&
                           p.Modules.Contains("ModuleLiftingSurface") ? "ok" : "module";
                case "FarboundHearth": return Tank(p, "FarboundKits");
                case "FarboundCourier": return Tank(p, "FarboundManifest", "FarboundKits");
                case "FBArc": return p.Modules.Contains("FarboundCentrifuge") ? "ok" : "module";
                case "FBQuarters": return p.CrewCapacity >= 4 ? "ok" : "seats";
                case "FBServiceDrum": return p.Modules.Contains("FarboundBay") ? "ok" : "module";
                case "FBGenerator": return Tank(p, "ElectricCharge");
                case "FBHarvester": return p.Modules.Contains("ModuleResourceHarvester") ? "ok" : "module";
                case "FBMooring": return p.Modules.Contains("ModuleDockingNode") ? "ok" : "module";
                case "FBAssembly": case "FBSpine": case "FBPier": return p.mass > 0 ? "ok" : "mass";
                case "FBVault3": case "FBVault16": return Tank(p, "FarboundPellets");
                case "FBHydrogen16": case "FBHydrogen72": return Tank(p, "FarboundHydrogen");
                case "FBDuplex": return Tank(p, "FarboundMethane", "Oxidizer");
                case "FBIngot": return Tank(p, "FarboundMetal");
                case "FBKite": case "FBTern": return Engine(p, null, "FarboundPellets") ? "ok" : "propellant";
                case "FBWisp": return Engine(p, null, "FarboundMetal") ? "ok" : "propellant";
                case "FBClimb": return Engine(p, null, "FarboundMethane", "Oxidizer") ? "ok" : "propellant";
                case "FBRook":
                    return p.Modules.Contains("MultiModeEngine") && Engine(p, "Thermal", "FarboundHydrogen") &&
                           Engine(p, "Boost", "FarboundHydrogen", "Oxidizer") ? "ok" : "mode";
                case "farboundLongwave":
                    foreach (PartModule m in p.Modules)
                        if (m is ModuleDataTransmitter tx && tx.antennaPower >= 1.4e16 &&
                            string.Equals(tx.antennaType.ToString(), "RELAY", StringComparison.OrdinalIgnoreCase)) return "ok";
                    return "antenna";
                default: return p.Modules.Contains("FarboundPlant") ? "ok" : "plant";
            }
        }

        private static bool Engine(Part part, string mode, params string[] propellants)
        {
            foreach (PartModule m in part.Modules)
            {
                var engine = m as ModuleEngines;
                if (engine == null || (mode != null && engine.engineID != mode) ||
                    engine.propellants == null || engine.propellants.Count != propellants.Length) continue;
                bool matched = true;
                foreach (string name in propellants)
                    if (!engine.propellants.Exists(fuel => fuel.name == name && fuel.ratio > 0)) matched = false;
                if (matched) return true;
            }
            return false;
        }

        private static string Tank(Part p, params string[] names)
        {
            foreach (string name in names)
                if (!p.Resources.Contains(name) || !(p.Resources[name].maxAmount > 0)) return "storage";
            return "ok";
        }

        private static void CheckBody(Action<string> report, List<CelestialBody> bodies, string name, string parent)
        {
            var hits = bodies.FindAll(b => b != null && b.bodyName == name);
            string result = hits.Count == 0 ? "missing" : hits.Count > 1 ? "duplicate" : Inspect(hits[0], name, parent);
            report("body " + name + " " + result);
        }

        private static string Inspect(CelestialBody b, string name, string parent)
        {
            if (!(b.Radius > 0 && b.gravParameter > 0)) return "gravity";
            if (parent != null && (b.referenceBody == null || b.referenceBody.bodyName != parent ||
                b.orbit == null || !(b.orbit.semiMajorAxis > 0) || !(b.sphereOfInfluence > b.Radius))) return "orbit";
            if (name == "Kerbin") return b.isHomeWorld ? "ok" : "home";
            if (name == "Sun") return b.isStar ? "ok" : "star";
            if (name == "Oriven" || name == "Caldris")
            {
                double axis = name == "Oriven" ? 18.4e12 : 42.6e12;
                return b.isStar && Math.Abs(b.orbit.semiMajorAxis / axis - 1) < .0001 ? "ok" : "star";
            }
            if (b.isStar || b.isHomeWorld) return "identity";
            if (b.atmosphere != (name == "Nerine" || name == "Orisca" || name == "Pelago")) return "atmosphere";
            if (name == "Pelago") return "ok";
            if (b.ocean != (name == "Nerine") || (name == "Nerine" && !b.atmosphereContainsOxygen)) return "ocean";
            if (b.pqsController == null) return "terrain";
            if (b.BiomeMap == null || b.BiomeMap.Attributes == null || b.BiomeMap.Attributes.Length < 6) return "biomes";
            return "ok";
        }
    }
}
