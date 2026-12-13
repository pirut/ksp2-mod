using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farbound
{
    // A single transient mesh contains crossed exhaust ribbons and leading-edge
    // streamlines. Positions stay local to the vessel across floating-origin shifts.
    internal sealed class FlightTrails
    {
        private static readonly string[] Shaders =
        {
            "Sprites/Default", "KSP/Particles/Alpha Blended",
            "Legacy Shaders/Particles/Alpha Blended", "Particles/Alpha Blended",
            "Legacy Shaders/Particles/Additive", "Particles/Additive"
        };
        private sealed class Geometry
        {
            private readonly List<Vector3> vertices = new List<Vector3>(720);
            private readonly List<Color32> colors = new List<Color32>(720);
            private readonly List<int> triangles = new List<int>(2304);
            internal int Points { get { return vertices.Count; } }

            internal void Reset()
            {
                vertices.Clear();
                colors.Clear();
                triangles.Clear();
            }

            // Each section has a bright center and two transparent edges.
            internal void Section(Vector3 center, Vector3 half, Color col, float alpha, bool start = false)
            {
                int index = vertices.Count;
                vertices.Add(center - half);
                vertices.Add(center);
                vertices.Add(center + half);
                col.a = 0;
                colors.Add(col);
                col.a = alpha;
                colors.Add(col);
                col.a = 0;
                colors.Add(col);
                if (start) return;
                for (int i = index; i < index + 2; ++i)
                {
                    triangles.Add(i - 3); triangles.Add(i); triangles.Add(i + 1);
                    triangles.Add(i - 3); triangles.Add(i + 1); triangles.Add(i - 2);
                }
            }

            internal void Upload(Mesh mesh)
            {
                mesh.Clear();
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0, true);
            }
        }

        private GameObject owner;
        private MeshRenderer renderer;
        private Material material;
        private Mesh mesh;
        private Geometry shape;
        private string failure;
        private float glow;
        private int count;
        internal string Status
        {
            get
            {
                if (failure != null) return failure;
                return "Plumes   " + count + "     Entry glow   " + Mathf.RoundToInt(100 * glow) + "%";
            }
        }

        internal void Clear()
        {
            if (renderer != null) renderer.enabled = false;
            if (owner != null) UnityEngine.Object.Destroy(owner);
            if (mesh != null) UnityEngine.Object.Destroy(mesh);
            if (material != null) UnityEngine.Object.Destroy(material);
            owner = null;
            renderer = null;
            mesh = null;
            material = null;
            failure = null;
            count = 0;
            glow = 0;
        }

        private void Create(Part root)
        {
            Shader shader = null;
            foreach (string name in Shaders)
            {
                shader = Shader.Find(name);
                if (shader != null && shader.isSupported) break;
            }
            if (shader == null || !shader.isSupported) throw new InvalidOperationException("No transparent shader.");
            material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave, mainTexture = Texture2D.whiteTexture };
            mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave, name = "Farbound streamlines" };
            mesh.MarkDynamic();
            owner = new GameObject("Farbound flow") { hideFlags = HideFlags.HideAndDontSave };
            Renderer model = root.FindModelComponent<Renderer>();
            owner.layer = model != null ? model.gameObject.layer : root.gameObject.layer;
            owner.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = owner.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static Color Tint(string body)
        {
            switch (body)
            {
                case "Duna": case "Orisca": return new Color(0.79f, 0.55f, 1);
                case "Eve": return new Color(0.40f, 1, 0.75f);
                case "Jool": case "Pelago": return new Color(1, 0.36f, 0.63f);
                case "Laythe": case "Nerine": return new Color(0.42f, 0.80f, 1);
                default: return new Color(1, 0.43f, 0.16f);
            }
        }

        private void Airflow(Vessel vessel, float gain)
        {
            FlowModel flow = FlowModel.Atmosphere(vessel.srfSpeed, vessel.dynamicPressurekPa);
            if (flow.Air < .001f && flow.Glow < .001f) return;
            glow = flow.Glow;
            Vector3 tail = -(Vector3)vessel.srf_velocity.normalized;
            if (!(tail.sqrMagnitude > .5f)) return;
            Vector3 normal = vessel.ReferenceTransform != null ? vessel.ReferenceTransform.right : Vector3.right;
            if (Mathf.Abs(Vector3.Dot(normal, tail)) > .95f)
                normal = Mathf.Abs(tail.y) < .9f ? Vector3.up : Vector3.forward;
            Vector3 side = Vector3.Cross(tail, normal).normalized;
            Vector3 up = Vector3.Cross(tail, side).normalized;
            float radius = Mathf.Clamp(vessel.vesselSize.magnitude * .17f, 1.1f, 18f);
            float length = flow.Length * radius;
            float alpha = gain * flow.Opacity;
            Color flight = new Color(.64f, .88f, 1);
            Color entry = Tint(vessel.mainBody.bodyName);
            Color tint = Color.Lerp(flight, entry, Mathf.Clamp01(2 * glow));
            for (int i = 0; i < 12; ++i)
            {
                float angle = i * (Mathf.PI / 6);
                Vector3 radial = Mathf.Cos(angle) * side + Mathf.Sin(angle) * up;
                Vector3 half = Vector3.Cross(tail, radial) * radius * (.07f + .19f * glow);
                Vector3 leading = -tail * (1.4f * radius);
                float extent = length * (.82f + .11f * Mathf.Sin(angle * 3 + Time.time * 1.2f));
                shape.Section(leading + radial * (radius * .60f), half, tint, 0, true);
                shape.Section(leading * .74f + radial * radius, half, Color.white, alpha * .8f);
                shape.Section(radial * (radius * 1.25f), half * 1.5f, tint, alpha);
                shape.Section(tail * (extent * .32f) + radial * (radius * 1.40f), half, tint, alpha * .58f);
                shape.Section(tail * extent + radial * (radius * 1.62f), half * .15f, tint, 0);
            }
            // A soft curved band around the upstream side as the entry cue rises.
            if (glow <= .01f) return;
            for (int i = 0; i <= 24; ++i)
            {
                float angle = i * (Mathf.PI / 12);
                Vector3 radial = Mathf.Cos(angle) * side + Mathf.Sin(angle) * up;
                shape.Section((radial - tail) * radius, (radial + tail) * (radius * .55f),
                    entry, glow * gain * .54f, i == 0);
            }
        }

        private void Plume(Vector3 start, Vector3 axial, Vector3 radial, FlowModel model, float gain)
        {
            float alpha = gain * model.Opacity;
            Color tip = new Color(.52f, .67f, 1);
            Color hot = new Color(1, .84f, .59f);
            Vector3 half = radial * model.Width;
            Vector3 length = axial * model.Length;
            shape.Section(start, half * .8f, Color.white, alpha * .65f, true);
            shape.Section(start + length * .08f, half, Color.white, alpha);
            shape.Section(start + length * .28f, half * model.Spread, hot, alpha * .72f);
            shape.Section(start + length * .60f, half * (model.Spread * 1.2f), tip, alpha * .44f);
            shape.Section(start + length, half * model.Spread, tip, 0);
        }

        private void Plumes(Vessel vessel, Vector3 origin, List<ModuleEngines> engines, float gain)
        {
            for (int i = 0; i < engines.Count && count < FlowModel.NozzleLimit; ++i)
            {
                ModuleEngines engine = engines[i];
                if (engine == null || !engine.EngineIgnited || !engine.isEnabled || engine.flameout ||
                    engine.part == null || engine.part.vessel != vessel || !(engine.finalThrust > 0)) continue;
                var nozzles = engine.thrustTransforms;
                if (nozzles == null || nozzles.Count == 0) continue;
                FlowModel model = FlowModel.Nozzle(engine.finalThrust / nozzles.Count, vessel.staticPressurekPa);
                if (model.Opacity <= .001f) continue;
                for (int j = 0; j < nozzles.Count && count < FlowModel.NozzleLimit; ++j)
                {
                    Transform t = nozzles[j];
                    if (t == null) continue;
                    Vector3 start = t.position - origin;
                    Plume(start, t.forward, t.right, model, gain);
                    Plume(start, t.forward, t.up, model, gain);
                    count++;
                }
            }
        }

        internal void Draw(Vessel vessel, List<ModuleEngines> engines, bool air, bool exhaust, float gain)
        {
            if (failure != null) return;
            try
            {
                count = 0;
                glow = 0;
                if (renderer != null) renderer.enabled = false;
                if (vessel == null || vessel.packed || vessel.isEVA || vessel.rootPart == null ||
                    !FlightStudio.Exterior || !(gain > 0)) return;
                if (shape == null) shape = new Geometry();
                shape.Reset();
                Vector3 origin = (Vector3)vessel.GetWorldPos3D();
                if (air && vessel.atmDensity > 0) Airflow(vessel, gain);
                if (exhaust) Plumes(vessel, origin, engines, gain);
                if (shape.Points == 0) return;
                if (owner == null) Create(vessel.rootPart);
                owner.transform.position = origin;
                shape.Upload(mesh);
                renderer.enabled = true;
            }
            catch (Exception e)
            {
                Clear();
                failure = "Visual overlays unavailable. See KSP.log.";
                Debug.LogWarning("[Farbound] Flow overlay disabled. " + e.Message);
            }
        }
    }
}
