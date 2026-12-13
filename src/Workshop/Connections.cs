using System;
using System.Collections.Generic;
using UnityEngine;

namespace Farbound
{
    internal sealed partial class DraftingView
    {
        private static readonly string[] Layers = { "Connections", "Balance", "Clean" };
        private static readonly Color OpenSocket = new Color(.15f, .89f, 1);
        private static readonly Color Attached = new Color(.38f, .94f, .43f);
        private static readonly Color Surface = new Color(.94f, .42f, .84f);
        private static readonly Color Root = new Color(1, .67f, .22f);
        private int layer, socket, firstMatch;
        private readonly List<AttachNode> open = new List<AttachNode>();
        private readonly List<AvailablePart> matches = new List<AvailablePart>();
        private Part inspected;
        private AttachNode lastSocket;
        private string query = "", search;
        private Vector3 wet, dry;
        private float shift, lever;
        private Ray thrust;
        private int powered;

        private static bool Stack(AttachNode n)
        {
            return n != null && n.nodeType == AttachNode.NodeType.Stack;
        }

        private static bool Fits(Part parent, AttachNode node, Part child)
        {
            if (child == null || parent == null) return false;
            if (node == null) return parent.attachRules.allowSrfAttach && child.attachRules.srfAttach
                && child.srfAttachNode != null && child.srfAttachNode.attachedPart == null;
            foreach (AttachNode plug in child.attachNodes)
                if (Stack(plug) && BenchRules.FitsStack(node.size, plug.size, parent.attachRules.allowStack,
                    child.attachRules.stack, node.attachedPart == null, plug.attachedPart == null)) return true;
            return false;
        }

        private static bool Available(AvailablePart part)
        {
            if (part == null || part.partPrefab == null || part.category == PartCategories.none ||
                part.TechHidden || string.IsNullOrEmpty(part.title)) return false;
            if (HighLogic.CurrentGame.Mode == Game.Modes.SANDBOX) return true;
            return ResearchAndDevelopment.PartTechAvailable(part) && ResearchAndDevelopment.PartModelPurchased(part);
        }

        private void Inspect(ShipConstruct ship)
        {
            layer = GUILayout.Toolbar(layer, Layers);
            if (layer == 1)
            {
                GUILayout.Label("Yellow marks loaded mass. White marks dry mass. Green marks initial thrust.");
                GUILayout.Label(string.Format("Dry to loaded center shift   {0:N3} m", shift));
                if (powered >= 0) GUILayout.Label(string.Format("Stage {0} thrust axis misses loaded center by {1:N3} m", powered, lever));
                GUILayout.Label("Part-mass estimate with all resources drained together. Crew, fuel order, lift and control inputs can change the balance.");
                return;
            }
            if (layer == 2)
            {
                GUILayout.Label("Click a visible part to select it. Views use the hangar axes and renderer bounds.");
                return;
            }
            GUILayout.Label("Amber marks the root. Cyan shows open stack nodes, green connected nodes and pink surface joints. White marks the selected socket.");
            if (inspected != selected)
            {
                inspected = selected;
                socket = firstMatch = 0;
                search = null;
            }
            open.Clear();
            if (selected.attachRules.allowStack)
                foreach (AttachNode n in selected.attachNodes)
                    if (Stack(n) && n.attachedPart == null) open.Add(n);
            if (selected.attachRules.allowSrfAttach) open.Add(null);
            if (open.Count == 0)
            {
                GUILayout.Label("No spare attachment points. Select another part in the drawing.");
                return;
            }
            if (socket >= open.Count) socket = 0;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("<", GUILayout.Width(34))) socket = (socket + open.Count - 1) % open.Count;
            if (GUILayout.Button(">", GUILayout.Width(34))) socket = (socket + 1) % open.Count;
            AttachNode target = open[socket];
            GUILayout.Label(target == null ? "Surface mount" : target.id + "   /   Stack size " + target.size);
            GUILayout.EndHorizontal();
            Part held = EditorLogic.SelectedPart;
            if (held != null)
            {
                GUILayout.Label(Fits(selected, target, held) ? "Selected connector fits the held part. Attach in the stock editor."
                    : "No matching connector on the held part. Check for a different stack size or surface mount.");
                return;
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label("Find parts");
            GUI.SetNextControlName("FarboundInputMatch");
            query = GUILayout.TextField(query, 40, GUILayout.Width(218));
            bool refreshList = GUILayout.Button("Refresh");
            GUILayout.EndHorizontal();
            if (search != query || target != lastSocket || refreshList)
            {
                search = query;
                lastSocket = target;
                firstMatch = 0;
                matches.Clear();
                foreach (AvailablePart part in PartLoader.LoadedPartsList)
                {
                    if (!Available(part) || (query.Length > 0 &&
                        part.title.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0 &&
                        part.category.ToString().IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0)) continue;
                    if (Fits(selected, target, part.partPrefab)) matches.Add(part);
                }
                matches.Sort((a, b) => string.Compare(a.title, b.title, StringComparison.OrdinalIgnoreCase));
            }
            const int batch = 5;
            GUILayout.BeginHorizontal();
            GUILayout.Label(matches.Count + " candidates    " + (matches.Count == 0 ? 0 : firstMatch + 1) + "–" +
                Math.Min(firstMatch + batch, matches.Count));
            if (firstMatch > 0 && GUILayout.Button("Previous")) firstMatch -= batch;
            if (firstMatch + batch < matches.Count && GUILayout.Button("Next")) firstMatch += batch;
            GUILayout.EndHorizontal();
            EditorLogic editor = EditorLogic.fetch;
            bool ready = editor.FSMStarted && editor.editorScreen == EditorScreen.Parts
                && editor.EditorConstructionMode == ConstructionMode.Place;
            if (!ready) GUILayout.Label("Switch to Parts and the Place tool to pick up a suggestion.");
            for (int i = firstMatch; i < Math.Min(firstMatch + batch, matches.Count); i++)
            {
                AvailablePart match = matches[i];
                GUILayout.BeginHorizontal();
                GUILayout.Label(match.title);
                bool place = ready && GUILayout.Button("Place", GUILayout.Width(70));
                GUILayout.EndHorizontal();
                if (place && EditorLogic.SelectedPart == null && ship.Contains(selected)
                    && Available(match) && Fits(selected, target, match.partPrefab))
                    editor.OnPartListIconTap(match);
            }
            GUILayout.Label("Based on catalog connectors. KSP checks fit at placement. Check clearance, variants and fuel flow.");
        }

