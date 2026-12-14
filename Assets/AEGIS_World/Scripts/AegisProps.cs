using UnityEngine;

namespace AegisWorld
{
    /// <summary>
    /// Stützpunkt-Füllung: Props, Stationsdetails, Schilder, Vegetation und Bodenmarkierungen.
    /// Alles prozedural, Collider aus (Deko), Laufbereich x -7,7..7,7 / z -7..-2,9 bleibt begehbar:
    /// große Props stehen an Rändern, hinter den Stationen (z &lt; -5,9) oder außerhalb (x &gt; 8),
    /// im Laufbereich nur flache Markierungen/Pfützen und kleine Randdetails.
    /// Interaktionspunkte (World.Points) werden nicht verschoben.
    /// </summary>
    public static class AegisProps
    {
        private static readonly Color Olive = new Color(.32f, .38f, .28f);
        private static readonly Color OliveDark = new Color(.22f, .27f, .20f);
        private static readonly Color Sand = new Color(.58f, .52f, .38f);
        private static readonly Color Wood = new Color(.45f, .34f, .22f);
        private static readonly Color BarrelBlue = new Color(.16f, .30f, .48f);
        private static readonly Color BarrelRust = new Color(.48f, .26f, .16f);
        private static readonly Color White = new Color(.88f, .90f, .90f);
        private static readonly Color Red = new Color(.78f, .16f, .14f);
        private static readonly Color Green = new Color(.20f, .34f, .18f);
        private static readonly Color GreenLight = new Color(.30f, .46f, .24f);
        private static readonly Color PuddleColor = new Color(.16f, .26f, .34f);

        private static Transform Root(Transform parent, string name, Vector3 pos, float yaw = 0)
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

        private static Transform Cyl(Transform p, string n, Vector3 pos, Vector3 scale, Color c,
            float smoothness = .4f, float emission = 0f, Vector3 euler = default)
            => AegisBuildings.Part(p, n, PrimitiveType.Cylinder, pos, scale, c, smoothness, emission, euler);

        private static Transform Sph(Transform p, string n, Vector3 pos, Vector3 scale, Color c,
            float smoothness = .2f, float emission = 0f, Vector3 euler = default)
            => AegisBuildings.Part(p, n, PrimitiveType.Sphere, pos, scale, c, smoothness, emission, euler);

        // ---------- Schilder mit NATO-Begriffen ----------
        public static Transform Sign(Transform parent, Vector3 pos, float yaw, string text, Color band)
        {
            var t = Root(parent, "Schild " + text, pos, yaw);
            Box(t, "Pfosten", new Vector3(-.48f, .62f, 0), new Vector3(.07f, 1.24f, .07f), AegisBuildings.Steel, .55f);
            Box(t, "Pfosten", new Vector3(.48f, .62f, 0), new Vector3(.07f, 1.24f, .07f), AegisBuildings.Steel, .55f);
            Box(t, "Tafel", new Vector3(0, 1.32f, 0), new Vector3(1.45f, .44f, .06f), AegisBuildings.WallDark, .45f);
            Box(t, "Farbband", new Vector3(0, 1.50f, -.04f), new Vector3(1.45f, .10f, .03f), band, .5f, .55f);
            Box(t, "Farbband Rueckseite", new Vector3(0, 1.50f, .04f), new Vector3(1.45f, .10f, .03f), band, .5f, .55f);
            Text(t, text, new Vector3(0, 1.27f, -.055f), .13f, White, 1.32f);
            return t;
        }

        // size = gewuenschte Buchstabenhoehe in Metern, maxWidth = Tafelbreite.
        // Unity rechnet TextMesh-Welthoehe als characterSize * fontSize / 10:
        // characterSize .16 bei fontSize 64 ergab ~1 m hohe Riesenbuchstaben.
        // Beschriftung wird beidseitig erzeugt (Vorder- und Rueckseite der Tafel),
        // damit sie aus jeder Blickrichtung lesbar und nie spiegelverkehrt ist.
        // pos.z zeigt die Vorderseite an (Vorzeichen = Aussenseite der Tafel).
        private static void Text(Transform parent, string text, Vector3 pos, float size, Color color,
            float maxWidth = 1.6f)
        {
            float fit = Mathf.Min(size, maxWidth / Mathf.Max(1, text.Length) / .62f);
            float side = pos.z >= 0f ? 1f : -1f;
            TextSide(parent, text, pos, fit, color, side);
            Vector3 back = pos;
            back.z = pos.z - side * .13f;
            TextSide(parent, text, back, fit, color, -side);
        }

