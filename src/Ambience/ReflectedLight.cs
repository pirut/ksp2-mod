using System;
using UnityEngine;

namespace Farbound
{
    // One short-range, shadowless light. It follows the active ship, with no
    // changes to stock lights, materials, exposure, ambient settings or saves.
    internal sealed class ReflectedLight
    {
        private UnityEngine.Light lamp;
        private CelestialBody source, primary;
        private Part root;
        private float next, strength;
        private bool failed;

        internal string Status
        {
            get
            {
                if (failed) return "Reflection unavailable. See KSP.log.";
                if (source == null || lamp == null || !lamp.enabled) return "No visible reflection";
                return "Reflection from " + source.bodyName + "   " +
                    Mathf.RoundToInt(100 * lamp.intensity / Reflection.Maximum) + "% of maximum";
            }
        }

        internal void Clear()
        {
            if (lamp != null)
            {
                lamp.enabled = false;
                UnityEngine.Object.Destroy(lamp.gameObject);
                lamp = null;
            }
            source = primary = null;
            root = null;
            strength = next = 0;
            failed = false;
        }

        private static bool Blocked(Vector3d from, Vector3d direction, double distance, CelestialBody body)
        {
            Vector3d center = body.position - from;
            return Reflection.Blocked(Vector3d.Dot(center, direction), center.sqrMagnitude, body.Radius, distance);
        }

        private static float Brightness(Vector3d observer, CelestialBody host, CelestialBody target)
        {
            if (target == null || target.isStar || !(target.Radius > 0 && target.albedo > 0)) return 0;
            Vector3d ray = target.position - observer;
            double distance = ray.magnitude;
            if (!(distance > 0 && distance <= 120 * target.Radius)) return 0;
            ray /= distance;
            if (target != host && Blocked(observer, ray, distance, host)) return 0;
            CelestialBody star = target.referenceBody;
            for (int i = 0; star != null && !star.isStar && i < 12; ++i) star = star.referenceBody;
            if (star == null || !star.isStar) return 0;
            Vector3d sunlight = star.position - target.position;
            double range = sunlight.magnitude;
            if (!(range > 0)) return 0;
            sunlight /= range;
            if (star != target.referenceBody && Blocked(target.position, sunlight, range, target.referenceBody)) return 0;
            double cosine = -Vector3d.Dot(ray, sunlight);
            return Reflection.Intensity(target.Radius, distance, target.albedo, cosine);
        }

        private static Color Tint(CelestialBody body)
        {
            switch (body.bodyName)
            {
                case "Duna": case "Orisca": return new Color(1, 0.66f, 0.48f);
                case "Eve": return new Color(0.87f, 0.66f, 1);
                case "Jool": return new Color(0.68f, 1, 0.65f);
                case "Minmus": case "Nerine": return new Color(0.61f, 1, 0.90f);
            }
            if (body.ocean) return new Color(0.56f, 0.77f, 1);
            if (!body.hasSolidSurface) return new Color(0.72f, 0.81f, 1);
            return new Color(0.92f, 0.93f, 1);
        }

        internal void Update(Vessel vessel)
        {
            if (failed) return;
            try { Illuminate(vessel); }
            catch (Exception e)
            {
                Clear();
                failed = true;
                Debug.LogWarning("[Farbound] Local reflection disabled. " + e.Message);
            }
        }

        private void Illuminate(Vessel vessel)
        {
            CameraManager camera = CameraManager.Instance;
            if (MapView.MapIsEnabled || camera == null || vessel.rootPart == null ||
                (camera.currentCameraMode != CameraManager.CameraMode.Flight &&
                 camera.currentCameraMode != CameraManager.CameraMode.External))
            {
                if (lamp != null) lamp.enabled = false;
                next = 0;
                return;
            }
            Vector3d position = vessel.GetWorldPos3D();
            float now = Time.unscaledTime;
            if (now >= next || vessel.mainBody != primary || root != vessel.rootPart)
            {
                next = now + 0.2f;
                primary = vessel.mainBody;
                CelestialBody best = null;
                strength = 0;
                var bodies = FlightGlobals.Bodies;
                if (bodies != null)
                {
                    for (int i = 0; i < bodies.Count; ++i)
                    {
                        float brightness = Brightness(position, primary, bodies[i]);
                        if (brightness <= strength) continue;
                        best = bodies[i];
                        strength = brightness;
                    }
                }
                if (lamp == null && best != null)
                {
                    var obj = new GameObject("Farbound reflected light") { hideFlags = HideFlags.HideAndDontSave };
                    try
                    {
                        lamp = obj.AddComponent<UnityEngine.Light>();
                        lamp.enabled = false;
                        lamp.type = LightType.Point;
                        lamp.shadows = LightShadows.None;
                        lamp.range = 360;
                        lamp.intensity = 0;
                    }
                    catch
                    {
                        UnityEngine.Object.Destroy(obj);
                        lamp = null;
                        throw;
                    }
                }
                if (root != vessel.rootPart || best != source)
                {
                    root = vessel.rootPart;
                    if (lamp != null)
                    {
                        Renderer model = root.FindModelComponent<Renderer>();
                        lamp.cullingMask = 1 << (model != null ? model.gameObject.layer : root.gameObject.layer);
                        lamp.intensity = 0;
                        if (best != null) lamp.color = Tint(best);
                    }
                }
                source = best;
            }
            if (lamp == null) return;
            lamp.enabled = source != null && strength > 0.001f;
            if (!lamp.enabled) return;
            Vector3d local = position + (source.position - position).normalized * 90;
            lamp.transform.position = (Vector3)local;
            lamp.intensity = Mathf.MoveTowards(lamp.intensity, strength, Time.unscaledDeltaTime * 0.35f);
        }
    }
}
