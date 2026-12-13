using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Scenario = Farbound.FarboundExpeditionScenario;

namespace Farbound
{
    public static partial class ExplorationPanel
    {
        private static readonly string[] Pages = { "Missions", "Field lab", "Atlas", "Flight school", "Research" };
        private static readonly string[] Missions = { "Main route", "Side missions", "Operations", "Completed" };
        private static readonly string[] SchoolPages = { "Lessons", "Landing", "Docking", "Aircraft" };
        private static readonly string[] LabPages = { "Surveys", "Telescope" };
        private static int page, list, lesson, missionPage, schoolPage, labPage;
        private static string target;
        private static bool autoLesson = true;

        public static string Status()
        {
            var state = Scenario.Current;
            if (state == null) return "Loading expedition log";
            if (state.Log.Practice != PracticeStep.Off && state.Log.Practice != PracticeStep.Complete)
                return "Flight school   /   " + Scenario.PracticeMessage(state.Log.Practice);
            if (state.Log.Pinned != null) return "Pinned   /   " + state.Log.Pinned.Title;
            return state.Log.Count + " goals  /  " + state.Log.Reports.Count(r => r.Holder == 0) + " reports archived";
        }

        public static void Draw()
        {
            var state = Scenario.Current;
            if (state == null)
            {
                GUILayout.Label("Loading the expedition log for this save.");
                return;
            }

            page = GUILayout.Toolbar(page, Pages);
            if (page == 3)
            {
                schoolPage = GUILayout.Toolbar(schoolPage, SchoolPages);
                if (schoolPage == 1) { LandingPanel.Draw(); return; }
            }
            LandingPanel.Suspend();
            if (page == 3 && schoolPage == 2) { FlightWorkshop.Docking(); return; }
            if (page == 3 && schoolPage == 3) { FlightWorkshop.Aircraft(); return; }
            var log = state.Log;
            if (LunaRelay.GuestMode)
                GUILayout.Label("Guest flight. Field progress stays local. Only the room manager can submit shared science.");
            else if (log.PendingScience > 0 && Scenario.ResearchMode)
            {
                if (ResearchAndDevelopment.Instance == null || Scenario.Multiplier <= 0)
                    GUILayout.Label("Research pending. Debrief when R&D and science rewards are enabled.");
                else if (GUILayout.Button("Debrief   /   Submit " + (log.PendingScience * Scenario.Multiplier).ToString("0.##") + " science to R&D"))
                    state.Debrief();
            }

            if (state.Message != "")
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(state.Message);
                if (GUILayout.Button("Clear", GUILayout.Width(58))) state.Message = "";
                GUILayout.EndHorizontal();
            }

            var vessel = Scenario.VesselInFlight();
            if (page == 0) DrawMissions(state);
            else if (page == 1)
            {
                labPage = GUILayout.Toolbar(labPage, LabPages);
                if (labPage == 0) DrawLab(state, vessel);
                else DrawTelescope(state, vessel);
            }
            else if (page == 4) DrawResearch(state, vessel);
            else if (page == 2) DrawAtlas(state, vessel);
            else DrawSchool(log, vessel);
        }

        private static void DrawMissions(Scenario state)
        {
            var log = state.Log;
            if (log.Practice != PracticeStep.Off && log.Practice != PracticeStep.Complete)
            {
                GUILayout.Label(Scenario.PracticeMessage(log.Practice));
                if (GUILayout.Button("View practice flight")) { schoolPage = 0; page = 3; }
            }
            else if (!log.Has("lift") && GUILayout.Button("New pilot?   /   Try the guided first flight")) { schoolPage = 0; page = 3; }
            var home = FlightGlobals.GetHomeBody();
            var bodies = FlightGlobals.Bodies;
            int moons = home == null || bodies == null ? 0 : bodies.Count(b => b != null && b.referenceBody == home);
            bool distant = home != null && bodies != null && bodies.Any(b => b != null && b.isStar && b != Scenario.StarOf(home));
            int choice = GUILayout.Toolbar(list, Missions);
            if (choice != list) { list = choice; missionPage = 0; }
            if (log.Pinned != null)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("Pinned   /   " + log.Pinned.Title);
                if (GUILayout.Button("Unpin", GUILayout.Width(72))) log.PinMission(null);
                GUILayout.EndHorizontal();
            }
            else if (list != 3) GUILayout.Label("Fly in any order. Pin a goal to track it in flight.");
            if (log.Credits > 0 && GUILayout.Button("Research   /   " + log.Credits + " points available")) page = 4;