        private static void TextSide(Transform parent, string text, Vector3 pos, float height,
            Color color, float facing)
        {
            var go = new GameObject("Beschriftung");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            // TextMesh-Vorderseite zeigt nach +Z; bei facing -1 um 180 Grad drehen.
            go.transform.localRotation = Quaternion.Euler(0, facing >= 0f ? 0f : 180f, 0);
            go.transform.localScale = Vector3.one;
            var mesh = go.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.fontSize = 64;
            mesh.characterSize = height * 10f / mesh.fontSize;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                        ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (font)
            {
                mesh.font = font;
                var renderer = go.GetComponent<MeshRenderer>();
                if (renderer)
                {
                    renderer.sharedMaterial = font.material;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
        }

        // ---------- Einzel-Props ----------
        public static Transform CrateStack(Transform parent, Vector3 pos, float yaw, int levels = 3)
        {
            var t = Root(parent, "Kistenstapel", pos, yaw);
            for (int i = 0; i < levels; i++)
            {
                float s = .78f - i * .08f;
                Box(t, "Kiste", new Vector3((i % 2) * .12f - .06f, .30f + i * .60f, 0),
                    new Vector3(s, .58f, s), i % 2 == 0 ? Wood : Olive, .3f, 0, new Vector3(0, i * 14, 0));
                Box(t, "Kistenband", new Vector3((i % 2) * .12f - .06f, .30f + i * .60f, 0),
                    new Vector3(s + .03f, .10f, s + .03f), OliveDark, .35f, 0, new Vector3(0, i * 14, 0));
            }
            return t;
        }

        public static Transform Barrels(Transform parent, Vector3 pos, float yaw)
        {
            var t = Root(parent, "Fässer", pos, yaw);
            Color[] colors = { Olive, BarrelBlue, BarrelRust };
            for (int i = 0; i < 3; i++)
            {
                var at = new Vector3((i - 1) * .68f, .46f, (i % 2) * .35f);
                Cyl(t, "Fass", at, new Vector3(.58f, .92f, .58f), colors[i], .55f);
                Cyl(t, "Fassring", at + Vector3.up * .22f, new Vector3(.61f, .07f, .61f), AegisBuildings.Steel, .6f);
                Cyl(t, "Fassring", at - Vector3.up * .22f, new Vector3(.61f, .07f, .61f), AegisBuildings.Steel, .6f);
            }
            return t;
        }

        public static Transform Sandbags(Transform parent, Vector3 pos, float yaw, float length = 3.2f)
        {
            var t = Root(parent, "Sandsackstellung", pos, yaw);
            int count = Mathf.Max(3, Mathf.RoundToInt(length / .62f));
            for (int row = 0; row < 3; row++)
            for (int i = 0; i < count; i++)
            {
                float x = -length / 2 + .31f + i * .62f + (row % 2) * .3f;
                Sph(t, "Sandsack", new Vector3(x, .20f + row * .34f, (i % 2) * .08f),
                    new Vector3(.66f, .38f, .48f), row % 2 == 0 ? Sand : Olive, .15f);
            }
            Box(t, "Holzbrett", new Vector3(0, 1.22f, 0), new Vector3(length, .08f, .55f), Wood, .3f);
            return t;
        }

        public static Transform TireStack(Transform parent, Vector3 pos, float yaw)
        {
            var t = Root(parent, "Reifenstapel", pos, yaw);
            for (int i = 0; i < 4; i++)
                Cyl(t, "Reifen", new Vector3((i % 2) * .08f, .18f + i * .34f, 0),
                    new Vector3(.85f, .32f, .85f), new Color(.07f, .08f, .09f), .25f);
            Cyl(t, "Reifen daneben", new Vector3(.85f, .42f, .2f), new Vector3(.85f, .32f, .85f),
                new Color(.07f, .08f, .09f), .25f, 0, new Vector3(0, 0, 90));
            return t;
        }

        public static Transform AmmoCrates(Transform parent, Vector3 pos, float yaw)
        {
            var t = Root(parent, "Munitionskisten", pos, yaw);
            for (int i = 0; i < 4; i++)
            {
                var at = new Vector3((i % 2) * .85f - .42f, .24f + (i / 2) * .48f, 0);
                Box(t, "Munitionskiste", at, new Vector3(.78f, .44f, .52f), OliveDark, .45f);
                Box(t, "Deckel", at + Vector3.up * .24f, new Vector3(.82f, .07f, .56f), Olive, .45f);
                Box(t, "Warnstreifen", at + new Vector3(0, 0, -.27f), new Vector3(.5f, .12f, .03f),
                    AegisBuildings.Warning, .4f, .3f);
            }
            return t;
        }

        public static Transform Generator(Transform parent, Vector3 pos, float yaw)
        {
            var t = Root(parent, "Generator", pos, yaw);
            Box(t, "Gehäuse", new Vector3(0, .55f, 0), new Vector3(1.5f, 1.0f, .9f), Olive, .5f);
            for (int i = 0; i < 4; i++)
                Box(t, "Lüftungsschlitz", new Vector3(-.45f + i * .3f, .62f, -.46f),
                    new Vector3(.16f, .55f, .04f), AegisBuildings.WallDark, .5f);
            Box(t, "Bedienfeld", new Vector3(.48f, .78f, -.47f), new Vector3(.42f, .34f, .05f),
                AegisBuildings.Steel, .6f);
            Box(t, "Statuslicht", new Vector3(.48f, .86f, -.51f), new Vector3(.12f, .12f, .04f),
                AegisBuildings.Accent, .5f, 1.6f);
            Cyl(t, "Auspuff", new Vector3(-.6f, 1.25f, .25f), new Vector3(.14f, .5f, .14f),
                AegisBuildings.Steel, .65f);
            for (int s = -1; s <= 1; s += 2)
                Cyl(t, "Rad", new Vector3(s * .55f, .24f, .42f), new Vector3(.44f, .16f, .44f),
                    new Color(.07f, .08f, .09f), .3f, 0, new Vector3(90, 0, 0));
            return t;
        }

        public static Transform AntennaMast(Transform parent, Vector3 pos, float yaw)
        {
            var t = Root(parent, "Antennenmast (CIS)", pos, yaw);
            Box(t, "Mast", new Vector3(0, 3.4f, 0), new Vector3(.12f, 6.8f, .12f), AegisBuildings.Steel, .6f);
            for (int i = 0; i < 3; i++)
                Box(t, "Querstrebe", new Vector3(0, 5.2f + i * .75f, 0),
                    new Vector3(1.5f - i * .35f, .07f, .07f), AegisBuildings.Steel, .6f);
            Box(t, "Dipol", new Vector3(0, 6.95f, 0), new Vector3(.07f, .9f, .07f), AegisBuildings.Steel, .6f);
            Box(t, "Warnlicht", new Vector3(0, 7.45f, 0), new Vector3(.17f, .17f, .17f),
                new Color(1, .25f, .2f), .4f, 1.8f);
            Box(t, "Funkschrank", new Vector3(.55f, .55f, .3f), new Vector3(.75f, 1.1f, .55f), OliveDark, .5f);
            Box(t, "Funklicht", new Vector3(.55f, .92f, .02f), new Vector3(.14f, .14f, .05f),
                AegisBuildings.Accent, .5f, 1.5f);
            return t;
        }

        public static Transform Tent(Transform parent, Vector3 pos, float yaw, bool medical)
        {
            var t = Root(parent, medical ? "Sanitätszelt" : "Zelt", pos, yaw);
            Color canvas = medical ? White : Olive;
            Box(t, "Zeltdach links", new Vector3(-.95f, 1.55f, 0), new Vector3(2.3f, .12f, 3.6f),
                canvas, .25f, 0, new Vector3(0, 0, 38));
            Box(t, "Zeltdach rechts", new Vector3(.95f, 1.55f, 0), new Vector3(2.3f, .12f, 3.6f),
                canvas, .25f, 0, new Vector3(0, 0, -38));
            Box(t, "Rückwand", new Vector3(0, 1.05f, 1.78f), new Vector3(3.1f, 2.1f, .1f), canvas, .25f);
            Box(t, "Eingang dunkel", new Vector3(0, 1.0f, -1.78f), new Vector3(1.5f, 2.0f, .08f),
                new Color(.08f, .10f, .10f), .2f);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(t, "Zeltstange", new Vector3(s * 1.55f, 1.0f, -1.8f), new Vector3(.08f, 2.0f, .08f),
                    AegisBuildings.Steel, .55f);
                Box(t, "Seitenwand", new Vector3(s * 1.58f, .65f, 0), new Vector3(.09f, 1.3f, 3.6f),
                    canvas, .25f);
            }
            if (medical)
            {
                Box(t, "Kreuz senkrecht", new Vector3(0, 2.15f, -1.86f), new Vector3(.28f, .95f, .06f), Red, .4f, .35f);
                Box(t, "Kreuz waagerecht", new Vector3(0, 2.15f, -1.86f), new Vector3(.95f, .28f, .06f), Red, .4f, .35f);
                Box(t, "Trage", new Vector3(1.9f, .42f, -1.2f), new Vector3(.62f, .12f, 1.9f), Olive, .3f);
                Box(t, "Trage Polster", new Vector3(1.9f, .52f, -1.2f), new Vector3(.52f, .09f, 1.7f), White, .3f);
            }
            return t;
        }

        public static Transform Fence(Transform parent, Vector3 pos, float yaw, float length)
        {
            var t = Root(parent, "Zaun", pos, yaw);
            int posts = Mathf.Max(2, Mathf.RoundToInt(length / 1.6f) + 1);
            for (int i = 0; i < posts; i++)
            {
                float x = -length / 2 + i * (length / (posts - 1));
                Box(t, "Zaunpfosten", new Vector3(x, .8f, 0), new Vector3(.1f, 1.6f, .1f),
                    AegisBuildings.Steel, .55f);
            }
            Box(t, "Zaunoberkante", new Vector3(0, 1.55f, 0), new Vector3(length, .07f, .07f),
                AegisBuildings.Steel, .55f);
            Box(t, "Zaunmitte", new Vector3(0, .85f, 0), new Vector3(length, .05f, .05f),
                AegisBuildings.Steel, .55f);
            int bars = Mathf.RoundToInt(length / .42f);
            for (int i = 0; i <= bars; i++)
                Box(t, "Zaunstab", new Vector3(-length / 2 + i * .42f, .8f, 0),
                    new Vector3(.045f, 1.5f, .045f), AegisBuildings.WallDark, .5f);
            return t;
        }

        public static Transform Bush(Transform parent, Vector3 pos, float scale = 1f)
        {
            var t = Root(parent, "Busch", pos, RandomYaw(pos));
            Sph(t, "Laub", new Vector3(0, .45f * scale, 0), new Vector3(1.15f, .85f, 1.0f) * scale, Green, .15f);
            Sph(t, "Laub", new Vector3(.42f * scale, .62f * scale, .18f * scale),
                new Vector3(.8f, .65f, .75f) * scale, GreenLight, .15f);
            Sph(t, "Laub", new Vector3(-.4f * scale, .58f * scale, -.15f * scale),
                new Vector3(.75f, .6f, .7f) * scale, Green, .15f);
            Cyl(t, "Stamm", new Vector3(0, .18f * scale, 0), new Vector3(.14f, .36f, .14f) * scale, Wood, .3f);
            return t;
        }

        public static Transform Tree(Transform parent, Vector3 pos, float scale = 1f)
        {
            var t = Root(parent, "Baum", pos, RandomYaw(pos));
            Cyl(t, "Stamm", new Vector3(0, 1.1f * scale, 0), new Vector3(.32f, 2.2f, .32f) * scale, Wood, .3f);
            Sph(t, "Krone", new Vector3(0, 2.9f * scale, 0), new Vector3(2.2f, 1.9f, 2.0f) * scale, Green, .15f);
            Sph(t, "Krone", new Vector3(.8f * scale, 3.5f * scale, .3f * scale),
                new Vector3(1.5f, 1.3f, 1.4f) * scale, GreenLight, .15f);
            Sph(t, "Krone", new Vector3(-.75f * scale, 3.4f * scale, -.25f * scale),
                new Vector3(1.4f, 1.2f, 1.3f) * scale, Green, .15f);
            return t;
        }

        private static float RandomYaw(Vector3 pos) =>
            Mathf.Abs(Mathf.Sin(pos.x * 12.9898f + pos.z * 78.233f) * 43758.5453f % 360f);

        // Flache Boden-Details (Laufbereich bleibt frei)
        public static void GroundMarking(Transform parent, Vector3 pos, Vector3 size, Color color, float yaw = 0)
        {
            Box(parent, "Bodenmarkierung", pos + Vector3.up * .02f, new Vector3(size.x, .025f, size.z),
                color, .3f, .15f, new Vector3(0, yaw, 0));
        }

        public static void Puddle(Transform parent, Vector3 pos, float radius)
        {
            Cyl(parent, "Pfütze", pos + Vector3.up * .015f, new Vector3(radius * 2, .02f, radius * 1.5f),
                PuddleColor, .95f, .12f);
        }

        // ---------- Stations-Aufwertung ----------
        // Punkte: 0 Werkstatt (-5,-5), 1 Sanität (-3,-5), 2 Wachposten (3,-5),
        //         3 Einsatzterminal (0,-4), 4 Vorratsecke (5,-5), 5 Vikis Quartier (7,-5)
        private static void StationCanopy(Transform t, Color band, string label)
        {
            for (int s = -1; s <= 1; s += 2)
                Box(t, "Stütze", new Vector3(s * .95f, 1.25f, -.55f), new Vector3(.1f, 2.5f, .1f),
                    AegisBuildings.Steel, .55f);
            Box(t, "Dach", new Vector3(0, 2.62f, -.15f), new Vector3(2.3f, .12f, 1.7f),
                AegisBuildings.Roof, .3f, 0, new Vector3(-7, 0, 0));
            Box(t, "Schildtafel", new Vector3(0, 2.28f, .62f), new Vector3(1.9f, .42f, .07f),
                AegisBuildings.WallDark, .45f);
            Box(t, "Schildband", new Vector3(0, 2.44f, .67f), new Vector3(1.9f, .1f, .03f), band, .5f, .7f);
            Text(t, label, new Vector3(0, 2.22f, .70f), .13f, White, 1.72f);
            Box(t, "Accentlicht", new Vector3(0, 2.02f, .55f), new Vector3(1.5f, .07f, .07f),
                band, .5f, 1.5f);
            Box(t, "Rückwand", new Vector3(0, 1.1f, -.95f), new Vector3(2.1f, 2.2f, .1f),
                AegisBuildings.Wall, .3f);
        }

        private static Transform Station(Transform parent, Vector3 point, string name)
        {
            var t = Root(parent, "Station " + name, point + new Vector3(0, 0, -.55f), 180);
            return t;
        }

        public static void DressStations(Transform parent)
        {
            // 0 Werkstatt
            var werk = Station(parent, new Vector3(-5, 0, -5), "Werkstatt");
            StationCanopy(werk, AegisBuildings.Warning, "WERKSTATT");
            Box(werk, "Werkbank", new Vector3(-.45f, .55f, -.45f), new Vector3(1.3f, .14f, .6f), Wood, .35f);
            Box(werk, "Werkbank Beine", new Vector3(-.45f, .25f, -.45f), new Vector3(1.15f, .5f, .5f),
                AegisBuildings.Steel, .5f);
            Box(werk, "Schraubstock", new Vector3(-.85f, .78f, -.45f), new Vector3(.3f, .32f, .3f),
                BarrelBlue, .6f);
            Box(werk, "Werkzeugwand", new Vector3(.55f, 1.35f, -.88f), new Vector3(.85f, 1.1f, .06f),
                AegisBuildings.Steel, .55f);
            for (int i = 0; i < 3; i++)
                Box(werk, "Werkzeug", new Vector3(.32f + i * .24f, 1.35f, -.82f),
                    new Vector3(.09f, .5f, .05f), i == 1 ? Red : AegisBuildings.Warning, .5f);
            TireStack(werk, new Vector3(1.45f, 0, -.5f), 20);
            Barrels(werk, new Vector3(-1.55f, 0, -.6f), 0);

            // 1 Sanitätsstation
            var san = Station(parent, new Vector3(-3, 0, -5), "Sanitätsstation");
            StationCanopy(san, Red, "SANITÄT · MEDEVAC");
            Box(san, "Kreuz senkrecht", new Vector3(0, 1.55f, -.86f), new Vector3(.26f, .85f, .06f), Red, .4f, .5f);
            Box(san, "Kreuz waagerecht", new Vector3(0, 1.55f, -.86f), new Vector3(.85f, .26f, .06f), Red, .4f, .5f);
            Box(san, "Liege", new Vector3(-.5f, .5f, -.4f), new Vector3(.65f, .14f, 1.5f), White, .35f);
            Box(san, "Liege Gestell", new Vector3(-.5f, .25f, -.4f), new Vector3(.55f, .5f, 1.3f),
                AegisBuildings.Steel, .55f);
            Box(san, "Sanitätsschrank", new Vector3(.62f, .85f, -.65f), new Vector3(.6f, 1.5f, .4f), White, .4f);
            Box(san, "Schrankkreuz", new Vector3(.62f, 1.15f, -.43f), new Vector3(.1f, .34f, .04f), Red, .4f, .4f);
            Box(san, "Schrankkreuz", new Vector3(.62f, 1.15f, -.43f), new Vector3(.34f, .1f, .04f), Red, .4f, .4f);
            CrateStack(san, new Vector3(1.5f, 0, -.55f), -15, 2);

            // 2 Wachposten
            var wach = Station(parent, new Vector3(3, 0, -5), "Wachposten");
            StationCanopy(wach, AegisBuildings.Accent, "WACHPOSTEN");
            Sandbags(wach, new Vector3(0, 0, .95f), 180, 2.6f);
            Box(wach, "Scheinwerfer Stativ", new Vector3(.85f, .7f, .3f), new Vector3(.09f, 1.4f, .09f),
                AegisBuildings.Steel, .55f);
            Cyl(wach, "Scheinwerfer", new Vector3(.85f, 1.55f, .3f), new Vector3(.42f, .36f, .42f),
                AegisBuildings.Steel, .6f, 0, new Vector3(90, 0, 0));
            Box(wach, "Scheinwerferglas", new Vector3(.85f, 1.55f, .55f), new Vector3(.34f, .34f, .05f),
                AegisBuildings.WindowWarm, .8f, 1.9f);
            AmmoCrates(wach, new Vector3(-1.35f, 0, -.45f), 10);
            Box(wach, "Funkgerät", new Vector3(-.5f, .75f, -.5f), new Vector3(.62f, .5f, .42f), OliveDark, .5f);
            Box(wach, "Funkantenne", new Vector3(-.72f, 1.55f, -.5f), new Vector3(.04f, 1.15f, .04f),
                AegisBuildings.Steel, .6f);
            Box(wach, "Funklicht", new Vector3(-.38f, .88f, -.27f), new Vector3(.11f, .11f, .04f),
                AegisBuildings.Accent, .5f, 1.6f);

            // 3 Einsatzterminal (0,-4) – frei stehend, nicht zustellen
            var term = Station(parent, new Vector3(0, 0, -4), "Einsatzterminal");
            StationCanopy(term, AegisBuildings.Accent, "EINSATZTERMINAL · CP");
            Box(term, "Bildschirm", new Vector3(0, 1.45f, -.82f), new Vector3(1.25f, .78f, .07f),
                AegisBuildings.Steel, .55f);
            Box(term, "Lagebild", new Vector3(0, 1.45f, -.77f), new Vector3(1.12f, .66f, .04f),
                new Color(.10f, .42f, .48f), .85f, .9f);
            Box(term, "Lagebild Freund", new Vector3(-.3f, 1.35f, -.74f), new Vector3(.16f, .12f, .03f),
                new Color(.25f, .45f, 1f), .6f, 1.2f);
            Box(term, "Lagebild Feind", new Vector3(.32f, 1.6f, -.74f), new Vector3(.16f, .12f, .03f),
                Red, .6f, 1.2f);
            AntennaMast(term, new Vector3(1.7f, 0, -.7f), 0);

            // 4 Vorratsecke / Versorgung S4
            var vor = Station(parent, new Vector3(5, 0, -5), "Vorratsecke");
            StationCanopy(vor, Sand, "VERSORGUNG · S4");
            CrateStack(vor, new Vector3(-.75f, 0, -.5f), 12, 3);
            CrateStack(vor, new Vector3(.35f, 0, -.55f), -8, 2);
            Barrels(vor, new Vector3(1.35f, 0, -.5f), 30);
            for (int i = 0; i < 3; i++)
                Sph(vor, "Sack", new Vector3(-.2f + i * .48f, .24f, .25f),
                    new Vector3(.52f, .46f, .42f), Sand, .15f);

            // 5 Vikis Quartier
            var qua = Station(parent, new Vector3(7, 0, -5), "Vikis Quartier");
            StationCanopy(qua, new Color(.85f, .45f, .62f), "VIKIS QUARTIER");
            Box(qua, "Tür", new Vector3(-.45f, 1.02f, -.88f), new Vector3(.82f, 2.04f, .09f), Wood, .4f);
            Box(qua, "Fenster warm", new Vector3(.55f, 1.45f, -.88f), new Vector3(.62f, .72f, .07f),
                AegisBuildings.WindowWarm, .85f, 1.1f);
            Box(qua, "Fensterkreuz", new Vector3(.55f, 1.45f, -.83f), new Vector3(.06f, .72f, .04f), Wood, .4f);
            Box(qua, "Blumenkasten", new Vector3(.55f, 1.0f, -.78f), new Vector3(.7f, .18f, .22f), Wood, .4f);
            for (int i = 0; i < 3; i++)
                Sph(qua, "Blume", new Vector3(.35f + i * .2f, 1.16f, -.78f),
                    new Vector3(.16f, .16f, .16f), new Color(.9f, .4f, .55f), .3f, .25f);
            Bush(qua, new Vector3(1.35f, 0, -.35f), .8f);
            Box(qua, "Bank", new Vector3(.35f, .45f, .25f), new Vector3(1.1f, .1f, .4f), Wood, .35f);
        }

        // ---------- Gesamt-Füllung Stützpunkt ----------
        public static void FillBase(Transform parent)
        {
            var t = Root(parent, "AEGIS Props und Stationen", Vector3.zero);

            DressStations(t);

            // Hinter den Stationen: Zaun + Zelte + Antenne (sichtbar, nicht im Laufweg)
            Fence(t, new Vector3(-4, 0, -8.6f), 0, 9f);
            Fence(t, new Vector3(4.5f, 0, -8.6f), 0, 8f);
            Tent(t, new Vector3(-10.5f, 0, -6.5f), 90, true);
            Tent(t, new Vector3(10.8f, 0, -6.8f), -90, false);
            Tent(t, new Vector3(-10.8f, 0, -1.5f), 90, false);
            AntennaMast(t, new Vector3(9.6f, 0, -3.2f), 0);
            Generator(t, new Vector3(-9.3f, 0, -4.2f), 90);
            Generator(t, new Vector3(9.2f, 0, 3.5f), -90);

            // Ränder des Laufbereichs (x ±7,2..8,2): Props, Laufweg bleibt frei
            CrateStack(t, new Vector3(-7.35f, 0, -6.6f), 15, 3);
            Barrels(t, new Vector3(-7.3f, 0, -3.4f), 0);
            Sandbags(t, new Vector3(-7.2f, 0, -1.2f), 90, 3f);
            AmmoCrates(t, new Vector3(7.35f, 0, -6.7f), -12);
            TireStack(t, new Vector3(7.4f, 0, -3.3f), 0);
            CrateStack(t, new Vector3(7.3f, 0, -.9f), -20, 2);
            Barrels(t, new Vector3(-7.35f, 0, 2.2f), 40);
            Sandbags(t, new Vector3(7.2f, 0, 1.8f), 90, 3.4f);
            AmmoCrates(t, new Vector3(-7.3f, 0, 5.2f), 8);
            CrateStack(t, new Vector3(7.35f, 0, 5.6f), 25, 3);

            // Vordergrund (Kamera-Seite z < -7): Ecken füllen, Mitte frei
            CrateStack(t, new Vector3(-6.8f, 0, -8.2f), -18, 2);
            Barrels(t, new Vector3(6.9f, 0, -8.3f), 15);
            Sandbags(t, new Vector3(-3.4f, 0, -8.9f), 0, 3f);
            TireStack(t, new Vector3(3.6f, 0, -8.9f), 30);

            // Schilder mit NATO-Begriffen an Straße und Stationen
            Sign(t, new Vector3(-8.1f, 0, -2.2f), 180, "STÜTZPUNKT NORD", AegisBuildings.Accent);
            Sign(t, new Vector3(8.1f, 0, -2.2f), 180, "GEFECHTSSTAND · CP", AegisBuildings.Accent);
            Sign(t, new Vector3(-8.1f, 0, 4.2f), 180, "VERSORGUNG · S4", Sand);
            Sign(t, new Vector3(8.1f, 0, 7.2f), 180, "SANITÄT · MEDEVAC", Red);
            Sign(t, new Vector3(-8.1f, 0, 10.2f), 180, "AUFKLÄRUNG · ISTAR", AegisBuildings.Accent);
            Sign(t, new Vector3(8.1f, 0, 13.2f), 180, "WERKSTATT", AegisBuildings.Warning);

            // Vegetation außerhalb der Plattform / an Gebäuden
            Vector3[] bushes =
            {
                new Vector3(-8.6f, 0, -7.8f), new Vector3(8.7f, 0, -8.0f),
                new Vector3(-8.8f, 0, .5f), new Vector3(8.8f, 0, .8f),
                new Vector3(-8.6f, 0, 4.5f), new Vector3(8.7f, 0, 9.5f),
                new Vector3(-8.8f, 0, 11f), new Vector3(8.6f, 0, 15.5f),
                new Vector3(-6.2f, 0, -9.4f), new Vector3(6.3f, 0, -9.5f),
                new Vector3(-9.5f, 0, 8.5f), new Vector3(9.6f, 0, -1.8f)
            };
            foreach (var b in bushes) Bush(t, b, .9f + (Mathf.Abs(b.x) % .5f));
            Tree(t, new Vector3(-10.2f, 0, 3.2f), 1.1f);
            Tree(t, new Vector3(10.4f, 0, 7.5f), 1.25f);
            Tree(t, new Vector3(-10.6f, 0, 12.5f), 1f);
            Tree(t, new Vector3(10.2f, 0, -9.8f), 1.15f);
            Tree(t, new Vector3(-10.4f, 0, -10f), 1.2f);

            // Bodenmarkierungen: Stations-Zonen, Laufweg, Sperrflächen (flach)
            float[] stationX = { -5, -3, 3, 5, 7 };
            foreach (float x in stationX)
            {
                GroundMarking(t, new Vector3(x, 0, -3.85f), new Vector3(1.9f, 0, .14f), AegisBuildings.Accent);
                GroundMarking(t, new Vector3(x - .95f, 0, -4.45f), new Vector3(.14f, 0, 1.3f), AegisBuildings.Accent);
                GroundMarking(t, new Vector3(x + .95f, 0, -4.45f), new Vector3(.14f, 0, 1.3f), AegisBuildings.Accent);
            }
            GroundMarking(t, new Vector3(0, 0, -2.95f), new Vector3(1.9f, 0, .14f), AegisBuildings.Accent);
            for (int i = 0; i < 6; i++)
                GroundMarking(t, new Vector3(0, 0, -6.6f + i * .75f), new Vector3(.32f, 0, .42f),
                    AegisBuildings.Warning);
            for (int i = 0; i < 5; i++)
            {
                GroundMarking(t, new Vector3(-6.9f, 0, -6.4f + i * 1.7f), new Vector3(.16f, 0, .9f), White);
                GroundMarking(t, new Vector3(6.9f, 0, -6.4f + i * 1.7f), new Vector3(.16f, 0, .9f), White);
            }
            // Warnstreifen vor Fahrzeugen / Tor
            for (int i = 0; i < 7; i++)
                GroundMarking(t, new Vector3(-3.6f + i * 1.2f, 0, 19.6f), new Vector3(.7f, 0, .5f),
                    i % 2 == 0 ? AegisBuildings.Warning : AegisBuildings.WallDark, 35);

            // Pfützen (spiegeln Licht, flach)
            Puddle(t, new Vector3(-2.2f, 0, -6.3f), .85f);
            Puddle(t, new Vector3(2.6f, 0, -3.3f), .7f);
            Puddle(t, new Vector3(-4.4f, 0, -.6f), 1.0f);
            Puddle(t, new Vector3(3.8f, 0, 2.8f), .9f);
            Puddle(t, new Vector3(-1.6f, 0, 6.4f), 1.1f);
            Puddle(t, new Vector3(1.9f, 0, 10.8f), .95f);
            Puddle(t, new Vector3(-3.1f, 0, 15.2f), 1.05f);

            // Lampen-Lichtkegel als transparente Kegel-Ersatzflächen (performant, keine Zusatzlichter)
            // Nur Emissive-Scheiben am Boden unter bestehenden Straßenlampen.
            for (int i = 0; i < 5; i++)
            {
                float z = -4f + i * 5.5f;
                Puddle(t, new Vector3(-5.2f, 0, z), 1.15f);
                Puddle(t, new Vector3(5.2f, 0, z + 2.7f), 1.15f);
            }

            Debug.Log("[AEGIS] Stützpunkt gefüllt: Stationen, Props, Schilder und Vegetation platziert.");
        }

        public static void FillHeadquarters(Transform parent)
        {
            var t = Root(parent, "AEGIS Props Gefechtsstand", Vector3.zero);
            CrateStack(t, new Vector3(-12.6f, 0, -6f), 15, 3);
            Barrels(t, new Vector3(12.6f, 0, 5f), 0);
            Sandbags(t, new Vector3(-12.4f, 0, 6.5f), 90, 3.4f);
            Sandbags(t, new Vector3(12.4f, 0, -7f), 90, 3.4f);
            Tent(t, new Vector3(-13.2f, 0, -1f), 90, true);
            Generator(t, new Vector3(12.8f, 0, -1.5f), -90);
            AntennaMast(t, new Vector3(-13f, 0, 10f), 0);
            Sign(t, new Vector3(-11.8f, 0, -9.5f), 180, "GEFECHTSSTAND · CP", AegisBuildings.Accent);
            Sign(t, new Vector3(11.8f, 0, -9.5f), 180, "LAGEBILD · COP", AegisBuildings.Accent);
            Bush(t, new Vector3(-13.5f, 0, -9f), 1.1f);
            Bush(t, new Vector3(13.5f, 0, 9f), 1.1f);
            Tree(t, new Vector3(-14f, 0, 3f), 1.2f);
            Tree(t, new Vector3(14f, 0, -3.5f), 1.1f);
            Puddle(t, new Vector3(-8f, 0, -9.8f), 1f);
            Puddle(t, new Vector3(8f, 0, -9.8f), 1f);
        }
    }
}
