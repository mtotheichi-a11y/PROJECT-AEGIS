using System.Collections.Generic;
using UnityEngine;

namespace AegisWorld
{
    /// <summary>
    /// Betretbare Gebaeude mit Innenraeumen fuer den Stuetzpunkt-Laufbereich.
    /// Annahme (Michael: "betreiber"): gemeint ist betretbar/begehbar.
    /// Gebaeude sind achsenparallel, Tuer zur Strasse (Ost/West), Dach wird
    /// ausgeblendet sobald der Spieler innen steht (Kamera von oben/suedlich).
    /// Kollision: einfache AABB-Wandliste, Resolve() schiebt den Spieler heraus,
    /// Tuerluecken bleiben frei -> rein/raus ohne Festhaengen.
    /// </summary>
    public static class AegisInteriors
    {
        private struct Rect2 { public float MinX, MaxX, MinZ, MaxZ; }
        private static readonly List<Rect2> Walls = new List<Rect2>();
        private static readonly List<Rect2> Rooms = new List<Rect2>();

        private static readonly Color FloorWood = new Color(.42f, .33f, .24f);
        private static readonly Color FloorTile = new Color(.62f, .68f, .70f);
        private static readonly Color FloorConcrete = new Color(.38f, .42f, .45f);
        private static readonly Color WallIn = new Color(.66f, .70f, .68f);
        private static readonly Color Wood = new Color(.45f, .34f, .22f);
        private static readonly Color Olive = new Color(.32f, .38f, .28f);
        private static readonly Color White = new Color(.88f, .90f, .90f);
        private static readonly Color Red = new Color(.78f, .16f, .14f);
        private static readonly Color Screen = new Color(.10f, .42f, .48f);
        private static readonly Color Skin = new Color(.82f, .62f, .48f);

        public static bool IsInside(Vector3 pos)
        {
            foreach (var r in Rooms)
                if (pos.x > r.MinX && pos.x < r.MaxX && pos.z > r.MinZ && pos.z < r.MaxZ) return true;
            return false;
        }

        /// <summary>Spielerposition gegen Wand-AABBs aufloesen (Radius .35).</summary>
        public static Vector3 Resolve(Vector3 pos)
        {
            const float radius = .35f;
            foreach (var r in Walls)
            {
                float minX = r.MinX - radius, maxX = r.MaxX + radius;
                float minZ = r.MinZ - radius, maxZ = r.MaxZ + radius;
                if (pos.x <= minX || pos.x >= maxX || pos.z <= minZ || pos.z >= maxZ) continue;
                float pushL = pos.x - minX, pushR = maxX - pos.x;
                float pushB = pos.z - minZ, pushF = maxZ - pos.z;
                float min = Mathf.Min(Mathf.Min(pushL, pushR), Mathf.Min(pushB, pushF));
                if (min == pushL) pos.x = minX;
                else if (min == pushR) pos.x = maxX;
                else if (min == pushB) pos.z = minZ;
                else pos.z = maxZ;
            }
            return pos;
        }

        private static void Solid(float cx, float cz, float w, float d)
        {
            Walls.Add(new Rect2 { MinX = cx - w / 2, MaxX = cx + w / 2, MinZ = cz - d / 2, MaxZ = cz + d / 2 });
        }

        private static Transform Box(Transform p, string n, Vector3 pos, Vector3 scale, Color c,
            float smoothness = .35f, float emission = 0f, Vector3 euler = default)
            => AegisBuildings.Box(p, n, pos, scale, c, smoothness, emission, euler);

        private static Transform Cyl(Transform p, string n, Vector3 pos, Vector3 scale, Color c,
            float smoothness = .4f, float emission = 0f, Vector3 euler = default)
            => AegisBuildings.Part(p, n, PrimitiveType.Cylinder, pos, scale, c, smoothness, emission, euler);

        private static Transform Sph(Transform p, string n, Vector3 pos, Vector3 scale, Color c,
            float smoothness = .25f, float emission = 0f)
            => AegisBuildings.Part(p, n, PrimitiveType.Sphere, pos, scale, c, smoothness, emission);

        // ---------- Moebel-Bausteine (lokale Koordinaten, Gebaeude-Mitte = 0) ----------
        private static void Table(Transform t, float x, float z, float yaw, Color top)
        {
            var g = new GameObject("Tisch").transform;
            g.SetParent(t, false); g.localPosition = new Vector3(x, 0, z);
            g.localRotation = Quaternion.Euler(0, yaw, 0);
            Box(g, "Platte", new Vector3(0, .74f, 0), new Vector3(1.7f, .09f, .95f), top, .4f);
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Box(g, "Bein", new Vector3(sx * .76f, .36f, sz * .4f), new Vector3(.08f, .72f, .08f),
                    AegisBuildings.Steel, .55f);
        }

