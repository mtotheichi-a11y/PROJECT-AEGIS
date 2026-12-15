using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AegisWorld
{
    /// <summary>
    /// Sichtbare Waffen + Kampf-Effekte, komplett prozedural (keine externen Assets).
    /// Der Griff der Waffe sitzt an der Hand (Fallback: Brustanker). Ausrichtung in
    /// Blickrichtung der Figur, damit unbekannte Knochen-Achsen der FBX-Rigs nichts
    /// verdrehen; Trage-/Zielpose wird aus der Handhoehe abgeleitet (siehe WeaponTunings).
    /// Effekte sind gepoolt. Qualitaet: F9 schaltet Hoch/Niedrig/Aus (PlayerPrefs).
    /// </summary>
    public static class AegisCombatFx
    {
        public static readonly string[] WeaponNames =
        {
            "Sturmgewehr", "Pistole + Sanitaetsgeraet", "Scharfschuetzengewehr",
            "Technik-Karabiner", "Schweres Gewehr + Armschild", "Kompaktkarabiner",
            "Spezial-MG", "Großschild + Pistole"
        };

        private static readonly Color[] Accents =
        {
            new Color(.42f,.78f,.85f), new Color(.85f,.66f,.46f), new Color(.47f,.81f,.75f),
            new Color(.58f,.73f,.51f), new Color(.81f,.55f,.62f), new Color(.40f,.48f,.32f),
            new Color(.33f,.39f,.32f), new Color(.45f,.46f,.35f)
        };

        /// <summary>Feinjustierung der Waffenlage pro Char/Waffentyp (Patch v12).
        /// Grip: lokaler Punkt der Waffe, der exakt in der Hand liegen muss
        /// (Mitte des Griffstuecks aus BuildWeapon). HandOffset: Verschiebung des
        /// Griffpunkts gegenueber dem Handknochen in Figurenachsen
        /// (x = rechts, y = hoch, z = vor), Meter.
        /// CarryPitch: Neigung der Muendung nach unten bei haengendem Arm
        /// (Studio/Idle), AimPitch bei gehobener Hand (Kampf), Grad.
        /// CarryYaw/AimYaw: seitliches Ausschwenken, Roll: Verkanten um die
        /// Laufachse, Grad. AimHandHeight: Handhoehe ueber Boden (Meter, bei
        /// Figurenhoehe ~1,7 m), ab der voll in Zielpose ueberblendet ist;
        /// 0,30 m darunter beginnt die Ueberblendung.</summary>
        internal struct WeaponTuning
        {
            public Vector3 Grip, HandOffset;
            public float CarryPitch, AimPitch, CarryYaw, AimYaw, Roll, AimHandHeight;
            public WeaponTuning(Vector3 grip, Vector3 handOffset, float carryPitch, float aimPitch,
                                float carryYaw, float aimYaw, float roll, float aimHandHeight)
            {
                Grip = grip; HandOffset = handOffset;
                CarryPitch = carryPitch; AimPitch = aimPitch;
                CarryYaw = carryYaw; AimYaw = aimYaw; Roll = roll;
                AimHandHeight = aimHandHeight;
            }
        }

        // Reihenfolge wie WeaponNames: Viki, Sophia, Mara, Jonas, Alex, Lena, Erik, Tom.
        // Kleine Korrekturen hier eintragen, nicht im Rig-Code (siehe docs/WAFFENLAGE_DE.md).
        private static readonly WeaponTuning[] WeaponTunings =
        {
            // Viki: Sturmgewehr, Griff nah an der Hand, Muendung im Studio deutlich gesenkt
            new WeaponTuning(new Vector3(0f,-.085f,.02f), new Vector3(.015f,-.01f,.03f), 60f, 2f, 10f, 0f, -6f, 1.24f),
            // Sophia: Pistole + Sanitaetsgeraet, kurz, weniger Neigung
            new WeaponTuning(new Vector3(0f,-.085f,.02f), new Vector3(.01f,0f,.025f), 34f, 0f, 8f, 0f, -4f, 1.20f),
            // Mara: Scharfschuetzengewehr, lang -> staerkste Trage-Neigung, Muendung weg vom Boden
            new WeaponTuning(new Vector3(0f,-.085f,.02f), new Vector3(.015f,-.01f,.03f), 66f, 1f, 10f, 0f, -6f, 1.26f),
            // Jonas: Technik-Karabiner
            new WeaponTuning(new Vector3(0f,-.085f,.02f), new Vector3(.015f,-.01f,.03f), 56f, 2f, 10f, 0f, -6f, 1.24f),
            // Alex: schweres Gewehr + Armschild links, Schild soll nicht zu stark kippen
            new WeaponTuning(new Vector3(0f,-.085f,.02f), new Vector3(.02f,-.01f,.03f), 46f, 2f, 8f, 0f, -4f, 1.24f),
            // Lena: Kompaktkarabiner, kuerzer -> etwas flacher getragen
            new WeaponTuning(new Vector3(0f,-.085f,.02f), new Vector3(.015f,-.01f,.03f), 52f, 2f, 10f, 0f, -6f, 1.22f),
            // Erik: Spezial-MG, schwer -> steil getragen, kaum Roll
            new WeaponTuning(new Vector3(0f,-.085f,.02f), new Vector3(.02f,-.015f,.03f), 62f, 3f, 9f, 0f, -3f, 1.26f),
            // Tom: Großschild + Pistole, Schild bleibt fast senkrecht vor der Figur
            new WeaponTuning(new Vector3(0f,-.085f,.02f), new Vector3(.01f,0f,.04f), 10f, 0f, 4f, 0f, 0f, 1.18f)
        };

        internal static WeaponTuning TuningFor(int charId) =>
            WeaponTunings[Mathf.Clamp(charId, 0, WeaponTunings.Length - 1)];

        private static readonly Dictionary<int, Transform> Muzzles = new Dictionary<int, Transform>();
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        // 0 = Aus, 1 = Niedrig, 2 = Hoch
        public static int Quality
        {
            get => PlayerPrefs.GetInt("AEGIS_FX_QUALITY", 2);
            set { PlayerPrefs.SetInt("AEGIS_FX_QUALITY", Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); }
        }

        private static AegisFxManager manager;
        private static AegisFxManager Manager
        {
            get
            {
                if (manager == null)
                {
                    var go = new GameObject("AEGIS Kampf-Effekte");
                    UnityEngine.Object.DontDestroyOnLoad(go);
                    manager = go.AddComponent<AegisFxManager>();
                }
                return manager;
            }
        }

        internal static Material Mat(Color color, float emission = 0f, bool transparent = false)
        {
            string key = color.r.ToString("F2") + color.g.ToString("F2") + color.b.ToString("F2")
                         + color.a.ToString("F2") + emission.ToString("F2") + transparent;
            if (Materials.TryGetValue(key, out var cached) && cached) return cached;
            bool urp = GraphicsSettings.currentRenderPipeline != null;
            Shader shader = transparent
                ? Shader.Find(urp ? "Universal Render Pipeline/Particles/Unlit" : "Particles/Standard Unlit")
                  ?? Shader.Find("Sprites/Default")
                : Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard");
            var mat = new Material(shader) { color = color };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", .45f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", .55f);
            if (emission > 0f && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * emission);
            }
            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 1f); // additiv, wo unterstuetzt
                mat.renderQueue = 3000;
            }
            Materials[key] = mat;
            return mat;
        }

        private static Material particleMaterial;

        /// <summary>Weiche runde Partikel-Textur (radialer Verlauf) statt eckiger Quads.
        /// Farbe kommt aus startColor des ParticleSystems, Material bleibt weiss.</summary>
        internal static Material ParticleMat()
        {
            if (particleMaterial) return particleMaterial;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                name = "AEGIS Soft Particle",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + .5f) / n * 2f - 1f;
                float dy = (y + .5f) / n * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a); // Smoothstep: weicher Rand
                pixels[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            bool urp = GraphicsSettings.currentRenderPipeline != null;
            Shader shader = Shader.Find(urp ? "Universal Render Pipeline/Particles/Unlit"
                                            : "Particles/Standard Unlit")
                            ?? Shader.Find("Sprites/Default");
            particleMaterial = new Material(shader) { name = "AEGIS Soft Particle", color = Color.white };
            if (particleMaterial.HasProperty("_BaseMap")) particleMaterial.SetTexture("_BaseMap", tex);
            if (particleMaterial.HasProperty("_MainTex")) particleMaterial.SetTexture("_MainTex", tex);
            if (particleMaterial.HasProperty("_BaseColor")) particleMaterial.SetColor("_BaseColor", Color.white);
            if (particleMaterial.HasProperty("_Surface")) particleMaterial.SetFloat("_Surface", 1f);
            if (particleMaterial.HasProperty("_Blend")) particleMaterial.SetFloat("_Blend", 0f); // Alpha
            if (particleMaterial.HasProperty("_ZWrite")) particleMaterial.SetFloat("_ZWrite", 0f);
            particleMaterial.renderQueue = 3000;
            return particleMaterial;
        }

        /// <summary>Weiche Partikel-Textur fuer die GPU-Partikel (AegisGpu).</summary>
        internal static Texture ParticleTexture()
        {
            var mat = ParticleMat();
            return mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap")
                ? mat.GetTexture("_BaseMap") : mat.mainTexture;
        }

        private static Transform FindBone(GameObject actor, params string[] names)
        {
            var all = actor.GetComponentsInChildren<Transform>(true);
            foreach (string wanted in names)
                foreach (var t in all)
                    if (string.Equals(t.name, wanted, StringComparison.OrdinalIgnoreCase)) return t;
            foreach (var t in all)
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("hand") && (n.Contains(".r") || n.Contains("right") || n.EndsWith("13"))) return t;
            }
            return null;
        }

        /// <summary>Waffe an Figur haengen. Wird aus Actors.Create fuer jeden Char gerufen.</summary>
        public static void AttachWeapon(GameObject actor, int charId)
        {
            if (!actor) return;
            charId = Mathf.Clamp(charId, 0, 7);
            if (actor.transform.Find("AEGIS Waffe")) return;
            try
            {
                var holder = new GameObject("AEGIS Waffe");
                holder.transform.SetParent(actor.transform, false);
                var rig = holder.AddComponent<AegisWeaponRig>();
                rig.Hand = FindBone(actor, "hand.R", "Hand_R", "RightHand", "hand13",
                                    "lowerarm02.R", "lowerArm12", "forearm.R");
                rig.LeftHand = FindBone(actor, "hand.L", "Hand_L", "LeftHand", "hand7",
                                        "lowerarm02.L", "lowerArm6", "forearm.L");
                rig.Facing = actor.transform.parent != null ? actor.transform.parent : actor.transform;
                rig.Owner = actor.transform;
                rig.CharId = charId;
                // lowerarm/forearm ist kein echter Handknochen: Griff etwas Richtung
                // Handgelenk schieben (wird im Rig als Offset angewendet).
                rig.ForearmBone = rig.Hand && (rig.Hand.name.IndexOf("lowerarm", StringComparison.OrdinalIgnoreCase) >= 0
                    || rig.Hand.name.IndexOf("forearm", StringComparison.OrdinalIgnoreCase) >= 0);
                Transform muzzle = BuildWeapon(holder.transform, charId, Accents[charId]);
                Muzzles[charId] = muzzle;
                Debug.Log("[AEGIS] Waffe " + WeaponNames[charId] + " an Char " + charId +
                          (rig.Hand ? " (Hand: " + rig.Hand.name + ")" : " (Fallback Brustanker)"));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[AEGIS] Waffe konnte nicht angehaengt werden: " + ex.Message);
            }
        }

        public static Vector3 MuzzlePosition(int charId, Vector3 fallback)
        {
            if (Muzzles.TryGetValue(charId, out var muzzle) && muzzle) return muzzle.position;
            return fallback;
        }

        // ---------- Effekt-API (von Defense gerufen, aendert keine Spielwerte) ----------

        public static void Shot(int charId, Vector3 fallbackFrom, Vector3 to, Color color)
        {
            if (Quality == 0) return;
            Vector3 from = MuzzlePosition(charId, fallbackFrom);
            Manager.Tracer(from, to, color);
            Manager.MuzzleFlash(from, color);
            Manager.Sparks(to, color, Quality == 2 ? 10 : 5, 2.2f);
        }

        public static void Impact(Vector3 at, Color color, bool big = false)
        {
            if (Quality == 0) return;
            Manager.Sparks(at, color, big ? 26 : 12, big ? 4f : 2.6f);
            Manager.Flash(at, color, big ? .85f : .45f);
        }

        public static void Death(Vector3 at, Color color)
        {
            if (Quality == 0) return;
            Manager.Sparks(at, color, Quality == 2 ? 42 : 20, 5f);
            Manager.Flash(at, color, 1.4f);
            Manager.Ring(at + Vector3.up * .1f, color, 2.6f, .55f);
        }

        /// <summary>Faehigkeiten F1-F8: 0 Schild, 1 Impuls, 2 Stoerung, 3 Scan,
        /// 4 Fokus, 5 Heilung, 6 Vorrat, 7 Sprint.</summary>
        public static void Ability(int slot, Vector3 center)
        {
            if (Quality == 0) return;
            switch (slot)
            {
                case 0: Manager.Bubble(center + Vector3.up * 1.05f, new Color(.35f,.85f,1f,.16f), 4f); break;
                case 1: Manager.Ring(center + Vector3.up * .6f, new Color(.72f,.5f,1f), 9f, .7f);
                        Manager.Flash(center + Vector3.up * 1.1f, new Color(.72f,.5f,1f), 1.2f); break;
                case 2: Manager.Ring(center + Vector3.up * .4f, new Color(.55f,.35f,1f), 7f, .9f); break;
                case 3: Manager.Ring(center + Vector3.up * .25f, new Color(.3f,.95f,.85f), 14f, 1.1f); break;
                case 4: Manager.Ring(center + Vector3.up * .15f, new Color(1f,.78f,.3f), 2.2f, .8f);
                        Manager.Sparks(center + Vector3.up * 1.2f, new Color(1f,.78f,.3f), 16, 1.4f); break;
                case 5: Manager.Ring(center + Vector3.up * .15f, new Color(.4f,1f,.55f), 2f, .9f);
                        Manager.Sparks(center + Vector3.up * .8f, new Color(.4f,1f,.55f), 20, 1.1f); break;
                case 6: Manager.Sparks(center + Vector3.up * 1f, new Color(1f,.72f,.28f), 14, 1.2f); break;
                case 7: Manager.Ring(center + Vector3.up * .1f, new Color(.45f,.9f,1f), 1.8f, .45f); break;
            }
        }

        public static void Special(Vector3 center)
        {
            if (Quality == 0) return;
            Manager.Ring(center + Vector3.up * .5f, new Color(1f,.62f,.25f), 12f, .9f);
            Manager.Flash(center + Vector3.up * 1.2f, new Color(1f,.62f,.25f), 1.8f);
        }

        public static void SetRain(Vector3 follow, bool raining)
        {
            if (!raining || Quality == 0)
            {
                AegisGpu.StopWeather();
                if (manager) manager.StopRain();
                return;
            }
            Manager.Rain(follow, true);
        }

        // ---------- Waffenbau (Primitive, Collider aus, Blickrichtung +Z) ----------

        private static GameObject Part(Transform parent, PrimitiveType type, Vector3 pos,
                                       Vector3 scale, Color color, float emission = 0f,
                                       Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = "Waffenteil";
            var col = go.GetComponent<Collider>();
            if (col) UnityEngine.Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = Mat(color, emission);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        private static Transform BuildWeapon(Transform root, int id, Color accent)
        {
            var dark = new Color(.13f,.14f,.16f);
            var steel = new Color(.32f,.35f,.38f);
            var grip = new Color(.20f,.18f,.16f);
            float len = id == 2 ? 1.05f : id == 1 || id == 7 ? .34f : id == 5 ? .62f : id == 6 ? .92f : .78f;
            float bulk = id == 6 || id == 4 ? 1.35f : 1f;

            // Gehaeuse, Lauf, Muendung
            Part(root, PrimitiveType.Cube, new Vector3(0,0,len*.28f), new Vector3(.055f*bulk,.085f*bulk,len*.62f), dark);
            Part(root, PrimitiveType.Cylinder, new Vector3(0,.012f,len*.78f),
                 new Vector3(.026f,.22f,.026f), steel, 0f, new Vector3(90,0,0));
            Part(root, PrimitiveType.Cylinder, new Vector3(0,.012f,len*.97f),
                 new Vector3(.038f,.05f,.038f), dark, 0f, new Vector3(90,0,0));
            // Griff + Abzugsschutz
            Part(root, PrimitiveType.Cube, new Vector3(0,-.085f,.02f), new Vector3(.045f,.13f,.06f), grip, 0f, new Vector3(18,0,0));
            Part(root, PrimitiveType.Cube, new Vector3(0,-.045f,.10f), new Vector3(.03f,.02f,.12f), steel);
            // Accent-Lichtstreifen (Char-Farbe)
            Part(root, PrimitiveType.Cube, new Vector3(.031f*bulk,0,len*.34f),
                 new Vector3(.006f,.018f,len*.42f), accent, 1.6f);
            Part(root, PrimitiveType.Cube, new Vector3(-.031f*bulk,0,len*.34f),
                 new Vector3(.006f,.018f,len*.42f), accent, 1.6f);

            if (id != 1 && id != 7)
            {
                // Magazin + Schulterstuetze + Visier
                Part(root, PrimitiveType.Cube, new Vector3(0,-.11f,len*.34f),
                     new Vector3(.04f,.16f,.07f), steel, 0f, new Vector3(-12,0,0));
                Part(root, PrimitiveType.Cube, new Vector3(0,-.01f,-.13f), new Vector3(.05f,.09f,.20f), grip);
                Part(root, PrimitiveType.Cube, new Vector3(0,.075f,len*.30f), new Vector3(.035f,.05f,.16f), dark);
                Part(root, PrimitiveType.Cube, new Vector3(0,.075f,len*.30f),
                     new Vector3(.012f,.02f,.02f), accent, 2f);
            }
            if (id == 2) // Scharfschuetze: langes Zielfernrohr + Zweibein
            {
                Part(root, PrimitiveType.Cylinder, new Vector3(0,.11f,len*.42f),
                     new Vector3(.045f,.16f,.045f), dark, 0f, new Vector3(90,0,0));
                Part(root, PrimitiveType.Cylinder, new Vector3(0,.11f,len*.58f),
                     new Vector3(.055f,.03f,.055f), accent, 1.2f, new Vector3(90,0,0));
                Part(root, PrimitiveType.Cube, new Vector3(-.07f,-.13f,len*.72f), new Vector3(.018f,.24f,.018f), steel, 0f, new Vector3(0,0,18));
                Part(root, PrimitiveType.Cube, new Vector3(.07f,-.13f,len*.72f), new Vector3(.018f,.24f,.018f), steel, 0f, new Vector3(0,0,-18));
            }
            if (id == 1) // Sanitaet: Geraet mit leuchtendem Kreuz am Lauf
            {
                Part(root, PrimitiveType.Cube, new Vector3(0,-.02f,.20f), new Vector3(.09f,.11f,.16f), new Color(.85f,.87f,.88f));
                Part(root, PrimitiveType.Cube, new Vector3(.048f,-.02f,.20f), new Vector3(.006f,.07f,.022f), new Color(.25f,.95f,.45f), 1.8f);
                Part(root, PrimitiveType.Cube, new Vector3(.048f,-.02f,.20f), new Vector3(.006f,.022f,.07f), new Color(.25f,.95f,.45f), 1.8f);
            }
            if (id == 3) // Technik: Antenne + Display
            {
                Part(root, PrimitiveType.Cylinder, new Vector3(-.04f,.16f,.06f), new Vector3(.008f,.18f,.008f), steel);
                Part(root, PrimitiveType.Sphere, new Vector3(-.04f,.35f,.06f), Vector3.one*.025f, accent, 2.2f);
                Part(root, PrimitiveType.Cube, new Vector3(.045f,.05f,.14f), new Vector3(.008f,.07f,.10f), new Color(.2f,.9f,.8f), 1.4f);
            }
            if (id == 4) // Verteidigung: Armschild links
                Part(root, PrimitiveType.Cube, new Vector3(-.30f,-.05f,.28f), new Vector3(.035f,.62f,.44f), steel);
            if (id == 6) // Spezial: Trommelmagazin + schwerer Laufmantel
            {
                Part(root, PrimitiveType.Cylinder, new Vector3(0,-.13f,len*.30f),
                     new Vector3(.13f,.05f,.13f), dark, 0f, new Vector3(0,0,90));
                Part(root, PrimitiveType.Cylinder, new Vector3(0,.012f,len*.66f),
                     new Vector3(.055f,.16f,.055f), steel, 0f, new Vector3(90,0,0));
            }
            if (id == 7) // Schutzschild: grosser Schild vor der Figur
            {
                Part(root, PrimitiveType.Cube, new Vector3(-.18f,-.28f,.42f), new Vector3(.62f,1.05f,.045f), steel);
                Part(root, PrimitiveType.Cube, new Vector3(-.18f,.02f,.45f), new Vector3(.40f,.10f,.01f), accent, 1.1f);
                Part(root, PrimitiveType.Cube, new Vector3(-.18f,-.28f,.45f), new Vector3(.08f,.08f,.012f), accent, 1.6f);
            }

            var muzzle = new GameObject("Muendung").transform;
            muzzle.SetParent(root, false);
            muzzle.localPosition = new Vector3(0, .012f, len + .04f);
            return muzzle;
        }
    }

    /// <summary>Haelt den Waffengriff an der Hand, ausgerichtet in Blickrichtung
    /// der Figur. Pose aus der Handhoehe: Arm haengt (Studio/Idle) -> Waffe wird
    /// mit gesenkter Muendung getragen statt waagerecht zu schweben; Hand gehoben
    /// (Kampf/Bereit-Animation) -> Waffe zeigt waagerecht nach vorn.
    /// Alle Korrekturwerte stehen in AegisCombatFx.WeaponTunings.</summary>
    public sealed class AegisWeaponRig : MonoBehaviour
    {
        public Transform Hand, LeftHand, Facing, Owner;
        public int CharId;
        public bool ForearmBone;
        private float aimBlend = -1f; // -1 = noch nicht gesetzt, erster Frame snappt

        private void LateUpdate()
        {
            if (!Owner) { Destroy(gameObject); return; }
            var tuning = AegisCombatFx.TuningFor(CharId);
            Vector3 forward = Facing ? Facing.forward : Vector3.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < .001f) forward = Vector3.forward;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);

            // Zielpose-Anteil aus der Handhoehe: haengender Arm ~0,80 m, Kampf ~1,30 m.
            float targetBlend;
            Vector3 gripWorld;
            if (Hand)
            {
                float handHeight = Hand.position.y - Owner.position.y;
                targetBlend = Mathf.SmoothStep(0f, 1f,
                    Mathf.InverseLerp(tuning.AimHandHeight - .30f, tuning.AimHandHeight, handHeight));
                Vector3 offset = tuning.HandOffset;
                // Unterarmknochen sitzt vor dem Handgelenk: Griff ein Stueck
                // abwaerts/vorwaerts in die eigentliche Hand legen.
                if (ForearmBone) offset += new Vector3(0f, -.055f, .02f);
                gripWorld = Hand.position + right * offset.x + Vector3.up * offset.y + forward * offset.z;
                // Sicherheitsnetz gegen Animations-Ausreisser: Griff bleibt in
                // Reichweite des Koerpers statt weit daneben zu schweben.
                Vector3 fromOwner = gripWorld - Owner.position;
                fromOwner.y = 0f;
                if (fromOwner.magnitude > .58f)
                {
                    Vector3 clamped = Owner.position + fromOwner.normalized * .58f;
                    gripWorld = new Vector3(clamped.x, gripWorld.y, clamped.z);
                }
            }
            else
            {
                targetBlend = 1f;
                gripWorld = Owner.position + Vector3.up * 1.16f + right * .24f + forward * .30f;
            }

            // Ueberblendung glaetten, damit die Waffe nicht pro Frame zittert.
            aimBlend = aimBlend < 0f ? targetBlend
                : Mathf.Lerp(aimBlend, targetBlend, 1f - Mathf.Exp(-10f * Time.deltaTime));
            float pitch = Mathf.Lerp(tuning.CarryPitch, tuning.AimPitch, aimBlend);
            float yaw = Mathf.Lerp(tuning.CarryYaw, tuning.AimYaw, aimBlend);
            Quaternion rotation = Quaternion.LookRotation(forward, Vector3.up)
                                  * Quaternion.Euler(pitch, yaw, tuning.Roll);

            float parentScale = Owner.lossyScale.x;
            float s = parentScale > .001f ? 1f / parentScale : 1f;
            transform.localScale = Vector3.one * s;
            transform.rotation = rotation;
            // Ursprung so setzen, dass der Griffpunkt exakt an der Hand liegt.
            float worldScale = Mathf.Max(.001f, transform.lossyScale.x);
            transform.position = gripWorld - rotation * (tuning.Grip * worldScale);
        }
    }

    /// <summary>Gepoolte Effekt-Objekte: Tracer, Muendungsfeuer, Funken, Ringe, Regen.</summary>
    public sealed class AegisFxManager : MonoBehaviour
    {
        private sealed class TracerFx { public LineRenderer Line; public float Life, Max; public Color Color; }
        private sealed class FlashFx { public GameObject Go; public Light Light; public float Life, Max, Size; }
        private sealed class RingFx { public LineRenderer Line; public Vector3 Center; public float Life, Max, Radius; public Color Color; }
        private sealed class BubbleFx { public GameObject Go; public float Life, Max; }

        private readonly List<TracerFx> tracers = new List<TracerFx>();
        private readonly List<FlashFx> flashes = new List<FlashFx>();
        private readonly List<RingFx> rings = new List<RingFx>();
        private readonly List<BubbleFx> bubbles = new List<BubbleFx>();
        private readonly List<ParticleSystem> sparkPool = new List<ParticleSystem>();
        private int sparkCursor;
        private ParticleSystem rain;
        private bool raining;

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F9))
            {
                AegisCombatFx.Quality = (AegisCombatFx.Quality + 1) % 3;
                Debug.Log("[AEGIS] Effekt-Qualitaet: " +
                          (AegisCombatFx.Quality == 0 ? "Aus" : AegisCombatFx.Quality == 1 ? "Niedrig" : "Hoch"));
                if (AegisCombatFx.Quality == 0 && rain) rain.Stop();
            }
            float dt = Time.deltaTime;
            for (int i = tracers.Count - 1; i >= 0; i--)
            {
                var t = tracers[i]; t.Life -= dt;
                if (t.Life <= 0f) { t.Line.gameObject.SetActive(false); tracers.RemoveAt(i); continue; }
                var c = t.Color; c.a = .9f * t.Life / t.Max;
                t.Line.startColor = c; t.Line.endColor = new Color(c.r, c.g, c.b, c.a * .25f);
            }
            for (int i = flashes.Count - 1; i >= 0; i--)
            {
                var f = flashes[i]; f.Life -= dt;
                if (f.Life <= 0f) { f.Go.SetActive(false); flashes.RemoveAt(i); continue; }
                float k = f.Life / f.Max;
                f.Go.transform.localScale = Vector3.one * f.Size * (1.25f - .55f * k);
                if (Camera.main) f.Go.transform.rotation = Camera.main.transform.rotation;
                if (f.Light) f.Light.intensity = 2.4f * k;
            }
            for (int i = rings.Count - 1; i >= 0; i--)
            {
                var r = rings[i]; r.Life -= dt;
                if (r.Life <= 0f) { r.Line.gameObject.SetActive(false); rings.RemoveAt(i); continue; }
                float k = 1f - r.Life / r.Max;
                float radius = Mathf.Lerp(.25f, r.Radius, 1f - (1f - k) * (1f - k));
                for (int p = 0; p <= 40; p++)
                {
                    float a = p / 40f * Mathf.PI * 2f;
                    r.Line.SetPosition(p, r.Center + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
                }
                var c = r.Color; c.a = .85f * (1f - k);
                r.Line.startColor = c; r.Line.endColor = c;
            }
            for (int i = bubbles.Count - 1; i >= 0; i--)
            {
                var b = bubbles[i]; b.Life -= dt;
                if (b.Life <= 0f) { b.Go.SetActive(false); bubbles.RemoveAt(i); }
            }
        }

        private LineRenderer NewLine(float width)
        {
            var go = new GameObject("FX Linie");
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.material = AegisCombatFx.Mat(Color.white, 0f, true);
            line.startWidth = width; line.endWidth = width * .5f;
            line.useWorldSpace = true;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        public void Tracer(Vector3 from, Vector3 to, Color color)
        {
            var line = NewLine(AegisCombatFx.Quality == 2 ? .028f : .02f);
            line.positionCount = 2;
            line.SetPosition(0, from); line.SetPosition(1, to);
            line.startColor = color; line.endColor = color;
            tracers.Add(new TracerFx { Line = line, Life = .09f, Max = .09f, Color = color });
            if (tracers.Count > 40) { tracers[0].Line.gameObject.SetActive(false); tracers.RemoveAt(0); }
        }

        public void MuzzleFlash(Vector3 at, Color color) => Flash(at, new Color(1f,.72f,.3f), .34f, true);

        public void Flash(Vector3 at, Color color, float size, bool withLight = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "FX Blitz";
            var col = go.GetComponent<Collider>(); if (col) Destroy(col);
            go.transform.SetParent(transform, false);
            go.transform.position = at;
            go.transform.localScale = Vector3.one * size;
            var renderer = go.GetComponent<Renderer>();
            var c = color; c.a = .85f;
            renderer.sharedMaterial = AegisCombatFx.Mat(c, 0f, true);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            Light light = null;
            if (withLight && AegisCombatFx.Quality == 2)
            {
                light = go.AddComponent<Light>();
                light.type = LightType.Point; light.color = color;
                light.range = 5f; light.intensity = 2.4f;
            }
            flashes.Add(new FlashFx { Go = go, Light = light, Life = .07f, Max = .07f, Size = size });
            if (flashes.Count > 24) { flashes[0].Go.SetActive(false); flashes.RemoveAt(0); }
        }

        public void Sparks(Vector3 at, Color color, int count, float speed)
        {
            // GPU-Compute zuerst, sonst bisheriges ParticleSystem (APK-Fallback).
            if (AegisGpu.Sparks(at, color, count, speed)) return;
            ParticleSystem ps;
            if (sparkPool.Count < 8)
            {
                var go = new GameObject("FX Funken");
                go.transform.SetParent(transform, false);
                ps = go.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.loop = false; main.playOnAwake = false;
                main.startLifetime = .45f; main.startSize = .045f;
                main.gravityModifier = .55f; main.maxParticles = 90;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var emission = ps.emission; emission.enabled = false;
                var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = .06f;
                var renderer = ps.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = AegisCombatFx.ParticleMat();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                sparkPool.Add(ps);
            }
            else ps = sparkPool[sparkCursor++ % sparkPool.Count];
            ps.transform.position = at;
            var m = ps.main;
            m.startColor = color; m.startSpeed = speed;
            ps.Emit(count);
        }

        public void Ring(Vector3 center, Color color, float radius, float duration)
        {
            var line = NewLine(.05f);
            line.positionCount = 41;
            rings.Add(new RingFx { Line = line, Center = center, Life = duration, Max = duration, Radius = radius, Color = color });
        }

        public void Bubble(Vector3 center, Color color, float duration)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "FX Schild";
            var col = go.GetComponent<Collider>(); if (col) Destroy(col);
            go.transform.SetParent(transform, false);
            go.transform.position = center;
            go.transform.localScale = Vector3.one * 2.1f;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = AegisCombatFx.Mat(color, 0f, true);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            bubbles.Add(new BubbleFx { Go = go, Life = duration, Max = duration });
        }

        internal void StopRain()
        {
            if (rain && raining) rain.Stop();
            raining = false;
        }

        public void Rain(Vector3 follow, bool active)
        {
            // GPU-Compute-Regen zuerst, sonst bisheriges ParticleSystem.
            if (AegisGpu.Weather(follow, active, false))
            {
                if (rain != null && raining) rain.Stop();
                raining = false;
                return;
            }
            if (active && rain == null)
            {
                var go = new GameObject("FX Regen");
                go.transform.SetParent(transform, false);
                rain = go.AddComponent<ParticleSystem>();
                var main = rain.main;
                main.loop = true; main.playOnAwake = false;
                main.startLifetime = .55f; main.startSpeed = 0f;
                main.startSize = .035f; main.maxParticles = 900;
                main.startColor = new Color(.65f,.78f,.95f,.55f);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var emission = rain.emission;
                emission.rateOverTime = AegisCombatFx.Quality == 2 ? 650f : 280f;
                var shape = rain.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(26f, .2f, 30f);
                var velocity = rain.velocityOverLifetime;
                velocity.enabled = true;
                velocity.y = new ParticleSystem.MinMaxCurve(-13f);
                velocity.x = new ParticleSystem.MinMaxCurve(-1.2f);
                var renderer = rain.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = AegisCombatFx.ParticleMat();
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = .06f;
                renderer.lengthScale = 2.2f;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            if (rain == null) return;
            rain.transform.position = follow + Vector3.up * 9f;
            if (active && !raining) rain.Play();
            if (!active && raining) rain.Stop();
            raining = active;
        }
    }
}
