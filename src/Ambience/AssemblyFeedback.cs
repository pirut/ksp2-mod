using System;
using UnityEngine;

namespace Farbound
{
    [KSPAddon(KSPAddon.Startup.EditorAny, false)]
    public sealed class AssemblyFeedback : MonoBehaviour
    {
        private readonly AssemblySound gate = new AssemblySound();
        private readonly AudioClip[] clips = new AudioClip[AssemblySound.Labels.Length];
        private AudioSource source;
        private ScreenMessage caption;
        private bool failed;

        private void OnEnable() { GameEvents.onEditorPartEvent.Add(PartEvent); }

        private void OnDisable()
        {
            GameEvents.onEditorPartEvent.Remove(PartEvent);
            if (source != null)
            {
                source.Stop();
                Destroy(source);
                source = null;
            }
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] != null) Destroy(clips[i]);
                clips[i] = null;
            }
            caption = null;
            failed = false;
        }

        private void PartEvent(ConstructionEventType kind, Part part)
        {
            if ((!AmbiencePanel.Construction && !AmbiencePanel.Connections) || part == null) return;
            AssemblyCue action;
            switch (kind)
            {
                case ConstructionEventType.PartAttached:
                    action = part.attachMode == AttachModes.SRF_ATTACH ? AssemblyCue.Surface : AssemblyCue.Stack;
                    break;
                case ConstructionEventType.PartDetached: action = AssemblyCue.Detach; break;
                case ConstructionEventType.PartRootSelected: action = AssemblyCue.Root; break;
                default: return;
            }
            if (!gate.Accept(action, Time.unscaledTime)) return;
            if (AmbiencePanel.Connections && ScreenMessages.Instance != null)
            {
                if (caption != null) ScreenMessages.RemoveMessage(caption);
                string title = part.partInfo == null ? part.name : part.partInfo.title;
                caption = ScreenMessages.PostScreenMessage(AssemblySound.Labels[(int)action] + "   " + title,
                    1.4f, ScreenMessageStyle.UPPER_CENTER);
            }
            if (!AmbiencePanel.Construction || failed) return;
            float volume = AmbiencePanel.Volume * GameSettings.MASTER_VOLUME * GameSettings.UI_VOLUME;
            if (!(volume > 0)) return;
            try
            {
                if (source == null)
                {
                    source = gameObject.AddComponent<AudioSource>();
                    source.playOnAwake = false;
                    source.spatialBlend = 0;
                }
                int index = (int)action;
                if (clips[index] == null)
                {
                    float[] samples = AssemblySound.Make(action);
                    clips[index] = AudioClip.Create("Farbound " + action, samples.Length, 1, FlightSound.Rate, false);
                    if (clips[index] == null || !clips[index].SetData(samples, 0))
                        throw new InvalidOperationException("Could not initialize the construction sound.");
                }
                source.Stop();
                source.clip = clips[index];
                source.volume = Mathf.Clamp01(volume);
                source.Play();
            }
            catch (Exception e)
            {
                failed = true;
                Debug.LogWarning("[Farbound] Construction sounds disabled in this editor. " + e.Message);
            }
        }
    }
}
