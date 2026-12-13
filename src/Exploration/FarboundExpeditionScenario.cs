using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Farbound
{
    [KSPScenario(ScenarioCreationOptions.AddToAllGames, GameScenes.SPACECENTER,
        GameScenes.TRACKSTATION, GameScenes.FLIGHT, GameScenes.EDITOR)]
    public sealed partial class FarboundExpeditionScenario : ScenarioModule
    {
        internal static FarboundExpeditionScenario Current { get; private set; }
        internal Expedition Log { get; private set; } = new Expedition();
        internal bool Notifications = true;
        internal bool FieldHints;
        private string lastHint;
        internal uint CarrierId;
        internal string Message = "";
        private float nextObservation;
        private readonly Dictionary<string, SitePosition?> sitePins = new Dictionary<string, SitePosition?>();

        internal static bool ResearchMode
        {
            get
            {
                var game = HighLogic.CurrentGame;
                return game != null && (game.Mode == Game.Modes.SCIENCE_SANDBOX || game.Mode == Game.Modes.CAREER);
            }
        }

        public override void OnAwake()
        {
            base.OnAwake();
            Current = this;
            GameEvents.OnScienceRecieved.Add(OnScience);
            GameEvents.onVesselRecovered.Add(OnRecovered);
            GameEvents.onDockingComplete.Add(OnDock);
            GameEvents.onHideUI.Add(HidePin);
            GameEvents.onShowUI.Add(ShowPin);
        }

        private void OnDestroy()
        {
            GameEvents.OnScienceRecieved.Remove(OnScience);
            GameEvents.onVesselRecovered.Remove(OnRecovered);
            GameEvents.onDockingComplete.Remove(OnDock);
            GameEvents.onHideUI.Remove(HidePin);
            GameEvents.onShowUI.Remove(ShowPin);
            if (Current == this) Current = null;
        }

        private void OnScience(float amount, ScienceSubject subject, ProtoVessel vessel, bool recovered)
        {
            if (Current != this || subject == null || !ResearchMode) return;
            if (HighLogic.LoadedSceneIsFlight && !LunaRelay.CanControl(FlightGlobals.ActiveVessel)) return;
            Log.StockScienceReceived(amount, subject.id);
        }

        private void OnRecovered(ProtoVessel vessel, bool quick)
        {
            // Also handle recovery from the tracking station without requiring
            // the player to switch to the landed carrier first.
            if (Current != this || vessel == null || vessel.protoPartSnapshots == null ||
                (!vessel.landed && !vessel.splashed) || vessel.orbitSnapShot == null ||
                vessel.orbitSnapShot.ReferenceBodyIndex != FlightGlobals.GetHomeBodyIndex()) return;
            Log.Deliver(new FlightReading { Region = Region.Home, Surface = true },
                vessel.protoPartSnapshots.Where(p => p != null).Select(p => p.flightID).ToArray());
        }

        public override void OnLoad(ConfigNode node)
        {
            base.OnLoad(node);
            Current = this;
            Log = Expedition.Restore(node.GetValues("entry"));
            Notifications = node.GetValue("notify") != "off";
            FieldHints = node.GetValue("hints") == "on";
            lastHint = null;
            lastReading = null;
            sitePins.Clear();
            CarrierId = 0;
            nextObservation = 0;
            Message = "";
        }

        public override void OnSave(ConfigNode node)
        {
            base.OnSave(node);
            node.AddValue("notify", Notifications ? "on" : "off");
            node.AddValue("hints", FieldHints ? "on" : "off");
            foreach (string row in Log.Save()) node.AddValue("entry", row);
        }

        internal static CelestialBody StarOf(CelestialBody body)
        {
            // Kopernicus stars can orbit the stock sun. Stop at the nearest
            // stellar ancestor. Also handle a primary that references itself.
            for (int depth = 0; body != null && depth < 32; depth++)
            {
                if (body.isStar || body.referenceBody == null || body.referenceBody == body) return body;
                body = body.referenceBody;
            }
            return null;
        }

        internal static Region RegionFor(CelestialBody body, CelestialBody home)
        {
            if (body == home) return Region.Home;
            if (body.referenceBody == home) return Region.Satellite;
            var star = StarOf(body);
            if (star == StarOf(home)) return body == star ? Region.LocalStar : Region.LocalWorld;
            return body == star ? Region.DistantStar : Region.DistantWorld;
        }

        internal static Vessel VesselInFlight()
        {
            if (!HighLogic.LoadedSceneIsFlight || !FlightGlobals.ready || FlightGlobals.GetHomeBody() == null) return null;
            Vessel v = FlightGlobals.ActiveVessel;
            if (v == null || !v.loaded || v.isEVA || !v.isCommandable || v.mainBody == null ||
                v.state == Vessel.State.DEAD) return null;
            return v;
        }

        internal static FlightReading Read(Vessel v, bool science = false)
        {
            var body = v.mainBody;
            double air = body.atmosphere ? body.atmosphereDepth : 0;
            var f = new FlightReading
            {
                Body = body.bodyName,
                Region = RegionFor(body, FlightGlobals.GetHomeBody()),
                Surface = v.LandedOrSplashed || v.situation == Vessel.Situations.PRELAUNCH,
                Splash = v.situation == Vessel.Situations.SPLASHED,
                Altitude = v.altitude,
                Periapsis = v.orbit == null ? 0 : v.orbit.PeA,
                VerticalSpeed = v.verticalSpeed,
                Latitude = v.latitude,
                Longitude = v.longitude,
                Radius = body.Radius,
                Atmosphere = air,
                Crew = v.GetCrewCount(),
                BoundOrbit = v.situation == Vessel.Situations.ORBITING && v.orbit != null &&
                    v.orbit.eccentricity < 1 && v.orbit.PeA > air,
                Linked = !HighLogic.CurrentGame.Parameters.Difficulty.EnableCommNet ||
                    (v.Connection != null && v.Connection.IsConnectedHome)
            };
            if (science && body.BiomeMap != null && !f.Star && (f.Surface || f.Altitude < air))
                f.Biome = ScienceUtil.GetExperimentBiome(body, v.latitude, v.longitude) ?? "";
            return f;
        }

        private static bool IsGiant(CelestialBody b)
        {
            return b != null && b.atmosphere && !b.hasSolidSurface && !b.isStar && StarOf(b) != b;
        }

        private void ObserveChallenges(Vessel v, FlightReading f)
        {
            f.GroundSpeed = v.srfSpeed;
            f.Height = v.heightFromTerrain;
            if (f.Home && !f.Surface && f.Altitude < f.Atmosphere && f.GroundSpeed >= 60 && !Log.Has("wings"))
                f.Winged = v.FindPartModulesImplementing<ModuleLiftingSurface>().Any(m => m.IsLifting);
            if (!f.Home && f.Surface && f.GroundSpeed >= 2 && !Log.Has("rover"))
                f.DrivenWheels = v.FindPartModulesImplementing<ModuleWheels.ModuleWheelMotor>().Count;
            if (!f.BoundOrbit || f.Star) return;
            f.Day = Math.Abs(v.mainBody.rotationPeriod);
            f.Giant = IsGiant(v.mainBody);
            f.GiantMoon = IsGiant(v.mainBody.referenceBody);
            f.Period = v.orbit.period;
            f.Inclination = v.orbit.inclination;
            f.Eccentricity = v.orbit.eccentricity;
            f.MissionTime = v.missionTime;
            if (f.Crew >= 2 && !Log.Has("lab")) f.Lab = v.FindPartModulesImplementing<ModuleScienceLab>().Count > 0;
            if (f.Linked && !Log.Has(f.Home ? "relay" : "remote"))
                f.Relay = v.FindPartModulesImplementing<ModuleDataTransmitter>().Any(a => a.antennaType == AntennaType.RELAY);
            if (Log.Has("meet") || v.packed) return;
            foreach (var other in FlightGlobals.VesselsLoaded)
            {
                if (other == null || other == v || other.packed || other.isEVA || !other.isCommandable ||
                    v.mainBody != other.mainBody || other.situation != Vessel.Situations.ORBITING) continue;
                if ((v.GetWorldPos3D() - other.GetWorldPos3D()).sqrMagnitude > 250 * 250 ||
                    (v.obt_velocity - other.obt_velocity).sqrMagnitude >= 1) continue;
                f.Formation = true;
                break;
            }
        }

        private void Update()
        {
            if (Current != this || !HighLogic.LoadedSceneIsFlight || Time.realtimeSinceStartup < nextObservation ||
                Time.timeScale <= 0) return;
            nextObservation = Time.realtimeSinceStartup + 0.4f;
            var vessel = VesselInFlight();
            if (vessel == null || !LunaRelay.CanControl(vessel)) { lastReading = null; return; }
            var reading = Read(vessel, FieldHints);
            int before = Log.Count;
            var pinned = Log.Pinned;
            lastReading = reading;
            ObserveOperations(vessel);
            ObserveChallenges(vessel, reading);
            Log.Observe(reading);
            if (Log.Practice != PracticeStep.Off && Log.Practice != PracticeStep.Complete && reading.Home && reading.Crew > 0)
            {
                var pod = Carriers(vessel).FirstOrDefault(p => p.protoModuleCrew.Count != 0 &&
                    (Log.PracticePod == 0 || Log.PracticePod == p.flightID));
                if (pod != null)
                {
                    var step = Log.Practice;
                    Log.Train(reading, pod.flightID, step == PracticeStep.Armed &&
                        vessel.FindPartModulesImplementing<ModuleParachute>().Count > 0);
                    if (step != Log.Practice && Notifications)
                        ScreenMessages.PostScreenMessage(PracticeMessage(Log.Practice), 5f, ScreenMessageStyle.UPPER_LEFT);
                }
            }
            if (FieldHints && vessel.IsControllable && !vessel.packed)
            {
                string subject = reading.Body + "/" + reading.Band + "/" + reading.SurveyBiome;
                if (lastHint != subject && !Log.Known(reading.Body, reading.Band, 0, reading.SurveyBiome))
                    ScreenMessages.PostScreenMessage("Field lab   /   " + FieldReport.Name(reading.Band) +
                        " available at " + reading.Body, 3f, ScreenMessageStyle.UPPER_LEFT);
                lastHint = subject;
            }
            int archived = 0;
            if (Log.Reports.Any(r => r.Holder != 0) && (reading.Linked || (reading.Home && reading.Surface)))
                archived = Log.Deliver(reading, Carriers(vessel).Select(p => p.flightID).ToArray());
            if (Log.Count > before || archived > 0)
            {
                Message = (pinned != null && Log.Pinned == null ? pinned.Title + " complete" : "Farbound") + "   /   " + (Log.Count - before) + " goals completed, " + archived + " reports archived.";
                if (Notifications) ScreenMessages.PostScreenMessage(Message, 4f, ScreenMessageStyle.UPPER_LEFT);
            }
        }

        internal static string PracticeMessage(PracticeStep step)
        {
            switch (step)
            {
                case PracticeStep.Armed: return "Take a crewed pod with a parachute to the launch pad.";
                case PracticeStep.Ready: return "Pod ready. Check staging and launch straight up.";
                case PracticeStep.Climb: return "Climb 1 km above your starting altitude.";
                case PracticeStep.Return: return "Height reached. Deploy the parachute when safe and land the same pod.";
                case PracticeStep.Complete: return "Flight school complete. Recover your pod or try reaching space.";
                default: return "";
            }
        }

        internal static List<Part> Carriers(Vessel v)
        {
            return v.FindPartModulesImplementing<ModuleCommand>()
                .Where(m => m != null && m.part != null && m.part.flightID != 0)
                .Select(m => m.part).Distinct().ToList();
        }

        internal SitePosition? Pin(FieldSite site)
        {
            if (!site.Geological) return site.Target;
            SitePosition? pin;
            return sitePins.TryGetValue(site.Body, out pin) ? pin : null;
        }

        internal void Calibrate(FieldSite site, CelestialBody body)
        {
            if (body == null || body.bodyName != site.Body || body.BiomeMap == null)
            {
                Message = "Biome map unavailable. Try again when flying near the body.";
                return;
            }
            var pin = site.Locate((lat, lon) => ScienceUtil.GetExperimentBiome(body, lat, lon));
            sitePins[site.Body] = pin;
            Message = pin.HasValue ? "Field coordinates confirmed against the biome map." :
                "No matching pin. A dry landing anywhere in the named biome still counts.";
        }

        internal void Collect(Vessel vessel, Part carrier, bool core, bool investigation = false)
        {
            if (vessel != VesselInFlight() || !CanOperate(vessel) ||
                carrier == null || carrier.vessel != vessel)
            {
                Message = "Take control of the vessel and resume normal time before sampling.";
                return;
            }
            FlightReading f = Read(vessel, true);
            var aboard = Carriers(vessel).Select(p => p.flightID).ToArray();
            Func<double, bool> spend = cost =>
                carrier.RequestResource("ElectricCharge", cost, true) >= cost - 1e-6 &&
                carrier.RequestResource("ElectricCharge", cost) >= cost - 1e-6;
            bool ok = investigation ? Log.Investigate(f, carrier.flightID, aboard, spend) :
                Log.Collect(f, core, carrier.flightID, spend);
            if (!ok)
            {
                Message = "Check available charge, location and the carrier's stored reports.";
                return;
            }
            int archived = Log.Deliver(f, aboard);
            Message = core ? "Core sealed. Return the carrier to the surface of home." :
                archived > 0 ? "Survey archived. Debrief to collect the research." :
                "Survey stored. Restore the home link or land back home to archive it.";
        }

        internal static float Multiplier
        {
            get { return ResearchMode ? Math.Max(0f, HighLogic.CurrentGame.Parameters.Career.ScienceGainMultiplier) : 0f; }
        }

        internal void Debrief()
        {
            if (LunaRelay.GuestMode || !ResearchMode || ResearchAndDevelopment.Instance == null || Multiplier <= 0) return;
            Log.Debrief(amount =>
            {
                float science = amount * Multiplier;
                ResearchAndDevelopment.Instance.AddScience(science, TransactionReasons.ScienceTransmission);
                Message = "Debrief complete. Submitted " + science.ToString("0.##") + " science to R&D.";
            });
        }
    }
}
