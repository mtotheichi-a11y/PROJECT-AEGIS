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
            string sn = (surface.name ?? "").ToLowerInvariant();
            string detail = sn.Contains("hair") || sn.Contains("fringe") ? "HairDetail"
                : sn.Contains("skin") || sn.Contains("face") || sn.Contains("hand") ? "SkinDetail"
                : sn.Contains("leather") || sn.Contains("boot") || sn.Contains("glove") ? "LeatherDetail"
                : sn.Contains("armor") || sn.Contains("armour") || sn.Contains("metal") || sn.Contains("plate") ? "ArmorDetail"
                : "FabricDetail";
            var detailTex = Resources.Load<Texture2D>("AEGIS_Textures/" + detail + "_Normal");
            if (detailTex && material.HasProperty("_BumpMap"))
            { material.SetTexture("_BumpMap", detailTex);
              material.SetTextureScale("_BumpMap", new Vector2(6, 6));
              Set(material, "_BumpScale", .35f); material.EnableKeyword("_NORMALMAP"); }
            Set(material, "_Glossiness", surface.smoothness);
            Set(material, "_Smoothness", surface.smoothness);
            Set(material, "_Metallic", surface.metallic);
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