        private static void Chair(Transform t, float x, float z, float yaw)
        {
            var g = new GameObject("Stuhl").transform;
            g.SetParent(t, false); g.localPosition = new Vector3(x, 0, z);
            g.localRotation = Quaternion.Euler(0, yaw, 0);
            Box(g, "Sitz", new Vector3(0, .47f, 0), new Vector3(.48f, .07f, .46f), Olive, .35f);
            Box(g, "Lehne", new Vector3(0, .82f, .22f), new Vector3(.48f, .62f, .06f), Olive, .35f);
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Box(g, "Bein", new Vector3(sx * .2f, .23f, sz * .19f), new Vector3(.05f, .46f, .05f),
                    AegisBuildings.Steel, .55f);
        }

        private static void ScreenWall(Transform t, float x, float z, float yaw, float w = 2.4f)
        {
            var g = new GameObject("Lagebild-Wand").transform;
            g.SetParent(t, false); g.localPosition = new Vector3(x, 0, z);
            g.localRotation = Quaternion.Euler(0, yaw, 0);
            Box(g, "Rahmen", new Vector3(0, 1.75f, 0), new Vector3(w, 1.35f, .09f), AegisBuildings.Steel, .55f);
            Box(g, "Bildschirm", new Vector3(0, 1.75f, -.06f), new Vector3(w - .18f, 1.18f, .04f), Screen, .85f, .95f);
            // APP-6 Lagepunkte: Freund blau, Feind rot, Neutral gruen
            Box(g, "Freund", new Vector3(-w * .28f, 1.55f, -.09f), new Vector3(.22f, .16f, .03f),
                new Color(.25f, .45f, 1f), .6f, 1.3f);
            Box(g, "Feind", new Vector3(w * .3f, 1.95f, -.09f), new Vector3(.22f, .16f, .03f), Red, .6f, 1.3f);
            Box(g, "Neutral", new Vector3(w * .05f, 1.45f, -.09f), new Vector3(.2f, .15f, .03f),
                new Color(.3f, .75f, .35f), .6f, 1.2f);
            Box(g, "Linie", new Vector3(0, 1.78f, -.09f), new Vector3(w - .5f, .05f, .03f),
                AegisBuildings.Accent, .6f, 1.1f);
        }

        private static void Shelf(Transform t, float x, float z, float yaw, Color fill)
        {
            var g = new GameObject("Regal").transform;
            g.SetParent(t, false); g.localPosition = new Vector3(x, 0, z);
            g.localRotation = Quaternion.Euler(0, yaw, 0);
            for (int sx = -1; sx <= 1; sx += 2)
                Box(g, "Seite", new Vector3(sx * .85f, 1.0f, 0), new Vector3(.07f, 2.0f, .5f),
                    AegisBuildings.Steel, .55f);
            for (int i = 0; i < 4; i++)
            {
                float y = .18f + i * .52f;
                Box(g, "Boden", new Vector3(0, y, 0), new Vector3(1.75f, .06f, .5f), Wood, .35f);
                for (int j = 0; j < 3; j++)
                    Box(g, "Kiste/Akte", new Vector3(-.55f + j * .55f, y + .19f, 0),
                        new Vector3(.42f, .34f, .4f), j % 2 == 0 ? fill : Olive, .35f);
            }
        }

        private static void Bed(Transform t, float x, float z, float yaw, Color blanket)
        {
            var g = new GameObject("Bett/Liege").transform;
            g.SetParent(t, false); g.localPosition = new Vector3(x, 0, z);
            g.localRotation = Quaternion.Euler(0, yaw, 0);
            Box(g, "Gestell", new Vector3(0, .28f, 0), new Vector3(.95f, .3f, 2.1f), AegisBuildings.Steel, .5f);
            Box(g, "Matratze", new Vector3(0, .5f, 0), new Vector3(.9f, .18f, 2.0f), White, .3f);
            Box(g, "Decke", new Vector3(0, .58f, .32f), new Vector3(.92f, .1f, 1.3f), blanket, .25f);
            Box(g, "Kissen", new Vector3(0, .62f, -.78f), new Vector3(.6f, .14f, .42f), White, .3f);
            Box(g, "Kopfteil", new Vector3(0, .75f, -1.06f), new Vector3(.95f, .9f, .08f), Wood, .35f);
        }

        private static void Cabinet(Transform t, float x, float z, float yaw, Color c, bool cross = false)
        {
            var g = new GameObject("Schrank").transform;
            g.SetParent(t, false); g.localPosition = new Vector3(x, 0, z);
            g.localRotation = Quaternion.Euler(0, yaw, 0);
            Box(g, "Korpus", new Vector3(0, 1.0f, 0), new Vector3(1.1f, 2.0f, .55f), c, .4f);
            Box(g, "Tuerfuge", new Vector3(0, 1.0f, -.29f), new Vector3(.05f, 1.85f, .03f),
                AegisBuildings.WallDark, .5f);
            for (int s = -1; s <= 1; s += 2)
                Box(g, "Griff", new Vector3(s * .12f, 1.05f, -.31f), new Vector3(.05f, .3f, .04f),
                    AegisBuildings.Steel, .6f);
            if (cross)
            {
                Box(g, "Kreuz", new Vector3(0, 1.55f, -.31f), new Vector3(.13f, .44f, .03f), Red, .4f, .5f);
                Box(g, "Kreuz", new Vector3(0, 1.55f, -.31f), new Vector3(.44f, .13f, .03f), Red, .4f, .5f);
            }
        }

