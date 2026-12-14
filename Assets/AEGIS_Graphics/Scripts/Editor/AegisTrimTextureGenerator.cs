using System.IO;
using UnityEditor;
using UnityEngine;

namespace AEGIS.Graphics.Editor
{
    /// <summary>
    /// Erzeugt die drei Trim-Texturen (Albedo/Normal/Roughness, 1024x1024)
    /// prozedural in Unity, falls die PNGs fehlen - z. B. weil sie als
    /// Binaerdateien nicht ueber den GitHub-Connector ins Repo kamen.
    /// Vorhandene Dateien werden NICHT ueberschrieben, vorhandene .meta
    /// (GUIDs der Level-Materialien) bleiben erhalten.
    /// Sechs horizontale Baender wie das mitgelieferte Sheet, in X kachelbar:
    /// 0 Metallplatte+Nieten, 1 Riffelblech, 2 Wandpanel+Vent/Statuslicht,
    /// 3 Warnstreifen, 4 Gitter/Lochblech, 5 Bildschirmrahmen.
    /// Albedo ist hell/grau, weil der Level-Shader nur graue Struktur toent;
    /// gesaettigte Farben (Warn-Gelb, Statuslicht) bleiben erhalten.
    /// </summary>
    public static class AegisTrimTextureGenerator
    {
        private const string Dir = "Assets/AEGIS_Graphics/Textures";
        private const int Size = 1024;
        private const int Bands = 6;

        [MenuItem("AEGIS/Trim-Texturen erzeugen (falls fehlend)")]
        public static void GenerateIfMissing()
        {
            string albedoPath = Dir + "/AEGIS_Trim_Albedo.png";
            string normalPath = Dir + "/AEGIS_Trim_Normal.png";
            string roughPath = Dir + "/AEGIS_Trim_Roughness.png";
            bool needAlbedo = !File.Exists(albedoPath);
            bool needNormal = !File.Exists(normalPath);
            bool needRough = !File.Exists(roughPath);
            if (!needAlbedo && !needNormal && !needRough)
            {
                Debug.Log("[AEGIS] Trim-Texturen vorhanden, nichts erzeugt.");
                return;
            }

            Directory.CreateDirectory(Dir);
            var albedo = new Color[Size * Size];
            var normal = new Color[Size * Size];
            var rough = new Color[Size * Size];
            float[,] height = BuildHeight();

            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                int i = y * Size + x;
                float u = x / (float)Size;
                float v = y / (float)Size;
                int band = Mathf.Min(Bands - 1, (int)(v * Bands));
                float bv = v * Bands - band; // 0..1 innerhalb des Bands
                albedo[i] = Albedo(band, u, bv, height[x, y]);
                rough[i] = Roughness(band, u, bv, height[x, y]);
                normal[i] = NormalFromHeight(height, x, y);
            }

            if (needAlbedo) WritePng(albedoPath, albedo, true);
            if (needNormal) WritePng(normalPath, normal, false);
            if (needRough) WritePng(roughPath, rough, false);
            AssetDatabase.Refresh();
            Configure(albedoPath, TextureImporterType.Default, true);
            Configure(normalPath, TextureImporterType.NormalMap, false);
            Configure(roughPath, TextureImporterType.Default, false);
            Debug.Log("[AEGIS] Trim-Texturen erzeugt in " + Dir +
                      " (nur fehlende; vorhandene .meta/GUIDs unveraendert). " +
                      "Danach AEGIS -> Grafik einrichten bzw. Level-Material pruefen.");
        }

        // Hoehenfeld als Basis fuer Normal-Map und Schattierung.
        private static float[,] BuildHeight()
        {
            var h = new float[Size, Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float u = x / (float)Size;
                float v = y / (float)Size;
                int band = Mathf.Min(Bands - 1, (int)(v * Bands));
                float bv = v * Bands - band;
                float value = 0.5f + (Noise(u * 64f, v * 64f) - 0.5f) * 0.06f;
                switch (band)
                {
                    case 0: // Metallplatte: Fugen + Nieten
                        value -= Seam(u * 4f) * 0.25f + Seam(bv) * 0.25f;
                        value += Rivets(u * 16f, bv * 2f);
                        break;
                    case 1: // Riffelblech: versetzte Rauten
                        value += Diamond(u * 24f, bv * 6f) * 0.35f;
                        break;
                    case 2: // Wandpanel: Rahmen, Vent-Schlitze
                        value -= Seam(bv) * 0.3f + Seam(u * 2f) * 0.2f;
                        if (u > 0.55f && u < 0.9f && bv > 0.25f && bv < 0.75f)
                            value -= (Frac(bv * 10f) < 0.45f ? 0.35f : 0f);
                        break;
                    case 3: // Warnstreifen: flach, leichte Kanten
                        value -= Seam(bv) * 0.2f;
                        break;
                    case 4: // Gitter/Lochblech
                        value -= Holes(u * 32f, bv * 8f) * 0.5f;
                        break;
                    case 5: // Bildschirmrahmen: vertiefte Flaeche
                        float frame = Mathf.Min(Mathf.Min(bv, 1f - bv) * 6f,
                                                Mathf.Min(u, 1f - u) * 3f);
                        value += Mathf.Clamp01(frame) * -0.3f + 0.15f;
                        break;
                }
                h[x, y] = value;
            }
            return h;
        }

