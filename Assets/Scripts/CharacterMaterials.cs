using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadWorld
{
    internal sealed class CharacterMaterials
    {
        [Serializable]
        private sealed class Palette
        {
            public Surface[] materials = null;
        }

        [Serializable]
        private sealed class Surface
        {
            public string name = "", texture = "", alpha = "";
            public float cutoff = .5f, smoothness = .2f, metallic = 0;
            public float[] tint = null, scale = null, offset = null;
            public bool doubleSided = false;
        }

        private readonly Dictionary<string, Dictionary<string, Material>> cached = new();

        public void Apply(GameObject model, string character)
        {
            string folder = "CharacterTextures/" + character + "_refined/";
            if (!cached.TryGetValue(character, out var palette))
            {
                palette = new Dictionary<string, Material>();
                cached.Add(character, palette);
                TextAsset recipe = Resources.Load<TextAsset>(folder + "materials");
                if (!recipe) return;
                Surface[] surfaces = JsonUtility.FromJson<Palette>(recipe.text)?.materials;
                if (surfaces == null) return;
                // URP: AEGIS-Cel-Shader bevorzugen, sonst URP Lit. Built-in: Standard.
                Shader shader = GraphicsSettings.currentRenderPipeline
                    ? Shader.Find("AEGIS/CharacterCelURP") ?? Shader.Find("Universal Render Pipeline/Lit")
                    : Shader.Find("Standard");
                if (!shader) return;
                foreach (Surface surface in surfaces ?? Array.Empty<Surface>())
                    palette[Key(surface.name)] = Build(shader, surface, folder);
            }

            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
            {
                Material[] slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                    if (slots[i] && palette.TryGetValue(Key(slots[i].name), out Material replacement))
                        slots[i] = replacement;
                renderer.sharedMaterials = slots;
            }
        }

        private static string Key(string value) =>
            new string((value ?? "").Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

        private static Material Build(Shader shader, Surface surface, string folder)
        {
            // Archive ist ein Built-in-Surface-Shader und waere unter URP pink.
            if (!GraphicsSettings.currentRenderPipeline && surface.alpha == "OPAQUE" &&
                (surface.name.Contains("hand-painted") || surface.name.EndsWith("fringe")))
            {
                Shader painted = Resources.Load<Shader>("Aegis/Archive");
                if (painted) shader = painted;
            }
            var material = new Material(shader) { name = surface.name };
            if (surface.tint != null && surface.tint.Length >= 4)
            {
                Color tint = new Color(surface.tint[0], surface.tint[1], surface.tint[2], surface.tint[3]);
                material.color = tint;
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint);
            }
            if (!string.IsNullOrEmpty(surface.texture))
            {
                Texture2D tex = Resources.Load<Texture2D>(folder + surface.texture);
                material.mainTexture = tex;
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", tex);
                if (surface.scale != null && surface.scale.Length >= 2)
                {
                    Vector2 scale = new Vector2(surface.scale[0], surface.scale[1]);
                    material.mainTextureScale = scale;
                    if (material.HasProperty("_BaseMap")) material.SetTextureScale("_BaseMap", scale);
                }
                if (surface.offset != null && surface.offset.Length >= 2)
                {
                    Vector2 offset = new Vector2(surface.offset[0], surface.offset[1]);
                    material.mainTextureOffset = offset;
                    if (material.HasProperty("_BaseMap")) material.SetTextureOffset("_BaseMap", offset);
                }
            }
            // Anime-HQ: Oberflaechen nach Namen klassifizieren, damit Haut, Haar,
            // Auge, Leder, Ruestung und Stoff eigenes Licht bekommen statt
            // alle als Stoff durchzulaufen. Namensregeln stehen in
            // docs/ANIME_HQ_DE.md (wichtig fuer neue VRoid-Exporte).
            string sn = (surface.name ?? "").ToLowerInvariant();
            bool eye = sn.Contains("sclera") || sn.Contains("catchlight") || sn.Contains("eyeball") || sn.Contains("iris") || sn.Contains("pupil");
            bool hair = !eye && (sn.Contains("hair") || sn.Contains("fringe") ||
                                 sn.Contains("eyelash") || sn.Contains("brow"));
            bool skin = !eye && !hair && (sn.Contains("skin") || sn.Contains("face") ||
                                          sn.Contains("hand") || sn.Contains("body") ||
                                          sn.Contains("teeth"));
            bool leather = sn.Contains("leather") || sn.Contains("boot") ||
                           sn.Contains("glove") || sn.Contains("harness");
            bool armor = sn.Contains("armor") || sn.Contains("armour") || sn.Contains("metal") ||
                         sn.Contains("plate") || sn.Contains("shell") || sn.Contains("binding") ||
                         sn.Contains("brass") || sn.Contains("gunmetal") || sn.Contains("pewter");
            // 0 Stoff, 1 Haut, 2 Haar, 3 Ruestung, 4 Auge, 5 Leder
            float type = eye ? 4 : hair ? 2 : skin ? 1 : armor ? 3 : leather ? 5 : 0;
            string detail = hair ? "HairDetail" : skin || eye ? "SkinDetail"
                : leather ? "LeatherDetail" : armor ? "ArmorDetail" : "FabricDetail";
            var detailTex = Resources.Load<Texture2D>("AEGIS_Textures/" + detail + "_Normal");
            var detailRough = Resources.Load<Texture2D>("AEGIS_Textures/" + detail + "_Roughness");
            if (detailTex && material.HasProperty("_DetailNormalMap"))
                material.SetTexture("_DetailNormalMap", detailTex);
            if (detailRough && material.HasProperty("_DetailRoughMap"))
                material.SetTexture("_DetailRoughMap", detailRough);
            if (detailTex && material.HasProperty("_BumpMap"))
            { material.SetTexture("_BumpMap", detailTex);
              Set(material, "_BumpScale", .18f); material.EnableKeyword("_NORMALMAP"); }
            float smoothFloor = eye ? .95f : hair ? .58f : skin ? .42f
                : leather ? .52f : armor ? .55f : .30f;
            float smoothness = Mathf.Max(surface.smoothness, smoothFloor);
            Set(material, "_Glossiness", smoothness);
            Set(material, "_Smoothness", smoothness);
            Set(material, "_Metallic", armor && surface.metallic <= 0 ? .55f : surface.metallic);
            Set(material, "_SurfaceType", type);
            Set(material, "_CelSteps", 3);
            Set(material, "_ShadowStrength", eye ? .15f : skin ? .32f : hair ? .42f : .46f);
            Set(material, "_RimStrength", eye ? .10f : skin ? .16f : hair ? .30f : .20f);
            Set(material, "_RimPower", 4.5f);
            Set(material, "_SpecStrength", eye ? 1.1f : hair ? .8f : armor ? .9f
                : leather ? .55f : skin ? .35f : .4f);
            Set(material, "_Wrap", skin ? .55f : hair ? .4f : .3f);
            Set(material, "_SssStrength", skin ? .65f : 0f);
            Set(material, "_SheenStrength", eye || hair || skin ? 0f : leather ? .18f : .35f);
            Set(material, "_EnvStrength", eye ? .9f : armor ? .8f : leather ? .55f
                : hair ? .45f : skin ? .25f : .2f);
            Set(material, "_HairBandStrength", hair ? .65f : 0f);
            Set(material, "_DetailScale", eye ? 1f : hair ? 10f : skin ? 4f
                : leather ? 7f : armor ? 6f : 8f);
            Set(material, "_DetailStrength", eye ? 0f : hair ? .7f : skin ? .35f
                : leather ? .6f : armor ? .5f : .55f);
            Set(material, "_AccentStrength", .18f);
            if (material.HasProperty("_ShadowTint"))
                material.SetColor("_ShadowTint", skin
                    ? new Color(.55f, .42f, .48f) : new Color(.42f, .50f, .66f));
            if (material.HasProperty("_RimColor"))
                material.SetColor("_RimColor", new Color(.45f, .75f, .85f));
            if (surface.doubleSided) Set(material, "_Cull", (int)CullMode.Off);
            if (surface.alpha == "MASK")
            {
                Set(material, "_Cutoff", surface.cutoff);
                Set(material, "_Mode", 1);
                Set(material, "_AlphaClip", 1);
                material.EnableKeyword("_ALPHATEST_ON");
                material.SetOverrideTag("RenderType", "TransparentCutout");
                material.renderQueue = (int)RenderQueue.AlphaTest;
            }
            if (surface.alpha == "BLEND")
            {
                Set(material, "_Mode", 2);
                Set(material, "_Surface", 1);
                Set(material, "_SrcBlend", (int)BlendMode.SrcAlpha);
                Set(material, "_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                Set(material, "_ZWrite", 0);
                material.EnableKeyword("_ALPHABLEND_ON");
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.SetOverrideTag("RenderType", "Transparent");
                material.renderQueue = (int)RenderQueue.Transparent;
            }
            return material;
        }

        private static void Set(Material material, string property, float value)
        {
            if (material.HasProperty(property)) material.SetFloat(property, value);
        }
    }
}
