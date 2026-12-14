using System.Collections.Generic;
using UnityEngine;

namespace AegisWorld
{
    /// <summary>Prozedurale Militärfahrzeuge, keine externen Modelle. Räder drehen bei Idle/Fahrt-Animation.</summary>
    public sealed class AegisVehicle : MonoBehaviour
    {
        public List<Transform> Wheels = new List<Transform>();
        public float IdleSpeed;
        private float phase;
        private Vector3 basePos;
        private Quaternion baseRot;
        private readonly List<Vector3> wheelBase = new List<Vector3>();
        private bool captured;

        private void Update()
        {
            if (!captured)
            {
                captured = true;
                basePos = transform.localPosition;
                baseRot = transform.localRotation;
                foreach (var w in Wheels) wheelBase.Add(w ? w.localPosition : Vector3.zero);
            }
            phase += Time.deltaTime;
            float speed = IdleSpeed;
            for (int i = 0; i < Wheels.Count; i++)
            {
                var w = Wheels[i];
                if (!w) continue;
                w.Rotate(Vector3.right, speed * Time.deltaTime * 57.3f, Space.Self);
                // Federweg pro Rad, versetzt, Staerke folgt der Geschwindigkeit.
                float travel = Mathf.Clamp01(Mathf.Abs(speed)) *
                               Mathf.Sin(phase * 7f + i * 1.7f) * 0.035f;
                if (i < wheelBase.Count)
                    w.localPosition = wheelBase[i] + Vector3.up * travel;
            }
            // Karosserie federt und rollt leicht mit, Standposition bleibt stabil.
            float body = Mathf.Clamp01(Mathf.Abs(speed));
            transform.localPosition = basePos + Vector3.up *
                (Mathf.Sin(phase * 5.2f) * 0.018f * body);
            transform.localRotation = baseRot * Quaternion.Euler(
                Mathf.Sin(phase * 4.1f) * 0.35f * body, 0f,
                Mathf.Cos(phase * 3.3f) * 0.45f * body);
        }
    }

    public static class AegisVehicles
    {
        private static readonly Color Olive = new Color(.32f, .38f, .28f);
        private static readonly Color OliveDark = new Color(.22f, .27f, .20f);
        private static readonly Color Sand = new Color(.58f, .52f, .38f);
        private static readonly Color Rubber = new Color(.07f, .08f, .09f);
        private static readonly Color Glass = new Color(.10f, .30f, .38f);
        private static readonly Color Steel = new Color(.24f, .32f, .40f);
        private static readonly Color LightWarm = new Color(1f, .82f, .52f);
        private static readonly Color Accent = new Color(.18f, .83f, .80f);

        private static Transform Root(Transform parent, string name, Vector3 pos, float yaw)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            t.gameObject.AddComponent<AegisVehicle>();
            return t;
        }

