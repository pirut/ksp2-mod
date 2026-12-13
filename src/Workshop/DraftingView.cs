using UnityEngine;
using UnityEngine.Rendering;

namespace Farbound
{
    // Render only the current assembly. The stock editor camera, part layers,
    // renderer materials and simultaneous mouse interaction remain untouched.
    internal sealed partial class DraftingView : MonoBehaviour
    {
        private static readonly string[] Faces = { "Front", "Rear", "Left", "Right", "Top", "Below" };
        private static readonly Vector3[] Axes = { Vector3.forward, Vector3.back, Vector3.right,
            Vector3.left, Vector3.down, Vector3.up };
        private const float Aspect = 1.75f;
        private Camera view;
        private RenderTexture film;
        private CommandBuffer drawing;
        private Material blue, pale, amber;
        private Part selected;
        private int face;
        private float zoom = 1, refresh;
        private bool centerSelected;
        private Vector2 size;
        private string error;

        internal static void Draw(ShipConstruct ship)
        {
            EditorLogic editor = EditorLogic.fetch;
            DraftingView panel = editor.GetComponent<DraftingView>();
            if (panel == null) panel = editor.gameObject.AddComponent<DraftingView>();
            panel.Controls(ship);
        }

        private static Material Ink(Shader shader, Color color)
        {
            var material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_ZWrite")) material.SetInt("_ZWrite", 1);
            if (material.HasProperty("_ZTest")) material.SetInt("_ZTest", (int)CompareFunction.LessEqual);
            return material;
        }

        private void Prepare()
        {
            if (view != null || error != null) return;
            Shader shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Hidden/Internal-Colored");
            if (shader == null || !shader.isSupported)
            {
                error = "Orthographic rendering is unavailable with this graphics configuration.";
                return;
            }
            blue = Ink(shader, new Color(.25f, .59f, .68f));
            pale = Ink(shader, new Color(.62f, .85f, .87f));
            amber = Ink(shader, new Color(1, .65f, .2f));
            film = new RenderTexture(896, 512, 24) { hideFlags = HideFlags.HideAndDontSave };
            var obj = new GameObject("Farbound drafting camera") { hideFlags = HideFlags.HideAndDontSave };
            view = obj.AddComponent<Camera>();
            view.enabled = false;
            view.useOcclusionCulling = false;
            view.allowHDR = false;
            view.orthographic = true;
            view.aspect = Aspect;
            view.cullingMask = 0;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(.04f, .08f, .11f);
            view.targetTexture = film;
            drawing = new CommandBuffer { name = "Farbound assembly" };
            view.AddCommandBuffer(CameraEvent.AfterEverything, drawing);
        }

