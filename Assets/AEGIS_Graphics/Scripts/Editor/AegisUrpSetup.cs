using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace AEGIS.Graphics.Editor
{
    /// <summary>
    /// URP-Einrichtung fuer die Windows-EXE (Branch grafik-urp).
    /// Erzeugt UniversalRendererData + UniversalRenderPipelineAsset per Code
    /// (kein geratenes YAML), traegt das Asset in GraphicsSettings und alle
    /// Quality-Stufen ein, setzt PC-Werte (MSAA 4x, Render Scale 1.0,
    /// Schatten 2048, Distanz 55 m, HDR an) und legt ein globales Volume
    /// mit AEGIS_VolumeProfile an. URP-Typen per Reflection, damit dieses
    /// Script auch kompiliert, bevor das URP-Paket importiert ist.
    /// Nicht-destruktiv: vorhandene Assets werden wiederverwendet.
    /// </summary>
    public static class AegisUrpSetup
    {
        private const string SettingsDir = "Assets/AEGIS_Graphics/Settings";
        private const string RendererPath = SettingsDir + "/AEGIS_URP_Renderer.asset";
        private const string PipelinePath = SettingsDir + "/AEGIS_URP_Pipeline.asset";
        private const string ProfilePath = SettingsDir + "/AEGIS_VolumeProfile.asset";

        // Kompatibilitaet: Das Paket liefert kein fertiges URP-Pipeline-Asset
        // (kein geratenes YAML). Frueher musste Michael das Menue manuell
        // ausfuehren; ohne diesen Schritt lief das Projekt in Built-in und
        // URP-Shader/Materialien waren pink bzw. "funktioniert nicht".
        // Deshalb richtet sich URP beim ersten Oeffnen automatisch ein,
        // idempotent und ohne Dialog. Fehler werden sichtbar geloggt,
        // nie als Exception in den Editor geworfen.
        [InitializeOnLoadMethod]
        private static void AutoSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
                    EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (GraphicsSettings.defaultRenderPipeline != null) return;
                try { SetupUrp(automatic: true); }
                catch (Exception e)
                {
                    Debug.LogError("[AEGIS] Automatische URP-Einrichtung fehlgeschlagen: " +
                        e.Message + " Bitte Menue AEGIS > URP einrichten ausfuehren.");
                }
            };
        }

        [MenuItem("AEGIS/URP einrichten (Pipeline + Volume, PC-EXE)")]
        public static void SetupUrp() => SetupUrp(automatic: false);

        public static void SetupUrp(bool automatic)
        {
            Type rendererDataType = Type.GetType(
                "UnityEngine.Rendering.Universal.UniversalRendererData, Unity.RenderPipelines.Universal.Runtime");
            Type pipelineType = Type.GetType(
                "UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset, Unity.RenderPipelines.Universal.Runtime");
            if (rendererDataType == null || pipelineType == null)
            {
                if (automatic)
                {
                    Debug.LogWarning("[AEGIS] URP-Paket noch nicht importiert, " +
                        "automatische Einrichtung uebersprungen. Nach dem Paket-Import " +
                        "Menue AEGIS > URP einrichten ausfuehren.");
                    return;
                }
                EditorUtility.DisplayDialog("AEGIS URP",
                    "URP-Paket noch nicht importiert. Bitte Unity das Paket " +
                    "com.unity.render-pipelines.universal (17.0.x, siehe " +
                    "Packages/manifest.json) laden lassen, dann erneut ausfuehren.\n\n" +
                    "Falls die Version nicht aufgeloest wird: Window > Package Manager > " +
                    "Universal RP in der fuer Unity 6000.0 angebotenen Version installieren " +
                    "und manifest.json entsprechend anpassen.",
                    "OK");
                return;
            }

            if (PlayerSettings.colorSpace != ColorSpace.Linear)
                Debug.LogWarning("[AEGIS] Color Space ist Gamma. Fuer URP/ACES bitte " +
                    "Edit > Project Settings > Player > Other Settings > Color Space = Linear " +
                    "setzen (Editor startet neu). Es wurde nichts automatisch umgestellt.");

            if (!AssetDatabase.IsValidFolder(SettingsDir))
            {
                Directory.CreateDirectory(SettingsDir);
                AssetDatabase.Refresh();
            }

            ScriptableObject rendererData = LoadOrCreate(rendererDataType, RendererPath);
            ScriptableObject pipeline = LoadOrCreatePipeline(pipelineType, rendererData);
            if (rendererData == null || pipeline == null)
            {
                Debug.LogError("[AEGIS] URP-Assets konnten nicht erzeugt werden. " +
                    "Bitte Assets > Create > Rendering > URP Asset (with Universal Renderer) " +
                    "manuell anlegen, nach " + SettingsDir + " legen und Menue erneut ausfuehren.");
                return;
            }

            ConfigurePipeline(pipeline);
            EditorUtility.SetDirty(pipeline);
            EditorUtility.SetDirty(rendererData);
            AssetDatabase.SaveAssets();

            GraphicsSettings.defaultRenderPipeline = pipeline as RenderPipelineAsset;

            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline as RenderPipelineAsset;
            }
            QualitySettings.SetQualityLevel(current, false);
            QualitySettings.antiAliasing = 4;
            QualitySettings.shadowDistance = 55f;
            QualitySettings.shadowCascades = 4;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;

            try { CreateGlobalVolume(); }
            catch (Exception e)
            {
                Debug.LogWarning("[AEGIS] Globales Volume nicht gesetzt: " + e.Message);
            }
            AssetDatabase.SaveAssets();
            if (!automatic)
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[AEGIS] URP eingerichtet: " + PipelinePath +
                " (MSAA 4x, Render Scale 1.0, HDR an, Schatten 2048/55 m). " +
                "Jetzt Play druecken und Studio/HQ/Arena pruefen, danach " +
                "AEGIS > EXE bauen (Windows 64-bit). APK erst nach EXE-Test.");
        }

        private static ScriptableObject LoadOrCreate(Type type, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath(path, type) as ScriptableObject;
            if (existing != null) return existing;
            var created = ScriptableObject.CreateInstance(type);
            AssetDatabase.CreateAsset(created, path);
            Debug.Log("[AEGIS] Erzeugt: " + path);
            return created;
        }

        private static ScriptableObject LoadOrCreatePipeline(Type pipelineType, ScriptableObject rendererData)
        {
            var existing = AssetDatabase.LoadAssetAtPath(PipelinePath, pipelineType) as ScriptableObject;
            if (existing != null) return existing;

            // UniversalRenderPipelineAsset.Create(rendererData) verdrahtet den Renderer.
            MethodInfo create = pipelineType.GetMethod("Create",
                BindingFlags.Public | BindingFlags.Static, null,
                new[] { rendererData.GetType() }, null);
            ScriptableObject pipeline = create != null
                ? create.Invoke(null, new object[] { rendererData }) as ScriptableObject
                : ScriptableObject.CreateInstance(pipelineType);
            if (pipeline == null) return null;
            AssetDatabase.CreateAsset(pipeline, PipelinePath);
            Debug.Log("[AEGIS] Erzeugt: " + PipelinePath);
            return pipeline;
        }

        private static void ConfigurePipeline(ScriptableObject pipeline)
        {
            // PC-EXE-Werte; APK bekommt spaeter eigene, leichtere Werte.
            Set(pipeline, "msaaSampleCount", 4);
            Set(pipeline, "renderScale", 1.0f);
            Set(pipeline, "supportsHDR", true);
            Set(pipeline, "shadowDistance", 55f);
            Set(pipeline, "shadowCascadeCount", 4);
            Set(pipeline, "mainLightShadowmapResolution", 2048);
            Set(pipeline, "additionalLightsShadowmapResolution", 1024);
            Set(pipeline, "additionalLightsPerObjectLimit", 4);
            Set(pipeline, "supportsSoftShadows", true);
            Set(pipeline, "colorGradingMode", 1); // High Dynamic Range, falls vorhanden
        }

        private static void Set(object target, string property, object value)
        {
            PropertyInfo prop = target.GetType().GetProperty(property);
            if (prop == null || !prop.CanWrite)
            {
                Debug.Log("[AEGIS] URP-Eigenschaft nicht gesetzt (fehlt in dieser Version): " + property);
                return;
            }
            try
            {
                object converted = prop.PropertyType.IsEnum
                    ? Enum.ToObject(prop.PropertyType, value)
                    : Convert.ChangeType(value, prop.PropertyType);
                prop.SetValue(target, converted);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AEGIS] URP-Eigenschaft " + property + " nicht gesetzt: " + e.Message);
            }
        }

        internal static void CreateGlobalVolume()
        {
            Type volumeType = Type.GetType(
                "UnityEngine.Rendering.Volume, Unity.RenderPipelines.Core.Runtime");
            if (volumeType == null)
            {
                Debug.LogWarning("[AEGIS] Volume-Typ nicht gefunden, Volume manuell anlegen.");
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
            // Load the VolumeProfile itself, not one of its ScriptableObject sub-assets.
            FieldInfo sharedProfile = volumeType.GetField("sharedProfile");
            if (sharedProfile == null)
                throw new MissingFieldException(volumeType.FullName, "sharedProfile");
            var profile = AssetDatabase.LoadAssetAtPath(ProfilePath, sharedProfile.FieldType);
            if (!profile) throw new InvalidDataException("Volume-Profil fehlt oder ist ungültig: " + ProfilePath);
            Undo.RecordObject(volume, "AEGIS Volume konfigurieren");
            volumeType.GetProperty("isGlobal")?.SetValue(volume, true);
            sharedProfile.SetValue(volume, profile);
            EditorUtility.SetDirty(volume);
        }
    }
}
