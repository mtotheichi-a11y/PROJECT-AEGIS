using UnityEngine;

namespace AegisWorld
{
    /// <summary>
    /// Charlie-Showcase: Szene am Tor des Stützpunkt Nord (Straßenende z ≈ 21).
    /// Nur diese Szene wird ausgebaut: Torportal mit Schriftzug, Schranke,
    /// Wachhaus, Sandbag-Posten, Flutlicht, NATO-Schilder, Straßenmarkierungen,
    /// Fahnenmasten, Props und zwei Wachen (Erik/Tom) mit Blick zur Straße.
    /// Bestehende Mauer/Tor (WallWithGate), Gebäude, Fahrzeuge und Laufbereich
    /// (x ±13,4 / z -8,2..18,8) bleiben unverändert; alles hier ist Deko ohne
    /// Collider, die Fahrbahnmitte bleibt als Blickachse frei.
    /// </summary>
    public static class AegisGateScene
    {
        private static readonly Color Olive = new Color(.32f, .38f, .28f);
        private static readonly Color OliveDark = new Color(.22f, .27f, .20f);
        private static readonly Color Red = new Color(.78f, .16f, .14f);
        private static readonly Color White = new Color(.90f, .92f, .92f);
        private static readonly Color Sand = new Color(.58f, .52f, .38f);

        private static Transform Box(Transform p, string n, Vector3 pos, Vector3 scale, Color c,
            float smoothness = .35f, float emission = 0f, Vector3 euler = default)
            => AegisBuildings.Box(p, n, pos, scale, c, smoothness, emission, euler);

        private static Transform Cyl(Transform p, string n, Vector3 pos, Vector3 scale, Color c,
            float smoothness = .4f, float emission = 0f, Vector3 euler = default)
            => AegisBuildings.Part(p, n, PrimitiveType.Cylinder, pos, scale, c, smoothness, emission, euler);

        public static void Build(Transform parent, bool approach = false)
        {
            if (parent.Find("AEGIS Tor-Szene Charlie")) return;
            var t = new GameObject("AEGIS Tor-Szene Charlie").transform;
            t.SetParent(parent, false);

            // Charlie has its own near portal. Leave the four approaches clear up to z=22.
            if (approach) t.localPosition = Vector3.forward * 9f;
            else Portal(t);
            Barrier(t);
            GuardHouse(t);
            SandbagPost(t);
            Floodlights(t);
            Flags(t);
            Markings(t);
            SignsAndProps(t);
            Guards(t);

            Debug.Log("[AEGIS] Tor-Szene Charlie gebaut: Portal, Schranke, Wachhaus, Flutlicht, Wachen.");
        }