        private void Controls(ShipConstruct ship)
        {
            Prepare();
            if (error != null)
            {
                GUILayout.Label(error);
                return;
            }
            if (selected == null || !ship.Contains(selected))
            {
                selected = ship.parts[0];
                centerSelected = false;
                refresh = 0;
            }
            int next = GUILayout.Toolbar(face, Faces);
            if (next != face) { face = next; refresh = 0; }
            Rect canvas = GUILayoutUtility.GetAspectRect(Aspect, GUILayout.ExpandWidth(true));
            Event e = Event.current;
            if (e.type == EventType.Repaint)
            {
                float now = Time.realtimeSinceStartup;
                if (now >= refresh)
                {
                    try { Render(ship); }
                    catch (System.Exception ex)
                    {
                        drawing.Clear();
                        error = "The orthographic view could not render this craft. Check the KSP log.";
                        Debug.LogException(ex);
                    }
                    refresh = now + .12f;
                }
                GUI.DrawTexture(canvas, film, ScaleMode.StretchToFill, false);
                if (error == null) Overlay(ship, canvas);
            }
            if (e.type == EventType.MouseDown && e.button == 0 && canvas.Contains(e.mousePosition))
            {
                var point = new Vector3((e.mousePosition.x - canvas.x) / canvas.width,
                    1 - (e.mousePosition.y - canvas.y) / canvas.height, 0);
                Ray ray = view.ViewportPointToRay(point);
                float nearest = float.PositiveInfinity;
                foreach (Part p in ship.parts)
                {
                    if (p == null) continue;
                    foreach (Collider collider in p.FindModelComponents<Collider>())
                    {
                        RaycastHit hit;
                        if (!collider.enabled || !collider.Raycast(ray, out hit, nearest)) continue;
                        nearest = hit.distance;
                        selected = p;
                    }
                }
                refresh = 0;
                e.Use();
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Fit craft")) { centerSelected = false; zoom = 1; refresh = 0; }
            if (GUILayout.Button("Focus part")) { centerSelected = true; zoom = 1; refresh = 0; }
            if (GUILayout.Button("Root")) { selected = ship.parts[0]; refresh = 0; }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Zoom   " + zoom.ToString("0.0") + "×", GUILayout.Width(105));
            float scale = GUILayout.HorizontalSlider(zoom, .5f, 6);
            if (scale != zoom) { zoom = scale; refresh = 0; }
            GUILayout.EndHorizontal();
            if (selected == null || selected.partInfo == null) return;
            GUILayout.Label((selected == ship.parts[0] ? "Root    " : "Selected    ") + selected.partInfo.title);
            GUILayout.Label(string.Format("{0} bounds    {1:N2} m wide    {2:N2} m high",
                centerSelected ? "Part" : "Craft", size.x, size.y));
            GUILayout.BeginHorizontal();
            if (selected.FindModuleImplementing<FarboundFinish>() != null && GUILayout.Button("Paint part"))
                WorkshopPanel.Select(selected, false);
            if (selected.FindModuleImplementing<FarboundWing>() != null && GUILayout.Button("Shape wing"))
                WorkshopPanel.Select(selected, true);
            GUILayout.EndHorizontal();
            Inspect(ship);
        }

        private void Render(ShipConstruct ship)
        {
            drawing.Clear();
            Bounds all = new Bounds(), focus = new Bounds();
            bool started = false, targeted = false;
            for (int i = 0; i < ship.parts.Count; i++)
            {
                Part p = ship.parts[i];
                if (p == null) continue;
                Material ink = p == selected ? amber : i % 2 == 0 ? blue : pale;
                foreach (Renderer r in p.FindModelComponents<Renderer>())
                {
                    if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
                    if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                    if (started) all.Encapsulate(r.bounds);
                    else { all = r.bounds; started = true; }
                    if (p == selected)
                    {
                        if (targeted) focus.Encapsulate(r.bounds);
                        else { focus = r.bounds; targeted = true; }
                    }
                    MeshFilter filter = r.GetComponent<MeshFilter>();
                    var skinned = r as SkinnedMeshRenderer;
                    Mesh mesh = filter != null ? filter.sharedMesh : skinned != null ? skinned.sharedMesh : null;
                    if (mesh == null) continue;
                    for (int m = 0; m < mesh.subMeshCount; m++)
                    {
                        if (filter != null) drawing.DrawMesh(mesh, r.transform.localToWorldMatrix, ink, m, 0);
                        else drawing.DrawRenderer(r, ink, m, 0);
                    }
                }
            }
            Bounds frame = centerSelected && targeted ? focus : all;
            Vector3 direction = Axes[face];
            Vector3 up = face == 4 ? Vector3.forward : face == 5 ? Vector3.back : Vector3.up;
            Vector3 right = Vector3.Cross(up, direction);
            size = new Vector2(Mathf.Abs(Vector3.Dot(frame.size, right)), Mathf.Abs(Vector3.Dot(frame.size, up)));
            float distance = all.size.magnitude + 2;
            view.transform.position = frame.center - direction * distance;
            view.transform.rotation = Quaternion.LookRotation(direction, up);
            view.orthographicSize = Mathf.Max(.05f, Mathf.Max(size.y, size.x / Aspect) * .55f / zoom);
            view.nearClipPlane = .01f;
            view.farClipPlane = distance * 2 + 1;
            if (layer == 1) Balance(ship);
            view.Render();
            drawing.Clear();
        }

        private void OnDestroy()
        {
            if (view != null)
            {
                view.RemoveCommandBuffer(CameraEvent.AfterEverything, drawing);
                view.targetTexture = null;
                Destroy(view.gameObject);
            }
            if (drawing != null) drawing.Release();
            if (film != null) { film.Release(); Destroy(film); }
            if (blue != null) Destroy(blue);
            if (pale != null) Destroy(pale);
            if (amber != null) Destroy(amber);
        }
    }
}
