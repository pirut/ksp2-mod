using System.Collections.Generic;
using UnityEngine;

namespace Farbound
{
    public sealed class FarboundWing : PartModule, IPartMassModifier, IPartCostModifier
    {
        [KSPField(isPersistant = true)] public float span = 4;
        [KSPField(isPersistant = true)] public float rootChord = 2.5f;
        [KSPField(isPersistant = true)] public float tipChord = 1;
        [KSPField(isPersistant = true)] public float setback = 1.5f;
        [KSPField(isPersistant = true)] public float depth = .2f;

        private Mesh skin, hull;
        private Material finish;
        private Texture2D atlas;
        private MeshFilter filter;
        private MeshCollider hitbox;
        private ModuleLiftingSurface surface;
        internal bool Ready => filter != null && hitbox != null && surface != null;
        internal WingPlan Plan => new WingPlan(span, rootChord, tipChord, setback, depth);

        [KSPEvent(guiActiveEditor = true, guiName = "Shape wing in Workshop")]
        public void SelectWing()
        {
            WorkshopPanel.Select(part, true);
        }

        public override string GetInfo()
        {
            return "Adjust the airfoil in Farbound's Workshop. Span 0.5–12 m. Lift, mass and cost follow the chosen shape.";
        }

        public float GetModuleMass(float defaultMass, ModifierStagingSituation sit) => Plan.Mass - defaultMass;
        public float GetModuleCost(float defaultCost, ModifierStagingSituation sit) => Plan.Cost - defaultCost;
        public ModifierChangeWhen GetModuleMassChangeWhen() => ModifierChangeWhen.FIXED;
        public ModifierChangeWhen GetModuleCostChangeWhen() => ModifierChangeWhen.FIXED;

        public override void OnStart(StartState state)
        {
            base.OnStart(state);
            if (!HighLogic.LoadedSceneIsEditor && !HighLogic.LoadedSceneIsFlight) return;

            surface = part.FindModuleImplementing<ModuleLiftingSurface>();
            foreach (MeshFilter mesh in part.FindModelComponents<MeshFilter>())
            {
                if (mesh.GetComponent<MeshRenderer>() == null) continue;
                filter = mesh;
                break;
            }
            hitbox = part.FindModelComponent<MeshCollider>();
            if (!Ready)
            {
                Debug.LogWarning("[Farbound] Spar needs its stock mesh, collider and ModuleLiftingSurface. Shape editing unavailable.");
                return;
            }

            // Never modify a prefab's shared assets, including those cloned via symmetry.
            skin = new Mesh { name = "SP-4 shell" };
            hull = new Mesh { name = "SP-4 hull" };
            Material source = filter.GetComponent<MeshRenderer>().sharedMaterial;
            Shader shader = Shader.Find("KSP/Diffuse");
            if (shader == null && source != null) shader = source.shader;
            if (shader != null)
            {
                atlas = new Texture2D(4, 1, TextureFormat.RGBA32, false);
                atlas.filterMode = FilterMode.Point;
                atlas.wrapMode = TextureWrapMode.Clamp;
                atlas.SetPixels(new[] { new Color(.94f, .95f, .95f), new Color(.13f, .17f, .2f),
                    new Color(.51f, .55f, .58f), new Color(.98f, .57f, .23f) });
                atlas.Apply(false, true);
                finish = new Material(shader) { mainTexture = atlas };
                filter.GetComponent<MeshRenderer>().sharedMaterial = finish;
            }
            Apply(Plan);
        }

        internal void Apply(WingPlan plan)
        {
            if (!Ready) return;
            span = plan.Span;
            rootChord = plan.Root;
            tipChord = plan.Tip;
            setback = plan.Setback;
            depth = plan.Depth;
            Fill(skin, plan, filter.transform, false);
            filter.sharedMesh = skin;
            // PhysX only needs the end profiles. Disconnect first to force a recook.
            hitbox.sharedMesh = null;
            Fill(hull, plan, hitbox.transform, true);
            hitbox.convex = true;
            hitbox.sharedMesh = hull;
            surface.deflectionLiftCoeff = plan.Lift;
            Vector3 centroid = new Vector3(plan.CenterX, plan.CenterY, 0);
            part.CoMOffset = centroid;
            part.CoLOffset = centroid;
            part.CoPOffset = centroid;
            part.UpdateMass();
        }

        private void Fill(Mesh mesh, WingPlan plan, Transform target, bool collision)
        {
            Matrix4x4 matrix = target.worldToLocalMatrix * part.transform.localToWorldMatrix;
            bool reverse = matrix.determinant < 0;
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            foreach (WingPlan.Triangle face in plan.Skin(collision))
            {
                int first = vertices.Count;
                vertices.Add(matrix.MultiplyPoint3x4(new Vector3(face.A.X, face.A.Y, face.A.Z)));
                vertices.Add(matrix.MultiplyPoint3x4(new Vector3(face.B.X, face.B.Y, face.B.Z)));
                vertices.Add(matrix.MultiplyPoint3x4(new Vector3(face.C.X, face.C.Y, face.C.Z)));
                triangles.Add(first);
                triangles.Add(first + (reverse ? 2 : 1));
                triangles.Add(first + (reverse ? 1 : 2));
                if (collision) continue;
                var color = new Vector2((face.Paint + .5f) / 4, .5f);
                uv.Add(color);
                uv.Add(color);
                uv.Add(color);
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            if (!collision) mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            if (!collision) mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        private void OnDestroy()
        {
            if (skin != null) Destroy(skin);
            if (hull != null) Destroy(hull);
            if (finish != null) Destroy(finish);
            if (atlas != null) Destroy(atlas);
        }
    }
}
