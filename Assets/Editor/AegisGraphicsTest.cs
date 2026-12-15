using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadWorld
{
    // SessionState survives the domain reload between edit mode and play mode.
    [InitializeOnLoad]
    internal static class AegisGraphicsTest
    {
        const string Run = "AEGIS.GraphicsRun";
        const string Scene = "Assets/Scenes/DeadWorld.unity";
        static string Folder => SessionState.GetString(Run, "");
        static double started;
        static bool stopping;

        static AegisGraphicsTest()
        {
            EditorApplication.playModeStateChanged += Changed;
            Application.logMessageReceived += OnLog;
        }

        public static void StartFromLauncher() => EditorApplication.delayCall += Begin;

        [MenuItem("AEGIS/Grafik testen (Studio, HQ, Arena)", false, 2)]
        static void Begin()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var folder = Path.GetFullPath(Path.Combine("Logs","AEGIS",DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")));
            Directory.CreateDirectory(folder);
            try
            {
                AegisTools.ValidateImport(false);
                if (!Resources.Load<TextAsset>("Nordpass/Visuals"))
                    throw new InvalidDataException("Nordpass/Visuals.bytes fehlt.");
                var scene = EditorSceneManager.OpenScene(Scene);
                if (!GraphicsSettings.currentRenderPipeline)
                {
                    if (!EditorUtility.DisplayDialog("AEGIS", "URP ist inaktiv. Jetzt URP einrichten und die Startszene speichern?", "Einrichten", "Abbrechen")) return;
                    global::AEGIS.Graphics.Editor.AegisUrpSetup.SetupUrp();
                    if (!GraphicsSettings.defaultRenderPipeline || !EditorSceneManager.SaveScene(scene))
                        throw new InvalidOperationException("URP oder Startszene konnte nicht gespeichert werden.");
                }
                foreach (var path in new[]{"Assets/Resources/AEGIS_CharacterCelURP.shader",
                    "Assets/Resources/AEGIS_Gpu/AegisGpuParticle.shader","Assets/Resources/AEGIS_EveningSky.shader"})
                {
                    var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
                    if (!shader || !shader.isSupported || ShaderUtil.ShaderHasError(shader))
                        throw new InvalidDataException("Shader prüfen: " + path);
                }
                File.WriteAllText(Path.Combine(folder,"Test.txt"),
                    $"Unity {Application.unityVersion} | {SystemInfo.graphicsDeviceName} | {QualitySettings.activeColorSpace}\nImport OK\n");
                SessionState.SetString(Run,folder);
                EditorApplication.isPlaying = true;
            }
            catch (Exception ex)
            {
                SessionState.EraseString(Run);
                File.WriteAllText(Path.Combine(folder,"Fehler.txt"),ex.ToString());
                Debug.LogException(ex);
                EditorUtility.RevealInFinder(folder);
            }
        }

        static void OnLog(string message, string trace, LogType type)
        {
            if (type == LogType.Log || type == LogType.Warning || Folder.Length == 0) return;
            var path = Path.Combine(Folder,"Fehler.txt");
            if (!File.Exists(path)) File.WriteAllText(path, message + "\n" + trace);
        }

        static void Changed(PlayModeStateChange mode)
        {
            string folder = Folder;
            if (folder.Length == 0) return;
            if (mode == PlayModeStateChange.EnteredPlayMode)
            {
                started = EditorApplication.timeSinceStartup;
                stopping = false;
                EditorApplication.update += Monitor;
            }
            if (mode != PlayModeStateChange.EnteredEditMode) return;
            EditorApplication.update -= Monitor;
            SessionState.EraseString(Run);
            bool ok = Directory.GetFiles(folder,"*.png").Length == 27 && File.Exists(Path.Combine(folder,"Fertig.txt")) && !File.Exists(Path.Combine(folder,"Fehler.txt"));
            File.AppendAllText(Path.Combine(folder,"Test.txt"), ok ? "Technischer Durchlauf OK. Bilder noch prüfen.\n" : "FEHLER oder Abbruch. Keine Build-Freigabe.\n");
            EditorApplication.delayCall += () => EditorUtility.RevealInFinder(Path.Combine(folder,"Test.txt"));
        }

        static void Monitor()
        {
            if (stopping || Folder.Length == 0 || !EditorApplication.isPlaying) return;
            var error = Path.Combine(Folder,"Fehler.txt");
            if (!File.Exists(error) && !File.Exists(Path.Combine(Folder,"Fertig.txt")))
            {
                if (EditorApplication.timeSinceStartup - started < 360) return;
                File.WriteAllText(error, "Zeitlimit erreicht. Game-Tab sichtbar lassen und Play nicht pausieren.");
            }
            stopping = true;
            EditorApplication.isPlaying = false;
        }
    }
}
