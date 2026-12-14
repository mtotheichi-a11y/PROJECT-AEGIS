using UnityEditor;
using UnityEngine;

namespace AegisGraphics.Editor
{
    /// <summary>Char-Texturen sauber importieren: Aniso, Mipmaps, schonende Kompression.</summary>
    public static class AegisCharacterQuality
    {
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
