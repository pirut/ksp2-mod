using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Farbound
{
    public static partial class WorkshopPanel
    {
        private static int selectedCard;
        private static AssemblyCard launchChoice;
        private static bool confirmSwitch, confirmReplace;

        private static void ResetBench()
        {
            selectedCard = 0;
            launchChoice = null;
            confirmSwitch = confirmReplace = branding = false;
            agency = "Farbound Airworks";
            livery = 0xDCE9EE;
            trim = 0xF08E3A;
            insignia = null;
        }

        private static ShipTemplate Template(ConfigNode design)
        {
            if (design == null || !design.HasNode("PART")) throw new InvalidDataException("Missing assembly.");
            var template = new ShipTemplate();
            template.LoadShip(design.CreateCopy());
            if (!template.shipPartsUnlocked || template.duplicatedParts || template.rootPartNode == null ||
                template.partCount != design.GetNodes("PART").Length)
                throw new InvalidDataException("Check for unavailable parts, duplicates or a loose root.");
            return template;
        }

        private static AssemblyCard FromDesign(ConfigNode design, float mass)
        {
            ShipTemplate template = Template(design);
            ConfigNode root = template.rootPartNode;
            var available = PartLoader.getPartInfoByName(ShipTemplate.GetPartName(root));
            if (available == null || available.partPrefab == null) throw new InvalidDataException("Unknown root part.");
            Part prefab = available.partPrefab;
            bool stack = false;
            if (prefab.attachRules.stack)
                foreach (AttachNode node in prefab.attachNodes)
                    if (node != null && node.nodeType == AttachNode.NodeType.Stack
                        && BenchRules.Unoccupied(node.id, root.GetValues("attN"))) stack = true;
            return new AssemblyCard
            {
                Name = design.GetValue("ship") ?? "Assembly", Parts = template.partCount, Mass = mass,
                Design = design, Root = available.title, Command = template.isControllable,
                Stack = stack, Surface = prefab.attachRules.srfAttach && prefab.srfAttachNode != null,
                Map = new PreviewMap(design, root.GetValue("part"))
            };
        }

        private static bool HasReceiver(ShipConstruct host, AssemblyCard card)
        {
            foreach (Part p in host.parts)
            {
                if (p == null) continue;
                if (card.Surface && p.attachRules.allowSrfAttach) return true;
                if (!card.Stack || !p.attachRules.allowStack) continue;
                foreach (AttachNode socket in p.attachNodes)
                    if (socket != null && socket.nodeType == AttachNode.NodeType.Stack && socket.attachedPart == null)
                        return true;
            }
            return false;
        }

        private static AssemblyCard Snapshot(ShipConstruct ship)
        {
            if (!ship.AreAllPartsConnected() || !session.AreAllPartsConnected())
                throw new InvalidDataException("Connect all loose parts before taking a snapshot.");
            return FromDesign(ship.SaveShip().CreateCopy(), ship.GetTotalMass());
        }

        private static void Bench(ShipConstruct ship)
        {
            try { BenchActions(ship); }
            catch (InvalidDataException e) { note = e.Message; }
            catch (Exception e)
            {
                note = "Could not prepare that assembly. Check the KSP log and the saved revisions in Bench.";
                Debug.LogWarning("[Farbound] Assembly error " + e);
            }
        }

        private static void BenchActions(ShipConstruct ship)
        {
            WorkspaceControls();
            bool ready = EditorLogic.SelectedPart == null && session.FSMStarted
                && session.editorScreen == EditorScreen.Parts && session.EditorConstructionMode == ConstructionMode.Place;
            bool active = ship.Count > 0;
            if (!ready) GUILayout.Label("Switch to Parts and the Place tool, then finish placing the selected part.");
            GUILayout.BeginHorizontal();
            GUILayout.Label(cards.Count + " / 6 cards    " + agency);
            bool pin = ready && active && cards.Count < 6 && GUILayout.Button("Pin current assembly");
            bool reroot = ready && active && session.toolsUI != null && GUILayout.Button("Re-root tool");
            GUILayout.EndHorizontal();
            if (pin)
            {
                cards.Add(Snapshot(ship));
                ChooseCard(cards.Count - 1);
                if (launchChoice == null) launchChoice = cards[selectedCard];
                note = "Pinned. Save a workspace to keep it, or choose a card below.";
            }
            if (reroot) session.toolsUI.SetMode(ConstructionMode.Root, true);
            if (cards.Count == 0)
            {
                GUILayout.Label("Pin connected designs to compare them, place a copy or choose one to launch.");
                return;
            }
            for (int i = 0; i < cards.Count; i += 3)
            {
                GUILayout.BeginHorizontal();
                for (int j = i; j < i + 3 && j < cards.Count; j++)
                {
                    Rect frame = GUILayoutUtility.GetRect(124, 91, GUILayout.ExpandWidth(true));
                    AssemblyCard item = cards[j];
                    if (GUI.Button(frame, GUIContent.none)) ChooseCard(j);
                    if (Event.current.type != EventType.Repaint) continue;
                    item.Map.Draw(new Rect(frame.x + 4, frame.y + 4, frame.width - 8, frame.height - 35), selectedCard == j);
                    string title = (j + 1) + (item == launchChoice ? " * " : "  ") + item.Name;
                    GUI.Label(new Rect(frame.x + 6, frame.yMax - 29, frame.width - 10, 23), title);
                }
                GUILayout.EndHorizontal();
            }
            AssemblyCard card = cards[selectedCard];
            GUILayout.Label(string.Format("{0}   /   {1} parts    {2:N2} t    Root   {3}", card.Name, card.Parts, card.Mass, card.Root));
            if (!card.Command) GUILayout.Label("No command source reported. Check control before launch.");
            bool accepts = active && HasReceiver(ship, card);
            if (!card.Stack && !card.Surface)
                GUILayout.Label("Root has no spare catalog connector. Re-root the active design before pinning a replacement.");
            else if (active && !accepts)
                GUILayout.Label("No compatible stack or surface receiver on the active craft.");
            GUILayout.BeginHorizontal();
            bool place = ready && accepts && GUILayout.Button("Place copy");
            if (GUILayout.Button("Use as payload"))
            {
                page = 0;
                payload = card.Mass.ToString("0.####", CultureInfo.InvariantCulture);
                note = "Pinned mass only. Enter zero once you attach this assembly.";
            }
            if (card != launchChoice && GUILayout.Button("Choose for launch"))
            {
                launchChoice = card;
                confirmSwitch = confirmReplace = false;
            }
            GUILayout.EndHorizontal();
            if (place)
            {
                if (!session.AreAllPartsConnected()) throw new InvalidDataException("Connect loose parts before adding a copy.");
                session.SpawnTemplate(Template(card.Design));
                note = "Position the copy in KSP. Check symmetry, crew and staging before launch.";
            }
            GUILayout.BeginHorizontal();
            if (ready && active && GUILayout.Button("Update from active"))
            {
                confirmReplace = true;
                confirmSwitch = false;
            }
            if (GUILayout.Button("Unpin"))
            {
                cards.RemoveAt(selectedCard);
                if (card == launchChoice) launchChoice = null;
                ChooseCard(Math.Max(0, selectedCard - 1));
                GUILayout.EndHorizontal();
                return;
            }
            GUILayout.EndHorizontal();
            if (confirmReplace && ready && active)
            {
                GUILayout.Label("Replace the selected snapshot with " + ship.shipName + "? Saved revisions will remain available.");
                GUILayout.BeginHorizontal();
                bool replace = GUILayout.Button("Replace card");
                if (GUILayout.Button("Cancel")) confirmReplace = false;
                GUILayout.EndHorizontal();
                if (replace)
                {
                    AssemblyCard updated = Snapshot(ship);
                    cards[selectedCard] = updated;
                    if (card == launchChoice) launchChoice = updated;
                    confirmReplace = false;
                }
            }
            if (launchChoice == null) return;
            GUILayout.Label("* Launch choice    " + launchChoice.Name);
            if (!ready || session.disallowSave) return;
            if (!confirmSwitch && GUILayout.Button("Prepare launch choice in editor"))
            {
                confirmSwitch = true;
                confirmReplace = false;
            }
            if (!confirmSwitch) return;
            GUILayout.Label("This saves the bench and a recovery copy of the current craft, then loads the chosen card. Review staging and crew before pressing KSP's Launch.");
            GUILayout.BeginHorizontal();
            bool load = GUILayout.Button("Back up and load");
            if (GUILayout.Button("Cancel")) confirmSwitch = false;
            GUILayout.EndHorizontal();
            if (load)
            {
                confirmSwitch = false;
                PrepareLaunch(ship);
            }
        }

        private static void ChooseCard(int index)
        {
            selectedCard = index;
            confirmSwitch = confirmReplace = false;
            note = null;
        }

        // Lightweight assembly diagrams from the pinned part positions. No
        // secondary physics vessels, part initialization or texture files.
        private sealed class PreviewMap
        {
            private readonly Dictionary<string, Vector2> points = new Dictionary<string, Vector2>();
            private readonly List<KeyValuePair<string, string>> links = new List<KeyValuePair<string, string>>();
            private readonly string anchor;
            private readonly Vector2 span, center;

            internal PreviewMap(ConfigNode design, string root)
            {
                anchor = root;
                bool plane = design.GetValue("type") == "SPH";
                Vector2 min = Vector2.zero, max = Vector2.zero;
                foreach (ConfigNode part in design.GetNodes("PART"))
                {
                    string key = part.GetValue("part");
                    if (string.IsNullOrEmpty(key) || !part.HasValue("pos")) continue;
                    Vector3 pos = ConfigNode.ParseVector3(part.GetValue("pos"));
                    Vector2 place = plane ? new Vector2(pos.x + .35f * pos.y, pos.z + .2f * pos.y)
                        : new Vector2(pos.x + .35f * pos.z, -pos.y + .2f * pos.z);
                    if (points.Count == 0) min = max = place;
                    min = Vector2.Min(min, place);
                    max = Vector2.Max(max, place);
                    points[key] = place;
                    foreach (string link in part.GetValues("link")) links.Add(new KeyValuePair<string, string>(key, link));
                }
                span = max - min;
                center = (min + max) / 2;
            }

            internal void Draw(Rect frame, bool selected)
            {
                Color old = GUI.color;
                GUI.color = selected ? new Color(.09f, .31f, .38f) : new Color(.06f, .1f, .14f);
                GUI.DrawTexture(frame, Texture2D.whiteTexture);
                float scale = Mathf.Min((frame.width - 14) / Mathf.Max(.001f, span.x),
                    (frame.height - 14) / Mathf.Max(.001f, span.y));
                GUI.color = new Color(.29f, .62f, .73f);
                Matrix4x4 original = GUI.matrix;
                foreach (var link in links)
                {
                    Vector2 b;
                    if (!points.TryGetValue(link.Value, out b)) continue;
                    Vector2 a = points[link.Key], delta = (b - a) * scale;
                    Vector2 start = frame.center + (a - center) * scale;
                    GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, start);
                    GUI.DrawTexture(new Rect(start.x, start.y - 1, delta.magnitude, 2), Texture2D.whiteTexture);
                    GUI.matrix = original;
                }
                GUI.color = new Color(.7f, .88f, .93f);
                foreach (var p in points)
                {
                    Vector2 at = frame.center + (p.Value - center) * scale;
                    GUI.DrawTexture(new Rect(at.x - 2, at.y - 2, 4, 4), Texture2D.whiteTexture);
                }
                Vector2 root;
                if (anchor != null && points.TryGetValue(anchor, out root))
                {
                    Vector2 at = frame.center + (root - center) * scale;
                    GUI.color = new Color(1, .64f, .23f);
                    GUI.DrawTexture(new Rect(at.x - 3, at.y - 3, 6, 6), Texture2D.whiteTexture);
                }
                GUI.color = old;
            }
        }
    }
}