        private static Color Albedo(int band, float u, float bv, float h)
        {
            float shade = Mathf.Clamp01(0.82f + (h - 0.5f) * 0.55f);
            Color grey = new Color(0.78f, 0.80f, 0.83f) * shade;
            switch (band)
            {
                case 1:
                    return new Color(0.66f, 0.68f, 0.71f) * shade;
                case 2:
                    // Statuslicht: gesaettigtes Tuerkis, bleibt im Shader erhalten
                    if (u > 0.06f && u < 0.11f && bv > 0.42f && bv < 0.58f)
                        return new Color(0.1f, 0.95f, 1.0f);
                    return grey;
                case 3:
                    // Warnstreifen gelb/schwarz diagonal
                    return Frac((u + bv * 0.25f) * 8f) < 0.5f
                        ? new Color(0.95f, 0.75f, 0.08f) * shade
                        : new Color(0.08f, 0.08f, 0.09f) * shade;
                case 4:
                    return new Color(0.55f, 0.57f, 0.60f) * shade;
                case 5:
                    float frame = Mathf.Min(Mathf.Min(bv, 1f - bv) * 6f,
                                            Mathf.Min(u, 1f - u) * 3f);
                    return frame < 1f ? grey
                        : new Color(0.05f, 0.12f, 0.16f) * (0.8f + shade * 0.4f);
                default:
                    return grey;
            }
        }

        private static Color Roughness(int band, float u, float bv, float h)
        {
            float r;
            switch (band)
            {
                case 1: r = 0.45f; break;  // Riffelblech, griffig-metallisch
                case 3: r = 0.65f; break;  // Lack
                case 5: r = 0.25f; break;  // Bildschirm/Glas glatter
                default: r = 0.55f; break;
            }
            r = Mathf.Clamp01(r + (Noise(u * 48f, bv * 48f + band * 7f) - 0.5f) * 0.18f
                                - (h - 0.5f) * 0.2f);
            return new Color(r, r, r, 1f);
        }

        private static Color NormalFromHeight(float[,] h, int x, int y)
        {
            // X kachelt (Wrap), Y an den Raendern klemmen (Bandgrenzen).
            float dx = h[(x + 1) % Size, y] - h[(x - 1 + Size) % Size, y];
            float dy = h[x, Mathf.Min(Size - 1, y + 1)] - h[x, Mathf.Max(0, y - 1)];
            var n = new Vector3(-dx * 2.2f, -dy * 2.2f, 1f).normalized;
            return new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
        }

        private static float Seam(float t)
        {
            float f = Mathf.Abs(Frac(t) - 0.5f);
            return Mathf.SmoothStep(0.46f, 0.5f, f);
        }

        private static float Rivets(float u, float v)
        {
            float dx = Frac(u) - 0.5f;
            float dy = Frac(v) - 0.5f;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            return Mathf.Clamp01(1f - d * 4f) * 0.3f;
        }

        private static float Diamond(float u, float v)
        {
            float row = Mathf.Floor(v);
            float x = Frac(u + (Frac(row * 0.5f) > 0.25f ? 0.5f : 0f)) - 0.5f;
            float y = Frac(v) - 0.5f;
            return Mathf.Clamp01(1f - (Mathf.Abs(x) + Mathf.Abs(y)) * 2.4f);
        }

        private static float Holes(float u, float v)
        {
            float dx = Frac(u) - 0.5f;
            float dy = Frac(v) - 0.5f;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            return d < 0.28f ? 1f : 0f;
        }

        private static float Frac(float t) { return t - Mathf.Floor(t); }

        // Deterministisches Wert-Rauschen, in X periodisch (Kachelung).
        private static float Noise(float x, float y)
        {
            int xi = Mathf.FloorToInt(x);
            int yi = Mathf.FloorToInt(y);
            float xf = x - xi;
            float yf = y - yi;
            float sx = xf * xf * (3f - 2f * xf);
            float sy = yf * yf * (3f - 2f * yf);
            float a = Hash(xi, yi), b = Hash(xi + 1, yi);
            float c = Hash(xi, yi + 1), d = Hash(xi + 1, yi + 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
        }

        private static float Hash(int x, int y)
        {
            // Periode 64 in X, damit Noise(u*64) nahtlos kachelt.
            x = ((x % 64) + 64) % 64;
            uint n = (uint)(x * 374761393 + y * 668265263);
            n = (n ^ (n >> 13)) * 1274126177u;
            return ((n ^ (n >> 16)) & 0xffff) / 65535f;
        }

        private static void WritePng(string path, Color[] pixels, bool srgb)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false, !srgb);
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void Configure(string path, TextureImporterType type, bool srgb)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            importer.textureType = type;
            importer.sRGBTexture = srgb;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.anisoLevel = 8;
            importer.maxTextureSize = Size;
            importer.SaveAndReimport();
        }
    }
}
