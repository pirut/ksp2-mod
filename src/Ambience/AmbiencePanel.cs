using System;
using System.Collections.Generic;
using UnityEngine;

namespace Farbound
{
    public static class AmbiencePanel
    {
        // Session options deliberately default to silence and do not touch game settings.
        internal static bool Music, Wind, Engines, Bells, Captions, Construction, Connections, Reflection;
        internal static bool Airflow, Plumes;
        internal static float Opacity = .55f;
        private static readonly string[] Pages = { "Sound", "Effects", "Camera", "Devices" };
        private static int page;
        internal static float Volume = 0.35f;
        internal static bool Audio { get { return (Music || Wind || Engines || Bells) && Volume > 0; } }

        public static string Status()
        {
            if (HighLogic.LoadedSceneIsEditor)
                return Construction || Connections ? "Assembly feedback on" : "Assembly feedback off";
            FarboundAmbience live = FarboundAmbience.Instance;
            if (live == null) return "Flight studio";
            if (!Audio && !Captions && !Reflection && !Airflow && !Plumes && !live.Studio.Active)
                return "Flight effects off";
            return live.NowPlaying;
        }

        public static void Draw()
        {
            FarboundAmbience live = FarboundAmbience.Instance;
            page = GUILayout.Toolbar(page, Pages);
            GUILayout.Space(6);
            if (page == 1) { Effects(live); return; }
            if (page > 1)
            {
                if (live == null) GUILayout.Label("Open this page in exterior flight.");
                else if (page == 2) live.Studio.DrawCamera();
                else live.Studio.DrawDevices(live.Mood);
                return;
            }
            GUILayout.Label("VEHICLE ASSEMBLY");
            Construction = GUILayout.Toggle(Construction, "  Play connection sounds in the editor");
            Connections = GUILayout.Toggle(Connections, "  Show connection type and part name");
            GUILayout.Space(6);
            GUILayout.Label("FLIGHT MIX");
            GUILayout.Label(live == null ? "Choose what to hear on your next flight." : live.NowPlaying);
            if (live != null) live.Meters();
            Music = GUILayout.Toggle(Music, "  Adaptive score");
            Wind = GUILayout.Toggle(Wind, "  Wind from airspeed and density");
            Engines = GUILayout.Toggle(Engines, "  Engine rumble and exhaust");
            Bells = GUILayout.Toggle(Bells, "  Chimes for staging and flight events");
            Captions = GUILayout.Toggle(Captions, "  Show event captions in flight");
            if (live != null && (Engines || Captions)) GUILayout.Label(live.ThrustStatus);
            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Mix   " + Mathf.RoundToInt(Volume * 100) + "%", GUILayout.Width(105));
            Volume = GUILayout.HorizontalSlider(Volume, 0, 1);
            GUILayout.EndHorizontal();
            GUILayout.Label("KSP's music, ambience, spacecraft and interface sliders also apply. The stock score keeps playing. Choices last until you quit KSP.");
            if (live == null) return;
            if (live.Failed)
                GUILayout.Label("Audio output unavailable. Captions still work. Check KSP.log for details.");
            GUILayout.Label("Start a countdown in Flight to hear the chimes. Stage manually when ready.");
            if (!string.IsNullOrEmpty(live.Last)) GUILayout.Label("Last cue     " + live.Last);
        }

