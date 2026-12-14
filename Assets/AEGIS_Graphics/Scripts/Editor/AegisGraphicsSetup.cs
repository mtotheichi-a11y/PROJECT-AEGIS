using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace AEGIS.Graphics.Editor
{
    /// <summary>
    /// Nicht-destruktives Setup: erkennt URP vs. Built-in, setzt Textur-Import
    /// der mitgelieferten Trim-Texturen, weist Char-Preset + Outline-Slot der
    /// Auswahl zu (mit Undo), erzeugt Licht-Rig und - nur unter URP -
    /// ein globales Volume mit dem mitgelieferten Profil.
    /// Kompiliert ohne URP-Paket: URP-Typen werden per Reflection angesprochen.
    /// </summary>
    public static class AegisGraphicsSetup
    {
        private const string Root = "Assets/AEGIS_Graphics";

        private static bool IsUrp => GraphicsSettings.currentRenderPipeline != null;

        [MenuItem("AEGIS/Grafik einrichten (Rig + Volume + Texturen)")]
        public static void SetupScene()
        {
            string pipeline = IsUrp ? "URP" : "Built-in Render Pipeline";
            bool ok = EditorUtility.DisplayDialog("AEGIS Grafik einrichten",
                "Erkannte Pipeline: " + pipeline + "\n\n" +
                "Es werden angelegt/aktualisiert:\n" +
                "- GameObject 'AEGIS_GraphicsRig' (Key/Fill/Rim, Nebel, Abendhimmel)\n" +
                (IsUrp ? "- Globales Volume mit AEGIS_VolumeProfile (ACES, Bloom, Vignette)\n" : "") +
                "- Import-Settings der Trim-Texturen (sRGB/Normal/Linear, ASTC, Aniso 8)\n\n" +
                "Bestehende Objekte, Materialien und Funktion bleiben unveraendert. " +
                "Szenen-Aenderungen sind per Undo rueckgaengig zu machen.",
                "Einrichten", "Abbrechen");
            if (!ok) return;

            SetTextureImports();
            CreateRig();
            if (IsUrp) CreateVolume();
            else Debug.Log("[AEGIS] Built-in erkannt: kein Volume/Post-Processing. " +
                           "Fuer ACES/Bloom URP-Paket installieren und Pipeline-Asset zuweisen, " +
                           "dann diesen Menuepunkt erneut ausfuehren. Built-in-Shader liegen bei.");
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[AEGIS] Grafik-Setup fertig (" + pipeline + "). " +
                      "Jetzt Char auswaehlen und 'AEGIS/Char-Preset auf Auswahl anwenden' nutzen.");
        }

        [MenuItem("AEGIS/Char-Preset auf Auswahl anwenden")]
        public static void ApplyCharPreset()
        {
            GameObject[] selection = Selection.gameObjects;
            if (selection.Length == 0)
            {
                EditorUtility.DisplayDialog("AEGIS", "Bitte zuerst einen Char im Hierarchy-Fenster auswaehlen.", "OK");
                return;
            }
            string[] names = { "Viki", "Sophia", "Mara", "Jonas", "Alex", "Lena", "Erik", "Tom" };
            int choice = EditorUtility.DisplayDialogComplex("AEGIS Char-Preset",
                "Preset wird auf alle Renderer der Auswahl gelegt (Texturen der alten " +
                "Materialien werden uebernommen, Outline-Slot wird ergaenzt). " +
                "Char-Namen im Konsolen-Dialog waehlen ist nicht moeglich - " +
                "das Preset wird anhand des Objekt-Namens erkannt, sonst Viki.",
                "Anwenden", "Abbrechen", "Nur Outline ergaenzen");
            if (choice == 1) return;

            Material outline = LoadMaterial("Materials/Characters/AEGIS_Outline.mat");
            foreach (GameObject go in selection)
            {
                string presetName = "Viki";
                foreach (string n in names)
                    if (go.name.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0) presetName = n;
                Material preset = LoadMaterial("Materials/Characters/AEGIS_Char_" + presetName + ".mat");

                foreach (Renderer renderer in go.GetComponentsInChildren<Renderer>(true))
                {
                    Undo.RecordObject(renderer, "AEGIS Char-Preset");
                    Material[] mats = renderer.sharedMaterials;
                    var result = new List<Material>();
                    foreach (Material old in mats)
                    {
                        if (old == null) { result.Add(null); continue; }
                        if (choice == 2) { result.Add(old); continue; }
                        // Kopie des Presets pro Slot, alte Albedo/Normal uebernehmen
                        var copy = new Material(preset) { name = preset.name + "_" + old.name };
                        CopyTexture(old, copy, "_BaseMap", "_MainTex");
                        CopyTexture(old, copy, "_BumpMap", "_BumpMap");
                        if (!IsUrp) SwapToBuiltIn(copy, "AEGIS/CharacterCelBuiltIn");
                        result.Add(copy);
                    }
                    if (outline != null && !result.Contains(outline))
                    {
                        var outlineCopy = new Material(outline);
                        if (!IsUrp) SwapToBuiltIn(outlineCopy, "AEGIS/OutlineBuiltIn");
                        result.Add(outlineCopy);
                    }
                    renderer.sharedMaterials = result.ToArray();
                    renderer.shadowCastingMode = ShadowCastingMode.On;
                    renderer.receiveShadows = true;
                    EditorUtility.SetDirty(renderer);
                }
                Debug.Log("[AEGIS] Preset " + presetName + " auf '" + go.name + "' angewendet.");
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        [MenuItem("AEGIS/Level-Material auf Auswahl anwenden")]
        public static void ApplyLevelMaterial()
        {
            GameObject[] selection = Selection.gameObjects;
            if (selection.Length == 0)
            {
                EditorUtility.DisplayDialog("AEGIS", "Bitte zuerst Level-Objekte auswaehlen.", "OK");
                return;
            }
            int choice = EditorUtility.DisplayDialogComplex("AEGIS Level-Material",
                "Welches Profil? HQ = hell innen, Arena = dunkler + nass, Studio = neutral.",
                "HQ", "Abbrechen", "Arena");
            if (choice == 1) return;
            Material level = LoadMaterial("Materials/Level/AEGIS_Level_" + (choice == 0 ? "HQ" : "Arena") + ".mat");
            if (level == null) return;
            foreach (GameObject go in selection)
            {
                foreach (Renderer renderer in go.GetComponentsInChildren<Renderer>(true))
                {
                    Undo.RecordObject(renderer, "AEGIS Level-Material");
                    Material[] mats = renderer.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        var copy = new Material(level);
                        if (!IsUrp)
                        {
                            SwapToBuiltIn(copy, "AEGIS/LevelTrimBuiltIn");
                            // Built-in-Shader nutzt dieselben Textur-Namen
                            copy.SetTexture("_BaseMap", level.GetTexture("_BaseMap"));
                            copy.SetTexture("_BumpMap", level.GetTexture("_BumpMap"));
                        }
                        mats[i] = copy;
                    }
                    renderer.sharedMaterials = mats;
                    renderer.receiveShadows = true;
                    EditorUtility.SetDirty(renderer);
                }
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[AEGIS] Level-Material angewendet. UVs muessen auf Trim-Baender zeigen (siehe README).");
        }

        [MenuItem("AEGIS/Qualitaet S26 FE vorschlagen (nur Log)")]
        public static void LogQualitySuggestion()
        {
            Debug.Log("[AEGIS] S26-FE-Empfehlung (1080p, 60 fps Ziel):\n" +
                "- URP Pipeline-Asset: Render Scale 0.85-1.0, MSAA 2x (statt FXAA), " +
                "HDR an, Schatten 2048 Hauptlicht / 1024 Zusatz, Shadow Distance 45 m, " +
                "Cascade 2, Soft Shadows an, Depth/Opaque Texture aus (wenn ungenutzt).\n" +
                "- Kamera: Post Processing an, Anti-Aliasing SMAA (oder MSAA 2x ohne SMAA).\n" +
                "- Built-in: QualitySettings Anti Aliasing 2x, Shadow Distance 45, " +
                "Pixel Light Count 2, Anisotropic Force Enable.\n" +
                "- Texturen Android: ASTC 6x6, Chars max. 1024-2048, Trim 1024.\n" +
                "Nichts wurde veraendert - Werte im Pipeline-/Quality-Asset selbst setzen.");
        }

        private static Material LoadMaterial(string relative)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Root + "/" + relative);
            if (mat == null)
                Debug.LogError("[AEGIS] Material nicht gefunden: " + Root + "/" + relative +
                               " - liegt der Ordner AEGIS_Graphics direkt unter Assets?");
            return mat;
        }

        private static void CopyTexture(Material from, Material to, string toProp, string fromPropAlt)
        {
            Texture tex = null;
            if (from.HasProperty(toProp)) tex = from.GetTexture(toProp);
            if (tex == null && from.HasProperty(fromPropAlt)) tex = from.GetTexture(fromPropAlt);
            if (tex == null && from.mainTexture != null) tex = from.mainTexture;
            if (tex != null && to.HasProperty(toProp)) to.SetTexture(toProp, tex);
        }

        private static void SwapToBuiltIn(Material material, string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader != null) material.shader = shader;
            else Debug.LogWarning("[AEGIS] Built-in-Shader nicht gefunden: " + shaderName);
        }

        private static void SetTextureImports()
        {
            ConfigureTexture(Root + "/Textures/AEGIS_Trim_Albedo.png", TextureImporterType.Default, true);
            ConfigureTexture(Root + "/Textures/AEGIS_Trim_Normal.png", TextureImporterType.NormalMap, false);
            ConfigureTexture(Root + "/Textures/AEGIS_Trim_Roughness.png", TextureImporterType.Default, false);
        }

        private static void ConfigureTexture(string path, TextureImporterType type, bool srgb)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) { Debug.LogWarning("[AEGIS] Textur fehlt: " + path); return; }
            importer.textureType = type;
            importer.sRGBTexture = srgb;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 8;
            importer.maxTextureSize = 1024;
            importer.wrapMode = TextureWrapMode.Repeat;
            var android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.format = TextureImporterFormat.ASTC_6x6;
            android.maxTextureSize = 1024;
            android.compressionQuality = 50;
            importer.SetPlatformTextureSettings(android);
            importer.SaveAndReimport();
        }

        private static void CreateRig()
        {
            GameObject rig = GameObject.Find("AEGIS_GraphicsRig");
            if (rig == null)
            {
                rig = new GameObject("AEGIS_GraphicsRig");
                Undo.RegisterCreatedObjectUndo(rig, "AEGIS Rig erstellen");
            }
            var component = rig.GetComponent<AegisGraphicsRig>();
            if (component == null) component = Undo.AddComponent<AegisGraphicsRig>(rig);
            Material sky = LoadMaterial("Materials/Level/AEGIS_EveningSky.mat");
            if (sky != null) component.eveningSky = sky;
            component.Apply();
            Selection.activeGameObject = rig;
        }

        private static void CreateVolume()
        {
            // URP-Volume per Reflection, damit dieses Script auch ohne
            // URP-Paket kompiliert (Built-in-Projekte).
            Type volumeType = Type.GetType(
                "UnityEngine.Rendering.Volume, Unity.RenderPipelines.Core.Runtime");
            if (volumeType == null)
            {
                Debug.LogWarning("[AEGIS] URP-Volume-Typ nicht gefunden. Volume manuell anlegen " +
                                 "und AEGIS_VolumeProfile zuweisen.");
                return;
            }
            GameObject go = GameObject.Find("AEGIS_GlobalVolume");
            if (go == null)
            {
                go = new GameObject("AEGIS_GlobalVolume");
                Undo.RegisterCreatedObjectUndo(go, "AEGIS Volume erstellen");
            }
            Component volume = go.GetComponent(volumeType);
            if (volume == null) volume = Undo.AddComponent(go, volumeType);
            var profile = AssetDatabase.LoadAssetAtPath<ScriptableObject>(
                Root + "/Settings/AEGIS_VolumeProfile.asset");
            PropertyInfo isGlobal = volumeType.GetProperty("isGlobal");
            PropertyInfo sharedProfile = volumeType.GetProperty("sharedProfile");
            if (isGlobal != null) isGlobal.SetValue(volume, true);
            if (sharedProfile != null && profile != null) sharedProfile.SetValue(volume, profile);
            if (profile == null)
                Debug.LogWarning("[AEGIS] Volume-Profil-Asset nicht ladbar - Profil im Volume " +
                                 "manuell neu anlegen (ACES/Bloom/Vignette, Werte in README).");

            // Post Processing an der Hauptkamera aktivieren (URP-Kamera-Daten)
            Camera cam = Camera.main;
            if (cam != null)
            {
                Type camDataType = Type.GetType(
                    "UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
                if (camDataType != null)
                {
                    Component data = cam.GetComponent(camDataType);
                    if (data == null) data = Undo.AddComponent(cam.gameObject, camDataType);
                    PropertyInfo renderPost = camDataType.GetProperty("renderPostProcessing");
                    if (renderPost != null) renderPost.SetValue(data, true);
                }
            }
            Debug.Log("[AEGIS] Globales Volume gesetzt (ACES, Bloom dezent, Vignette leicht).");
        }
    }
}
