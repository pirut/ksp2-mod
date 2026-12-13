using System;
using UnityEngine;

namespace Farbound
{
    public static class AmbiencePanel
    {
        // Session options deliberately default to silence and do not touch game settings.
        internal static bool Music, Wind, Bells, Captions, Construction, Connections;
        internal static float Volume = 0.35f;
        internal static bool Audio { get { return (Music || Wind || Bells) && Volume > 0; } }

        public static string Status()
        {
            if (HighLogic.LoadedSceneIsEditor)
                return Construction || Connections ? "Assembly feedback on" : "Assembly feedback off";
            FarboundAmbience live = FarboundAmbience.Instance;
            if (live == null) return "Flight audio";
            if (!Audio && !Captions) return "Flight audio off";
            return live.NowPlaying;
        }

        public static void Draw()
        {
            FarboundAmbience live = FarboundAmbience.Instance;
            GUILayout.Label("VEHICLE ASSEMBLY");
            Construction = GUILayout.Toggle(Construction, "  Play connection sounds in the editor");
            Connections = GUILayout.Toggle(Connections, "  Show connection type and part name");
            GUILayout.Space(6);
            GUILayout.Label("FLIGHT MIX");
            GUILayout.Label(live == null ? "Choose what to hear on your next flight." : live.NowPlaying);
            if (live != null) live.Meters();
            Music = GUILayout.Toggle(Music, "  Adaptive score");
            Wind = GUILayout.Toggle(Wind, "  Wind from airspeed and density");
            Bells = GUILayout.Toggle(Bells, "  Chimes for staging and flight events");
            Captions = GUILayout.Toggle(Captions, "  Show event captions in flight");
            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Mix   " + Mathf.RoundToInt(Volume * 100) + "%", GUILayout.Width(105));
            Volume = GUILayout.HorizontalSlider(Volume, 0, 1);
            GUILayout.EndHorizontal();
            GUILayout.Label("KSP's music, ambience and interface sliders also apply. The stock score keeps playing. Choices last until you quit KSP.");
            if (live == null) return;
            if (live.Failed)
                GUILayout.Label("Audio output unavailable. Captions still work. Check KSP.log for details.");
            GUILayout.Label("Start a countdown in Flight to hear the chimes. Stage manually when ready.");
            if (!string.IsNullOrEmpty(live.Last)) GUILayout.Label("Last cue     " + live.Last);
        }
    }

    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public sealed class FarboundAmbience : MonoBehaviour
    {
        internal static FarboundAmbience Instance { get; private set; }
        private readonly CountdownTracker count = new CountdownTracker();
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
        }

        private void OnDisable()
        {
            GameEvents.onStageActivate.Remove(Stage);
            if (Instance == this) Instance = null;
            StopAudio();
            vessel = null;
            world = null;
            count.Observe(-1);
        }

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
            if (AmbiencePanel.Bells || AmbiencePanel.Captions)
                Show(FlightChime.Stage, "Stage " + index + " activated");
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
                count.Observe(-1);
                vessel = null;
                world = null;
                return;
            }
            if (FlightDriver.Pause || Time.timeScale == 0)
            {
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
            }
            FlightMood current = Detect(active);
            FlightChime cue = switched ? FlightChime.Silent :
                SoundMap.Transition(mood, current, active.mainBody != world);
            vessel = active;
            world = active.mainBody;
            mood = current;
            airflow = !active.packed && active.atmDensity > 0 ? SoundMap.Wind(active.dynamicPressurekPa) : 0;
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