        private static Transform Wheel(Transform t, float x, float z, float radius, float width)
        {
            var hub = new GameObject("Rad").transform;
            hub.SetParent(t, false);
            hub.localPosition = new Vector3(x, radius, z);
            AegisBuildings.Part(hub, "Reifen", PrimitiveType.Cylinder, Vector3.zero,
                new Vector3(radius * 2, width, radius * 2), Rubber, .25f, 0, new Vector3(0, 0, 90));
            AegisBuildings.Part(hub, "Felge", PrimitiveType.Cylinder, new Vector3(Mathf.Sign(x) * width * .55f, 0, 0),
                new Vector3(radius * 1.05f, .08f, radius * 1.05f), OliveDark, .5f, 0, new Vector3(0, 0, 90));
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                AegisBuildings.Box(hub, "Radmutter",
                    new Vector3(Mathf.Sign(x) * width * .62f, Mathf.Sin(a) * radius * .34f, Mathf.Cos(a) * radius * .34f),
                    new Vector3(.07f, .09f, .09f), Steel, .6f);
            }
            t.GetComponent<AegisVehicle>().Wheels.Add(hub);
            return hub;
        }

        private static void Headlights(Transform t, float width, float y, float z)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                AegisBuildings.Part(t, "Scheinwerfer", PrimitiveType.Cylinder, new Vector3(s * width, y, z),
                    new Vector3(.34f, .16f, .34f), Steel, .6f, 0, new Vector3(90, 0, 0));
                AegisBuildings.Box(t, "Scheinwerferglas", new Vector3(s * width, y, z - .10f),
                    new Vector3(.27f, .27f, .05f), LightWarm, .85f, 1.7f);
                AegisBuildings.Box(t, "Rücklicht", new Vector3(s * width, y, -z + .02f),
                    new Vector3(.30f, .16f, .05f), new Color(.85f, .16f, .12f), .6f, 1.0f);
            }
        }

        public static Transform Truck(Transform parent, Vector3 pos, float yaw = 0)
        {
            var t = Root(parent, "AEGIS Militär-LKW", pos, yaw);
            AegisBuildings.Box(t, "Rahmen", new Vector3(0, .85f, 0), new Vector3(2.15f, .35f, 6.8f), OliveDark, .4f);
            AegisBuildings.Box(t, "Fahrerhaus", new Vector3(0, 1.75f, -2.35f), new Vector3(2.25f, 1.65f, 1.85f), Olive, .45f);
            AegisBuildings.Box(t, "Windschutzscheibe", new Vector3(0, 2.08f, -3.30f), new Vector3(1.95f, .78f, .08f), Glass, .9f, .3f, new Vector3(-10, 0, 0));
            for (int s = -1; s <= 1; s += 2)
            {
                AegisBuildings.Box(t, "Seitenfenster", new Vector3(s * 1.14f, 2.08f, -2.45f), new Vector3(.06f, .68f, 1.15f), Glass, .9f, .25f);
                AegisBuildings.Box(t, "Spiegel", new Vector3(s * 1.38f, 2.12f, -3.12f), new Vector3(.08f, .42f, .28f), Steel, .6f);
                AegisBuildings.Box(t, "Trittbrett", new Vector3(s * 1.28f, .72f, -2.35f), new Vector3(.34f, .10f, 1.25f), Steel, .55f);
            }
            AegisBuildings.Box(t, "Motorhaube", new Vector3(0, 1.42f, -3.55f), new Vector3(2.05f, .72f, .75f), Olive, .45f);
            AegisBuildings.Box(t, "Kühlergrill", new Vector3(0, 1.35f, -3.96f), new Vector3(1.55f, .62f, .08f), OliveDark, .5f);
            AegisBuildings.Box(t, "Stoßstange", new Vector3(0, .72f, -4.02f), new Vector3(2.35f, .34f, .22f), Steel, .55f);
            Headlights(t, .82f, 1.48f, -3.98f);
            // Ladefläche mit Plane und Spriegeln
            AegisBuildings.Box(t, "Ladefläche", new Vector3(0, 1.28f, 1.05f), new Vector3(2.3f, .22f, 4.35f), OliveDark, .4f);
            for (int s = -1; s <= 1; s += 2)
                AegisBuildings.Box(t, "Bordwand", new Vector3(s * 1.12f, 1.78f, 1.05f), new Vector3(.10f, .85f, 4.35f), Olive, .4f);
            AegisBuildings.Box(t, "Plane", new Vector3(0, 2.72f, 1.05f), new Vector3(2.34f, .95f, 4.4f), new Color(.38f, .44f, .33f), .25f);
            for (int i = 0; i < 4; i++)
                AegisBuildings.Box(t, "Spriegel", new Vector3(0, 3.22f, -.85f + i * 1.27f), new Vector3(2.42f, .10f, .16f), OliveDark, .4f);
            AegisBuildings.Box(t, "Accentstreifen", new Vector3(0, 1.02f, -3.98f), new Vector3(2.0f, .12f, .04f), Accent, .5f, .8f);
            Wheel(t, -1.08f, -2.75f, .56f, .42f); Wheel(t, 1.08f, -2.75f, .56f, .42f);
            Wheel(t, -1.08f, 1.85f, .56f, .42f); Wheel(t, 1.08f, 1.85f, .56f, .42f);
            Wheel(t, -1.08f, 3.05f, .56f, .42f); Wheel(t, 1.08f, 3.05f, .56f, .42f);
            return t;
        }

        public static Transform Humvee(Transform parent, Vector3 pos, float yaw = 0)
        {
            var t = Root(parent, "AEGIS Geländewagen", pos, yaw);
            AegisBuildings.Box(t, "Karosserie", new Vector3(0, .92f, 0), new Vector3(2.15f, .78f, 4.55f), Sand, .45f);
            AegisBuildings.Box(t, "Kabine", new Vector3(0, 1.68f, .28f), new Vector3(2.02f, .82f, 2.45f), Sand, .45f);
            AegisBuildings.Box(t, "Windschutzscheibe", new Vector3(0, 1.74f, -.98f), new Vector3(1.78f, .66f, .08f), Glass, .9f, .3f, new Vector3(-14, 0, 0));
            for (int s = -1; s <= 1; s += 2)
            {
                AegisBuildings.Box(t, "Seitenfenster", new Vector3(s * 1.03f, 1.76f, .28f), new Vector3(.06f, .58f, 2.05f), Glass, .9f, .25f);
                AegisBuildings.Box(t, "Kotflügel", new Vector3(s * 1.08f, .92f, -1.55f), new Vector3(.28f, .42f, 1.25f), OliveDark, .4f);
                AegisBuildings.Box(t, "Kotflügel", new Vector3(s * 1.08f, .92f, 1.55f), new Vector3(.28f, .42f, 1.25f), OliveDark, .4f);
            }
            AegisBuildings.Box(t, "Motorhaube", new Vector3(0, 1.28f, -1.72f), new Vector3(1.95f, .28f, 1.25f), Sand, .45f, 0, new Vector3(5, 0, 0));
            AegisBuildings.Box(t, "Grill", new Vector3(0, 1.02f, -2.31f), new Vector3(1.45f, .55f, .08f), OliveDark, .5f);
            for (int i = 0; i < 5; i++)
                AegisBuildings.Box(t, "Grillstab", new Vector3(-.56f + i * .28f, 1.02f, -2.37f), new Vector3(.09f, .5f, .04f), Steel, .6f);
            Headlights(t, .78f, 1.12f, -2.32f);
            AegisBuildings.Box(t, "Dachreling", new Vector3(0, 2.18f, .28f), new Vector3(1.7f, .10f, 2.2f), OliveDark, .45f);
            AegisBuildings.Box(t, "Antenne", new Vector3(.92f, 3.05f, 1.38f), new Vector3(.045f, 1.9f, .045f), Steel, .6f, 0, new Vector3(6, 0, -4));
            AegisBuildings.Box(t, "Ersatzrad", new Vector3(0, 1.25f, 2.42f), new Vector3(1.0f, 1.0f, .28f), Rubber, .25f);
            Wheel(t, -1.02f, -1.55f, .54f, .44f); Wheel(t, 1.02f, -1.55f, .54f, .44f);
            Wheel(t, -1.02f, 1.55f, .54f, .44f); Wheel(t, 1.02f, 1.55f, .54f, .44f);
            return t;
        }

        public static Transform Apc(Transform parent, Vector3 pos, float yaw = 0)
        {
            var t = Root(parent, "AEGIS Schützenpanzer", pos, yaw);
            AegisBuildings.Box(t, "Wanne", new Vector3(0, 1.05f, 0), new Vector3(2.65f, 1.15f, 5.9f), Olive, .4f);
            AegisBuildings.Box(t, "Bugplatte", new Vector3(0, 1.02f, -3.18f), new Vector3(2.55f, 1.25f, .28f), OliveDark, .4f, 0, new Vector3(-24, 0, 0));
            AegisBuildings.Box(t, "Oberdeck", new Vector3(0, 1.72f, .25f), new Vector3(2.35f, .28f, 4.9f), Olive, .4f);
            // Ketten
            for (int s = -1; s <= 1; s += 2)
            {
                AegisBuildings.Box(t, "Kette", new Vector3(s * 1.38f, .58f, 0), new Vector3(.62f, 1.02f, 6.15f), Rubber, .25f);
                for (int i = 0; i < 7; i++)
                {
                    float z = -2.55f + i * .85f;
                    AegisBuildings.Part(t, "Laufrolle", PrimitiveType.Cylinder, new Vector3(s * 1.72f, .55f, z),
                        new Vector3(.78f, .12f, .78f), OliveDark, .45f, 0, new Vector3(0, 0, 90));
                }
                for (int i = 0; i < 12; i++)
                    AegisBuildings.Box(t, "Kettenglied", new Vector3(s * 1.72f, .10f, -2.85f + i * .52f),
                        new Vector3(.10f, .16f, .40f), Steel, .5f);
                AegisBuildings.Box(t, "Seitenschürze", new Vector3(s * 1.52f, 1.28f, 0), new Vector3(.12f, .62f, 5.9f), OliveDark, .4f);
            }
            // Turm mit Kanone
            var turret = new GameObject("Turm").transform;
            turret.SetParent(t, false);
            turret.localPosition = new Vector3(0, 2.05f, -.55f);
            AegisBuildings.Part(turret, "Turmring", PrimitiveType.Cylinder, Vector3.zero,
                new Vector3(1.85f, .55f, 2.25f), Olive, .4f);
            AegisBuildings.Box(turret, "Turmdach", new Vector3(0, .38f, .1f), new Vector3(1.55f, .22f, 1.9f), OliveDark, .4f);
            AegisBuildings.Part(turret, "Kanone", PrimitiveType.Cylinder, new Vector3(0, .12f, -2.15f),
                new Vector3(.20f, 2.5f, .20f), Steel, .6f, 0, new Vector3(90, 0, 0));
            AegisBuildings.Part(turret, "Mündungsbremse", PrimitiveType.Cylinder, new Vector3(0, .12f, -3.55f),
                new Vector3(.34f, .42f, .34f), OliveDark, .5f, 0, new Vector3(90, 0, 0));
            AegisBuildings.Box(turret, "Optik", new Vector3(.48f, .62f, -.55f), new Vector3(.42f, .30f, .55f), Steel, .55f);
            AegisBuildings.Box(turret, "Optikglas", new Vector3(.48f, .62f, -.85f), new Vector3(.32f, .20f, .05f), Accent, .85f, 1.0f);
            AegisBuildings.Part(turret, "Luke", PrimitiveType.Cylinder, new Vector3(-.45f, .55f, .25f),
                new Vector3(.72f, .14f, .72f), OliveDark, .45f);
            Headlights(t, .95f, 1.35f, -3.28f);
            AegisBuildings.Box(t, "Heckluke", new Vector3(0, 1.15f, 2.98f), new Vector3(1.55f, 1.45f, .12f), OliveDark, .4f);
            AegisBuildings.Box(t, "Accentnummer", new Vector3(-1.36f, 1.45f, -1.2f), new Vector3(.04f, .42f, 1.15f), Accent, .5f, .7f);
            return t;
        }
    }
}