        private Vector2 Project(Rect frame, Vector3 point)
        {
            Vector3 v = view.WorldToViewportPoint(point);
            return new Vector2(frame.x + v.x * frame.width, frame.yMax - v.y * frame.height);
        }

        private void Mark(Rect frame, Vector3 point, Color color, float size, bool ring = false)
        {
            Vector2 at = Project(frame, point);
            if (!frame.Contains(at)) return;
            Rect box = new Rect(at.x - size, at.y - size, size * 2, size * 2);
            GUI.color = color;
            if (!ring) GUI.DrawTexture(box, Texture2D.whiteTexture);
            else
            {
                GUI.DrawTexture(new Rect(box.x, box.y, box.width, 1), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(box.x, box.yMax, box.width + 1, 1), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(box.x, box.y, 1, box.height), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(box.xMax, box.y, 1, box.height), Texture2D.whiteTexture);
            }
        }

        private void Overlay(ShipConstruct ship, Rect frame)
        {
            if (layer == 2 || ship.Count == 0) return;
            Color old = GUI.color;
            try
            {
                if (layer == 1)
                {
                    Mark(frame, wet, Color.yellow, 5);
                    Mark(frame, dry, Color.white, 7, true);
                    if (powered >= 0)
                    {
                        float distance = Vector3.Dot(wet - thrust.origin, thrust.direction);
                        for (int i = 0; i <= 24; i++)
                            Mark(frame, thrust.GetPoint(distance * i / 24), Attached, 1.5f);
                        Mark(frame, thrust.origin, Attached, 4);
                    }
                    return;
                }
                Part held = EditorLogic.SelectedPart;
                foreach (Part p in ship.parts)
                {
                    if (p == null) continue;
                    foreach (AttachNode n in p.attachNodes)
                    {
                        if (!Stack(n)) continue;
                        Vector3 position = p.transform.TransformPoint(n.position);
                        Mark(frame, position, n.attachedPart != null ? Attached : OpenSocket, 3);
                        if (p == selected && n == lastSocket) Mark(frame, position, Color.white, 6, true);
                        if (held != null && Fits(p, n, held)) Mark(frame, position, Root, 8, true);
                    }
                    if (p.parent != null && p.attachMode == AttachModes.SRF_ATTACH && p.srfAttachNode != null)
                        Mark(frame, p.transform.TransformPoint(p.srfAttachNode.position), Surface, 3);
                }
                Mark(frame, ship.parts[0].transform.position, Root, 9, true);
            }
            finally { GUI.color = old; }
        }

        private void Balance(ShipConstruct ship)
        {
            wet = dry = Vector3.zero;
            float wetTotal = 0, dryTotal = 0;
            foreach (Part part in ship.parts)
            {
                if (part == null) continue;
                Vector3 position = part.transform.TransformPoint(part.CoMOffset);
                float bare = Mathf.Max(0, part.mass), loaded = bare + Mathf.Max(0, part.GetResourceMass());
                wet += loaded * position;
                dry += bare * position;
                wetTotal += loaded;
                dryTotal += bare;
            }
            if (wetTotal > 0) wet /= wetTotal;
            if (dryTotal > 0) dry /= dryTotal;
            shift = (wet - dry).magnitude;
            powered = -1;
            VesselDeltaV simulation = ship.vesselDeltaV;
            if (simulation == null || !simulation.IsReady || simulation.OperatingStageInfo == null) return;
            foreach (DeltaVStageInfo stage in simulation.OperatingStageInfo)
            {
                if (stage == null || stage.stage <= powered || !(stage.thrustVac > 0)) continue;
                Ray axis = stage.CoTForStage();
                if (!(axis.direction.sqrMagnitude > .001f)) continue;
                powered = stage.stage;
                thrust = axis;
                lever = Vector3.Cross(wet - axis.origin, axis.direction.normalized).magnitude;
            }
        }
    }
}