            var visible = new List<ExpeditionGoal>();
            foreach (var goal in Expedition.Goals)
            {
                if (list == 3)
                {
                    if (log.Has(goal.Id)) visible.Add(goal);
                    continue;
                }
                if (log.Has(goal.Id) || (list == 1) != (goal.Track == Track.Challenge) ||
                    (list == 2) != (goal.Track == Track.Operations)) continue;
                if (!distant && goal.Track == Track.Interstellar ||
                    moons == 0 && goal.Id.StartsWith("moon", StringComparison.Ordinal) ||
                    moons < 2 && goal.Id == "siblings" ||
                    !Scenario.ResearchMode && (goal.Id == "science" || goal.Id == "instruments")) continue;
                visible.Add(goal);
            }
            const int batch = 5;
            int pages = Math.Max(1, (visible.Count + batch - 1) / batch);
            missionPage = Math.Min(missionPage, pages - 1);
            if (pages > 1) missionPage = Select(missionPage, pages,
                "Page " + (missionPage + 1) + " / " + pages + "     " + visible.Count + " missions");
            foreach (var goal in visible.Skip(batch * missionPage).Take(batch))
            {
                bool next = list == 0 && goal == visible[0];
                GUILayout.BeginVertical(GUI.skin.box);
                string reward = Scenario.ResearchMode ? "   +" + (goal.Value * Scenario.Multiplier).ToString("0.##") + " science" : "";
                GUILayout.BeginHorizontal();
                GUILayout.Label((next ? "NEXT   /   " : "") + goal.Title + reward);
                if (list != 3 && GUILayout.Button(goal == log.Pinned ? "Unpin" : "Pin", GUILayout.Width(72)))
                    log.PinMission(goal == log.Pinned ? null : goal.Id);
                GUILayout.EndHorizontal();
                GUILayout.Label(goal.Task);
                string progress = list == 3 ? "" : log.Progress(goal.Id);
                if (progress.Length > 0) GUILayout.Label(progress);
                if (goal.Track == Track.Operations && list != 3)
                {
                    if ((goal.Id == "docked" || goal.Id == "wings") && GUILayout.Button("Practise in flight school"))
                    { page = 3; schoolPage = goal.Id == "docked" ? 2 : 3; }
                    if ((goal.Id == "plates" || goal.Id == "close") && GUILayout.Button("Open the telescope"))
                    { page = 1; labPage = 1; }
                }
                if (next && GUILayout.Button("Open the flight lesson"))
                {
                    schoolPage = 0;
                    lesson = LessonFor(goal.Id);
                    autoLesson = false;
                    page = 3;
                }
                GUILayout.EndVertical();
            }
            if (visible.Count == 0) GUILayout.Label(list == 3 ? "Completed missions will appear here." : "All available missions on this list are complete.");
            if (list == 0 && !distant) GUILayout.Label("Interstellar missions appear when another star is installed.");
            if (!Scenario.ResearchMode) GUILayout.Label("Sandbox records your discoveries without changing the tech tree.");
            state.Notifications = GUILayout.Toggle(state.Notifications, "Show flight notifications");
            state.FieldHints = GUILayout.Toggle(state.FieldHints, "Alert me to new field survey opportunities");
        }

        private static void DrawLab(Scenario state, Vessel v)
        {
            if (v == null)
            {
                var eva = HighLogic.LoadedSceneIsFlight && FlightGlobals.ready ? FlightGlobals.ActiveVessel : null;
                if (eva != null && eva.loaded && eva.isEVA)
                {
                    GUILayout.Label("On EVA, use your suit's experiments. Board a vessel to use its instruments or collect a Farbound core.");
                    if (Scenario.CanOperate(eva) && Scenario.ResearchMode) DrawInstruments(eva);
                }
                else GUILayout.Label("Fly a vessel with a command pod or probe core. Every command module can survey its surroundings and carry samples.");
                return;
            }

            FlightReading f = Scenario.Read(v, true);
            var log = state.Log;
            var parts = Scenario.Carriers(v);
            if (parts.Count == 0)
            {
                GUILayout.Label("This craft needs a pod or probe core to store data.");
                return;
            }
            var ids = parts.Select(p => p.flightID).ToArray();
            var carrier = parts.FirstOrDefault(p => p.flightID == state.CarrierId) ?? parts[0];
            int index = parts.IndexOf(carrier);
            if (parts.Count > 1)
            {
                index = Select(index, parts.Count, "Carrier " + (index + 1) + " of " + parts.Count);
                carrier = parts[index];
            }
            state.CarrierId = carrier.flightID;
            GUILayout.Label("Carrier   /   " + (carrier.partInfo == null ? carrier.name : carrier.partInfo.title) + " #" + carrier.flightID);
            GUILayout.Label(f.Body + (f.SurveyBiome == "" ? "" : "   /   " + f.SurveyBiome) + "   /   " + (f.Linked ? "Home link available" : "No link. Data stays aboard until contact or landing at home."));
            GUILayout.BeginVertical(GUI.skin.box);
            if (!Scenario.CanOperate(v))
                GUILayout.Label("Resume normal time and take control to collect data.");
            else
            {
                CollectionButton(state, v, carrier, f, false);
                if (f.CanSample) CollectionButton(state, v, carrier, f, true);
                else GUILayout.Label("Land on solid ground away from home to collect a core.");
            }
            GUILayout.EndVertical();
            DrawSite(state, v.mainBody, v, f, ids, carrier);
            var cargo = log.Reports.Where(r => r.Holder != 0 && ids.Contains(r.Holder)).ToList();
            GUILayout.Label("ABOARD   /   " + cargo.Count + " unarchived");
            foreach (var r in cargo) GUILayout.Label("#" + r.Holder + "   " + r.Title);
            if (cargo.Any(r => r.Holder != carrier.flightID) && Scenario.CanOperate(v) &&
                GUILayout.Button("Move all sealed reports and cores to #" + carrier.flightID))
            {
                log.Transfer(ids, carrier.flightID);
                state.Message = "Cargo moved. Keep the selected part through reentry.";
            }
            GUILayout.Label("Survey data uploads on contact. Bring cores home in their carrier. When docked, move cargo to the returning pod before staging.");
            if (Scenario.CanOperate(v) && Scenario.ResearchMode) DrawInstruments(v);
        }

        private static void DrawInstruments(Vessel v)
        {
            bool first = true;
            foreach (var experiment in v.FindPartModulesImplementing<ModuleScienceExperiment>())
            {
                if (experiment == null || !experiment.isEnabled || !experiment.moduleIsEnabled ||
                    experiment.Events == null || !experiment.Events.Contains("DeployExperiment")) continue;
                var run = experiment.Events["DeployExperiment"];
                if (!run.active || !run.guiActive) continue;
                if (first)
                {
                    first = false;
                    GUILayout.Label("ONBOARD INSTRUMENTS   /   Opens the normal experiment dialog");
                }
                // Use the event exposed by the part so the instrument retains
                // its own crew, situation, storage and reset requirements.
                if (GUILayout.Button(run.guiName + "   /   #" + experiment.part.flightID)) run.Invoke();
            }
        }

        private static void CollectionButton(Scenario state, Vessel v, Part carrier, FlightReading f, bool core)
        {
            var kind = core ? Study.Core : f.Band;
            var name = core ? "Surface core" : FieldReport.Name(kind);
            var biome = core ? "" : f.SurveyBiome;
            if (state.Log.Known(f.Body, kind, carrier.flightID, biome))
                GUILayout.Label(name + (state.Log.Known(f.Body, kind, 0, biome) ? " archived" : " stored in this carrier"));
            else
            {
                var report = new FieldReport { Region = f.Region, Kind = kind, AwardBonus = state.Log.Bonus(kind, f.Region) };
                string reward = Scenario.ResearchMode ? "   /   " + (report.Value * Scenario.Multiplier).ToString("0.##") + " science" : "";
                if (GUILayout.Button("Collect " + name.ToLowerInvariant() + "   /   " +
                    state.Log.Power(kind) + " EC" + reward))
                    state.Collect(v, carrier, core);
            }
        }

        private static void DrawSite(Scenario state, CelestialBody body, Vessel v, FlightReading f,
            uint[] aboard, Part carrier)
        {
            var site = FieldSite.For(body.bodyName);
            if (site == null) return;
            var log = state.Log;
            if (!log.CanLocate(site, aboard))
            {
                GUILayout.Label("Unidentified field site. Collect an orbital mosaic to reveal its location.");
                return;
            }
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("FIELD SITE   /   " + site.Title);
            GUILayout.Label(site.Question);
            bool archived = log.Known(site.Body, Study.Site, 0);
            if (archived) GUILayout.Label(site.Finding);
            var pin = state.Pin(site);
            if (pin.HasValue)
            {
                SitePosition point = pin.Value;
                GUILayout.Label(Math.Abs(point.Latitude).ToString("0.0") + (point.Latitude < 0 ? " S" : " N") +
                    "   /   " + Math.Abs(point.Longitude).ToString("0.0") + (point.Longitude < 0 ? " W" : " E"));
                if (f != null)
                {
                    double bearing;
                    double distance = point.Distance(f.Latitude, f.Longitude, body.Radius, out bearing);
                    string range = distance >= 1000 ? (distance / 1000).ToString("N2") + " km" : distance.ToString("N0") + " m";
                    GUILayout.Label("Surface range " + range + (double.IsNaN(bearing) ? "" :
                        "   /   Bearing " + (Math.Round(bearing) % 360).ToString("000") + " deg true"));
                }
            }
            else if (GUILayout.Button("Locate on biome map")) state.Calibrate(site, body);
            if (!archived)
            {
                GUILayout.Label(site.Geological ? "Land on dry ground in this named biome." :
                    "Land or splash within " + (site.Range / 1000).ToString("0") + " km of the coordinates.");
                if (carrier == null) GUILayout.Label("Open Field lab on arrival to investigate.");
                else if (log.Known(site.Body, Study.Site, carrier.flightID)) GUILayout.Label("Investigation stored on this carrier.");
                else if (site.Contains(f) && Scenario.CanOperate(v))
                {
                    var report = new FieldReport { Region = f.Region, Kind = Study.Site, AwardBonus = log.Bonus(Study.Site, f.Region) };
                    string reward = Scenario.ResearchMode ? "   /   " + (report.Value * Scenario.Multiplier).ToString("0.##") + " science" : "";
                    if (GUILayout.Button("Investigate site   /   " + log.Power(Study.Site) + " EC" + reward))
                        state.Collect(v, carrier, false, true);
                }
            }
            GUILayout.EndVertical();
        }

        private static void DrawAtlas(Scenario state, Vessel v)
        {
            var log = state.Log;
            var bodies = FlightGlobals.Bodies;
            if (bodies == null || bodies.Count == 0) return;
            int index = bodies.FindIndex(b => b != null && b.bodyName == target);
            if (index < 0) index = Math.Max(0, bodies.IndexOf(v == null ? FlightGlobals.GetHomeBody() : v.mainBody));
            index = Select(index, bodies.Count, bodies[index] == null ? "Unknown" : bodies[index].bodyName);
            var body = bodies[index];
            if (body == null) return;
            target = body.bodyName;
            if (v != null && LunaRelay.CanControl(v) && body != v.mainBody && GUILayout.Button("Set " + target + " as flight target"))
                FlightGlobals.fetch.SetVesselTarget(body, true);
            if (v != null && body != v.mainBody && GUILayout.Button("Show current location")) target = v.mainBody.bodyName;

            var star = Scenario.StarOf(body);
            GUILayout.Label((star == null ? "Unknown system" : star.bodyName + " system") +
                (body.referenceBody == null || body.referenceBody == body ? "" : "   /   Orbits " + body.referenceBody.bodyName));
            GUILayout.Label("Radius " + (body.Radius / 1000).ToString("N0") + " km   /   " +
                (body.atmosphere ? "Air to " + (body.atmosphereDepth / 1000).ToString("0.#") + " km" : "Airless"));
            if (body != star)
            {
                double radius = body.Radius + (body.atmosphere ? body.atmosphereDepth : 0) + 20000;
                GUILayout.Label("Circular speed 20 km above " + (body.atmosphere ? "the air" : "datum") +
                    "   /   " + Math.Sqrt(body.gravParameter / radius).ToString("N0") + " m/s");
            }
            bool local = v != null && body == v.mainBody;
            DrawSite(state, body, v, local ? Scenario.Read(v) : null,
                local ? Scenario.Carriers(v).Select(p => p.flightID).ToArray() : null, null);
            GUILayout.Label("ARCHIVE   /   " + target);
            var archive = log.Reports.Where(r => r.Body == target && r.Holder == 0).ToList();
            if (archive.Count == 0) GUILayout.Label("No field reports yet. Visit with a powered command module.");
            foreach (var r in archive)
                GUILayout.Label(FieldReport.Name(r.Kind) + (r.Biome == "" ? "" : "   /   " + r.Biome) + (Scenario.ResearchMode ? "   /   " + (r.Value * Scenario.Multiplier).ToString("0.##") + " science" : ""));
            if (body.orbitingBodies == null || body.orbitingBodies.Count == 0) return;
            GUILayout.Label("ORBITING   /   " + target);
            foreach (var b in body.orbitingBodies)
            {
                if (b == null || b == body) continue;
                int count = log.Reports.Count(r => r.Body == b.bodyName && r.Holder == 0);
                if (GUILayout.Button(b.bodyName + "   /   " + count + " reports")) target = b.bodyName;
            }
        }

        private static int Select(int index, int count, string caption)
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("<", GUILayout.Width(36))) index = (index + count - 1) % count;
            GUILayout.Label(caption);
            if (GUILayout.Button(">", GUILayout.Width(36))) index = (index + 1) % count;
            GUILayout.EndHorizontal();
            return index;
        }

        private static int LessonFor(string id)
        {
            switch (id)
            {
                case "lift": return 0;
                case "space": return 1;
                case "orbit": return 2;
                case "map": return 3;
                case "moon": return 4;
                case "moonLand": return 5;
                case "moonReturn": case "return": return 6;
                case "escape": case "planet": case "field": return 7;
                default: return 8;
            }
        }

        private static readonly string[] Lessons =
        {
            "Build for the trip home", "Pitch into the climb", "Close your orbit", "Read the planet",
            "Meet a moon", "Land on an airless moon", "Return the core", "Leave the home system of moons", "Cross between stars"
        };

        private static readonly string[] Advice =
        {
            "Start with a pod, parachute, heat shield and decoupler. Add a tank and matching engine below. Check that the engine fires first and the parachute opens last. A launch thrust-to-weight ratio above 1 lets you climb. Try 1.4 for room to steer.",
            "Fly up at first. As speed builds, tip east a few degrees and turn gradually toward the horizon. The yellow prograde marker shows your direction of motion. Ease off when apoapsis, the high point, is safely above the atmosphere.",
            "Coast toward apoapsis. Select Orbit on the navball and point prograde. Burn near the high point to lift periapsis, the low point. Stop once both ends clear the atmosphere. The estimate below assumes an instantaneous burn without drag.",
            "Open Field lab and take an orbital mosaic. Check the displayed ElectricCharge cost. Watch for the archive message. Without a link, fly with the same carrier until a relay clears the horizon. Debrief to spend your results on research in Science or Career.",
            "Set a moon as your target in Atlas. Match its orbital plane at a node, then place a prograde burn so your apoapsis touches its orbit. Slide the burn around your path until a close approach becomes an encounter. Brake near the moon's periapsis.",
            "Lower periapsis toward a broad plain. Use Surface mode on the navball and burn retrograde early enough to cancel sideways motion. Switch the altimeter to terrain. Reduce the last few metres to a walking pace and cut thrust at touchdown.",
            "On dry ground away from home, collect a core. Dock with your return ship and move the cargo into the pod you plan to keep. Aim for a shallow entry and point the shield into the airflow. Wait for the archive message at home before recovery.",
            "Pick a planet in Atlas. Around the home star, gain orbital speed to reach an outer orbit or shed speed to reach an inner one. Adjust departure time for an encounter. Reserve fuel for braking and correct the approach well before arrival.",
            "Review the destination star and its planets in Atlas. Plan the acceleration and braking legs before launch. Protect the command module and its power source through staging. Beyond radio range, stored observations need a return mission."
        };

        private static void DrawSchool(Expedition log, Vessel v)
        {
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("FIRST FLIGHT   /   Out and back");
            StarterStack.Draw(log);
            if (log.Practice == PracticeStep.Off)
            {
                GUILayout.Label("Launch a crewed pod, climb 1 km above the pad and land the same pod. Practice uses your actual flight.");
                if (GUILayout.Button("Start practice flight")) log.SetPractice(true);
            }
            else
            {
                GUILayout.Label(Scenario.PracticeMessage(log.Practice));
                if (log.Practice == PracticeStep.Armed || log.Practice == PracticeStep.Ready)
                {
                    GUILayout.Label("In the VAB, put a Mk16 parachute above a Mk1 Command Pod and an RT-5 Flea below it. Put the pilot in the pod. Give the motor its own first stage and the chute a later stage.");
                    GUILayout.Label("On the pad, enable stability assist if available. Launch with the engine stage. Once you are descending, wait for the chute to show Safe before staging it.");
                }
                if (log.Practice == PracticeStep.Climb && v != null && Scenario.Carriers(v).Any(p => p.flightID == log.PracticePod))
                    GUILayout.Label("Height above launch   " + (v.altitude - log.PracticeStart).ToString("N0") + " / 1,000 m");
                if (log.PracticePod > 0) GUILayout.Label("Tracking crew pod #" + log.PracticePod);
                if (log.Practice == PracticeStep.Complete)
                    GUILayout.Label("Once stopped on Kerbin, open the altimeter recovery menu. Recover Vessel returns crew and experiments.");
                else GUILayout.Label("Missed a stage? When enabled, the pause menu can revert to launch or the editor. Reverting also rolls back this flight's results.");
                if (GUILayout.Button(log.Practice == PracticeStep.Complete ? "Finish practice" : "Stop tracking this practice flight"))
                    log.SetPractice(false);
            }
            GUILayout.EndVertical();
            autoLesson = GUILayout.Toggle(autoLesson, "Follow my flight");
            if (autoLesson)
            {
                var f = v == null ? null : Scenario.Read(v);
                if (f == null) lesson = !log.Has("orbit") ? 0 : !log.Has("moon") ? 4 : 7;
                else if (f.Star) lesson = f.Region == Region.DistantStar ? 8 : 7;
                else if (!f.Home) lesson = f.Surface ? 6 : f.Atmosphere > 0 ? 3 : 5;
                else if (f.Surface) lesson = 0;
                else if (!f.BoundOrbit) lesson = v.orbit != null && v.orbit.ApA > f.Atmosphere ? 2 : 1;
                else lesson = !log.Has("map") ? 3 : !log.Has("moon") ? 4 : 7;
            }
            int choice = Select(lesson, Lessons.Length, (lesson + 1) + " / " + Lessons.Length + "   " + Lessons[lesson]);
            if (choice != lesson) { lesson = choice; autoLesson = false; }
            if (lesson == 2) FlightWorkshop.Orbit();
            GUILayout.Label(Advice[lesson]);
            if (v == null) return;
            var flight = Scenario.Read(v);
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label(flight.Body + "   /   " + v.situation + "   /   " + (v.altitude / 1000).ToString("0.0") + " km");
            if (flight.Atmosphere > 0) GUILayout.Label("Top of atmosphere   " + (flight.Atmosphere / 1000).ToString("0.#") + " km");
            if (!flight.Surface && v.orbit != null && v.orbit.eccentricity < 1)
            {
                GUILayout.Label("Apoapsis " + (v.orbit.ApA / 1000).ToString("N1") + " km   /   Periapsis " + (v.orbit.PeA / 1000).ToString("N1") + " km");
                if (lesson == 2 && v.orbit.ApA > flight.Atmosphere)
                {
                    double radius = v.mainBody.Radius + v.orbit.ApA;
                    double circular = Math.Sqrt(v.mainBody.gravParameter / radius);
                    double delta = circular * (1 - Math.Sqrt(1 - v.orbit.eccentricity));
                    GUILayout.Label("To circularize at apoapsis   /   " + delta.ToString("N0") + " m/s prograde");
                }
            }
            GUILayout.EndVertical();
        }
    }
}
