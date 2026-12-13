using System.Collections.Generic;
using UnityEngine;

namespace Farbound
{
    public sealed class FarboundFinish : PartModule
    {
        // -1 means untouched. A single packed RGB integer is culture-independent in .craft files.
        [KSPField(isPersistant = true)] public int tint = -1;
        private Dictionary<Renderer, Color> originals;
        private bool subscribed;

        [KSPEvent(guiActiveEditor = true, guiName = "Paint in Workshop")]
        public void SelectPaint()
        {
            WorkshopPanel.Select(part, false);
        }

        public override void OnStartFinished(StartState state)
        {
            base.OnStartFinished(state);
            if ((HighLogic.LoadedSceneIsEditor || HighLogic.LoadedSceneIsFlight) && tint >= 0)
                SetTint(tint);
        }

        internal static Color Swatch(int rgb)
        {
            return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }

        // Avoid renderer.material and never mutate a shared part or variant material.
        // Particle systems, line renderers and transparent effects are left alone.
        internal bool SetTint(int rgb, bool newVariant = false)
        {
            if (rgb < 0 && tint < 0) return false;
            FarboundWing spar = part.FindModuleImplementing<FarboundWing>();
            if (spar != null && spar.SetPaint(rgb, spar.accent))
            {
                tint = rgb;
                return true;
            }
            if (originals == null) originals = new Dictionary<Renderer, Color>();
            bool changed = false;
            var block = new MaterialPropertyBlock();
            foreach (Renderer renderer in part.FindModelComponents<Renderer>())
            {
                if (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer)) continue;
                Material material = renderer.sharedMaterial;
                if (material == null || !material.HasProperty("_Color") || material.renderQueue >= 3000) continue;
                renderer.GetPropertyBlock(block);
                Color original;
                if (newVariant || !originals.TryGetValue(renderer, out original))
                {
                    if (rgb < 0) continue;
                    original = newVariant ? material.GetColor("_Color") : block.GetColor("_Color");
                    if (original == Color.clear) original = material.GetColor("_Color");
                    originals[renderer] = original;
                }
                block.SetColor("_Color", rgb < 0 ? original : original * Swatch(rgb));
                renderer.SetPropertyBlock(block);
                changed = true;
            }
            if (changed || rgb < 0) tint = rgb;
            if (rgb < 0)
            {
                originals.Clear();
                Unsubscribe();
            }
            else if (changed && HighLogic.LoadedSceneIsEditor && !subscribed)
            {
                GameEvents.onEditorVariantApplied.Add(OnVariant);
                subscribed = true;
            }
            return changed;
        }

        private void OnVariant(Part target, PartVariant variant)
        {
            if (target != part || tint < 0) return;
            SetTint(tint, true);
        }

        private void Unsubscribe()
        {
            if (!subscribed) return;
            GameEvents.onEditorVariantApplied.Remove(OnVariant);
            subscribed = false;
        }

        private void OnDestroy()
        {
            Unsubscribe();
        }
    }
}
