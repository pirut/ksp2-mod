using System.Collections.Generic;
using UnityEngine;

namespace Farbound
{
    // Only the stock backbone has collision geometry. The moving ring is a
    // visual, with its swept volume checked separately before deployment.
    public sealed class FarboundCentrifuge : PartModule
    {
        private const string MeshName = "Farbound Arc rotor";
        [KSPField(isPersistant = true)] public bool deployed;
        internal bool Preview { get; private set; }
        private GameObject rotor;
        private Mesh shell;
        private Material finish;
        private Texture2D colors;
        private float angle, rpm, extension, inspectAt, powerAt;
        private int count = -1;
        private bool powered;
        private string obstruction;

        public override string GetInfo() =>
            "Preview in Base assembly. One Arc per orbital Hearth uses 3 MW of spare Beacon power. Adds two habitat levels and one greenhouse level.";

        public override void OnStart(StartState state)
        {
            base.OnStart(state);
            if (part == null) return;
            // Editor duplicates can inherit a transient preview object.
            Transform old = part.transform.Find(MeshName);
            if (old != null && old.gameObject != rotor) Destroy(old.gameObject);
            if (HighLogic.LoadedSceneIsEditor) deployed = false;
            extension = deployed ? 1 : 0;
        }

        [KSPEvent(guiActiveEditor = true, guiName = "Toggle Arc preview")]
        public void TogglePreview()
        {
            if (!HighLogic.LoadedSceneIsEditor) return;
            Preview = !Preview;
            inspectAt = 0;
        }

