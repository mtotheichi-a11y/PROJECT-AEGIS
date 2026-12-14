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
                if (path.Contains("_dermis")) importer.maxTextureSize = 2048;
                else if (path.Contains("Portraits")) importer.maxTextureSize = 512;
                else if (importer.maxTextureSize < 1024) importer.maxTextureSize = 1024;
                importer.SaveAndReimport();
                count++;
            }
            Debug.Log("[AEGIS] Char-Textur-Import optimiert: " + count +
                      " Texturen (Aniso 16, Mipmaps, HQ-Kompression). " +
                      "Groessere Albedo-Texturen bleiben der naechste Qualitaetsschritt.");
        }
    }
}
