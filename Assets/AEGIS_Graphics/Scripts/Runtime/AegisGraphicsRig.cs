using UnityEngine;
using UnityEngine.Rendering;

namespace AEGIS.Graphics
{
    /// <summary>
    /// Licht-Rig fuer Studio / HQ / Arena. Erzeugt bzw. aktualisiert drei
    /// Directional Lights (warmes Key, kuehles Fill, tuerkises Rim),
    /// Ambient, Nebel und Abendhimmel. Bestehende Szenen-Objekte ausserhalb
    /// dieses GameObjects werden nicht veraendert.
    /// Kompiliert ohne URP-Paket (Built-in und URP), keine URP-Typen.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class AegisGraphicsRig : MonoBehaviour
    {
        public enum Profile { Studio, HQ, Arena }

        [Tooltip("Studio = Char-Nahaufnahme, HQ = Basis innen, Arena = Kampf aussen/abends")]
        public Profile profile = Profile.HQ;
        [Tooltip("Beim Aktivieren automatisch anwenden")]
        public bool applyOnEnable = true;
        [Tooltip("Optional: AEGIS_EveningSky-Material. Leer = wird per Shader gesucht")]
        public Material eveningSky;
        [Tooltip("Schatten-Distanz in Metern (mobil eng halten)")]
        [Range(15f, 120f)] public float shadowDistance = 45f;

        private void OnEnable()
        {
            if (applyOnEnable) Apply();
        }

        [ContextMenu("AEGIS Rig anwenden")]
        public void Apply()
        {
            switch (profile)
            {
                case Profile.Studio:
                    SetupLight("AEGIS_Key", new Vector3(35f, -35f, 0f),
                        new Color(1f, 0.92f, 0.82f), 2.6f, true);
                    SetupLight("AEGIS_Fill", new Vector3(20f, 55f, 0f),
                        new Color(0.62f, 0.74f, 0.95f), 0.7f, false);
                    SetupLight("AEGIS_Rim", new Vector3(25f, 160f, 0f),
                        new Color(0.25f, 0.9f, 0.95f), 1.6f, false);
                    SetAmbient(new Color(0.32f, 0.38f, 0.5f), new Color(0.14f, 0.15f, 0.2f), 0.85f);
                    SetFog(false, Color.black, 0f, 0f);
                    break;
                case Profile.Arena:
                    SetupLight("AEGIS_Key", new Vector3(28f, -55f, 0f),
                        new Color(1f, 0.72f, 0.5f), 2.9f, true);
                    SetupLight("AEGIS_Fill", new Vector3(35f, 70f, 0f),
                        new Color(0.5f, 0.65f, 0.95f), 0.55f, false);
                    SetupLight("AEGIS_Rim", new Vector3(18f, 150f, 0f),
                        new Color(0.2f, 0.9f, 0.95f), 1.9f, false);
                    SetAmbient(new Color(0.3f, 0.42f, 0.62f), new Color(0.1f, 0.11f, 0.16f), 0.8f);
                    SetFog(true, new Color(0.16f, 0.22f, 0.34f), 35f, 140f);
                    break;
                default: // HQ
                    SetupLight("AEGIS_Key", new Vector3(42f, -30f, 0f),
                        new Color(1f, 0.9f, 0.8f), 2.4f, true);
                    SetupLight("AEGIS_Fill", new Vector3(25f, 60f, 0f),
                        new Color(0.6f, 0.75f, 0.95f), 0.65f, false);
                    SetupLight("AEGIS_Rim", new Vector3(20f, 165f, 0f),
                        new Color(0.25f, 0.88f, 0.92f), 1.3f, false);
                    SetAmbient(new Color(0.34f, 0.42f, 0.55f), new Color(0.13f, 0.14f, 0.18f), 0.9f);
                    SetFog(true, new Color(0.12f, 0.16f, 0.24f), 45f, 160f);
                    break;
            }

            ApplySky();
            // Mobil: enge Schatten-Distanz. Unter URP steuert das Pipeline-Asset
            // die Schatten; dieser Wert wirkt vor allem im Built-in-Pfad.
            QualitySettings.shadowDistance = shadowDistance;
            QualitySettings.shadowCascades = 2;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        }

        private Light SetupLight(string lightName, Vector3 euler, Color color, float intensity, bool shadows)
        {
            Transform child = transform.Find(lightName);
            GameObject go = child != null ? child.gameObject : new GameObject(lightName);
            if (child == null) go.transform.SetParent(transform, false);
            go.transform.localRotation = Quaternion.Euler(euler);
            Light light = go.GetComponent<Light>();
            if (light == null) light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            light.shadowStrength = 0.85f;
            light.shadowBias = 0.04f;
            light.shadowNormalBias = 0.35f;
            light.shadowNearPlane = 0.2f;
            return light;
        }

        private void SetAmbient(Color sky, Color ground, float intensity)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = Color.Lerp(sky, ground, 0.5f);
            RenderSettings.ambientGroundColor = ground;
            RenderSettings.ambientIntensity = intensity;
            RenderSettings.reflectionIntensity = 0.7f;
        }

        private void SetFog(bool enabled, Color color, float start, float end)
        {
            RenderSettings.fog = enabled;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = color;
            RenderSettings.fogStartDistance = start;
            RenderSettings.fogEndDistance = end;
        }

        private void ApplySky()
        {
            Material sky = eveningSky;
            if (sky == null)
            {
                Shader shader = Shader.Find("AEGIS/EveningSky");
                if (shader != null) sky = new Material(shader) { name = "AEGIS_EveningSky (Runtime)" };
            }
            if (sky != null && profile != Profile.Studio)
                RenderSettings.skybox = sky;
        }
    }
}
