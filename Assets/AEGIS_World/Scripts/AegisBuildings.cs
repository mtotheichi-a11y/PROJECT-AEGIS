using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AegisWorld
{
    /// <summary>Prozedurale AEGIS-Gebäude aus detaillierten Bauteilen, URP-Materialien, keine externen Assets.</summary>
    public static class AegisBuildings
    {
        private static readonly Dictionary<(Color,float,float), Material> Cache = new Dictionary<(Color,float,float), Material>();
        public static readonly Color Wall = new Color(.52f, .58f, .60f);
        public static readonly Color WallDark = new Color(.30f, .36f, .39f);
        public static readonly Color Roof = new Color(.16f, .20f, .23f);
        public static readonly Color Steel = new Color(.24f, .32f, .40f);
        public static readonly Color Glass = new Color(.10f, .30f, .38f);
        public static readonly Color WindowWarm = new Color(1f, .72f, .38f);
        public static readonly Color Accent = new Color(.18f, .83f, .80f);
        public static readonly Color Warning = new Color(.95f, .72f, .12f);
        public static readonly Color Concrete = new Color(.42f, .45f, .47f);

        internal static void ReleaseMaterials()
        {
            foreach (var m in Cache.Values) if (m) Object.Destroy(m);
            Cache.Clear();
        }

        public static Material Mat(Color c, float smoothness = .35f, float emission = 0f)
        {
            if (Cache.TryGetValue((c,smoothness,emission), out var m) && m) return m;
            Shader shader = GraphicsSettings.currentRenderPipeline
                ? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")
                : Shader.Find("Standard");
            m = new Material(shader) { color = c };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (emission > 0)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * emission);
            }
            ApplyTexture(m, c);
            Cache[(c,smoothness,emission)] = m;
            return m;
        }

        // CC0-/Detail-Texturen (Resources/AEGIS_Textures) nach Farbrolle zuordnen.
        private static void ApplyTexture(Material m, Color c)
        {
            string set = null; float tile = 3f;
            bool Near(Color a, float e = .06f) =>
                Mathf.Abs(c.r - a.r) < e && Mathf.Abs(c.g - a.g) < e && Mathf.Abs(c.b - a.b) < e;
            if (Near(Wall) || Near(WallDark) || Near(Concrete) || Near(new Color(.45f, .50f, .42f))) set = "Concrete";
            else if (Near(Roof)) { set = "Roof"; tile = 4f; }
            else if (Near(Steel)) set = "Metal";
            else if (Near(new Color(.32f, .38f, .28f)) || Near(new Color(.22f, .27f, .20f)) ||
                     Near(new Color(.58f, .52f, .38f))) { set = "VehicleCamo"; tile = 2f; }
            else if (Near(new Color(.07f, .08f, .09f))) { set = "Asphalt"; tile = 5f; }
            else if (Near(new Color(.88f, .92f, .96f), .10f) || Near(new Color(.80f, .86f, .92f), .10f)) { set = "Snow"; tile = 4f; }
            else if (Near(new Color(.36f, .34f, .32f), .08f)) { set = "Rock"; tile = 3f; }
            else if (Near(new Color(.30f, .36f, .24f), .08f)) { set = "Fabric"; tile = 2f; }
            else if (Near(new Color(.38f, .26f, .18f), .08f)) { set = "Leather"; tile = 2f; }
            if (set == null) return;
            var alb = Resources.Load<Texture2D>("AEGIS_Textures/" + set + "_Albedo");
            var nor = Resources.Load<Texture2D>("AEGIS_Textures/" + set + "_Normal");
            var ms = Resources.Load<Texture2D>("AEGIS_Textures/" + set + "_MetallicSmoothness");
            if (!alb) return;
            // Albedo bringt die Farbe, Tint nur noch leicht mischen (sonst zu dunkel).
            Color tint = Color.Lerp(Color.white, c, .30f);
            m.color = tint;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            m.mainTexture = alb; m.mainTextureScale = new Vector2(tile, tile);
            if (m.HasProperty("_BaseMap"))
            { m.SetTexture("_BaseMap", alb); m.SetTextureScale("_BaseMap", new Vector2(tile, tile)); }
            if (nor && m.HasProperty("_BumpMap"))
            { m.SetTexture("_BumpMap", nor); m.SetTextureScale("_BumpMap", new Vector2(tile, tile));
              m.SetFloat("_BumpScale", .8f); m.EnableKeyword("_NORMALMAP"); }
            if (ms && m.HasProperty("_MetallicGlossMap"))
            { m.SetTexture("_MetallicGlossMap", ms); m.EnableKeyword("_METALLICSPECGLOSSMAP");
              if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 1f); }
        }

        public static Transform Part(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale,
            Color color, float smoothness = .35f, float emission = 0f, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col) col.enabled = false;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.GetComponent<Renderer>().sharedMaterial = Mat(color, smoothness, emission);
            return go.transform;
        }

        public static Transform Box(Transform p, string n, Vector3 pos, Vector3 scale, Color c,
            float smoothness = .35f, float emission = 0f, Vector3 euler = default)
            => Part(p, n, PrimitiveType.Cube, pos, scale, c, smoothness, emission, euler);

        private static Transform Root(Transform parent, string name, Vector3 pos, float yaw = 0)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            return t;
        }

        private static void Windows(Transform t, float width, float y, float z, int count, bool warm)
        {
            for (int i = 0; i < count; i++)
            {
                float x = count == 1 ? 0 : Mathf.Lerp(-width / 2, width / 2, i / (float)(count - 1));
                Box(t, "Fensterrahmen", new Vector3(x, y, z), new Vector3(.86f, 1.06f, .07f), Steel, .5f);
                Box(t, "Fenster", new Vector3(x, y, z - .045f), new Vector3(.72f, .92f, .05f),
                    warm && i % 2 == 0 ? WindowWarm : Glass, .85f, warm && i % 2 == 0 ? .9f : .25f);
                Box(t, "Fensterkreuz", new Vector3(x, y, z - .08f), new Vector3(.06f, .92f, .03f), Steel, .5f);
            }
        }

        private static void RoofDetails(Transform t, float w, float d, float y)
        {
            Box(t, "Dachrand", new Vector3(0, y, 0), new Vector3(w + .35f, .22f, d + .35f), Roof, .25f);
            Box(t, "Klimaanlage", new Vector3(-w * .28f, y + .42f, d * .18f), new Vector3(1.2f, .62f, .9f), Steel, .55f);
            Part(t, "Lüfter", PrimitiveType.Cylinder, new Vector3(-w * .28f, y + .78f, d * .18f),
                new Vector3(.62f, .12f, .62f), WallDark, .5f);
            Box(t, "Rohr", new Vector3(w * .34f, y + .55f, -d * .22f), new Vector3(.16f, 1.1f, .16f), Steel, .6f);
            Box(t, "Antenne", new Vector3(w * .42f, y + 1.7f, d * .30f), new Vector3(.07f, 3.4f, .07f), Steel, .6f);
            Box(t, "Antennenlicht", new Vector3(w * .42f, y + 3.45f, d * .30f), new Vector3(.18f, .18f, .18f),
                new Color(1, .25f, .2f), .4f, 1.6f);
            Box(t, "Solarmodul", new Vector3(w * .12f, y + .38f, d * .24f), new Vector3(2.2f, .08f, 1.3f),
                new Color(.08f, .18f, .34f), .9f, 0, new Vector3(-18, 0, 0));
        }

        public static Transform Headquarters(Transform parent, Vector3 pos, float yaw = 0)
        {
            var t = Root(parent, "AEGIS HQ-Gebäude", pos, yaw);
            Box(t, "Fundament", new Vector3(0, .18f, 0), new Vector3(10.6f, .36f, 7.2f), Concrete, .2f);
            Box(t, "Haupthaus", new Vector3(0, 2.35f, 0), new Vector3(9.6f, 4.0f, 6.2f), Wall, .3f);
            Box(t, "Sockel", new Vector3(0, .75f, -3.14f), new Vector3(9.7f, 1.1f, .12f), WallDark, .3f);
            Box(t, "Accentband", new Vector3(0, 4.02f, -3.16f), new Vector3(9.7f, .18f, .10f), Accent, .5f, .7f);
            Windows(t, 7.2f, 3.15f, -3.12f, 5, true);
            Windows(t, 7.2f, 1.55f, -3.12f, 5, false);
            Box(t, "Eingang", new Vector3(0, 1.25f, -3.28f), new Vector3(1.7f, 2.5f, .18f), Glass, .9f, .35f);
            Box(t, "Türrahmen", new Vector3(0, 2.62f, -3.30f), new Vector3(2.0f, .22f, .22f), Steel, .6f);
            Box(t, "Vordach", new Vector3(0, 2.85f, -3.85f), new Vector3(2.8f, .14f, 1.35f), Roof, .3f);
            for (int s = -1; s <= 1; s += 2)
                Box(t, "Säule", new Vector3(s * 1.25f, 1.42f, -4.35f), new Vector3(.18f, 2.84f, .18f), Steel, .6f);
            Box(t, "Schild", new Vector3(0, 3.85f, -3.24f), new Vector3(3.4f, .5f, .08f), Steel, .6f);
            Box(t, "Schildlicht", new Vector3(0, 3.85f, -3.30f), new Vector3(3.1f, .30f, .04f), Accent, .5f, 1.1f);
            RoofDetails(t, 9.6f, 6.2f, 4.48f);
            return t;
        }

        public static Transform Barracks(Transform parent, Vector3 pos, float yaw = 0)
        {
            var t = Root(parent, "AEGIS Baracke", pos, yaw);
            Box(t, "Fundament", new Vector3(0, .15f, 0), new Vector3(8.4f, .3f, 4.6f), Concrete, .2f);
            Box(t, "Haus", new Vector3(0, 1.65f, 0), new Vector3(7.8f, 2.7f, 4.0f), new Color(.45f, .50f, .42f), .3f);
            Box(t, "Satteldach links", new Vector3(0, 3.35f, -1.05f), new Vector3(8.3f, .16f, 2.65f), Roof, .25f, 0, new Vector3(24, 0, 0));
            Box(t, "Satteldach rechts", new Vector3(0, 3.35f, 1.05f), new Vector3(8.3f, .16f, 2.65f), Roof, .25f, 0, new Vector3(-24, 0, 0));
            Windows(t, 5.6f, 1.95f, -2.02f, 4, true);
            Box(t, "Tür", new Vector3(3.05f, 1.25f, -2.06f), new Vector3(.95f, 2.1f, .12f), Steel, .55f);
            Box(t, "Stufe", new Vector3(3.05f, .18f, -2.45f), new Vector3(1.3f, .36f, .8f), Concrete, .2f);
            for (int i = 0; i < 3; i++)
                Box(t, "Klimagerät", new Vector3(-2.8f + i * 2.8f, .75f, -2.18f), new Vector3(.8f, .55f, .3f), Steel, .55f);
            return t;
        }

        public static Transform Hangar(Transform parent, Vector3 pos, float yaw = 0)
        {
            var t = Root(parent, "AEGIS Hangar", pos, yaw);
            Box(t, "Bodenplatte", new Vector3(0, .14f, 0), new Vector3(11f, .28f, 8f), Concrete, .2f);
            for (int s = -1; s <= 1; s += 2)
                Box(t, "Seitenwand", new Vector3(s * 5.1f, 2.2f, 0), new Vector3(.35f, 4.4f, 7.6f), WallDark, .35f);
            Box(t, "Rückwand", new Vector3(0, 2.2f, 3.75f), new Vector3(10.5f, 4.4f, .35f), WallDark, .35f);
            for (int i = 0; i < 5; i++)
            {
                float z = -3.4f + i * 1.7f;
                Box(t, "Dachbogen links", new Vector3(-2.65f, 5.05f, z), new Vector3(5.9f, .18f, .34f), Steel, .45f, 0, new Vector3(0, 0, 17));
                Box(t, "Dachbogen rechts", new Vector3(2.65f, 5.05f, z), new Vector3(5.9f, .18f, .34f), Steel, .45f, 0, new Vector3(0, 0, -17));
            }
            Box(t, "Dachhaut links", new Vector3(-2.65f, 5.18f, 0), new Vector3(5.9f, .08f, 7.8f), Roof, .3f, 0, new Vector3(0, 0, 17));
            Box(t, "Dachhaut rechts", new Vector3(2.65f, 5.18f, 0), new Vector3(5.9f, .08f, 7.8f), Roof, .3f, 0, new Vector3(0, 0, -17));
            for (int i = 0; i < 4; i++)
                Box(t, "Torsektion", new Vector3(-3.75f + i * 2.5f, 2.05f, -3.82f), new Vector3(2.35f, 4.1f, .16f),
                    i % 2 == 0 ? Steel : WallDark, .5f);
            Box(t, "Warnstreifen", new Vector3(0, .48f, -3.94f), new Vector3(10.2f, .42f, .06f), Warning, .4f, .35f);
            Box(t, "Hangarlicht", new Vector3(0, 4.55f, -3.95f), new Vector3(4.2f, .18f, .08f), Accent, .5f, 1.2f);
            return t;
        }

        public static Transform WatchTower(Transform parent, Vector3 pos, float yaw = 0)
        {
            var t = Root(parent, "AEGIS Wachturm", pos, yaw);
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Box(t, "Bein", new Vector3(x * .95f, 2.6f, z * .95f), new Vector3(.22f, 5.2f, .22f), Steel, .55f,
                    0, new Vector3(z * 7, 0, -x * 7));
            for (int i = 0; i < 4; i++)
            {
                float y = 1.1f + i * 1.25f;
                Box(t, "Querstrebe", new Vector3(0, y, -1.02f), new Vector3(2.25f, .14f, .14f), Steel, .55f);
                Box(t, "Querstrebe", new Vector3(0, y, 1.02f), new Vector3(2.25f, .14f, .14f), Steel, .55f);
            }
            Box(t, "Plattform", new Vector3(0, 5.35f, 0), new Vector3(3.1f, .25f, 3.1f), Concrete, .25f);
            Box(t, "Kabine", new Vector3(0, 6.45f, 0), new Vector3(2.55f, 1.95f, 2.55f), Wall, .3f);
            Box(t, "Kabinenfenster", new Vector3(0, 6.72f, -1.30f), new Vector3(2.15f, .82f, .08f), Glass, .9f, .45f);
            Box(t, "Kabinenfenster Seite", new Vector3(-1.30f, 6.72f, 0), new Vector3(.08f, .82f, 2.15f), Glass, .9f, .35f);
            Box(t, "Kabinenfenster Seite", new Vector3(1.30f, 6.72f, 0), new Vector3(.08f, .82f, 2.15f), Glass, .9f, .35f);
            Box(t, "Dach", new Vector3(0, 7.62f, 0), new Vector3(3.25f, .22f, 3.25f), Roof, .3f);
            Part(t, "Suchscheinwerfer", PrimitiveType.Cylinder, new Vector3(.85f, 5.85f, -1.55f),
                new Vector3(.52f, .42f, .52f), Steel, .6f, 0, new Vector3(90, 0, 0));
            Box(t, "Scheinwerferglas", new Vector3(.85f, 5.85f, -1.98f), new Vector3(.42f, .42f, .05f),
                WindowWarm, .8f, 1.8f);
            Box(t, "Leiter", new Vector3(-1.45f, 2.7f, 0), new Vector3(.08f, 5.4f, .55f), Steel, .55f);
            return t;
        }

        public static Transform WallWithGate(Transform parent, Vector3 pos, float yaw = 0, float length = 18f)
        {
            var t = Root(parent, "AEGIS Mauer mit Tor", pos, yaw);
            float seg = (length - 4.6f) / 2f;
            for (int s = -1; s <= 1; s += 2)
            {
                Box(t, "Mauer", new Vector3(s * (2.3f + seg / 2), 1.35f, 0), new Vector3(seg, 2.7f, .45f), Concrete, .25f);
                Box(t, "Mauerkrone", new Vector3(s * (2.3f + seg / 2), 2.82f, 0), new Vector3(seg, .24f, .62f), WallDark, .3f);
                Box(t, "Torpfosten", new Vector3(s * 2.45f, 1.75f, 0), new Vector3(.55f, 3.5f, .75f), Steel, .5f);
                Box(t, "Torlicht", new Vector3(s * 2.45f, 3.62f, 0), new Vector3(.34f, .22f, .34f), Accent, .5f, 1.3f);
                for (int i = 0; i < 5; i++)
                    Box(t, "Zaunstab", new Vector3(s * (.45f + i * .42f), 1.25f, 0), new Vector3(.09f, 2.5f, .09f), Steel, .6f);
                Box(t, "Torquerbalken", new Vector3(s * 1.28f, 2.35f, 0), new Vector3(2.35f, .14f, .12f), Steel, .6f);
                Box(t, "Torquerbalken", new Vector3(s * 1.28f, .55f, 0), new Vector3(2.35f, .14f, .12f), Steel, .6f);
            }
            Box(t, "Warnschild", new Vector3(0, 2.95f, -.32f), new Vector3(2.6f, .5f, .07f), Warning, .4f, .5f);
            return t;
        }

        public static Transform StreetLamp(Transform parent, Vector3 pos, float yaw = 0)
        {
            var t = Root(parent, "AEGIS Straßenlampe", pos, yaw);
            Part(t, "Sockel", PrimitiveType.Cylinder, new Vector3(0, .3f, 0), new Vector3(.55f, .6f, .55f), Concrete, .3f);
            Box(t, "Mast", new Vector3(0, 2.9f, 0), new Vector3(.16f, 5.2f, .16f), Steel, .6f);
            Box(t, "Arm", new Vector3(0, 5.45f, -.75f), new Vector3(.14f, .14f, 1.65f), Steel, .6f);
            Box(t, "Leuchte", new Vector3(0, 5.32f, -1.5f), new Vector3(.55f, .18f, .85f), WallDark, .5f);
            Box(t, "Lampenglas", new Vector3(0, 5.20f, -1.5f), new Vector3(.44f, .07f, .70f), WindowWarm, .8f, 2.0f);
            return t;
        }
    }
}
