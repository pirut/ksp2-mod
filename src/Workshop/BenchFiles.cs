using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Farbound
{
    // Workspaces append named revisions. Replacing the active ship requires a
    // separate explicit action and successful workspace and recovery saves.
    public static partial class WorkshopPanel
    {
        private static string workspace = "Expedition";
        private static string[] saves;
        private static int chosenSave;

        private static string BenchFolder()
        {
            string folder = HighLogic.SaveFolder;
            if (string.IsNullOrWhiteSpace(folder) || Path.GetFileName(folder) != folder ||
                folder == "." || folder == "..") throw new InvalidOperationException("No active campaign folder.");
            return Path.Combine(KSPUtil.ApplicationRootPath, "saves", folder, "Ships", "Farbound-workspaces");
        }

        private static void RefreshFiles()
        {
            saves = new string[0];
            chosenSave = 0;
            string directory = BenchFolder();
            if (!Directory.Exists(directory)) return;
            saves = Directory.GetFiles(directory, "FB-*.cfg");
            Array.Sort(saves, StringComparer.OrdinalIgnoreCase);
        }

        private static void SaveBench()
        {
            string title = workspace.Trim();
            if (!BenchRules.ValidTitle(title))
            {
                note = "Use a workspace name with letters, digits, spaces, hyphens or underscores.";
                return;
            }
            if (!BenchRules.ValidTitle(agency))
            {
                note = "Use letters, digits, spaces, hyphens or underscores in the Paint agency name.";
                return;
            }
            string path = WriteSet(title, cards, launchChoice);
            RefreshFiles();
            chosenSave = Math.Max(0, Array.IndexOf(saves, path));
            note = "Saved " + cards.Count + " assemblies to " + Path.GetFileName(path);
        }

        private static string WriteSet(string title, List<AssemblyCard> items, AssemblyCard launch)
        {
            string directory = BenchFolder();
            if (!BenchRules.ValidTitle(title)) throw new InvalidDataException("Please enter a valid workspace name.");
            var file = new ConfigNode();
            ConfigNode set = file.AddNode("FARBOUND_WORKSPACE");
            set.AddValue("format", "1");
            set.AddValue("launch", items.IndexOf(launch));
            if (BenchRules.ValidTitle(agency)) set.AddValue("agency", agency.Trim());
            set.AddValue("livery", livery);
            set.AddValue("trim", trim);
            if (FlagTexture(insignia) != null) set.AddValue("flag", insignia);
            foreach (AssemblyCard card in items)
            {
                ConfigNode node = set.AddNode("CARD");
                node.AddValue("mass", card.Mass.ToString("R", CultureInfo.InvariantCulture));
                node.AddNode("CRAFT", card.Design.CreateCopy());
            }
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "FB-" + title + ".cfg");
            for (int version = 2; File.Exists(path); ++version)
                path = Path.Combine(directory, "FB-" + title + "-" + version + ".cfg");
            string pending = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".pending");
            try
            {
                if (!file.Save(pending)) throw new IOException("KSP could not write the assembly set.");
                // Confirm KSP can parse the serialized designs before a launch
                // handoff is allowed to replace the active editor state.
                ConfigNode[] stored = ReadSet(pending).GetNodes("CARD");
                if (stored.Length != items.Count) throw new InvalidDataException("Incomplete workspace write.");
                for (int i = 0; i < stored.Length; ++i)
                {
                    AssemblyCard roundTrip = ReadCard(stored[i]);
                    if (roundTrip.Parts != items[i].Parts || roundTrip.Mass != items[i].Mass)
                        throw new InvalidDataException("Assembly failed workspace verification.");
                }
                File.Move(pending, path); // Never overwrite an earlier revision.
            }
            finally
            {
                if (File.Exists(pending)) File.Delete(pending);
            }
            return path;
        }

        private static int LoadBrush(string text, int fallback)
        {
            int value;
            return int.TryParse(text, out value) && value >= 0 && value <= 0xFFFFFF ? value : fallback;
        }

        private static void PrepareLaunch(ShipConstruct ship)
        {
            if (launchChoice == null || EditorLogic.SelectedPart != null || session.disallowSave) return;
            ConfigNode design = launchChoice.Design.CreateCopy();
            string facility = design.GetValue("type");
            if (facility != EditorDriver.editorFacility.ToString())
                throw new InvalidDataException("Open this workspace in the original editor (" + facility + ") to prepare this craft.");
            Template(design);
            string stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            string saved = WriteSet(BenchRules.ValidTitle(workspace.Trim()) ? workspace.Trim() : "Bench-" + stamp,
                cards, launchChoice);
            if (ship.Count > 0)
            {
                AssemblyCard old = Snapshot(ship);
                WriteSet("Recovery-" + stamp, new List<AssemblyCard> { old }, old);
            }
            RefreshFiles();
            chosenSave = Math.Max(0, Array.IndexOf(saves, saved));
            // Never overwrite a stock craft file. Normalize the embedded CRAFT
            // wrapper to an ordinary .craft root and check it again from disk.
            design.name = string.Empty;
            string path = Path.Combine(BenchFolder(), Guid.NewGuid().ToString("N") + ".craft");
            if (!design.Save(path)) throw new IOException("Could not write the prepared assembly.");
            Template(ConfigNode.Load(path));
            note = "Review crew, symmetry and staging before using KSP's Launch. Recovery cards are in the saved workspace list.";
            EditorLogic.LoadShipFromFile(path);
        }

        private static ConfigNode ReadSet(string path)
        {
            if (!File.Exists(path)) throw new InvalidDataException("This workspace is missing. Refresh the list.");
            ConfigNode root = ConfigNode.Load(path);
            ConfigNode set = root == null ? null : root.GetNode("FARBOUND_WORKSPACE");
            if (set == null || set.GetValue("format") != "1")
                throw new InvalidDataException("Unrecognized workspace format.");
            return set;
        }

        private static AssemblyCard ReadCard(ConfigNode card)
        {
            float mass;
            if (!float.TryParse(card.GetValue("mass"), NumberStyles.Float, CultureInfo.InvariantCulture, out mass)
                || !(mass > 0 && mass < 1e9f)) throw new InvalidDataException("Invalid assembly mass.");
            return FromDesign(card.GetNode("CRAFT"), mass);
        }

        private static void AppendBench(string path)
        {
            ConfigNode set = ReadSet(path);
            ConfigNode[] stored = set.GetNodes("CARD");
            if (stored.Length < 1 || stored.Length > 6 || cards.Count + stored.Length > 6)
            {
                note = "This workspace needs " + stored.Length + " free slots. Unpin cards to make room.";
                return;
            }
            var incoming = new List<AssemblyCard>();
            foreach (ConfigNode card in stored) incoming.Add(ReadCard(card));
            int saved;
            if (!int.TryParse(set.GetValue("launch"), out saved)) saved = 0;
            ChooseCard(BenchRules.SavedChoice(saved, incoming.Count, cards.Count));
            if (cards.Count == 0)
            {
                string title = set.GetValue("agency");
                if (BenchRules.ValidTitle(title)) agency = title;
                livery = LoadBrush(set.GetValue("livery"), livery);
                trim = LoadBrush(set.GetValue("trim"), trim);
                insignia = set.GetValue("flag");
                workspace = Path.GetFileNameWithoutExtension(path).Substring(3);
            }
            cards.AddRange(incoming);
            if (launchChoice == null) launchChoice = cards[selectedCard];
            note = "Added " + incoming.Count + " pinned assemblies. The current craft is unchanged.";
        }

        private static void WorkspaceControls()
        {
            GUILayout.BeginVertical(GUI.skin.box);
            try
            {
                if (saves == null) RefreshFiles();
                GUILayout.BeginHorizontal();
                GUI.SetNextControlName("FarboundInputWorkspace");
                workspace = GUILayout.TextField(workspace, 36, GUILayout.Width(186));
                bool save = cards.Count > 0 && GUILayout.Button("Save workspace");
                bool refresh = GUILayout.Button("Refresh");
                GUILayout.EndHorizontal();
                if (save) SaveBench();
                else if (refresh) RefreshFiles();
                if (saves.Length == 0) return;
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("<", GUILayout.Width(30))) chosenSave = (chosenSave + saves.Length - 1) % saves.Length;
                GUILayout.Label(Path.GetFileNameWithoutExtension(saves[chosenSave]).Substring(3));
                if (GUILayout.Button(">", GUILayout.Width(30))) chosenSave = (chosenSave + 1) % saves.Length;
                bool load = GUILayout.Button("Add cards");
                GUILayout.EndHorizontal();
                if (load) AppendBench(saves[chosenSave]);
            }
            catch (InvalidDataException e) { note = e.Message; }
            catch (Exception e)
            {
                note = "Workspace could not be opened or saved. Check the KSP log.";
                Debug.LogWarning("[Farbound] Workspace error " + e);
            }
            finally { GUILayout.EndVertical(); }
        }
    }
}