        [KSPEvent(guiActive = true, guiName = "Deploy / stow Arc")]
        public void ToggleDeployment()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || vessel != FlightGlobals.ActiveVessel ||
                !vessel.IsControllable || vessel.packed || TimeWarp.CurrentRate > 1)
            {
                Tell("Control this station at 1× to deploy or stow.");
                return;
            }
            if (!deployed)
            {
                BasePanel.Invalidate();
                string problem = Blocker(BasePanel.Layout(vessel)) ?? Clearance(vessel.parts, true);
                if (problem != null) { Tell(problem); return; }
            }
            SetExtended(!deployed);
        }

        private static void Tell(string message)
        {
            ScreenMessages.PostScreenMessage("Farbound Arc | " + message, 5f, ScreenMessageStyle.UPPER_CENTER);
        }

        private void SetExtended(bool value)
        {
            deployed = value;
            powerAt = 0;
            BasePanel.Invalidate();
        }

        private string Blocker(BaseLayout layout)
        {
            if (!BasePanel.StableOrbit(vessel)) return "Reach a stable orbit clear of the atmosphere.";
            if (layout.Hearths < 1) return "Connect to a Hearth.";
            if (layout.Deployed > (deployed ? 1 : 0)) return "Stow the other connected Arc.";
            if (!layout.Spinning && layout.Available - layout.Used < BaseLayout.ArcPower)
                return "Provide 3 MW of spare Beacon power.";
            return null;
        }

        internal string Report(BaseLayout layout, bool editor)
        {
            if (editor) return Clearance(EditorLogic.fetch.ship.parts, false) ?? "No attached obstruction detected.";
            string status = Blocker(layout) ?? Clearance(vessel.parts, false);
            if (status != null) return status;
            return deployed ? "Powered    " + rpm.ToString("N1") + " rpm" : "Stowed    Ready to deploy";
        }

        private string Clearance(List<Part> parts, bool force)
        {
            if (!force && parts.Count == count && Time.realtimeSinceStartup < inspectAt) return obstruction;
            count = parts.Count;
            inspectAt = Time.realtimeSinceStartup + 0.75f;
            obstruction = null;
            Matrix4x4 local = part.transform.worldToLocalMatrix;
            foreach (Part other in parts)
            {
                if (other == null || other == part) continue;
                bool shape = false, hit = false;
                Collider[] colliders = other.GetPartColliders();
                if (colliders != null)
                    foreach (Collider col in colliders)
                    {
                        if (col == null || !col.enabled || col.isTrigger) continue;
                        shape = true;
                        var box = col as BoxCollider;
                        var mesh = col as MeshCollider;
                        if (box != null)
                            hit = Overlap(local * col.transform.localToWorldMatrix, new Bounds(box.center, box.size));
                        else if (mesh != null && mesh.sharedMesh != null)
                            hit = Overlap(local * col.transform.localToWorldMatrix, mesh.sharedMesh.bounds);
                        else hit = Overlap(local, col.bounds);
                        if (hit) break;
                    }
                if (!shape)
                    hit = Overlap(local, new Bounds(other.transform.position, Vector3.one * 0.25f));
                if (!hit) continue;
                obstruction = "Check clearance near " + (other.partInfo != null ? other.partInfo.title : "an attached part") + ".";
                break;
            }
            return obstruction;
        }

        private static bool Overlap(Matrix4x4 local, Bounds bounds)
        {
            Vector3 center = local.MultiplyPoint3x4(bounds.center);
            Vector3 h = bounds.extents;
            double x = Mathf.Abs(local.m00) * h.x + Mathf.Abs(local.m01) * h.y + Mathf.Abs(local.m02) * h.z;
            double y = Mathf.Abs(local.m10) * h.x + Mathf.Abs(local.m11) * h.y + Mathf.Abs(local.m12) * h.z;
            double z = Mathf.Abs(local.m20) * h.x + Mathf.Abs(local.m21) * h.y + Mathf.Abs(local.m22) * h.z;
            return ArcGeometry.Overlaps(center.x, center.y, center.z, x, y, z);
        }

        private void Update()
        {
            bool editor = HighLogic.LoadedSceneIsEditor;
            if (part == null || (!editor && (!HighLogic.LoadedSceneIsFlight || vessel == null ||
                !FlightGlobals.ready || !vessel.loaded))) return;

            if (!editor && deployed && Time.realtimeSinceStartup >= powerAt)
            {
                powerAt = Time.realtimeSinceStartup + 0.5f;
                powered = BasePanel.Layout(vessel).Spinning;
                if (!vessel.packed && (vessel.LandedOrSplashed || vessel.situation == Vessel.Situations.PRELAUNCH ||
                    (vessel.mainBody != null && vessel.altitude < vessel.mainBody.atmosphereDepth) ||
                    Clearance(vessel.parts, false) != null))
                {
                    SetExtended(false);
                    if (vessel == FlightGlobals.ActiveVessel) Tell("Stowed after clearance or flight conditions changed.");
                }
            }

            bool open = editor ? Preview : deployed;
            if (!open && extension <= 0)
            {
                if (rotor != null && rotor.activeSelf) rotor.SetActive(false);
                return;
            }
            if (rotor == null && !BuildRotor()) return;
            if (!rotor.activeSelf) rotor.SetActive(true);

            // Visual rates are bounded at high time warp. The actual colony bonus
            // uses the deployed flag and live power allocation, including when unloaded.
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            extension = Mathf.MoveTowards(extension, open ? 1 : 0, dt / (editor ? 0.6f : 4f));
            float radius = Mathf.SmoothStep(0.12f, 1, extension);
            bool spinning = open && extension >= 1 && (editor || powered);
            rpm = Mathf.MoveTowards(rpm, spinning ? (float)ArcGeometry.Rpm : 0, dt * 2);
            angle = (angle + 6 * rpm * dt) % 360;
            rotor.transform.localScale = new Vector3(radius, 1, radius);
            rotor.transform.localRotation = Quaternion.AngleAxis(angle, Vector3.up);
        }

        private bool BuildRotor()
        {
            Shader shader = Shader.Find("KSP/Diffuse") ?? Shader.Find("Standard");
            if (shader == null)
            {
                enabled = false;
                Debug.LogWarning("[Farbound] No compatible shader for Arc geometry.");
                return false;
            }
            Color[] palette =
            {
                new Color(.91f, .93f, .92f), new Color(.055f, .09f, .13f), new Color(.33f, .40f, .45f),
                new Color(.06f, .52f, .56f), new Color(1, .64f, .14f), new Color(.42f, .84f, .97f)
            };
            colors = new Texture2D(palette.Length, 1, TextureFormat.RGBA32, false);
            colors.filterMode = FilterMode.Point;
            colors.wrapMode = TextureWrapMode.Clamp;
            colors.SetPixels(palette);
            colors.Apply(false, true);
            finish = new Material(shader) { mainTexture = colors };
            var faces = ArcGeometry.Build();
            var vertices = new List<Vector3>(faces.Count * 4);
            var uv = new List<Vector2>(faces.Count * 4);
            var indices = new List<int>(faces.Count * 6);
            foreach (ArcFace face in faces)
            {
                int start = vertices.Count;
                vertices.Add(Position(face.A));
                vertices.Add(Position(face.B));
                vertices.Add(Position(face.C));
                vertices.Add(Position(face.D));
                for (int i = 0; i < 4; i++) uv.Add(new Vector2((face.Paint + .5f) / palette.Length, .5f));
                indices.Add(start); indices.Add(start + 1); indices.Add(start + 2);
                indices.Add(start); indices.Add(start + 2); indices.Add(start + 3);
            }
            shell = new Mesh { name = MeshName };
            shell.SetVertices(vertices);
            shell.SetTriangles(indices, 0);
            shell.SetUVs(0, uv);
            shell.RecalculateNormals();
            shell.RecalculateBounds();
            rotor = new GameObject(MeshName) { layer = part.gameObject.layer };
            rotor.transform.SetParent(part.transform, false);
            rotor.AddComponent<MeshFilter>().sharedMesh = shell;
            rotor.AddComponent<MeshRenderer>().sharedMaterial = finish;
            return true;
        }

        private static Vector3 Position(ArcPoint p) => new Vector3((float)p.X, (float)p.Y, (float)p.Z);

        private void OnDestroy()
        {
            if (rotor != null) Destroy(rotor);
            if (shell != null) Destroy(shell);
            if (finish != null) Destroy(finish);
            if (colors != null) Destroy(colors);
        }
    }
}
