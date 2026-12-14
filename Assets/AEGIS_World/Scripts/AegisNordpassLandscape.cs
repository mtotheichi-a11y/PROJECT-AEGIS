using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace AegisWorld
{
    /// <summary>
    /// Nordpass-Landschaft: Nadelbäume mit Schnee, Felsen, Verwehungen, Schilder,
    /// Strommasten, Zäune, Wachposten, Tunnelportal, Bergkette, Nebel und Schneefall.
    /// Alles prozedural und deterministisch, Deko ohne Collider, Fahrbahn (|Offset| &lt; 6)
    /// bleibt frei. Keine Gameplay-Änderung, Streckenführung kommt aus PassDrive.
    /// </summary>
    public static class AegisNordpassLandscape
    {
        private static readonly Color Snow = new Color(.82f, .88f, .94f);
        private static readonly Color SnowBright = new Color(.93f, .96f, .99f);
        private static readonly Color Pine = new Color(.10f, .26f, .20f);
        private static readonly Color PineDark = new Color(.07f, .19f, .16f);
        private static readonly Color Trunk = new Color(.30f, .22f, .16f);
        private static readonly Color Rock = new Color(.36f, .40f, .45f);
        private static readonly Color RockDark = new Color(.27f, .31f, .37f);
        private static readonly Color Wood = new Color(.42f, .32f, .21f);
        private static readonly Color ReflectorRed = new Color(.90f, .16f, .12f);
        private static readonly Color ReflectorWhite = new Color(.95f, .97f, .98f);

        private static bool fogSaved;
        private static bool oldFog;
        private static Color oldFogColor;
        private static float oldFogDensity;
        private static FogMode oldFogMode;

        // Deterministischer Zufall aus einem Seed, damit die Landschaft stabil bleibt.
        private static float Rand(int seed)
        {
            float v = Mathf.Sin(seed * 127.1f + 311.7f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }

        private static Transform Root(Transform parent, string name, Vector3 pos, float yaw)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            return t;
        }

        private static Transform Box(Transform p, string n, Vector3 pos, Vector3 scale, Color c,
            float smoothness = .35f, float emission = 0f, Vector3 euler = default)
            => AegisBuildings.Box(p, n, pos, scale, c, smoothness, emission, euler);

        private static Transform Part(Transform p, string n, PrimitiveType type, Vector3 pos, Vector3 scale,
            Color c, float smoothness = .3f, float emission = 0f, Vector3 euler = default)
            => AegisBuildings.Part(p, n, type, pos, scale, c, smoothness, emission, euler);

        public static void Decorate(Transform route, Camera camera, Func<float, float, Vector3> road, float loop)
        {
            var root = new GameObject("Nordpass Landschaft").transform;
            root.SetParent(route, false);

            float Yaw(float dist, float offset)
            {
                Vector3 tangent = road(dist + 1f, offset) - road(dist - 1f, offset);
                return Mathf.Atan2(tangent.x, tangent.z) * Mathf.Rad2Deg;
            }

            // --- Bäume, Felsen, Verwehungen entlang der Strecke ---
            for (int i = 0; i < 150; i++)
            {
                float dist = i * loop / 150f;
                float r1 = Rand(i * 3 + 1), r2 = Rand(i * 3 + 2), r3 = Rand(i * 3 + 3);
                // Außen- und Innenseite abwechselnd, Abstand zur Fahrbahn mindestens 8 m.
                float side = i % 2 == 0 ? 1f : -1f;
                float offset = side * (8.5f + r1 * 16f);
                Vector3 at = road(dist, offset);
                if (r2 < .62f) PineTree(root, at, .8f + r3 * .9f, i);
                else if (r2 < .85f) RockCluster(root, at, .7f + r3 * 1.5f, i);
                else Drift(root, at, 1.6f + r3 * 2.4f, Yaw(dist, offset));

                // Zweite Reihe weiter draußen für Tiefe.
                if (i % 2 == 0)
                {
                    float far = side * (26f + r2 * 20f);
                    Vector3 farAt = road(dist + 2f, far);
                    if (r3 < .7f) PineTree(root, farAt, 1.3f + r1 * 1.2f, i + 500);
                    else RockCluster(root, farAt, 1.6f + r1 * 2.2f, i + 500);
                }

                // Schneeverwehung am Straßenrand, flach und außerhalb der Fahrspur.
                if (i % 3 == 0)
                {
                    float edge = (i % 6 == 0 ? 1f : -1f) * (6.35f + r1 * .5f);
                    Drift(root, road(dist, edge), 1.1f + r2 * 1.4f, Yaw(dist, edge));
                }
            }

            // --- Reflektoren an den Leitpfosten-Linien (rot außen, weiß innen) ---
            for (int i = 0; i < 60; i++)
            {
                float dist = i * loop / 60f;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 at = road(dist, 6.45f * s);
                    var t = Root(root, "Reflektor", at + Vector3.up * .62f, Yaw(dist, 6.45f * s));
                    Box(t, "Reflektorband", new Vector3(0, 0, s > 0 ? -.10f : .10f),
                        new Vector3(.20f, .12f, .04f), s > 0 ? ReflectorRed : ReflectorWhite, .7f, .8f);
                }
            }

            // --- Schilder mit NATO-Begriffen und Streckenhinweisen ---
            string[] signs =
            {
                "NORDPASS", "KURVE", "GEFECHTSSTAND (CP)", "VORSICHT GLATTEIS",
                "MEDEVAC", "ISTAR", "STÜTZPUNKT NORD", "VERSORGUNG (S4)"
            };
            for (int i = 0; i < signs.Length; i++)
            {
                float dist = (i + .5f) * loop / signs.Length;
                float offset = i % 2 == 0 ? 8.2f : -8.2f;
                AegisProps.Sign(root, road(dist, offset), Yaw(dist, offset), signs[i],
                    i % 2 == 0 ? AegisBuildings.Accent : AegisBuildings.Warning);
            }

            // --- Strommasten außen mit Leitungen ---
            Vector3 prevTop = Vector3.zero;
            bool hasPrev = false;
            for (int i = 0; i < 12; i++)
            {
                float dist = i * loop / 12f;
                Vector3 at = road(dist, 12.5f);
                var pole = Root(root, "Strommast", at, Yaw(dist, 12.5f));
                Box(pole, "Mast", new Vector3(0, 3.4f, 0), new Vector3(.22f, 6.8f, .22f), Wood, .3f);
                Box(pole, "Traverse", new Vector3(0, 6.35f, 0), new Vector3(2.4f, .16f, .16f), Wood, .3f);
                Box(pole, "Schneekappe", new Vector3(0, 6.85f, 0), new Vector3(.34f, .14f, .34f), SnowBright, .2f);
                Vector3 top = at + Vector3.up * 6.35f;
                if (hasPrev) Wire(root, prevTop, top);
                prevTop = top;
                hasPrev = true;
            }
            Wire(root, prevTop, road(0f, 12.5f) + Vector3.up * 6.35f);

            // --- Schneezäune innen in Abschnitten ---
            for (int i = 0; i < 36; i++)
            {
                if (i % 3 == 2) continue;
                float dist = i * loop / 36f;
                Vector3 at = road(dist, -8.6f);
                var fence = Root(root, "Schneezaun", at, Yaw(dist, -8.6f));
                for (int p = -1; p <= 1; p++)
                    Box(fence, "Zaunpfosten", new Vector3(0, .55f, p * 2.1f), new Vector3(.10f, 1.1f, .10f), Wood, .3f);
                Box(fence, "Zaunlatte", new Vector3(0, .92f, 0), new Vector3(.05f, .14f, 4.4f), Wood, .3f);
                Box(fence, "Zaunlatte", new Vector3(0, .48f, 0), new Vector3(.05f, .14f, 4.4f), Wood, .3f);
            }

            // --- Wachposten und Baracke am Rand ---
            float towerDist = loop * .18f;
            AegisBuildings.WatchTower(root, road(towerDist, 17f), Yaw(towerDist, 17f) + 180f);
            float barracksDist = loop * .55f;
            AegisBuildings.Barracks(root, road(barracksDist, -18f), Yaw(barracksDist, -18f));
            float tower2Dist = loop * .82f;
            AegisBuildings.WatchTower(root, road(tower2Dist, -16f), Yaw(tower2Dist, -16f));

            // --- Tunnelportal über der Strecke (Durchfahrt bleibt frei) ---
            TunnelPortal(root, road, loop * .38f, Yaw(loop * .38f, 0f));

            // --- Entfernte Bergkette als Ring ---
            for (int i = 0; i < 26; i++)
            {
                float angle = i * Mathf.PI * 2f / 26f;
                float radius = 150f + Rand(i + 900) * 45f;
                float height = 34f + Rand(i + 950) * 34f;
                var at = new Vector3(Mathf.Cos(angle) * radius, height * .32f, Mathf.Sin(angle) * radius);
                Part(root, "Berg", PrimitiveType.Sphere, at,
                    new Vector3(70f + Rand(i + 970) * 40f, height * 1.15f, 60f), RockDark, .15f);
                Part(root, "Bergschnee", PrimitiveType.Sphere, at + Vector3.up * (height * .42f),
                    new Vector3(42f, height * .5f, 38f), Snow, .2f);
            }

            // --- Wolken als flache, helle Ballen ---
            for (int i = 0; i < 14; i++)
            {
                float angle = Rand(i + 1100) * Mathf.PI * 2f;
                float radius = 60f + Rand(i + 1150) * 110f;
                var at = new Vector3(Mathf.Cos(angle) * radius, 46f + Rand(i + 1200) * 22f,
                    Mathf.Sin(angle) * radius);
                var cloud = Root(root, "Wolke", at, Rand(i + 1250) * 360f);
                for (int b = 0; b < 4; b++)
                    Part(cloud, "Wolkenballen", PrimitiveType.Sphere,
                        new Vector3((b - 1.5f) * 6f, Rand(i * 4 + b + 1300) * 2f, 0),
                        new Vector3(13f - b * 1.6f, 3.2f, 8f), SnowBright, .1f);
            }

            // --- Nebel für Tiefe, alter Zustand wird in Restore zurückgesetzt ---
            if (!fogSaved)
            {
                fogSaved = true;
                oldFog = RenderSettings.fog;
                oldFogColor = RenderSettings.fogColor;
                oldFogDensity = RenderSettings.fogDensity;
                oldFogMode = RenderSettings.fogMode;
            }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(.68f, .78f, .88f);
            RenderSettings.fogDensity = .0028f;

            // --- Schneefall um die Kamera ---
            if (camera != null) Snowfall(camera.transform);

            Debug.Log("[AEGIS] Nordpass-Landschaft platziert: Bäume, Felsen, Schilder, Masten, Tunnel, Berge, Schneefall.");
        }

        public static void Restore()
        {
            if (!fogSaved) return;
            RenderSettings.fog = oldFog;
            RenderSettings.fogColor = oldFogColor;
            RenderSettings.fogDensity = oldFogDensity;
            RenderSettings.fogMode = oldFogMode;
            fogSaved = false;
        }

        private static void PineTree(Transform parent, Vector3 at, float scale, int seed)
        {
            var t = Root(parent, "Nadelbaum", at, Rand(seed + 77) * 360f);
            Part(t, "Stamm", PrimitiveType.Cylinder, new Vector3(0, .8f * scale, 0),
                new Vector3(.34f * scale, 1.6f * scale, .34f * scale), Trunk, .25f);
            for (int layer = 0; layer < 3; layer++)
            {
                float y = (1.7f + layer * 1.25f) * scale;
                float width = (3.1f - layer * .85f) * scale;
                Part(t, "Krone", PrimitiveType.Sphere, new Vector3(0, y, 0),
                    new Vector3(width, 1.9f * scale, width), layer % 2 == 0 ? Pine : PineDark, .2f);
                Part(t, "Schnee auf Krone", PrimitiveType.Sphere, new Vector3(0, y + .62f * scale, 0),
                    new Vector3(width * .82f, .55f * scale, width * .82f), SnowBright, .25f);
            }
            Part(t, "Spitze", PrimitiveType.Sphere, new Vector3(0, 5.6f * scale, 0),
                new Vector3(.7f * scale, 1.3f * scale, .7f * scale), PineDark, .2f);
        }

        private static void RockCluster(Transform parent, Vector3 at, float scale, int seed)
        {
            var t = Root(parent, "Felsen", at, Rand(seed + 55) * 360f);
            for (int i = 0; i < 3; i++)
            {
                float s = scale * (1f - i * .24f);
                var pos = new Vector3((i - 1) * .9f * scale, .42f * s, Rand(seed + i + 60) * .8f - .4f);
                Part(t, "Fels", PrimitiveType.Sphere, pos, new Vector3(1.7f * s, 1.05f * s, 1.4f * s),
                    i % 2 == 0 ? Rock : RockDark, .3f, 0f,
                    new Vector3(Rand(seed + i) * 24f - 12f, Rand(seed + i + 9) * 180f, 0));
                Part(t, "Felsschnee", PrimitiveType.Sphere, pos + Vector3.up * (.48f * s),
                    new Vector3(1.35f * s, .34f * s, 1.1f * s), SnowBright, .25f);
            }
        }

        private static void Drift(Transform parent, Vector3 at, float scale, float yaw)
        {
            var t = Root(parent, "Schneeverwehung", at, yaw);
            Part(t, "Verwehung", PrimitiveType.Sphere, new Vector3(0, .10f, 0),
                new Vector3(1.5f * scale, .55f * scale, 2.6f * scale), SnowBright, .3f);
            Part(t, "Verwehung klein", PrimitiveType.Sphere, new Vector3(.4f * scale, .06f, .8f * scale),
                new Vector3(1.0f * scale, .38f * scale, 1.7f * scale), Snow, .3f);
        }

        private static void Wire(Transform parent, Vector3 from, Vector3 to)
        {
            Vector3 mid = (from + to) * .5f - Vector3.up * .8f;
            var wire = Box(parent, "Stromleitung", mid, new Vector3(.035f, .035f, Vector3.Distance(from, to)),
                new Color(.08f, .09f, .11f), .4f);
            wire.rotation = Quaternion.LookRotation(to - from);
        }

        private static void TunnelPortal(Transform parent, Func<float, float, Vector3> road, float dist, float yaw)
        {
            Vector3 center = road(dist, 0f);
            var t = Root(parent, "Tunnelportal", center, yaw);
            // Pfeiler außerhalb der Fahrbahn, Sturz hoch über den Fahrzeugen.
            for (int s = -1; s <= 1; s += 2)
            {
                Box(t, "Portalpfeiler", new Vector3(s * 7.4f, 2.6f, 0), new Vector3(2.2f, 5.2f, 3.2f),
                    AegisBuildings.Concrete, .3f);
                Box(t, "Warnstreifen", new Vector3(s * 6.25f, 1.1f, -1.65f), new Vector3(.28f, 2.2f, .08f),
                    AegisBuildings.Warning, .5f, .35f);
                Part(t, "Felsmasse", PrimitiveType.Sphere, new Vector3(s * 11f, 3.4f, 1.5f),
                    new Vector3(9f, 8f, 8f), RockDark, .2f);
                Part(t, "Felsmasse Schnee", PrimitiveType.Sphere, new Vector3(s * 11f, 6.9f, 1.5f),
                    new Vector3(7.4f, 2.2f, 6.6f), Snow, .25f);
            }
            Box(t, "Portalsturz", new Vector3(0, 5.9f, 0), new Vector3(17f, 1.7f, 3.4f),
                AegisBuildings.Concrete, .3f);
            Box(t, "Portalband", new Vector3(0, 5.15f, -1.74f), new Vector3(17f, .34f, .08f),
                AegisBuildings.Accent, .5f, .7f);
            Part(t, "Berg über Tunnel", PrimitiveType.Sphere, new Vector3(0, 8.6f, 3.5f),
                new Vector3(22f, 7f, 10f), Rock, .2f);
            Part(t, "Bergschnee über Tunnel", PrimitiveType.Sphere, new Vector3(0, 11.4f, 3.5f),
                new Vector3(17f, 3f, 8f), SnowBright, .25f);
            AegisProps.Sign(t, new Vector3(8.6f, 0, -3.4f), 0f, "TUNNEL NORDPASS", AegisBuildings.Warning);
        }

        private static void Snowfall(Transform camera)
        {
            var go = new GameObject("Nordpass Schneefall");
            go.transform.SetParent(camera, false);
            go.transform.localPosition = new Vector3(0, 7f, 6f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = 3.2f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(.05f, .13f);
            main.maxParticles = 700;
            main.startColor = new Color(.96f, .98f, 1f, .85f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 190f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(34f, .4f, 40f);
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.y = new ParticleSystem.MinMaxCurve(-2.6f);
            velocity.x = new ParticleSystem.MinMaxCurve(-.7f);
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = AegisCombatFx.Mat(Color.white, 0f, true);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            ps.Play();
        }

        /// <summary>Fahrzeug-Details: Scheinwerfer-Licht, Rücklicht-Glühen, Schnee-Spritzer, Abgas.</summary>
        public static AegisPassCarFx EnhanceCar(Transform car, int id, float length)
        {
            // Zusatzdetails je Fahrzeugtyp.
            Box(car, "Dachreling links", new Vector3(-.72f, 1.56f, 0), new Vector3(.07f, .07f, length * .52f),
                AegisBuildings.Steel, .6f);
            Box(car, "Dachreling rechts", new Vector3(.72f, 1.56f, 0), new Vector3(.07f, .07f, length * .52f),
                AegisBuildings.Steel, .6f);
            Box(car, "Kennzeichen", new Vector3(0, .52f, -length / 2 - .04f), new Vector3(.52f, .15f, .03f),
                ReflectorWhite, .6f, .25f);
            Box(car, "Antenne", new Vector3(.78f, 1.75f, -length * .34f), new Vector3(.03f, .75f, .03f),
                AegisBuildings.Steel, .6f);
            if (id == 1)
                Box(car, "Ersatzrad", new Vector3(0, .95f, -length / 2 - .18f), new Vector3(.78f, .78f, .24f),
                    new Color(.06f, .07f, .08f), .3f);
            if (id == 3)
                Box(car, "Blaulichtbalken", new Vector3(0, 2.32f, length * .28f), new Vector3(1.15f, .13f, .34f),
                    new Color(.10f, .45f, 1f), .6f, 1.4f);

            for (int s = -1; s <= 1; s += 2)
            {
                // Scheinwerfer: echtes Spot-Licht nach vorn (+Z ist Fahrtrichtung).
                var lampGo = new GameObject("Scheinwerfer-Licht");
                lampGo.transform.SetParent(car, false);
                lampGo.transform.localPosition = new Vector3(s * .66f, .68f, length / 2);
                lampGo.transform.localRotation = Quaternion.Euler(6f, 0, 0);
                var spot = lampGo.AddComponent<Light>();
                spot.type = LightType.Spot;
                spot.color = new Color(1f, .93f, .78f);
                spot.intensity = 26f;
                spot.range = 26f;
                spot.spotAngle = 34f;
                spot.shadows = LightShadows.None;
                // Rücklicht-Glühen.
                Box(car, "Rücklicht-Glühen", new Vector3(s * .70f, .68f, -length / 2 - .045f),
                    new Vector3(.36f, .13f, .04f), ReflectorRed, .6f, 1.1f);
                Box(car, "Scheinwerfer-Glas", new Vector3(s * .66f, .66f, length / 2 + .045f),
                    new Vector3(.44f, .17f, .04f), new Color(1f, .96f, .82f), .8f, 1.2f);
            }

            var fx = car.gameObject.AddComponent<AegisPassCarFx>();
            fx.Build(length);
            return fx;
        }
    }

    /// <summary>Schnee-Spritzer hinter den Rädern und Abgas, Stärke folgt der Geschwindigkeit.</summary>
    public sealed class AegisPassCarFx : MonoBehaviour
    {
        private ParticleSystem spray;
        private ParticleSystem exhaust;
        private float speed01;

        public void Build(float length)
        {
            spray = MakeParticles("Schnee-Spritzer", new Vector3(0, .22f, -length / 2 + .2f),
                new Color(.92f, .95f, .99f, .8f), .09f, .55f, 260);
            var sprayVelocity = spray.velocityOverLifetime;
            sprayVelocity.enabled = true;
            sprayVelocity.z = new ParticleSystem.MinMaxCurve(-4.5f);
            sprayVelocity.y = new ParticleSystem.MinMaxCurve(1.6f);

            exhaust = MakeParticles("Abgas", new Vector3(.55f, .34f, -length / 2 - .1f),
                new Color(.75f, .78f, .82f, .45f), .16f, 1.1f, 90);
            var exhaustVelocity = exhaust.velocityOverLifetime;
            exhaustVelocity.enabled = true;
            exhaustVelocity.z = new ParticleSystem.MinMaxCurve(-2.2f);
            exhaustVelocity.y = new ParticleSystem.MinMaxCurve(.55f);
            SetSpeed(0f);
        }

        private ParticleSystem MakeParticles(string name, Vector3 localPos, Color color, float size,
            float lifetime, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = lifetime;
            main.startSpeed = 0f;
            main.startSize = size;
            main.maxParticles = max;
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1.5f, .18f, .25f);
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = AegisCombatFx.Mat(Color.white, 0f, true);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        public void SetSpeed(float value)
        {
            speed01 = Mathf.Clamp01(value);
            if (spray != null)
            {
                var emission = spray.emission;
                emission.rateOverTime = speed01 * 150f;
            }
            if (exhaust != null)
            {
                var emission = exhaust.emission;
                emission.rateOverTime = 7f + speed01 * 26f;
            }
        }
    }
}