        // ---------- Torportal über der Fahrbahn, vor der bestehenden Mauer ----------
        private static void Portal(Transform t)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 3.55f;
                Box(t, "Torportal Sockel", new Vector3(x, .30f, 20.55f), new Vector3(1.15f, .60f, 1.15f),
                    AegisBuildings.Concrete, .25f);
                Box(t, "Torportal Pfeiler", new Vector3(x, 2.85f, 20.55f), new Vector3(.72f, 5.1f, .72f),
                    AegisBuildings.WallDark, .35f);
                Box(t, "Torportal Accentband", new Vector3(x, 4.55f, 20.16f), new Vector3(.76f, .22f, .06f),
                    AegisBuildings.Accent, .5f, 1.0f);
                Box(t, "Torportal Warnband", new Vector3(x, .95f, 20.16f), new Vector3(.76f, .34f, .06f),
                    AegisBuildings.Warning, .45f, .35f);
                Box(t, "Torportal Kopf", new Vector3(x, 5.55f, 20.55f), new Vector3(1.0f, .34f, 1.0f),
                    AegisBuildings.Steel, .55f);
                Box(t, "Torportal Positionslicht", new Vector3(x, 5.86f, 20.55f), new Vector3(.20f, .20f, .20f),
                    s < 0 ? Red : new Color(.25f, .85f, .40f), .5f, 1.8f);
            }
            // Querträger mit Schriftzug, von der Straße (Kamera-Seite -z) lesbar
            Box(t, "Torportal Träger", new Vector3(0, 5.18f, 20.55f), new Vector3(7.9f, .78f, .55f),
                AegisBuildings.Steel, .55f);
            Box(t, "Torportal Schildtafel", new Vector3(0, 5.18f, 20.24f), new Vector3(5.6f, .62f, .07f),
                AegisBuildings.WallDark, .45f);
            Box(t, "Torportal Schildlicht oben", new Vector3(0, 5.56f, 20.22f), new Vector3(5.6f, .07f, .05f),
                AegisBuildings.Accent, .5f, 1.4f);
            Box(t, "Torportal Schildlicht unten", new Vector3(0, 4.80f, 20.22f), new Vector3(5.6f, .07f, .05f),
                AegisBuildings.Accent, .5f, 1.4f);
            Label(t, "STÜTZPUNKT NORD", new Vector3(0, 5.18f, 20.18f), .42f, White, 5.3f);
            Label(t, "TOR NORD · GATE NORTH", new Vector3(0, 4.42f, 20.30f), .20f,
                AegisBuildings.Accent, 4.6f);
            // Streben vom Träger zu den Pfeilern
            for (int s = -1; s <= 1; s += 2)
                Box(t, "Torportal Strebe", new Vector3(s * 3.05f, 4.55f, 20.55f), new Vector3(.14f, 1.55f, .14f),
                    AegisBuildings.Steel, .6f, 0, new Vector3(0, 0, s * 38f));
        }

        // ---------- Schranke, halb geöffnet, Fahrbahn als Blickachse frei ----------
        private static void Barrier(Transform t)
        {
            var root = new GameObject("Schranke Tor Nord").transform;
            root.SetParent(t, false);
            root.localPosition = new Vector3(-3.15f, 0, 19.35f);
            Box(root, "Schrankengehäuse", new Vector3(0, .62f, 0), new Vector3(.62f, 1.24f, .78f),
                AegisBuildings.Warning, .45f);
            Box(root, "Schrankengehäuse Deckel", new Vector3(0, 1.30f, 0), new Vector3(.70f, .12f, .86f),
                AegisBuildings.WallDark, .4f);
            Box(root, "Schranken Statuslicht", new Vector3(0, 1.52f, 0), new Vector3(.18f, .18f, .18f),
                Red, .5f, 1.9f);
            Cyl(root, "Schranken Achse", new Vector3(.36f, 1.05f, 0), new Vector3(.30f, .16f, .30f),
                AegisBuildings.Steel, .6f, 0, new Vector3(90, 0, 0));
            // Arm um 32 Grad angehoben: Segmente rot/weiß entlang der Armachse
            var arm = new GameObject("Schrankenarm").transform;
            arm.SetParent(root, false);
            arm.localPosition = new Vector3(.36f, 1.05f, 0);
            arm.localRotation = Quaternion.Euler(0, 0, 32f);
            for (int i = 0; i < 6; i++)
                Box(arm, "Schrankenarm Segment", new Vector3(.48f + i * .86f, 0, 0),
                    new Vector3(.84f, .13f, .07f), i % 2 == 0 ? Red : White, .45f, .25f);
            Box(arm, "Schrankenarm Endlicht", new Vector3(5.55f, 0, 0), new Vector3(.16f, .20f, .12f),
                Red, .5f, 1.8f);
            Box(root, "Schranken Gegengewicht", new Vector3(-.62f, .82f, 0), new Vector3(.55f, .62f, .55f),
                AegisBuildings.Concrete, .3f);
            // Auflagerpfosten gegenüber
            Box(t, "Schranken Auflager", new Vector3(2.55f, .52f, 19.35f), new Vector3(.22f, 1.04f, .22f),
                AegisBuildings.Steel, .55f);
            Box(t, "Schranken Auflager Gabel", new Vector3(2.55f, 1.12f, 19.35f), new Vector3(.34f, .14f, .34f),
                AegisBuildings.Warning, .45f, .3f);
        }

        // ---------- Wachhaus rechts am Tor, warm beleuchtet ----------
        private static void GuardHouse(Transform t)
        {
            var h = new GameObject("Wachhaus Tor Nord").transform;
            h.SetParent(t, false);
            h.localPosition = new Vector3(4.85f, 0, 19.55f);
            h.localRotation = Quaternion.Euler(0, -14f, 0);
            Box(h, "Wachhaus Fundament", new Vector3(0, .14f, 0), new Vector3(2.7f, .28f, 2.5f),
                AegisBuildings.Concrete, .25f);
            Box(h, "Wachhaus Körper", new Vector3(0, 1.45f, 0), new Vector3(2.35f, 2.35f, 2.15f),
                new Color(.45f, .50f, .42f), .3f);
            Box(h, "Wachhaus Dach", new Vector3(0, 2.78f, 0), new Vector3(2.85f, .18f, 2.65f),
                AegisBuildings.Roof, .3f);
            Box(h, "Wachhaus Dachrand", new Vector3(0, 2.62f, -1.16f), new Vector3(2.85f, .12f, .10f),
                AegisBuildings.Accent, .5f, .8f);
            // Fenster zur Straße (-z) und zum Tor (-x), warmes Licht innen
            Box(h, "Wachhaus Fensterrahmen", new Vector3(-.45f, 1.78f, -1.09f), new Vector3(1.35f, .95f, .07f),
                AegisBuildings.Steel, .55f);
            Box(h, "Wachhaus Fenster", new Vector3(-.45f, 1.78f, -1.13f), new Vector3(1.18f, .80f, .05f),
                AegisBuildings.WindowWarm, .85f, 1.25f);
            Box(h, "Wachhaus Fensterkreuz", new Vector3(-.45f, 1.78f, -1.17f), new Vector3(.06f, .80f, .03f),
                AegisBuildings.Steel, .55f);
            Box(h, "Wachhaus Seitenfenster", new Vector3(-1.19f, 1.78f, 0), new Vector3(.05f, .80f, 1.15f),
                AegisBuildings.WindowWarm, .85f, 1.05f);
            Box(h, "Wachhaus Tür", new Vector3(.78f, 1.18f, -1.09f), new Vector3(.78f, 2.05f, .08f),
                AegisBuildings.Steel, .55f);
            Box(h, "Wachhaus Türgriff", new Vector3(.50f, 1.18f, -1.16f), new Vector3(.16f, .05f, .05f),
                AegisBuildings.Warning, .5f, .4f);
            Box(h, "Wachhaus Stufe", new Vector3(.78f, .20f, -1.42f), new Vector3(1.05f, .22f, .55f),
                AegisBuildings.Concrete, .25f);
            Box(h, "Wachhaus Klimaanlage", new Vector3(1.28f, 2.05f, .35f), new Vector3(.22f, .62f, .85f),
                AegisBuildings.Steel, .55f);
            Cyl(h, "Wachhaus Antenne", new Vector3(.95f, 3.75f, .75f), new Vector3(.05f, 1.75f, .05f),
                AegisBuildings.Steel, .6f);
            Box(h, "Wachhaus Antennenlicht", new Vector3(.95f, 4.66f, .75f), new Vector3(.13f, .13f, .13f),
                Red, .5f, 1.8f);
            Label(h, "WACHE · GUARD", new Vector3(-.20f, 2.42f, -1.14f), .17f, White, 1.9f);
            var lamp = new GameObject("Wachhaus Licht").AddComponent<Light>();
            lamp.transform.SetParent(h, false);
            lamp.transform.localPosition = new Vector3(0, 2.1f, -1.7f);
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, .76f, .48f);
            lamp.intensity = 14f;
            lamp.range = 7.5f;
            lamp.shadows = LightShadows.None;
        }

        // ---------- Sandbag-Posten links mit Scheinwerfer ----------
        private static void SandbagPost(Transform t)
        {
            AegisProps.Sandbags(t, new Vector3(-4.85f, 0, 19.45f), 18f, 3.4f);
            AegisProps.Sandbags(t, new Vector3(-5.55f, 0, 20.45f), 96f, 2.6f);
            AegisProps.AmmoCrates(t, new Vector3(-5.9f, 0, 18.75f), -14f);
            Cyl(t, "Posten Scheinwerfer Stativ", new Vector3(-4.35f, .75f, 20.15f),
                new Vector3(.07f, 1.5f, .07f), AegisBuildings.Steel, .6f);
            Cyl(t, "Posten Scheinwerfer", new Vector3(-4.35f, 1.62f, 20.05f),
                new Vector3(.46f, .38f, .46f), AegisBuildings.WallDark, .55f, 0, new Vector3(72, 0, 0));
            Box(t, "Posten Scheinwerferglas", new Vector3(-4.35f, 1.74f, 19.84f),
                new Vector3(.36f, .36f, .05f), AegisBuildings.WindowWarm, .8f, 2.0f);
        }

        // ---------- Flutlichtmasten beidseitig, warm auf Tor und Fahrbahn ----------
        private static void Floodlights(Transform t)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 6.85f;
                Cyl(t, "Flutlicht Sockel", new Vector3(x, .35f, 18.9f), new Vector3(.62f, .7f, .62f),
                    AegisBuildings.Concrete, .3f);
                Box(t, "Flutlicht Mast", new Vector3(x, 3.4f, 18.9f), new Vector3(.17f, 6.2f, .17f),
                    AegisBuildings.Steel, .6f);
                Box(t, "Flutlicht Traverse", new Vector3(x, 6.55f, 18.9f), new Vector3(1.25f, .14f, .14f),
                    AegisBuildings.Steel, .6f);
                for (int i = -1; i <= 1; i++)
                {
                    Box(t, "Flutlicht Kopf", new Vector3(x + i * .44f, 6.38f, 19.02f),
                        new Vector3(.36f, .30f, .24f), AegisBuildings.WallDark, .55f, 0,
                        new Vector3(28, -s * 12, 0));
                    Box(t, "Flutlicht Glas", new Vector3(x + i * .44f, 6.30f, 19.13f),
                        new Vector3(.28f, .22f, .04f), AegisBuildings.WindowWarm, .8f, 2.2f,
                        new Vector3(28, -s * 12, 0));
                }
                var spot = new GameObject("Tor Flutlicht").AddComponent<Light>();
                spot.transform.SetParent(t, false);
                spot.transform.localPosition = new Vector3(x, 6.35f, 18.9f);
                spot.transform.LookAt(t.TransformPoint(new Vector3(s * .8f, .4f, 20.4f)));
                spot.type = LightType.Spot;
                spot.color = new Color(1f, .80f, .55f);
                spot.intensity = 260f;
                spot.range = 26f;
                spot.spotAngle = 52f;
                spot.shadows = LightShadows.None;
            }
        }

        // ---------- Fahnenmasten vor der Mauer ----------
        private static void Flags(Transform t)
        {
            Flag(t, -5.65f, AegisBuildings.Accent);
            Flag(t, 5.65f, Olive);
        }

        private static void Flag(Transform t, float x, Color cloth)
        {
            Cyl(t, "Fahnenmast Sockel", new Vector3(x, .28f, 20.35f), new Vector3(.55f, .56f, .55f),
                AegisBuildings.Concrete, .3f);
            Cyl(t, "Fahnenmast", new Vector3(x, 3.9f, 20.35f), new Vector3(.07f, 7.3f, .07f),
                AegisBuildings.Steel, .65f);
            Box(t, "Fahnenmast Spitze", new Vector3(x, 7.62f, 20.35f), new Vector3(.15f, .15f, .15f),
                AegisBuildings.Warning, .55f, .5f);
            // Fahne in drei leicht versetzten Segmenten (Windandeutung, statisch)
            float dir = x < 0 ? 1f : -1f;
            for (int i = 0; i < 3; i++)
                Box(t, "Fahne", new Vector3(x + dir * (.34f + i * .62f), 6.95f - i * .07f, 20.35f),
                    new Vector3(.62f, .92f, .035f), cloth, .3f, .18f,
                    new Vector3(0, dir * i * 9f, dir * -3f));
            Box(t, "Fahne Band", new Vector3(x + dir * .34f, 6.62f, 20.35f),
                new Vector3(.62f, .20f, .045f), White, .35f, .25f);
        }

        // ---------- Straßenmarkierungen: Haltelinie, Zebrastreifen, Pfeile, Poller ----------
        private static void Markings(Transform t)
        {
            // Haltelinie vor der Schranke + STOP-Schildfläche am Bodenrand
            AegisProps.GroundMarking(t, new Vector3(-1.55f, 0, 18.55f), new Vector3(4.6f, 0, .42f), White);
            AegisProps.GroundMarking(t, new Vector3(1.55f, 0, 18.55f), new Vector3(4.6f, 0, .42f),
                AegisBuildings.Warning);
            // Zebrastreifen über die Fahrbahn vor dem Tor
            for (int i = 0; i < 7; i++)
                AegisProps.GroundMarking(t, new Vector3(-3.3f + i * 1.1f, 0, 17.35f),
                    new Vector3(.62f, 0, 1.65f), White);
            // Fahrbahnpfeile Richtung Tor (Schaft + Spitze)
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 1.85f;
                AegisProps.GroundMarking(t, new Vector3(x, 0, 15.9f), new Vector3(.34f, 0, 1.7f),
                    AegisBuildings.Accent);
                AegisProps.GroundMarking(t, new Vector3(x - .38f, 0, 16.95f), new Vector3(.30f, 0, .95f),
                    AegisBuildings.Accent, 42f);
                AegisProps.GroundMarking(t, new Vector3(x + .38f, 0, 16.95f), new Vector3(.30f, 0, .95f),
                    AegisBuildings.Accent, -42f);
            }
            // Poller-Reihe an den Fahrbahnrändern zum Tor
            for (int s = -1; s <= 1; s += 2)
            for (int i = 0; i < 4; i++)
            {
                float x = s * 4.05f, z = 16.4f + i * 1.15f;
                Cyl(t, "Poller", new Vector3(x, .42f, z), new Vector3(.20f, .84f, .20f),
                    AegisBuildings.Steel, .55f);
                Cyl(t, "Poller Reflektor", new Vector3(x, .72f, z), new Vector3(.215f, .13f, .215f),
                    AegisBuildings.Warning, .5f, .9f);
            }
            // Betonsperren (Jersey) gestaffelt neben der Fahrbahn
            Jersey(t, -5.15f, 17.15f, 24f);
            Jersey(t, 5.15f, 17.15f, -24f);
            Jersey(t, -6.35f, 19.9f, 78f);
            Jersey(t, 6.55f, 20.9f, -78f);
            // Pfützen im Flutlicht
            AegisProps.Puddle(t, new Vector3(-1.9f, 0, 18.1f), 1.05f);
            AegisProps.Puddle(t, new Vector3(2.3f, 0, 19.7f), .9f);
        }

        private static void Jersey(Transform t, float x, float z, float yaw)
        {
            var j = new GameObject("Betonsperre").transform;
            j.SetParent(t, false);
            j.localPosition = new Vector3(x, 0, z);
            j.localRotation = Quaternion.Euler(0, yaw, 0);
            Box(j, "Betonsperre Fuß", new Vector3(0, .26f, 0), new Vector3(2.15f, .52f, .62f),
                AegisBuildings.Concrete, .3f);
            Box(j, "Betonsperre Krone", new Vector3(0, .72f, 0), new Vector3(2.15f, .42f, .30f),
                AegisBuildings.Concrete, .3f);
            Box(j, "Betonsperre Warnband", new Vector3(0, .58f, -.20f), new Vector3(2.17f, .16f, .06f),
                AegisBuildings.Warning, .45f, .4f);
        }

        // ---------- NATO-Schilder und Props rund ums Tor ----------
        private static void SignsAndProps(Transform t)
        {
            AegisProps.Sign(t, new Vector3(-4.35f, 0, 17.9f), 180f, "HALT · STOP", Red);
            AegisProps.Sign(t, new Vector3(4.35f, 0, 17.9f), 180f, "AUSWEISKONTROLLE", AegisBuildings.Warning);
            AegisProps.Sign(t, new Vector3(-7.6f, 0, 20.1f), 180f, "TOR NORD · GATE", AegisBuildings.Accent);
            AegisProps.Sign(t, new Vector3(7.6f, 0, 20.1f), 180f, "WACHE · GUARD", Olive);
            AegisProps.Sign(t, new Vector3(-7.6f, 0, 16.6f), 180f, "GEFECHTSSTAND · CP", AegisBuildings.Accent);
            AegisProps.Sign(t, new Vector3(7.6f, 0, 16.6f), 180f, "VERSORGUNG · S4", Sand);

            AegisProps.CrateStack(t, new Vector3(6.35f, 0, 18.35f), 18f, 3);
            AegisProps.Barrels(t, new Vector3(-6.45f, 0, 18.25f), 30f);
            AegisProps.TireStack(t, new Vector3(6.7f, 0, 21.6f), 12f);
            AegisProps.Generator(t, new Vector3(-7.15f, 0, 21.7f), 90f);
            AegisProps.AntennaMast(t, new Vector3(8.35f, 0, 19.4f), 0f);
            AegisProps.Bush(t, new Vector3(-8.7f, 0, 18.2f), 1.1f);
            AegisProps.Bush(t, new Vector3(8.8f, 0, 17.4f), 1.0f);
            AegisProps.Tree(t, new Vector3(-9.4f, 0, 21.9f), 1.2f);
            AegisProps.Tree(t, new Vector3(9.5f, 0, 22.1f), 1.1f);
            // Hinter dem Tor: Tiefe statt leerer Fläche (durchs Tor sichtbar)
            AegisProps.CrateStack(t, new Vector3(-2.6f, 0, 23.4f), -12f, 2);
            AegisProps.Barrels(t, new Vector3(2.8f, 0, 23.6f), 45f);
            AegisProps.Bush(t, new Vector3(0f, 0, 24.6f), 1.3f);
        }

        // ---------- Wachen: Erik an der Schranke, Tom am Wachhaus ----------
        private static void Guards(Transform t)
        {
            Guard(t, new Vector3(-2.35f, 0, 18.95f), 168f, 6, 1); // Erik Weiss, Spezialkräfte
            Guard(t, new Vector3(3.55f, 0, 18.55f), 192f, 7, 4);  // Tom Brenner, Schutzschild
        }

        private static void Guard(Transform t, Vector3 pos, float yaw, int member, int tint)
        {
            var pivot = new GameObject("Torwache " + DeadWorld.Actors.Key(member)).transform;
            pivot.SetParent(t, false);
            pivot.localPosition = pos;
            pivot.localRotation = Quaternion.Euler(0, yaw, 0);
            var model = DeadWorld.Actors.Create(pivot, member, 0, tint, 0, 0, true);
            if (!model) return;
            var animation = model.GetComponentInChildren<Animation>();
            if (animation)
                foreach (AnimationState clip in animation)
                    if (clip.enabled) clip.normalizedTime = (member * .31f) % 1f;
        }

        // ---------- Beschriftung beidseitig, nie spiegelverkehrt ----------
        private static void Label(Transform parent, string text, Vector3 pos, float height,
            Color color, float maxWidth)
        {
            float fit = Mathf.Min(height, maxWidth / Mathf.Max(1, text.Length) / .62f);
            LabelSide(parent, text, pos, fit, color, -1f);
            Vector3 back = pos;
            back.z += .14f;
            LabelSide(parent, text, back, fit, color, 1f);
        }

        private static void LabelSide(Transform parent, string text, Vector3 pos, float height,
            Color color, float facing)
        {
            var go = new GameObject("Tor Beschriftung");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, facing >= 0f ? 0f : 180f, 0);
            var mesh = go.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.fontSize = 64;
            mesh.characterSize = height * 10f / mesh.fontSize;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                        ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (!font) return;
            mesh.font = font;
            var renderer = go.GetComponent<MeshRenderer>();
            if (!renderer) return;
            renderer.sharedMaterial = font.material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
