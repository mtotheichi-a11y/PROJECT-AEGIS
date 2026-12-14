using UnityEngine;

namespace AegisWorld
{
    /// <summary>
    /// Hängt Gebäude/Fahrzeuge in bestehende Code-Welten ein, ohne Gameplay zu ändern:
    /// sucht die Wurzeln „Stützpunkt Nord“ (Welt/Arena) und „Gefechtsstand Nord“ (HQ-Bauansicht)
    /// und dekoriert jede genau einmal. Kollisionsfrei (Collider aus), Park-/Randpositionen.
    /// </summary>
    public sealed class AegisWorldSpawner : MonoBehaviour
    {
        private bool worldDone, hqDone;
        private float timer;

        private void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0) return;
            timer = .5f;
            if (!worldDone)
            {
                var root = GameObject.Find("Stützpunkt Nord");
                if (root) { DecorateWorld(root.transform); worldDone = true; }
            }
            if (!hqDone)
            {
                var root = GameObject.Find("Gefechtsstand Nord");
                if (root) { DecorateHeadquarters(root.transform); hqDone = true; }
            }
            if (worldDone && hqDone) enabled = false;
        }

        public static void DecorateWorld(Transform root)
        {
            if (root.Find("AEGIS Gebäude und Fahrzeuge")) return;
            var t = new GameObject("AEGIS Gebäude und Fahrzeuge").transform;
            t.SetParent(root, false);

            // Gebäude beidseitig der Straße, hinter den bestehenden Blöcken gestaffelt
            AegisBuildings.Headquarters(t, new Vector3(-13.5f, 0, 16f), 90);
            AegisBuildings.Barracks(t, new Vector3(13.5f, 0, 10f), -90);
            AegisBuildings.Hangar(t, new Vector3(14.5f, 0, 24f), -90);
            AegisBuildings.Barracks(t, new Vector3(-13.5f, 0, 30f), 90);
            AegisBuildings.WatchTower(t, new Vector3(-8.6f, 0, 2.5f), 25);
            AegisBuildings.WatchTower(t, new Vector3(8.6f, 0, 38f), -155);
            AegisBuildings.WallWithGate(t, new Vector3(0, 0, 44f), 0, 20f);

            // Straßenlampen entlang der Fahrbahn
            for (int i = 0; i < 6; i++)
            {
                float z = 4f + i * 7.5f;
                AegisBuildings.StreetLamp(t, new Vector3(-6.1f, 0, z), 90);
                AegisBuildings.StreetLamp(t, new Vector3(6.1f, 0, z + 3.7f), -90);
            }

            // Fahrzeuge geparkt am Rand, Fahrbahn bleibt frei
            AegisVehicles.Truck(t, new Vector3(-4.4f, 0, 20f), 180);
            AegisVehicles.Humvee(t, new Vector3(4.4f, 0, 14f), 0);
            AegisVehicles.Humvee(t, new Vector3(4.4f, 0, 27f), 180);
            AegisVehicles.Apc(t, new Vector3(-4.3f, 0, 35f), 0);
        }

        public static void DecorateHeadquarters(Transform root)
        {
            if (root.Find("AEGIS Gebäude und Fahrzeuge")) return;
            var t = new GameObject("AEGIS Gebäude und Fahrzeuge").transform;
            t.SetParent(root, false);

            // Außerhalb der Baufelder, als Basis-Kulisse der Bauansicht
            AegisBuildings.WatchTower(t, new Vector3(-14.5f, 0, -10.5f), 35);
            AegisBuildings.WatchTower(t, new Vector3(14.5f, 0, 10.5f), -145);
            AegisBuildings.Hangar(t, new Vector3(0, 0, 15.5f), 180);
            AegisVehicles.Truck(t, new Vector3(-9.5f, 0, -12.5f), 90);
            AegisVehicles.Humvee(t, new Vector3(9.5f, 0, -12.5f), -90);
            AegisVehicles.Apc(t, new Vector3(13.8f, 0, -4f), 180);
            AegisBuildings.StreetLamp(t, new Vector3(-12.4f, 0, 0), 90);
            AegisBuildings.StreetLamp(t, new Vector3(12.4f, 0, 0), -90);
        }
    }
}
