using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AegisWorld
{
    /// <summary>
    /// GPU-/PhysX-Pass (Patch v15): Compute-Partikel (Regen/Schnee/Funken) mit
    /// Instanced-Draw und Fallback auf die bisherigen ParticleSystems, wenn die
    /// Plattform kein Compute unterstuetzt (z. B. aeltere Android-Geraete).
    /// Dazu PhysX-Einstellungen, Truemmer-Ragdoll bei Gegner-Tod, Federungs-
    /// Anzeige an Fahrzeugen (in AegisVehicle), Haar-/Stoff-Spring-Bones und
    /// eine Performance-Anzeige (F10). Qualitaet teilt sich F9 mit den
    /// Kampf-Effekten: 0 Aus, 1 Niedrig, 2 Hoch. F11 schaltet Spring-Bones.
    /// GPU Skinning selbst ist eine PlayerSettings-Option und wird ueber das
    /// Editor-Menue AEGIS/GPU/Einrichten gesetzt (siehe AegisGpuSetup).
    /// </summary>
    public static class AegisGpu
    {
        public static bool ComputeSupported =>
            SystemInfo.supportsComputeShaders && SystemInfo.supportsInstancing;

        public static bool SpringEnabled
        {
            get => PlayerPrefs.GetInt("AEGIS_SPRING", 1) == 1;
            set { PlayerPrefs.SetInt("AEGIS_SPRING", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        private static AegisGpuManager manager;
        private static AegisGpuManager Manager
        {
            get
            {
                if (manager == null)
                {
                    var go = new GameObject("AEGIS GPU");
                    Object.DontDestroyOnLoad(go);
                    manager = go.AddComponent<AegisGpuManager>();
                }
                return manager;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            ApplyPhysicsSettings();
            _ = Manager; // Manager fuer F10/F11 und Partikel bereitstellen
            Debug.Log("[AEGIS] GPU: " + SystemInfo.graphicsDeviceName +
                      " | Compute: " + (ComputeSupported ? "ja" : "nein (Fallback Partikel)") +
                      " | VRAM: " + SystemInfo.graphicsMemorySize + " MB");
        }

        /// <summary>PhysX (Unity-Physik) auf stabile 60 Hz stellen, Solver
        /// etwas genauer als Standard. Keine Gameplay-Werte, nur Stabilitaet.</summary>
        public static void ApplyPhysicsSettings()
        {
            Time.fixedDeltaTime = 1f / 60f;
            Physics.defaultSolverIterations = 8;
            Physics.defaultSolverVelocityIterations = 2;
            Physics.sleepThreshold = 0.005f;
            Physics.bounceThreshold = 1.5f;
            Physics.defaultContactOffset = 0.01f;
        }

        /// <summary>Funken-Burst ueber Compute. false = Aufrufer nutzt Fallback.</summary>
        public static bool Sparks(Vector3 at, Color color, int count, float speed)
        {
            if (!ComputeSupported || AegisCombatFx.Quality == 0 || !Manager.CanDraw) return false;
            Manager.Burst(at, color, count, speed, 5.5f, 0.55f, 0.045f);
            return true;
        }

        /// <summary>Regen/Schnee als Compute-Partikel um einen Punkt.
        /// false = Aufrufer nutzt das bisherige ParticleSystem.</summary>
        public static bool Weather(Vector3 follow, bool active, bool snow)
        {
            if (!ComputeSupported || !Manager.CanDraw) return false;
            Manager.SetWeather(follow, active, snow);
            return true;
        }

        public static void StopWeather()
        {
            if (manager != null) manager.SetWeather(Vector3.zero, false, false);
        }

        /// <summary>Truemmer-Ragdoll: sichtbare Teile des Gegners als physikalische
        /// Bruchstuecke weiterfliegen lassen, Original wird wie bisher entfernt.
        /// Nur Darstellung, Schaden/Spielstand unveraendert.</summary>
        public static void Debris(GameObject body, Vector3 impulse)
        {
            if (!body || AegisCombatFx.Quality == 0) return;
            int budget = AegisCombatFx.Quality == 2 ? 14 : 7;
            var renderers = body.GetComponentsInChildren<MeshRenderer>();
            foreach (var r in renderers)
            {
                if (budget-- <= 0) break;
                var filter = r.GetComponent<MeshFilter>();
                if (!filter || !filter.sharedMesh) continue;
                var piece = new GameObject("AEGIS Truemmer");
                piece.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                piece.transform.localScale = r.transform.lossyScale;
                piece.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                piece.AddComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials;
                var bounds = filter.sharedMesh.bounds;
                var col = piece.AddComponent<BoxCollider>();
                col.center = bounds.center;
                col.size = Vector3.Max(bounds.size, Vector3.one * 0.05f);
                var rb = piece.AddComponent<Rigidbody>();
                rb.mass = 2f;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                rb.AddForce(impulse + Random.insideUnitSphere * 1.6f + Vector3.up * 1.8f,
                    ForceMode.Impulse);
                rb.AddTorque(Random.insideUnitSphere * 6f, ForceMode.Impulse);
                Object.Destroy(piece, 2.6f);
            }
        }

        /// <summary>Haar-/Stoff-Spring-Bones an vorhandene Knochen haengen
        /// (Namen mit hair/ponytail/skirt/cloth/cape/ribbon/tail). Ohne passende
        /// Knochen passiert nichts. Abschaltbar mit F11.</summary>
        public static void AttachSpringBones(GameObject actor)
        {
            if (!actor) return;
            var found = new List<Transform>();
            foreach (var t in actor.GetComponentsInChildren<Transform>())
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("hair") || n.Contains("ponytail") || n.Contains("skirt") ||
                    n.Contains("cloth") || n.Contains("cape") || n.Contains("ribbon") ||
                    n.Contains("tail"))
                    found.Add(t);
                if (found.Count >= 24) break;
            }
            if (found.Count == 0) return;
            var spring = actor.GetComponent<AegisSpringBones>() ??
                         actor.AddComponent<AegisSpringBones>();
            spring.Init(found);
            Debug.Log("[AEGIS] Spring-Bones: " + found.Count + " Knochen an " + actor.name);
        }
    }

    /// <summary>Einfache Federung fuer Haar-/Stoff-Knochen: Rotation folgt der
    /// Bewegung der Figur verzoegert nach, mit Rueckstellkraft und Daempfung.</summary>
    public sealed class AegisSpringBones : MonoBehaviour
    {
        private readonly List<Transform> bones = new List<Transform>();
        private readonly List<Quaternion> rest = new List<Quaternion>();
        private readonly List<Vector3> velocity = new List<Vector3>();
        private Vector3 lastPos;

        public void Init(List<Transform> found)
        {
            bones.Clear(); rest.Clear(); velocity.Clear();
            foreach (var b in found)
            {
                bones.Add(b);
                rest.Add(b.localRotation);
                velocity.Add(Vector3.zero);
            }
            lastPos = transform.position;
        }

        private void LateUpdate()
        {
            if (!AegisGpu.SpringEnabled || bones.Count == 0) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            Vector3 move = (transform.position - lastPos) / dt;
            lastPos = transform.position;
            Vector3 localMove = transform.InverseTransformDirection(move);
            for (int i = 0; i < bones.Count; i++)
            {
                if (!bones[i]) continue;
                // Feder: Ziel ist Ruhepose plus Gegenbewegung, gedaempft.
                Vector3 target = new Vector3(
                    Mathf.Clamp(localMove.z * 4f, -18f, 18f), 0f,
                    Mathf.Clamp(-localMove.x * 4f, -18f, 18f));
                Vector3 current = (Quaternion.Inverse(rest[i]) * bones[i].localRotation).eulerAngles;
                if (current.x > 180f) current.x -= 360f;
                if (current.z > 180f) current.z -= 360f;
                Vector3 v = velocity[i];
                v += ((target - new Vector3(current.x, 0f, current.z)) * 42f - v * 7f) * dt;
                velocity[i] = v;
                Vector3 next = new Vector3(current.x, 0f, current.z) + v * dt;
                bones[i].localRotation = rest[i] * Quaternion.Euler(next.x, 0f, next.z);
            }
        }
    }

    /// <summary>Compute-Partikel-Manager: ein Buffer fuer Funken, Regen und
    /// Schnee, Simulation im Compute-Shader, Zeichnen instanziert als
    /// Billboard-Quads. Faellt still aus, wenn Shader/Compute fehlen.</summary>
    public sealed class AegisGpuManager : MonoBehaviour
    {
        private const int Capacity = 8192;
        private struct Particle
        {
            public Vector4 PosSize;
            public Vector4 VelLife;
            public Vector4 Color;
        }

        private readonly Particle[] cpu = new Particle[Capacity];
        private ComputeBuffer buffer;
        private ComputeShader compute;
        private int kernel = -1;
        private Material material;
        private Mesh quad;
        private int cursor;
        private bool ready;
        internal bool CanDraw => ready && material && material.enableInstancing && material.shader.isSupported;
        private MaterialPropertyBlock drawProperties;
        private static readonly int InstanceOffset = Shader.PropertyToID("_InstanceOffset");
        private const int BatchSize = 1023;
        private float remainingLife;
        private bool weatherActive;
        private bool weatherSnow;
        private Vector3 weatherFollow;
        private float emitAccumulator;
        private bool overlay;
        private float fpsSmooth = 60f;

        private void Awake()
        {
            if (!AegisGpu.ComputeSupported) return;
            compute = Resources.Load<ComputeShader>("AEGIS_Gpu/AegisParticles");
            var shader = Shader.Find("AEGIS/GpuParticle");
            if (!compute || !compute.HasKernel("Simulate") || !shader || !shader.isSupported ||
                GraphicsSettings.currentRenderPipeline == null)
            {
                Debug.LogWarning("[AEGIS] GPU-Partikel oder URP nicht verfügbar, Fallback aktiv.");
                return;
            }
            kernel = compute.FindKernel("Simulate");
            buffer = new ComputeBuffer(Capacity, 48);
            buffer.SetData(cpu);
            material = new Material(shader) { enableInstancing = true };
            drawProperties = new MaterialPropertyBlock();
            material.SetBuffer("_Particles", buffer);
            material.SetTexture("_MainTex", AegisCombatFx.ParticleTexture());
            quad = new Mesh
            {
                vertices = new[]
                {
                    new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0),
                    new Vector3(.5f, .5f, 0), new Vector3(-.5f, .5f, 0)
                },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            // The shader expands positions in world space, independently of the identity matrices.
            quad.bounds = new Bounds(Vector3.zero,Vector3.one*300f);
            ready = true;
        }

        private void OnDestroy()
        {
            ready = false;
            if (buffer != null) buffer.Release();
            if (material) Destroy(material);
            if (quad) Destroy(quad);
        }

        private int dirtyStart = -1;
        private int dirtyCount;

        private void Spawn(Vector3 pos, Vector3 vel, Color color, float life, float size)
        {
            remainingLife = Mathf.Max(remainingLife, life);
            if (dirtyStart < 0) { dirtyStart = cursor; dirtyCount = 0; }
            cpu[cursor] = new Particle
            {
                PosSize = new Vector4(pos.x, pos.y, pos.z, size),
                VelLife = new Vector4(vel.x, vel.y, vel.z, life),
                Color = color
            };
            cursor = (cursor + 1) % Capacity;
            dirtyCount++;
        }

        /// <summary>Nur den neu beschriebenen Ring-Bereich zur GPU laden
        /// statt des ganzen Buffers (weniger Bandbreite, kein GC).</summary>
        private void FlushDirty()
        {
            if (dirtyStart < 0 || buffer == null) { dirtyStart = -1; dirtyCount = 0; return; }
            int count = Mathf.Min(dirtyCount, Capacity);
            int first = Mathf.Min(count, Capacity - dirtyStart);
            buffer.SetData(cpu, dirtyStart, dirtyStart, first);
            if (count > first) buffer.SetData(cpu, 0, 0, count - first);
            dirtyStart = -1; dirtyCount = 0;
        }

        public void Burst(Vector3 at, Color color, int count, float speed,
                          float gravity, float life, float size)
        {
            if (!CanDraw) return;
            int n = AegisCombatFx.Quality == 2 ? count * 3 : count;
            for (int i = 0; i < n; i++)
            {
                Vector3 dir = Random.insideUnitSphere;
                dir.y = Mathf.Abs(dir.y) * 0.9f + 0.25f;
                Spawn(at, dir.normalized * speed * Random.Range(0.35f, 1f),
                    color, life * Random.Range(0.6f, 1.25f), size * Random.Range(0.7f, 1.5f));
            }
            FlushDirty();
            _ = gravity; // Gravitation wirkt global im Compute (Funken/Wetter getrennt per Frame gesetzt)
        }

        public void SetWeather(Vector3 follow, bool active, bool snow)
        {
            weatherFollow = follow;
            weatherActive = active && AegisCombatFx.Quality > 0;
            weatherSnow = snow;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F10)) overlay = !overlay;
            if (Input.GetKeyDown(KeyCode.F11))
            {
                AegisGpu.SpringEnabled = !AegisGpu.SpringEnabled;
                Debug.Log("[AEGIS] Spring-Bones: " + (AegisGpu.SpringEnabled ? "an" : "aus"));
            }
            if (Time.deltaTime > 0f)
                fpsSmooth = Mathf.Lerp(fpsSmooth, 1f / Time.deltaTime, 0.05f);
            if (!CanDraw) return;

            if (weatherActive)
            {
                float rate = AegisCombatFx.Quality == 2
                    ? (weatherSnow ? 900f : 2600f)
                    : (weatherSnow ? 350f : 1000f);
                emitAccumulator += rate * Time.deltaTime;
                int emit = Mathf.FloorToInt(emitAccumulator);
                emitAccumulator -= emit;
                for (int i = 0; i < emit; i++)
                {
                    Vector3 pos = weatherFollow + new Vector3(
                        Random.Range(-16f, 16f), Random.Range(9f, 15f), Random.Range(-16f, 16f));
                    if (weatherSnow)
                        Spawn(pos, new Vector3(Random.Range(-.6f, .6f), Random.Range(-1.6f, -1f),
                                Random.Range(-.6f, .6f)),
                            new Color(.95f, .97f, 1f, .9f), 9f, Random.Range(.035f, .08f));
                    else
                        Spawn(pos, new Vector3(-1.4f + .8f*Mathf.Sin(Time.time*.74f), Random.Range(-16f,-12f), .32f),
                            new Color(.65f, .78f, .95f, .55f), 1.4f, -Random.Range(.013f, .023f));
                }
                if (emit > 0) FlushDirty();
            }

            // Do not dispatch or draw an empty buffer in the editor or menus.
            if (remainingLife <= 0f) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            remainingLife -= dt;
            compute.SetBuffer(kernel, "_Particles", buffer);
            compute.SetFloat("_DeltaTime", dt);
            compute.SetFloat("_Gravity", weatherSnow && weatherActive ? 0.25f : 5.5f);
            compute.SetInt("_Count", Capacity);
            compute.Dispatch(kernel, Capacity / 64, 1, 1);

            DrawAll();
        }

        private Matrix4x4[][] slices;
        private void DrawAll()
        {
            if (slices == null)
            {
                // Einmal vorbereiten, danach kein GC pro Frame.
                var list = new List<Matrix4x4[]>();
                for (int start = 0; start < Capacity; start += BatchSize)
                {
                    int count = Mathf.Min(BatchSize, Capacity - start);
                    var slice = new Matrix4x4[count];
                    for (int i = 0; i < count; i++) slice[i] = Matrix4x4.identity;
                    list.Add(slice);
                }
                slices = list.ToArray();
            }
            // DrawMeshInstanced nimmt max. 1023 Instanzen pro Aufruf.
            // Unity copies this property block per draw. Shared material changes would affect all batches.
            for (int i = 0; i < slices.Length; i++)
            {
                drawProperties.SetInt(InstanceOffset, i * BatchSize);
                Graphics.DrawMeshInstanced(quad, 0, material, slices[i],
                    slices[i].Length, drawProperties, ShadowCastingMode.Off, false);
            }
        }

        private void OnGUI()
        {
            if (!overlay) return;
            float ms = fpsSmooth > 0f ? 1000f / fpsSmooth : 0f;
            string text =
                "AEGIS GPU  ·  " + Mathf.RoundToInt(fpsSmooth) + " FPS  ·  " + ms.ToString("F1") + " ms\n" +
                SystemInfo.graphicsDeviceName + "  ·  " + SystemInfo.graphicsMemorySize + " MB VRAM\n" +
                "Compute-Partikel: " + (CanDraw ? "aktiv (" + Capacity + ")" : "Fallback") +
                "  ·  FX-Qualitaet (F9): " + AegisCombatFx.Quality +
                "  ·  Spring-Bones (F11): " + (AegisGpu.SpringEnabled ? "an" : "aus") + "\n" +
                "PhysX 60 Hz  ·  GPU Skinning: Editor-Menue AEGIS/GPU/Einrichten";
            GUI.Box(new Rect(14, 14, 560, 86), text);
        }
    }
}
