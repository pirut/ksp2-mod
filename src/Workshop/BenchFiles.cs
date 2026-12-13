using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Farbound
{
    // Pinned assemblies stay local. Only explicit Save workspace clicks write
    // data. Never load a workspace into the user's current stock ship.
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
            string directory = BenchFolder();
            string title = workspace.Trim();
            if (!BenchRules.ValidTitle(title))
            {
                note = "Use a workspace name with letters, digits, spaces, hyphens or underscores.";
                return;
            }
            var file = new ConfigNode();
            ConfigNode set = file.AddNode("FARBOUND_WORKSPACE");
            set.AddValue("format", "1");
            foreach (AssemblyCard card in cards)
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
                File.Move(pending, path); // Never overwrite an earlier revision.
            }
            finally
            {
                if (File.Exists(pending)) File.Delete(pending);
            }
            RefreshFiles();
            chosenSave = Math.Max(0, Array.IndexOf(saves, path));
            note = "Saved " + cards.Count + " assemblies to " + Path.GetFileName(path);
        }

        private static void AppendBench(string path)
        {
            if (!File.Exists(path)) throw new InvalidDataException("This workspace is missing. Refresh the list.");
            ConfigNode root = ConfigNode.Load(path);
            ConfigNode set = root == null ? null : root.GetNode("FARBOUND_WORKSPACE");
            if (set == null || set.GetValue("format") != "1")
                throw new InvalidDataException("Unrecognized workspace format.");
            ConfigNode[] stored = set.GetNodes("CARD");
            if (stored.Length < 1 || stored.Length > 6 || cards.Count + stored.Length > 6)
            {
                note = "This workspace needs " + stored.Length + " free slots. Unpin cards to make room.";
                return;
            }
            var incoming = new List<AssemblyCard>();
            foreach (ConfigNode card in stored)
            {
                ConfigNode design = card.GetNode("CRAFT");
                float mass;
                if (design == null || !design.HasNode("PART") ||
                    !float.TryParse(card.GetValue("mass"), NumberStyles.Float, CultureInfo.InvariantCulture, out mass) ||
                    !(mass > 0 && mass < 1e9f)) throw new InvalidDataException("Invalid assembly.");
                var template = new ShipTemplate();
                template.LoadShip(design.CreateCopy());
                if (!template.shipPartsUnlocked || template.duplicatedParts || template.rootPartNode == null)
                    throw new InvalidDataException("Assembly has missing, locked or duplicate parts.");
                incoming.Add(new AssemblyCard { Name = design.GetValue("ship") ?? "Assembly", Mass = mass,
                    Design = design, Parts = design.GetNodes("PART").Length });
            }
            cards.AddRange(incoming);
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