        private static void DeskWithMonitor(Transform t, float x, float z, float yaw)
        {
            Table(t, x, z, yaw, Wood);
            var g = new GameObject("Arbeitsplatz").transform;
            g.SetParent(t, false); g.localPosition = new Vector3(x, 0, z);
            g.localRotation = Quaternion.Euler(0, yaw, 0);
            Box(g, "Monitor", new Vector3(-.35f, 1.12f, -.28f), new Vector3(.72f, .46f, .05f),
                AegisBuildings.Steel, .55f);
            Box(g, "Monitorbild", new Vector3(-.35f, 1.12f, -.32f), new Vector3(.64f, .39f, .03f), Screen, .85f, .9f);
            Box(g, "Tastatur", new Vector3(-.35f, .8f, .08f), new Vector3(.55f, .04f, .2f),
                AegisBuildings.WallDark, .5f);
            Box(g, "Funkgeraet", new Vector3(.5f, .95f, -.2f), new Vector3(.5f, .34f, .38f), Olive, .5f);
            Box(g, "Funklicht", new Vector3(.38f, 1.05f, -.4f), new Vector3(.1f, .1f, .03f),
                AegisBuildings.Accent, .5f, 1.6f);
            Cyl(g, "Antenne", new Vector3(.68f, 1.5f, -.2f), new Vector3(.035f, .8f, .035f),
                AegisBuildings.Steel, .6f);
        }

        private static void NpcFigure(Transform t, float x, float z, float yaw, Color uniform, Color accent)
        {
            var g = new GameObject("NPC-Standplatz").transform;
            g.SetParent(t, false); g.localPosition = new Vector3(x, 0, z);
            g.localRotation = Quaternion.Euler(0, yaw, 0);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(g, "Bein", new Vector3(s * .13f, .42f, 0), new Vector3(.19f, .84f, .22f), uniform, .35f);
                Box(g, "Stiefel", new Vector3(s * .13f, .06f, -.05f), new Vector3(.2f, .12f, .34f),
                    AegisBuildings.WallDark, .4f);
                Box(g, "Arm", new Vector3(s * .36f, 1.12f, 0), new Vector3(.15f, .66f, .18f), uniform, .35f,
                    0, new Vector3(0, 0, s * 7));
            }
            Box(g, "Torso", new Vector3(0, 1.18f, 0), new Vector3(.52f, .72f, .3f), uniform, .35f);
            Box(g, "Weste", new Vector3(0, 1.2f, -.17f), new Vector3(.44f, .52f, .07f), Olive, .4f);
            Box(g, "Accent", new Vector3(0, 1.42f, -.22f), new Vector3(.3f, .07f, .03f), accent, .5f, .8f);
            Sph(g, "Kopf", new Vector3(0, 1.74f, 0), new Vector3(.34f, .4f, .34f), Skin, .35f);
            Cyl(g, "Kappe", new Vector3(0, 1.92f, 0), new Vector3(.38f, .14f, .38f), uniform, .4f);
            Box(g, "Kappenschirm", new Vector3(0, 1.88f, -.24f), new Vector3(.3f, .04f, .2f), uniform, .4f);
        }

        private static void CeilingLamp(Transform t, float x, float z, float y)
        {
            Box(t, "Deckenlampe", new Vector3(x, y, z), new Vector3(1.1f, .09f, .32f), White, .6f, 1.7f);
        }

