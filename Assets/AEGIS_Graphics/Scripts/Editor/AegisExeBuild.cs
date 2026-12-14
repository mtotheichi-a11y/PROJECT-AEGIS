using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class AegisExeBuild
{
    [MenuItem("AEGIS/EXE bauen (Windows 64-bit)")]
    public static void BuildWindowsExe()
    {
        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();

        if (scenes.Length == 0)
        {
            EditorUtility.DisplayDialog("AEGIS", "Keine aktive Szene in den Build Settings. Bitte Studio, HQ, Arena eintragen.", "OK");
            return;
        }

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
        if (report.summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"AEGIS BETA 1.1 EXE gebaut: {outputPath} ({report.summary.totalSize / (1024 * 1024)} MB)");
            EditorUtility.RevealInFinder(outputPath);
        }
        else
        {
            Debug.LogError($"AEGIS EXE-Build fehlgeschlagen: {report.summary.result}");
            EditorUtility.DisplayDialog("AEGIS", "EXE-Build fehlgeschlagen. Details in der Console.", "OK");
        }
    }
}
