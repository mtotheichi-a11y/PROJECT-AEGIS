using UnityEngine;

namespace AEGIS.Graphics
{
    /// <summary>
    /// Setzt Accent-Farbe und Outline-Breite auf allen Renderern des Chars,
    /// ohne Materialien zu kopieren (MaterialPropertyBlock). Bestehende
    /// Materialien und Texturen bleiben unveraendert.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AegisCharacterGraphics : MonoBehaviour
    {
        [Tooltip("Accent-Farbe des Chars, z. B. Viki #6cc6d8")]
        public Color accentColor = new Color(0.42f, 0.78f, 0.85f);
        [Range(0f, 2f)] public float accentStrength = 0.6f;
        [Range(0f, 2f)] public float rimStrength = 0.7f;
        [Tooltip("Outline-Breite in Metern (nur wirksam mit Outline-Material-Slot)")]
        [Range(0f, 0.02f)] public float outlineWidth = 0.0035f;
        public bool applyOnEnable = true;

        private static readonly int AccentColorId = Shader.PropertyToID("_AccentColor");
        private static readonly int AccentStrengthId = Shader.PropertyToID("_AccentStrength");
        private static readonly int RimStrengthId = Shader.PropertyToID("_RimStrength");
        private static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");

        private void OnEnable()
        {
            if (applyOnEnable) Apply();
        }

        [ContextMenu("Accent anwenden")]
        public void Apply()
        {
            var block = new MaterialPropertyBlock();
            foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                renderer.receiveShadows = true;
                Material[] mats = renderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    renderer.GetPropertyBlock(block, i);
                    if (mats[i].HasProperty(AccentColorId)) block.SetColor(AccentColorId, accentColor);
                    if (mats[i].HasProperty(AccentStrengthId)) block.SetFloat(AccentStrengthId, accentStrength);
                    if (mats[i].HasProperty(RimStrengthId)) block.SetFloat(RimStrengthId, rimStrength);
                    if (mats[i].HasProperty(OutlineWidthId)) block.SetFloat(OutlineWidthId, outlineWidth);
                    renderer.SetPropertyBlock(block, i);
                }
            }
        }
    }
}