        // ---------- Gebaeude-Huelle ----------
        // doorSide: +1 Tuer in Ostwand (x+), -1 Tuer in Westwand (x-)
        private static Transform Shell(Transform parent, string name, Vector3 center, float w, float d,
            float h, int doorSide, Color wall, Color floor, Color accent, string sign, out Transform roof)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = center;
            const float th = .26f; // Wandstaerke
            // Boden + Fundament + Weg zur Tuer
            Box(t, "Boden", new Vector3(0, .09f, 0), new Vector3(w, .18f, d), floor, .3f);
            Box(t, "Fundament", new Vector3(0, .03f, 0), new Vector3(w + .7f, .1f, d + .7f),
                AegisBuildings.Concrete, .2f);
            Box(t, "Tuerweg", new Vector3(doorSide * (w / 2 + 1.1f), .035f, 0),
                new Vector3(2.2f, .05f, 1.9f), AegisBuildings.Concrete, .25f);
            Box(t, "Tuerstufe", new Vector3(doorSide * (w / 2 + .18f), .1f, 0),
                new Vector3(.4f, .2f, 1.8f), AegisBuildings.Concrete, .25f);
            // Nord-/Suedwand (voll)
            for (int s = -1; s <= 1; s += 2)
            {
                Box(t, "Wand", new Vector3(0, h / 2 + .15f, s * (d / 2 - th / 2)),
                    new Vector3(w, h, th), wall, .3f);
                Solid(center.x, center.z + s * (d / 2 - th / 2), w, th);
                // Fensterband aussen + innen sichtbar (Emissive)
                for (int i = -1; i <= 1; i++)
                {
                    Box(t, "Fenster", new Vector3(i * w * .3f, h * .62f, s * (d / 2 + .02f)),
                        new Vector3(1.05f, .95f, .06f), AegisBuildings.WindowWarm, .85f, .75f);
                    Box(t, "Fensterrahmen", new Vector3(i * w * .3f, h * .62f, s * (d / 2 - th - .02f)),
                        new Vector3(1.15f, 1.05f, .05f), AegisBuildings.Steel, .5f);
                }
            }
            // Ost-/Westwand, Tuerseite mit Luecke (1,7 m breit, 2,25 m hoch)
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * (w / 2 - th / 2);
                if (s == doorSide)
                {
                    float seg = (d - 1.7f) / 2f;
                    for (int q = -1; q <= 1; q += 2)
                    {
                        float cz = q * (1.7f / 2 + seg / 2);
                        Box(t, "Wand Tuer", new Vector3(x, h / 2 + .15f, cz),
                            new Vector3(th, h, seg), wall, .3f);
                        Solid(center.x + x, center.z + cz, th, seg);
                    }
                    Box(t, "Sturz", new Vector3(x, 2.25f + (h - 2.25f) / 2 + .15f, 0),
                        new Vector3(th, h - 2.25f, 1.7f), wall, .3f);
                    // Offene Tuerblaetter an den Seiten (eingeklappt, Weg frei)
                    for (int q = -1; q <= 1; q += 2)
                        Box(t, "Tuerblatt offen", new Vector3(x - doorSide * .42f, 1.25f, q * 1.22f),
                            new Vector3(.07f, 2.2f, .82f), AegisBuildings.Steel, .55f);
                    Box(t, "Tuerlicht", new Vector3(x + doorSide * .2f, 2.5f, 0),
                        new Vector3(.1f, .12f, 1.5f), accent, .5f, 1.6f);
                }
                else
                {
                    Box(t, "Wand", new Vector3(x, h / 2 + .15f, 0), new Vector3(th, h, d), wall, .3f);
                    Solid(center.x + x, center.z, th, d);
                    Box(t, "Fenster", new Vector3(s * (w / 2 + .02f), h * .62f, 0),
                        new Vector3(.06f, .95f, 1.4f), AegisBuildings.Glass, .85f, .4f);
                }
            }
            // Accentband + Schild an der Tuerseite
            Box(t, "Accentband", new Vector3(doorSide * (w / 2 + .03f), h - .25f, 0),
                new Vector3(.07f, .2f, d * .8f), accent, .5f, .8f);
            AegisProps.Sign(parent, center + new Vector3(doorSide * (w / 2 + 1.5f), 0, 1.9f),
                doorSide > 0 ? 90 : -90, sign, accent);
            // Dach als eigene Gruppe (wird innen ausgeblendet)
            roof = new GameObject("Dach (innen ausgeblendet)").transform;
            roof.SetParent(t, false);
            Box(roof, "Dachplatte", new Vector3(0, h + .32f, 0), new Vector3(w + .6f, .24f, d + .6f),
                AegisBuildings.Roof, .25f);
            Box(roof, "Dachrand", new Vector3(0, h + .55f, 0), new Vector3(w * .55f, .3f, d * .5f),
                AegisBuildings.WallDark, .3f);
            Box(roof, "Klimaanlage", new Vector3(-w * .3f, h + .75f, d * .22f),
                new Vector3(1.2f, .6f, .9f), AegisBuildings.Steel, .55f);
            Cyl(roof, "Antenne", new Vector3(w * .38f, h + 1.6f, -d * .3f),
                new Vector3(.07f, 2.6f, .07f), AegisBuildings.Steel, .6f);
            Box(roof, "Antennenlicht", new Vector3(w * .38f, h + 2.95f, -d * .3f),
                new Vector3(.17f, .17f, .17f), Red, .4f, 1.7f);
            // Innenlicht (ein Punktlicht pro Gebaeude, ohne Schatten)
            var lightGo = new GameObject("Innenlicht");
            lightGo.transform.SetParent(t, false);
            lightGo.transform.localPosition = new Vector3(0, h - .35f, 0);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, .88f, .72f);
            light.intensity = 14f;
            light.range = Mathf.Max(w, d) * 1.15f;
            light.shadows = LightShadows.None;
            CeilingLamp(t, -w * .25f, 0, h - .12f);
            CeilingLamp(t, w * .25f, 0, h - .12f);
            Rooms.Add(new Rect2
            {
                MinX = center.x - w / 2, MaxX = center.x + w / 2,
                MinZ = center.z - d / 2, MaxZ = center.z + d / 2
            });
            var fade = t.gameObject.AddComponent<AegisInteriorRoofFade>();
            fade.Setup(roof, new Rect(center.x - w / 2, center.z - d / 2, w, d));
            return t;
        }

        // ---------- Die fuenf betretbaren Gebaeude ----------
        public static void BuildAll(Transform parent)
        {
            Walls.Clear();
            Rooms.Clear();
            var root = new GameObject("AEGIS Betretbare Gebaeude").transform;
            root.SetParent(parent, false);

            // Stationsbloecke der Laufansicht als Hindernisse (Interaktion bleibt erreichbar)
            foreach (var p in new[] { new Vector3(-5, 0, -5), new Vector3(-3, 0, -5), new Vector3(3, 0, -5),
                                      new Vector3(0, 0, -4), new Vector3(5, 0, -5), new Vector3(7, 0, -5) })
                Solid(p.x, p.z, 1.25f, .95f);
            // Fahrzeuge an der Strasse (ungefaehre Huelle)
            Solid(4.6f, 1.5f, 2.2f, 4.6f); Solid(-4.6f, 7f, 2.5f, 6.4f);
            Solid(4.5f, 12f, 2.7f, 6.2f); Solid(-4.6f, -1f, 2.2f, 4.6f);
            Solid(-11.5f, 16f, 4.8f, 8.6f); // solide Baracken-Kulisse Nordwest

            HeadquartersInterior(root);
            MedicalInterior(root);
            WorkshopInterior(root);
            QuartersInterior(root);
            HangarInterior(root);
            FillGrounds(root);
            Debug.Log("[AEGIS] Betretbare Gebaeude gebaut: Gefechtsstand, Sanitaet, Werkstatt, Quartier, Hangar.");
        }

        private static void HeadquartersInterior(Transform parent)
        {
            var c = new Vector3(-10.6f, 0, -0.5f);
            var t = Shell(parent, "Gefechtsstand (betretbar)", c, 6.4f, 7.6f, 3.3f, +1,
                AegisBuildings.Wall, FloorConcrete, AegisBuildings.Accent, "GEFECHTSSTAND · CP", out _);
            // Lagebild an der Rueckwand (West), Besprechungstisch Mitte, Arbeitsplaetze
            ScreenWall(t, -2.95f, 0, 90, 3.4f);
            Table(t, -.4f, 0, 90, Wood);
            for (int i = -1; i <= 1; i++)
            {
                Chair(t, -1.25f, i * 1.15f, -90);
                Chair(t, .45f, i * 1.15f, 90);
            }
            Solid(c.x - .4f, c.z, 1.1f, 2.0f);
            DeskWithMonitor(t, 1.9f, -2.7f, 180);
            DeskWithMonitor(t, 1.9f, 2.7f, 180);
            Chair(t, 1.9f, -1.85f, 180);
            Chair(t, 1.9f, 3.45f, 0);
            Shelf(t, -2.2f, -3.25f, 0, AegisBuildings.Accent);
            Shelf(t, -2.2f, 3.25f, 180, Wood);
            Cabinet(t, 2.55f, -3.3f, 0, Olive);
            // Kartenwand Nord, Funkecke Sued
            Box(t, "Karte", new Vector3(.6f, 1.8f, -3.58f), new Vector3(2.6f, 1.5f, .06f),
                new Color(.55f, .62f, .48f), .4f, .25f);
            Box(t, "Kartenlinie", new Vector3(.6f, 1.8f, -3.53f), new Vector3(2.2f, .07f, .03f), Red, .5f, .8f);
            NpcFigure(t, -1.9f, 1.9f, 90, Olive, AegisBuildings.Accent);
            NpcFigure(t, 2.2f, -.9f, -90, new Color(.30f, .36f, .42f), AegisBuildings.Accent);
            AegisProps.CrateStack(t, new Vector3(2.5f, .18f, 3.2f), 12, 2);
        }

        private static void MedicalInterior(Transform parent)
        {
            var c = new Vector3(10.6f, 0, -0.5f);
            var t = Shell(parent, "Sanitaet (betretbar)", c, 6.4f, 7.6f, 3.3f, -1,
                White, FloorTile, Red, "SANITÄT · MEDEVAC", out _);
            // Rotes Kreuz an der Rueckwand (Ost)
            Box(t, "Kreuz", new Vector3(3.02f, 2.15f, 0), new Vector3(.07f, 1.15f, .36f), Red, .4f, .55f);
            Box(t, "Kreuz", new Vector3(3.02f, 2.15f, 0), new Vector3(.07f, .36f, 1.15f), Red, .4f, .55f);
            Bed(t, 2.2f, -2.3f, 0, White);
            Bed(t, 2.2f, .1f, 0, new Color(.55f, .72f, .85f));
            Bed(t, 2.2f, 2.5f, 0, White);
            Solid(c.x + 2.2f, c.z - 2.3f, 1.05f, 2.2f);
            Solid(c.x + 2.2f, c.z + .1f, 1.05f, 2.2f);
            Solid(c.x + 2.2f, c.z + 2.5f, 1.05f, 2.2f);
            Cabinet(t, -2.55f, -3.25f, 0, White, true);
            Cabinet(t, -1.25f, -3.25f, 0, White, true);
            Shelf(t, -.2f, 3.3f, 180, White);
            DeskWithMonitor(t, -2.1f, 2.6f, 90);
            Chair(t, -1.25f, 2.6f, -90);
            // OP-Lampe + Geraetewagen + Trennvorhang
            Cyl(t, "OP-Lampe Arm", new Vector3(.9f, 2.9f, .1f), new Vector3(.07f, .7f, .07f),
                AegisBuildings.Steel, .6f);
            Cyl(t, "OP-Lampe", new Vector3(.9f, 2.5f, .1f), new Vector3(.85f, .22f, .85f), White, .5f, 1.5f);
            Box(t, "Geraetewagen", new Vector3(1.15f, .55f, -1.2f), new Vector3(.8f, .95f, .55f),
                AegisBuildings.Steel, .55f);
            Box(t, "Monitor Vital", new Vector3(1.15f, 1.35f, -1.2f), new Vector3(.62f, .44f, .06f), Screen, .85f, 1f);
            Box(t, "EKG-Linie", new Vector3(1.15f, 1.35f, -1.25f), new Vector3(.5f, .06f, .03f),
                new Color(.3f, .95f, .45f), .6f, 1.5f);
            Box(t, "Trennvorhang", new Vector3(.95f, 1.45f, 1.35f), new Vector3(.06f, 2.2f, 2.0f),
                new Color(.62f, .78f, .80f), .2f);
            NpcFigure(t, -.6f, -1.6f, -90, White, Red);
            AegisProps.CrateStack(t, new Vector3(-2.6f, .18f, .9f), -10, 2);
        }

        private static void WorkshopInterior(Transform parent)
        {
            var c = new Vector3(-10.6f, 0, 7.5f);
            var t = Shell(parent, "Werkstatt (betretbar)", c, 6.4f, 7.6f, 3.3f, +1,
                new Color(.45f, .50f, .42f), FloorConcrete, AegisBuildings.Warning, "WERKSTATT", out _);
            // Werkbaenke an Rueckwand, Hebebuehne Mitte, Regale, Reifen, Fässer
            for (int i = -1; i <= 1; i++)
            {
                Table(t, -2.55f, i * 2.3f, 90, Wood);
                Box(t, "Werkzeugwand", new Vector3(-3.05f, 1.7f, i * 2.3f), new Vector3(.07f, 1.15f, 1.7f),
                    AegisBuildings.Steel, .55f);
                for (int j = 0; j < 3; j++)
                    Box(t, "Werkzeug", new Vector3(-2.99f, 1.7f, i * 2.3f - .5f + j * .5f),
                        new Vector3(.05f, .55f, .1f), j == 1 ? Red : AegisBuildings.Warning, .5f);
            }
            Solid(c.x - 2.55f, c.z, 1.05f, 6.4f);
            Box(t, "Hebebuehne", new Vector3(.3f, .32f, 0), new Vector3(2.4f, .28f, 4.4f),
                AegisBuildings.Steel, .55f);
            Box(t, "Fahrzeug auf Buehne", new Vector3(.3f, 1.05f, 0), new Vector3(1.85f, .85f, 3.9f), Olive, .45f);
            Box(t, "Kabine", new Vector3(.3f, 1.72f, -.6f), new Vector3(1.7f, .6f, 1.6f),
                AegisBuildings.Glass, .85f, .35f);
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Cyl(t, "Rad", new Vector3(.3f + sx * .95f, .62f, sz * 1.45f), new Vector3(.62f, .3f, .62f),
                    new Color(.07f, .08f, .09f), .3f, 0, new Vector3(0, 0, 90));
            Solid(c.x + .3f, c.z, 2.5f, 4.5f);
            Shelf(t, 2.45f, -3.25f, 0, AegisBuildings.Warning);
            AegisProps.TireStack(t, new Vector3(2.45f, .18f, 2.9f), 15);
            AegisProps.Barrels(t, new Vector3(2.3f, .18f, -1.4f), 0);
            AegisProps.Generator(t, new Vector3(2.35f, .18f, 1.1f), 90);
            NpcFigure(t, -1.35f, 1.8f, -90, new Color(.36f, .34f, .30f), AegisBuildings.Warning);
        }

        private static void QuartersInterior(Transform parent)
        {
            var c = new Vector3(10.6f, 0, 7.5f);
            var t = Shell(parent, "Quartier (betretbar)", c, 6.4f, 7.6f, 3.3f, -1,
                new Color(.55f, .58f, .52f), FloorWood, new Color(.85f, .45f, .62f), "QUARTIER", out _);
            Bed(t, 2.35f, -2.5f, 0, new Color(.45f, .55f, .75f));
            Bed(t, 2.35f, -.1f, 0, Olive);
            Bed(t, 2.35f, 2.3f, 0, new Color(.75f, .5f, .55f));
            Solid(c.x + 2.35f, c.z - 2.5f, 1.05f, 2.2f);
            Solid(c.x + 2.35f, c.z - .1f, 1.05f, 2.2f);
            Solid(c.x + 2.35f, c.z + 2.3f, 1.05f, 2.2f);
            Cabinet(t, -2.55f, -3.25f, 0, Olive);
            Cabinet(t, -1.25f, -3.25f, 0, Olive);
            Cabinet(t, .05f, -3.25f, 0, Olive);
            Table(t, -1.5f, 1.3f, 0, Wood);
            Chair(t, -2.15f, 1.3f, 90);
            Chair(t, -.85f, 1.3f, -90);
            Chair(t, -1.5f, 2.15f, 180);
            Solid(c.x - 1.5f, c.z + 1.3f, 1.8f, 1.05f);
            // Sofaecke + Teppich + Poster + Pflanze
            Box(t, "Teppich", new Vector3(-1.2f, .21f, -1.2f), new Vector3(2.6f, .04f, 2.0f),
                new Color(.5f, .28f, .32f), .2f);
            Box(t, "Sofa", new Vector3(-2.45f, .55f, -1.2f), new Vector3(.85f, .75f, 2.1f),
                new Color(.32f, .42f, .52f), .25f);
            Box(t, "Sofalehne", new Vector3(-2.82f, .95f, -1.2f), new Vector3(.22f, .95f, 2.1f),
                new Color(.28f, .38f, .48f), .25f);
            Box(t, "Poster", new Vector3(-.8f, 1.85f, 3.58f), new Vector3(1.15f, 1.5f, .05f),
                new Color(.75f, .45f, .65f), .4f, .3f);
            Box(t, "Poster 2", new Vector3(.75f, 1.85f, 3.58f), new Vector3(1.15f, 1.5f, .05f),
                Screen, .5f, .45f);
            AegisProps.Bush(t, new Vector3(-2.6f, .18f, 3.15f), .75f);
            DeskWithMonitor(t, 1.2f, 3.15f, 180);
            NpcFigure(t, -.2f, -.4f, 160, new Color(.42f, .46f, .40f), new Color(.85f, .45f, .62f));
        }

        private static void HangarInterior(Transform parent)
        {
            var c = new Vector3(10.9f, 0, 15.5f);
            var t = Shell(parent, "Hangar (betretbar)", c, 7.2f, 8.6f, 4.6f, -1,
                AegisBuildings.WallDark, FloorConcrete, AegisBuildings.Accent, "HANGAR", out _);
            // Fahrzeug Mitte (Humvee-Art), Kisten/Regale an Waenden, Werkbank, Reifen
            var veh = new GameObject("Fahrzeug im Hangar").transform;
            veh.SetParent(t, false); veh.localPosition = new Vector3(.9f, .18f, 0);
            Box(veh, "Karosserie", new Vector3(0, .85f, 0), new Vector3(2.1f, .95f, 4.6f), Olive, .45f);
            Box(veh, "Kabine", new Vector3(0, 1.68f, -.5f), new Vector3(1.95f, .8f, 2.1f),
                AegisBuildings.Glass, .85f, .35f);
            Box(veh, "Ladeflaeche", new Vector3(0, 1.35f, 1.65f), new Vector3(2.0f, .35f, 1.4f), Olive, .45f);
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Cyl(veh, "Rad", new Vector3(sx * 1.02f, .48f, sz * 1.6f), new Vector3(.92f, .36f, .92f),
                    new Color(.07f, .08f, .09f), .3f, 0, new Vector3(0, 0, 90));
            Box(veh, "Scheinwerfer", new Vector3(-.7f, .95f, -2.32f), new Vector3(.42f, .3f, .06f),
                AegisBuildings.WindowWarm, .8f, 1.4f);
            Box(veh, "Scheinwerfer", new Vector3(.7f, .95f, -2.32f), new Vector3(.42f, .3f, .06f),
                AegisBuildings.WindowWarm, .8f, 1.4f);
            Solid(c.x + .9f, c.z, 2.5f, 4.9f);
            Shelf(t, 2.9f, -3.7f, 0, Olive);
            Shelf(t, 2.9f, 3.7f, 180, Olive);
            AegisProps.CrateStack(t, new Vector3(-2.7f, .18f, -3.4f), 10, 3);
            AegisProps.CrateStack(t, new Vector3(-2.7f, .18f, 3.4f), -14, 2);
            AegisProps.TireStack(t, new Vector3(3.0f, .18f, 1.6f), 0);
            AegisProps.Barrels(t, new Vector3(3.0f, .18f, -1.6f), 20);
            Table(t, -2.6f, 0, 90, Wood);
            Solid(c.x - 2.6f, c.z, 1.05f, 1.9f);
            // Warnstreifen am Boden + Kranbalken
            for (int i = 0; i < 6; i++)
                AegisProps.GroundMarking(t, new Vector3(-2.4f + i * .95f, .2f, -2.85f),
                    new Vector3(.55f, 0, .4f), i % 2 == 0 ? AegisBuildings.Warning : AegisBuildings.WallDark, 35);
            Box(t, "Kranbalken", new Vector3(0, 4.25f, 0), new Vector3(6.6f, .3f, .4f),
                AegisBuildings.Warning, .5f);
            Box(t, "Kranhaken", new Vector3(.9f, 3.55f, 0), new Vector3(.16f, 1.15f, .16f),
                AegisBuildings.Steel, .6f);
            NpcFigure(t, -1.7f, 1.9f, 120, Olive, AegisBuildings.Accent);
        }

        // ---------- Leere Flaechen fuellen ----------
        private static void FillGrounds(Transform parent)
        {
            var t = new GameObject("AEGIS Wege und Plaetze").transform;
            t.SetParent(parent, false);
            // Querwege Strasse <-> Gebaeudetueren
            foreach (float z in new[] { -.5f, 7.5f, 15.5f })
            {
                Box(t, "Querweg", new Vector3(0, .03f, z), new Vector3(15.5f, .05f, 2.0f),
                    AegisBuildings.Concrete, .25f);
                for (int i = 0; i < 9; i++)
                    AegisProps.GroundMarking(t, new Vector3(-6.4f + i * 1.6f, .06f, z),
                        new Vector3(.8f, 0, .14f), AegisBuildings.Accent);
            }
            // Platz vor den Stationen + Fahnenmasten
            Box(t, "Stationsplatz", new Vector3(0, .025f, -6.9f), new Vector3(15f, .05f, 1.7f),
                AegisBuildings.Concrete, .25f);
            for (int s = -1; s <= 1; s += 2)
            {
                Cyl(t, "Fahnenmast", new Vector3(s * 2.2f, 3.1f, -7.6f), new Vector3(.09f, 6.2f, .09f),
                    AegisBuildings.Steel, .6f);
                Box(t, "Flagge", new Vector3(s * 2.2f + .62f, 5.75f, -7.6f), new Vector3(1.25f, .72f, .05f),
                    s < 0 ? AegisBuildings.Accent : new Color(.2f, .35f, .75f), .35f, .35f);
                Solid(s * 2.2f, -7.6f, .35f, .35f);
            }
            // Baenke + Pflanzkuebel entlang der Strasse (Rand, Weg frei)
            for (int i = 0; i < 4; i++)
            {
                float z = 2.5f + i * 4.6f;
                for (int s = -1; s <= 1; s += 2)
                {
                    Box(t, "Bank", new Vector3(s * 6.55f, .48f, z), new Vector3(.55f, .1f, 1.9f), Wood, .35f);
                    Box(t, "Banklehne", new Vector3(s * 6.82f, .85f, z), new Vector3(.09f, .65f, 1.9f), Wood, .35f);
                    Box(t, "Pflanzkuebel", new Vector3(s * 6.55f, .3f, z + 1.7f),
                        new Vector3(.85f, .6f, .85f), AegisBuildings.Concrete, .3f);
                    AegisProps.Bush(t, new Vector3(s * 6.55f, .55f, z + 1.7f), .8f);
                }
            }
            // Anschlagtafel + Fahrradstaender + zusaetzliche Vegetation hinten
            AegisProps.Sign(t, new Vector3(-6.6f, 0, -6.9f), 180, "LAGEBILD · COP", AegisBuildings.Accent);
            AegisProps.Sign(t, new Vector3(6.6f, 0, -6.9f), 180, "EINSATZ · OPORD", AegisBuildings.Warning);
            for (int i = 0; i < 4; i++)
                Box(t, "Fahrradstaender", new Vector3(-6.7f, .45f, 11.2f + i * .8f),
                    new Vector3(.07f, .9f, .55f), AegisBuildings.Steel, .6f);
            AegisProps.Tree(t, new Vector3(-14.6f, 0, 3.5f), 1.2f);
            AegisProps.Tree(t, new Vector3(14.8f, 0, 3.8f), 1.1f);
            AegisProps.Tree(t, new Vector3(-14.8f, 0, 11.5f), 1.15f);
            AegisProps.Tree(t, new Vector3(-14.5f, 0, -4.5f), 1.05f);
            AegisProps.Bush(t, new Vector3(-7.6f, 0, 18.6f), 1.1f);
            AegisProps.Bush(t, new Vector3(7.6f, 0, 18.6f), 1.1f);
            AegisProps.CrateStack(t, new Vector3(-7.4f, 0, 17.8f), 18, 2);
            AegisProps.Barrels(t, new Vector3(7.4f, 0, 17.6f), 0);
            AegisProps.Sandbags(t, new Vector3(0, 0, 19.2f), 0, 4.2f);
        }
    }

    /// <summary>Blendet das Dach aus, sobald der Spieler im Gebaeude steht.</summary>
    public sealed class AegisInteriorRoofFade : MonoBehaviour
    {
        private Transform roof;
        private Rect room;
        private float timer;

        public void Setup(Transform roofGroup, Rect roomRect)
        {
            roof = roofGroup;
            room = roomRect;
        }

        private void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0 || !roof) return;
            timer = .15f;
            var player = GameObject.Find("Einsatzfigur");
            bool inside = player && room.Contains(new Vector2(player.transform.position.x,
                player.transform.position.z));
            if (roof.gameObject.activeSelf == inside) roof.gameObject.SetActive(!inside);
        }
    }
}
