using System;
using System.Linq;
using UnityEngine;

namespace Farbound
{
    // Let the stock editor handle part placement and undo. A click requests
    // one stock part. Never replace the current ship, change staging or launch.
    internal static class StarterStack
    {
        private static readonly string[] Parts = { "mk1pod.v2", "parachuteSingle", "solidBooster.sm.v2" };
        private static readonly string[] Steps =
        {
            "Place the command pod in the empty VAB.",
            "Snap the parachute to the green top node of the pod.",
            "Snap the booster to the bottom of the pod."
        };

        internal static void Draw(Expedition log)
        {
            if (log.Practice != PracticeStep.Armed && log.Practice != PracticeStep.Off) return;
            if (!HighLogic.LoadedSceneIsEditor || EditorDriver.editorFacility != EditorFacility.VAB)
            {
                if (log.Practice == PracticeStep.Armed)
                {
                    FlightWorkshop.Stack(0);
                    GUILayout.Label("Open this lesson inside an empty VAB for help placing each stock part.");
                }
                return;
            }
            var editor = EditorLogic.fetch;
            if (editor == null || editor.ship == null || !editor.FSMStarted) return;
            var ship = editor.ship;
            var pod = ship.parts.Find(p => Named(p, 0));
            if (ship.Count > 0 && (pod == null || ship.Count > 3 ||
                ship.parts.Any(p => p == null || p.partInfo == null || !Parts.Contains(p.partInfo.name)))) return;
            var chute = pod == null ? null : pod.FindAttachNode("top")?.attachedPart;
            var motor = pod == null ? null : pod.FindAttachNode("bottom")?.attachedPart;
            int step = pod == null ? 0 : !Named(chute, 1) ? 1 : !Named(motor, 2) ? 2 : 3;
            FlightWorkshop.Stack(step);
            if (step == 3)
            {
                GUILayout.Label(motor.inverseStage > chute.inverseStage ?
                    "Pod, chute and motor connected. Staging order looks good. Check for a pilot in Crew before launch." :
                    "Drag the booster into a higher numbered stage so it fires before the parachute.");
                return;
            }
            if (EditorLogic.SelectedPart != null) { GUILayout.Label(Steps[step]); return; }
            if (editor.editorScreen != EditorScreen.Parts || editor.EditorConstructionMode != ConstructionMode.Place)
            { GUILayout.Label("Choose the Parts tab and the Place tool."); return; }
            if ((step == 1 && chute != null) || (step == 2 && motor != null) || ship.parts.Any(p => Named(p, step)))
            { GUILayout.Label("Check the attachment nodes. The chute belongs on top and the Flea goes underneath."); return; }
            var part = PartLoader.getPartInfoByName(Parts[step]);
            if (part == null || part.partPrefab == null)
            { GUILayout.Label("This starter design needs all three stock parts. An alternative crew pod and chute can also complete practice."); return; }
            if (HighLogic.CurrentGame.Mode != Game.Modes.SANDBOX &&
                (ResearchAndDevelopment.Instance == null || !ResearchAndDevelopment.PartTechAvailable(part) ||
                    HighLogic.CurrentGame.Mode == Game.Modes.CAREER && !ResearchAndDevelopment.PartModelPurchased(part)))
            { GUILayout.Label("Unlock and purchase " + part.title + " before placing it."); return; }
            GUILayout.Label(Steps[step]);
            if (GUILayout.Button("Pick up " + part.title))
            {
                try { editor.OnPartListIconTap(part); }
                catch (Exception e)
                {
                    Debug.LogWarning("[Farbound] Stock part selection declined. " + e.Message);
                    FarboundExpeditionScenario.Current.Message = "Select " + part.title + " from the stock parts list.";
                }
            }
        }

        private static bool Named(Part part, int i)
        {
            return part != null && part.partInfo != null && part.partInfo.name == Parts[i];
        }
    }
}
