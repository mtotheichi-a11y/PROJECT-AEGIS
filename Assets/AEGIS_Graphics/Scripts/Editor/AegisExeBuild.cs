using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AegisExeBuild
{
    [MenuItem("AEGIS/EXE bauen (Windows 64-bit)")]
    public static void BuildWindowsExe()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
            throw new System.InvalidOperationException("Windows x64 Build Support fehlt.");

        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0 || scenes[0] != "Assets/Scenes/DeadWorld.unity" || !scenes.All(File.Exists))
            throw new InvalidDataException("Build-Profil prüfen. Startszene muss Assets/Scenes/DeadWorld.unity sein. Alle aktiven Szenen müssen vorhanden sein.");

        DeadWorld.AegisTools.ValidateImport(false);

        string outputDir = Path.Combine("Builds", "Windows");
        Directory.CreateDirectory(outputDir);
        string outputPath = Path.Combine(outputDir, "PROJECT-AEGIS_BETA_1.1.exe");

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outputPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded || !File.Exists(outputPath))
            throw new System.InvalidOperationException($"AEGIS EXE-Build fehlgeschlagen ({report.summary.result}). Siehe Console und Editor.log.");

        Debug.Log($"AEGIS BETA 1.1 EXE gebaut: {outputPath} ({report.summary.totalSize / (1024 * 1024)} MB)");
        if (!Application.isBatchMode) EditorUtility.RevealInFinder(outputPath);
    }
}
