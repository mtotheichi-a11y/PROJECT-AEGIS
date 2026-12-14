using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AegisWorld.Editor
{
    /// <summary>
    /// Menue AEGIS/GPU/Einrichten: GPU Skinning, Batching, SRP Batcher und
    /// Physik-/Quality-Werte setzen. Laeuft nur im Editor, speichert die
    /// ProjectSettings. DLSS wird bewusst nicht eingebaut: In URP braucht es
    /// ein Zusatzpaket, auf 1080p schafft die RTX 3060 Ti das nativ.
    /// </summary>
    public static class AegisGpuSetup
    {
        [MenuItem("AEGIS/GPU/Einrichten (GPU Skinning + Batching + PhysX)")]
        private static void Setup()
        {
            // Char-Animation auf der Grafikkarte statt CPU.
            PlayerSettings.gpuSkinning = true;
            // Statisches Batching fuer Gebaeude/Props, dynamisches fuer kleine Teile.
            PlayerSettings.SetBatchingForPlatform(BuildTargetGroup.Standalone, 1, 1);
            PlayerSettings.SetBatchingForPlatform(BuildTargetGroup.Android, 1, 0);

            QualitySettings.skinWeights = SkinWeights.FourBones;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            QualitySettings.softParticles = true;

            // SRP Batcher am aktiven URP-Asset einschalten (per Reflection,
            // damit das Script auch ohne URP-Paket kompiliert).
            var pipeline = GraphicsSettings.currentRenderPipeline;
            if (pipeline != null)
            {
                var prop = pipeline.GetType().GetProperty("useSRPBatcher",
                    BindingFlags.Public | BindingFlags.Instance);
                if (prop != null && prop.CanWrite)
                {
                    prop.SetValue(pipeline, true);
                    EditorUtility.SetDirty(pipeline);
                }
            }

            // PhysX: stabile 60 Hz, genauerer Solver.
            Time.fixedDeltaTime = 1f / 60f;
            Physics.defaultSolverIterations = 8;
            Physics.defaultSolverVelocityIterations = 2;
            Physics.sleepThreshold = 0.005f;
            Physics.bounceThreshold = 1.5f;
            Physics.defaultContactOffset = 0.01f;

            AssetDatabase.SaveAssets();
            Debug.Log("[AEGIS] GPU eingerichtet: GPU Skinning an, Batching Standalone " +
                      "statisch+dynamisch / Android statisch, SRP Batcher " +
                      (pipeline != null ? "an" : "kein URP-Asset aktiv") +
                      ", SkinWeights 4, Aniso an, PhysX 60 Hz. " +
                      "Grafikkarte: " + SystemInfo.graphicsDeviceName +
                      " | Compute: " + (SystemInfo.supportsComputeShaders ? "ja" : "nein"));
            EditorUtility.DisplayDialog("AEGIS GPU",
                "GPU Skinning, Batching, SRP Batcher und PhysX 60 Hz sind gesetzt.\n\n" +
                "Im Spiel: F9 Effekt-Qualitaet, F10 Performance-Anzeige, " +
                "F11 Haar-/Stoff-Spring-Bones.\n\n" +
                "Danach EXE bauen: AEGIS/EXE bauen (Windows 64-bit).",
                "OK");
        }

        [MenuItem("AEGIS/GPU/Status anzeigen")]
        private static void Status()
        {
            Debug.Log("[AEGIS] GPU-Status: " + SystemInfo.graphicsDeviceName +
                      " | VRAM " + SystemInfo.graphicsMemorySize + " MB" +
                      " | Compute " + SystemInfo.supportsComputeShaders +
                      " | Instancing " + SystemInfo.supportsInstancing +
                      " | GPU Skinning (PlayerSettings) " + PlayerSettings.gpuSkinning +
                      " | Shader-Level " + SystemInfo.graphicsShaderLevel);
        }
    }
}
