using System;
using System.Collections.Generic;
using UnityEngine;

namespace Farbound
{
    internal sealed class FlightStudio
    {
        private readonly FlightLighting lighting = new FlightLighting();
        private readonly FlightDirector director = new FlightDirector();
        private readonly FlightTrails trails = new FlightTrails();
        private int brightness = 30;
        internal bool Active { get { return director.Active || lighting.Active; } }
        internal string VisualStatus { get { return trails.Status; } }

        internal static bool Exterior
        {
            get
            {
                CameraManager manager = CameraManager.Instance;
                return !MapView.MapIsEnabled && manager != null &&
                    (manager.currentCameraMode == CameraManager.CameraMode.Flight ||
                     manager.currentCameraMode == CameraManager.CameraMode.External);
            }
        }

        internal void Suspend()
        {
            lighting.Stop();
            director.Stop();
        }

        internal void Clear()
        {
            Suspend();
            trails.Clear();
        }

        internal void Update(MonoBehaviour host, FlightMood mood)
        {
            if (!Active) return;
            if (!Application.isFocused || !Exterior) { Suspend(); return; }
            director.Update(host);
            if (lighting.Active) lighting.Update(DeviceColor.For(mood, brightness), Time.unscaledTime);
        }

        internal void LateUpdate(Vessel vessel, List<ModuleEngines> engines)
        {
            if (AmbiencePanel.Airflow || AmbiencePanel.Plumes)
                trails.Draw(vessel, engines, AmbiencePanel.Airflow, AmbiencePanel.Plumes, AmbiencePanel.Opacity);
            else trails.Clear();
        }

        internal void DrawCamera() { director.Draw(); }

        internal void DrawDevices(FlightMood mood)
        {
            GUILayout.Label("LOGITECH G LIGHTING");
            GUILayout.Label("One steady color for the current flight phase. Preview works without a device.");
            GUILayout.BeginHorizontal();
            GUILayout.Label("Brightness   " + brightness + "%", GUILayout.Width(165));
            brightness = Mathf.RoundToInt(GUILayout.HorizontalSlider(brightness, 5, 60));
            GUILayout.EndHorizontal();
            DeviceColor preview = DeviceColor.For(mood, brightness);
            GUILayout.BeginHorizontal();
            Rect patch = GUILayoutUtility.GetRect(50, 26, GUILayout.Width(50));
            if (Event.current.type == EventType.Repaint)
            {
                Color previous = GUI.color;
                try
                {
                    GUI.color = new Color(preview.Red / 100f, preview.Green / 100f, preview.Blue / 100f);
                    GUI.DrawTexture(patch, Texture2D.whiteTexture);
                }
                finally { GUI.color = previous; }
            }
            GUILayout.Label(preview.Name + "     R " + preview.Red + "%    G " + preview.Green + "%    B " + preview.Blue + "%");
            GUILayout.EndHorizontal();
            if (Application.platform != RuntimePlatform.WindowsPlayer || IntPtr.Size != 8)
            {
                GUILayout.Label("Hardware control requires Windows x64 and the installed Logitech LED SDK.");
                return;
            }
            GUILayout.Label("Controls all supported lights through G HUB. Pause, change views or switch away to release the lights. Use one lighting app at a time.");
            if (lighting.Active)
            {
                if (GUILayout.Button("Restore device lighting")) lighting.Stop();
            }
            else if (!Exterior || FlightDriver.Pause || !Application.isFocused || FlightGlobals.ActiveVessel == null)
                GUILayout.Label("Return to exterior flight to enable lighting.");
            else if (GUILayout.Button("Enable for this flight view"))
                lighting.Start(new LogitechLighting(), Time.unscaledTime);
            GUILayout.Label(lighting.Status);
        }
    }
}
