using UnityEditor;
using UnityEngine;

namespace AegisGraphics.Editor
{
    /// <summary>Char-Texturen sauber importieren: Aniso, Mipmaps, schonende Kompression.</summary>
    public static class AegisCharacterQuality
    {
        [MenuItem("AEGIS/Texturen/Import optimieren (1024/2048, Aniso 16)")]
        public static void OptimizeLevelTextures()
        {
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D",
                         new[] { "Assets/Resources/AEGIS_Textures", "Assets/AEGIS_Graphics/Textures" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                bool normal = path.Contains("_Normal");
                bool linear = normal || path.Contains("Roughness") || path.Contains("MetallicSmoothness");
                importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !linear;
                importer.mipmapEnabled = true;
                importer.anisoLevel = 16;
                importer.filterMode = FilterMode.Trilinear;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.compressionQuality = 100;
                importer.maxTextureSize = path.Contains("Roughness") || path.Contains("MetallicSmoothness") ? 1024 : 2048;
                var android = importer.GetPlatformTextureSettings("Android");
                android.overridden = true;
                android.maxTextureSize = 1024;
                android.format = TextureImporterFormat.ASTC_6x6;
                importer.SetPlatformTextureSettings(android);
                importer.SaveAndReimport();
                count++;
            }
            Debug.Log("[AEGIS] Level-/Detail-Texturen optimiert: " + count +
                      " (2048 Albedo/Normal, 1024 Roughness, Aniso 16, Android ASTC 6x6 max 1024).");
        }

        [MenuItem("AEGIS/Char-Qualitaet/Textur-Import optimieren")]
        public static void OptimizeImports()
        {
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D",
                         new[] { "Assets/Resources/Aegis", "Assets/Resources/CharacterTextures", "Assets/Resources/Portraits" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                importer.mipmapEnabled = true;
                importer.anisoLevel = 16;
                importer.filterMode = FilterMode.Trilinear;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.compressionQuality = 100;
                // Anime-HQ: Char-Albedo/Haut bis 2048, Portraets 512,
                // UV-Inseln nicht kacheln (Clamp), Albedo bleibt sRGB.
                bool portrait = path.Contains("Portraits");
                importer.sRGBTexture = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = portrait ? 512 : 2048;
                var android = importer.GetPlatformTextureSettings("Android");
                android.overridden = true;
                android.maxTextureSize = portrait ? 512 : 1024;
                android.format = TextureImporterFormat.ASTC_6x6;
                importer.SetPlatformTextureSettings(android);
                importer.SaveAndReimport();
                count++;
            }
            Debug.Log("[AEGIS] Char-Textur-Import optimiert: " + count +
                      " Texturen (2048 Char/Haut, 512 Portraets, Aniso 16, Clamp, " +
                      "HQ-Kompression, Android ASTC 6x6).");
        }
    }
}