        private static void Effects(FarboundAmbience live)
        {
            GUILayout.Label("EXTERIOR LIGHT");
            Reflection = GUILayout.Toggle(Reflection, "  Reflected light from planets and moons");
            if (Reflection && live != null) GUILayout.Label(live.ReflectionStatus);
            GUILayout.Space(6);
            GUILayout.Label("FLOW AND EXHAUST");
            Airflow = GUILayout.Toggle(Airflow, "  Airflow trails and atmospheric entry glow");
            Plumes = GUILayout.Toggle(Plumes, "  Exhaust plumes at firing nozzles");
            GUILayout.BeginHorizontal();
            GUILayout.Label("Opacity   " + Mathf.RoundToInt(Opacity * 100) + "%", GUILayout.Width(125));
            Opacity = GUILayout.HorizontalSlider(Opacity, .05f, 1);
            GUILayout.EndHorizontal();
            if ((Airflow || Plumes) && live != null) GUILayout.Label(live.Studio.VisualStatus);
            GUILayout.Label("These optional exterior effects leave stock visuals in place. Check part temperatures under Flight.");
        }
    }

    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public sealed class FarboundAmbience : MonoBehaviour
    {
        internal static FarboundAmbience Instance { get; private set; }
        internal readonly FlightStudio Studio = new FlightStudio();
        internal FlightMood Mood { get { return mood; } }
        private readonly CountdownTracker count = new CountdownTracker();
        private readonly ReflectedLight reflection = new ReflectedLight();
        private readonly EngineNotice notice = new EngineNotice();
        private readonly List<ModuleEngines> engines = new List<ModuleEngines>();
        private float nextScan, nextSample;
        private int partCount;
        private double thrust;
        internal string ThrustStatus
        {
            get
            {
                if (vessel == null) return "Waiting for vessel";
                if (vessel.packed) return "Engine layer paused during packed flight";
                return "Engine thrust   " + thrust.ToString("N2") + " kN";
            }
        }
        internal string ReflectionStatus { get { return reflection.Status; } }
        internal string Last { get; private set; }
        internal bool Failed { get; private set; }
        internal string NowPlaying
        {
            get
            {
                if (world == null || vessel == null) return "Waiting for vessel";
                return world.bodyName + "   /   " + SoundMap.Labels[(int)mood] +
                    "   /   Wind " + Mathf.RoundToInt(airflow * 100) + "%";
            }
        }
        internal void Meters()
        {
            Rect area = GUILayoutUtility.GetRect(60, 19, GUILayout.ExpandWidth(true));
            if (Event.current.type != EventType.Repaint) return;
            Color prior = GUI.color;
            try
            {
                bool active = score != null && !suspended;
                Meter(area, active ? score.Left : 0, 1);
                Meter(area, active ? score.Right : 0, 9);
            }
            finally { GUI.color = prior; }
        }

        private static void Meter(Rect area, float level, float offset)
        {
            Rect r = new Rect(area.x, area.y + offset, area.width, 5);
            GUI.color = new Color32(32, 47, 61, 255);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            if (!(level > 0.001f)) return;
            r.width *= Mathf.Clamp01(1 + Mathf.Log10(level) / 3);
            GUI.color = new Color32(129, 229, 208, 255);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
        }

        private Vessel vessel;
        private CelestialBody world;
        private FlightMood mood;
        private float airflow, lastCueTime = -10;
        private AudioSource source;
        private AudioClip stream;
        private FlightSound score;
        private bool suspended;

        private void OnEnable()
        {
            Instance = this;
            GameEvents.onStageActivate.Add(Stage);
            GameEvents.onGamePause.Add(Studio.Suspend);
            GameEvents.onGameSceneLoadRequested.Add(Leaving);
        }

        private void OnDisable()
        {
            GameEvents.onStageActivate.Remove(Stage);
            GameEvents.onGamePause.Remove(Studio.Suspend);
            GameEvents.onGameSceneLoadRequested.Remove(Leaving);
            if (Instance == this) Instance = null;
            StopAudio();
            ResetEffects();
            vessel = null;
            world = null;
            count.Observe(-1);
        }

        private void Leaving(GameScenes scene) { Studio.Clear(); }
        private void OnApplicationFocus(bool focused) { if (!focused) Studio.Suspend(); }
        private void OnApplicationQuit() { Studio.Clear(); }
        private void LateUpdate() { Studio.LateUpdate(vessel, engines); }

        private void StopAudio()
        {
            if (source != null)
            {
                source.Stop();
                source.clip = null;
                Destroy(source);
                source = null;
            }
            if (stream != null) Destroy(stream);
            stream = null;
            score = null;
            suspended = false;
        }

        private void Mix()
        {
            if (!AmbiencePanel.Audio)
            {
                if (score != null) StopAudio();
                Failed = false;
                return;
            }
            if (Failed) return;
            if (score == null) score = new FlightSound();
            float gain = AmbiencePanel.Volume * GameSettings.MASTER_VOLUME;
            score.Engine.Set(thrust, vessel.atmDensity, AmbiencePanel.Engines ? gain * GameSettings.SHIP_VOLUME : 0);
            score.Set(mood, world.flightGlobalsIndex,
                AmbiencePanel.Music ? gain * GameSettings.MUSIC_VOLUME : 0,
                AmbiencePanel.Wind ? gain * GameSettings.AMBIENCE_VOLUME * airflow : 0,
                AmbiencePanel.Bells ? gain * GameSettings.UI_VOLUME : 0);
            if (source == null)
            {
                try
                {
                    source = gameObject.AddComponent<AudioSource>();
                    source.playOnAwake = false;
                    source.loop = true;
                    source.spatialBlend = 0;
                    stream = AudioClip.Create("Farbound flight", FlightSound.Rate * 8, 2, FlightSound.Rate,
                        true, score.Render);
                    if (stream == null) throw new InvalidOperationException("Unity did not create the audio stream.");
                    source.clip = stream;
                    source.Play();
                }
                catch (Exception e)
                {
                    Failed = true;
                    StopAudio();
                    Debug.LogWarning("[Farbound] Audio disabled. " + e.Message);
                    return;
                }
            }
            if (suspended)
            {
                source.UnPause();
                suspended = false;
            }
        }

        private void Show(FlightChime cue, string label)
        {
            Last = label;
            lastCueTime = Time.unscaledTime;
            if (AmbiencePanel.Bells && score != null) score.Cue(cue);
            if (AmbiencePanel.Captions)
                ScreenMessages.PostScreenMessage(label, 1.8f, ScreenMessageStyle.UPPER_CENTER);
        }

        private void Stage(int index)
        {
            if (vessel == null || vessel != FlightGlobals.ActiveVessel) return;
            nextScan = nextSample = 0;
            if (AmbiencePanel.Bells || AmbiencePanel.Captions)
                Show(FlightChime.Stage, "Stage " + index + " activated");
        }

        private void ResetEffects()
        {
            Studio.Clear();
            reflection.Clear();
            engines.Clear();
            nextScan = nextSample = 0;
            thrust = 0;
            notice.Reset();
        }

        private void SampleEngines(Vessel active)
        {
            if ((!AmbiencePanel.Engines && !AmbiencePanel.Captions && !AmbiencePanel.Plumes) || active.packed || active.isEVA)
            {
                if (engines.Count > 0) engines.Clear();
                nextScan = nextSample = 0;
                thrust = 0;
                notice.Reset();
                return;
            }
            float now = Time.unscaledTime;
            if (now < nextSample) return;
            nextSample = now + 0.075f;
            if (now >= nextScan || partCount != active.parts.Count)
            {
                nextScan = now + 2;
                engines.Clear();
                partCount = active.parts.Count;
                for (int i = 0; i < partCount; ++i)
                {
                    Part part = active.parts[i];
                    if (part == null || part.Modules == null) continue;
                    for (int j = 0; j < part.Modules.Count; ++j)
                    {
                        ModuleEngines engine = part.Modules[j] as ModuleEngines;
                        if (engine != null) engines.Add(engine);
                    }
                }
            }
            thrust = 0;
            for (int i = 0; i < engines.Count; ++i)
            {
                ModuleEngines engine = engines[i];
                if (engine == null || !engine.isEnabled || !engine.EngineIgnited || engine.flameout ||
                    engine.part == null || engine.part.vessel != active) continue;
                if (engine.finalThrust > 0 && !float.IsInfinity(engine.finalThrust)) thrust += engine.finalThrust;
            }
            int change = notice.Observe(thrust, now);
            if (change != 0 && AmbiencePanel.Captions)
                ScreenMessages.PostScreenMessage(change > 0 ? "Engine thrust detected" : "Engine thrust ended",
                    1.3f, ScreenMessageStyle.UPPER_RIGHT);
        }

        private static FlightMood Detect(Vessel ship)
        {
            if (ship.isEVA) return FlightMood.Eva;
            switch (ship.situation)
            {
                case Vessel.Situations.PRELAUNCH: return FlightMood.Pad;
                case Vessel.Situations.SPLASHED: return FlightMood.Water;
                case Vessel.Situations.LANDED: return FlightMood.Surface;
            }
            if (ship.atmDensity > 0.000001)
                return SoundMap.Air(ship.verticalSpeed, ship.srfSpeed);
            if (ship.situation == Vessel.Situations.ESCAPING || ship.mainBody.flightGlobalsIndex == 0)
                return FlightMood.Crossing;
            if (ship.situation == Vessel.Situations.ORBITING) return FlightMood.Orbit;
            return FlightMood.Coast;
        }

        private void Update()
        {
            Vessel active = FlightGlobals.ready ? FlightGlobals.ActiveVessel : null;
            if (active == null || !active.loaded || active.mainBody == null)
            {
                if (score != null) StopAudio();
                ResetEffects();
                count.Observe(-1);
                vessel = null;
                world = null;
                return;
            }
            if (FlightDriver.Pause || Time.timeScale == 0)
            {
                Studio.Suspend();
                if (source != null && !suspended)
                {
                    source.Pause();
                    suspended = true;
                }
                return;
            }
            bool switched = active != vessel;
            if (switched)
            {
                Last = null;
                count.Observe(-1);
                ResetEffects();
            }
            FlightMood current = Detect(active);
            FlightChime cue = switched ? FlightChime.Silent :
                SoundMap.Transition(mood, current, active.mainBody != world);
            vessel = active;
            world = active.mainBody;
            mood = current;
            Studio.Update(this, mood);
            airflow = !active.packed && active.atmDensity > 0 ? SoundMap.Wind(active.dynamicPressurekPa) : 0;
            if (AmbiencePanel.Reflection) reflection.Update(active);
            else reflection.Clear();
            SampleEngines(active);
            Mix();
            if (score != null && AmbiencePanel.Bells) score.Cue(count.Observe(FarboundFlightDeck.CurrentCount));
            else count.Observe(-1);
            if (cue == FlightChime.Silent || !(AmbiencePanel.Bells || AmbiencePanel.Captions)) return;
            if (cue != FlightChime.Arrival && Time.unscaledTime - lastCueTime < 1.75f) return;
            switch (cue)
            {
                case FlightChime.Arrival: Show(cue, "Near " + world.bodyName); break;
                case FlightChime.Orbit: Show(cue, "In orbit around " + world.bodyName); break;
                case FlightChime.Entry: Show(cue, "Fast atmospheric descent"); break;
                case FlightChime.Lift: Show(cue, "Liftoff"); break;
                case FlightChime.Land: Show(cue, "Touchdown"); break;
                case FlightChime.Splash: Show(cue, "Splashdown"); break;
            }
        }
    }
}
