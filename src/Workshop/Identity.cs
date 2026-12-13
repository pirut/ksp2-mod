using UnityEngine;

namespace Farbound
{
    public static partial class WorkshopPanel
    {
        private static string agency, insignia;
        private static int livery, trim;
        private static bool branding;

        private static string MissionFlag(ShipConstruct ship)
        {
            if (!string.IsNullOrEmpty(ship.missionFlag)) return ship.missionFlag;
            if (!string.IsNullOrEmpty(EditorLogic.FlagURL)) return EditorLogic.FlagURL;
            return HighLogic.CurrentGame.flagURL;
        }

        private static Texture2D FlagTexture(string url)
        {
            if (string.IsNullOrEmpty(url) || GameDatabase.Instance == null || !GameDatabase.Instance.ExistsTexture(url))
                return null;
            return GameDatabase.Instance.GetTexture(url, false);
        }

        private static void Identity(ShipConstruct ship)
        {
            branding = GUILayout.Toggle(branding, "Agency colors and mission flag");
            if (!branding) return;
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.BeginHorizontal();
            Texture2D flag = FlagTexture(insignia ?? MissionFlag(ship));
            if (flag != null) GUILayout.Label(flag, GUILayout.Width(72), GUILayout.Height(46));
            GUILayout.BeginVertical();
            GUI.SetNextControlName("FarboundInputAgency");
            agency = GUILayout.TextField(agency, 36);
            GUILayout.Label("Body #" + livery.ToString("X6") + "   /   Stripe #" + trim.ToString("X6"));
            GUILayout.EndVertical();
            FlagBrowserButton picker = session.flagBrowserButton;
            if (picker != null && picker.button != null && picker.button.IsInteractable() && GUILayout.Button("Pick flag"))
                picker.button.onClick.Invoke();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Brush to body")) livery = brush;
            if (GUILayout.Button("Brush to stripe")) trim = brush;
            if (GUILayout.Button("Use ship flag")) insignia = MissionFlag(ship);
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Apply agency colors and flag to craft"))
            {
                var logo = FlagTexture(insignia);
                if (logo != null)
                {
                    ship.missionFlag = EditorLogic.FlagURL = insignia;
                    if (picker != null) picker.SetFlag(logo);
                }
                int count = 0;
                foreach (Part target in ship.parts)
                {
                    if (target == null) continue;
                    if (logo != null)
                    {
                        target.flagURL = insignia;
                        foreach (FlagDecal decal in target.FindModulesImplementing<FlagDecal>())
                            decal.UpdateFlagTexture();
                    }
                    FarboundFinish coat = target.FindModuleImplementing<FarboundFinish>();
                    if (coat == null || !coat.SetTint(livery)) continue;
                    FarboundWing spar = target.FindModuleImplementing<FarboundWing>();
                    if (spar != null) spar.SetPaint(livery, trim);
                    ++count;
                }
                if (count > 0 || logo != null) RecordChange(ship);
                note = "Applied " + agency + " colors to " + count + " parts." +
                    (logo == null ? " Kept the current flag." : " Updated the mission flag.");
            }
            GUILayout.Label("Use Pick flag, then Use ship flag. Save a workspace in Bench to keep this agency.");
            GUILayout.EndVertical();
        }
    }
}
