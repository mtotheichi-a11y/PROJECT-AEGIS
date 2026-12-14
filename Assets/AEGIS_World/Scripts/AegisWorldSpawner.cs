using System;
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
            // GameObject.Find findet keine inaktiven Wurzeln (Welt startet deaktiviert):
            // deshalb alle Transforms inkl. inaktiver durchsuchen, Namensvarianten erlauben.
            if (!worldDone)
            {
                var root = FindRoot("Stützpunkt Nord", "Stuetzpunkt Nord", "Stützpunkt", "World");
                if (root && root.gameObject.activeInHierarchy)
                {
                    try { DecorateWorld(root); worldDone = true; Debug.Log("[AEGIS] Stützpunkt dekoriert: Gebäude und Fahrzeuge sichtbar platziert."); }
                    catch (Exception ex) { worldDone = true; Debug.LogError("[AEGIS] Dekoration Stützpunkt fehlgeschlagen: " + ex); }
                }
            }
            if (!hqDone)
            {
                var root = FindRoot("Gefechtsstand Nord", "Gefechtsstand", "Headquarters");
                if (root && root.gameObject.activeInHierarchy)
                {
                    try { DecorateHeadquarters(root); hqDone = true; }
                    catch (Exception ex) { hqDone = true; Debug.LogError("[AEGIS] Dekoration Gefechtsstand fehlgeschlagen: " + ex); }
                }
            }
            if (worldDone && hqDone) enabled = false;
        }

        private static Transform FindRoot(params string[] names)
        {
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (t == null || t.hideFlags != HideFlags.None) continue;
                if (!t.gameObject.scene.IsValid()) continue;
                foreach (string n in names)
                    if (string.Equals(t.name, n, StringComparison.OrdinalIgnoreCase)) return t;
            }
            return null;
        }

        public static void DecorateWorld(Transform root)
        {
            if (root.Find("AEGIS Gebäude und Fahrzeuge")) return;
            var t = new GameObject("AEGIS Gebäude und Fahrzeuge").transform;
            t.SetParent(root, false);

            // Sichtbar aus der Laufkamera (Spieler z -7..-2,9, Blick +z):
            // Gebäude nah an der Straße statt erst hinter den grauen Blöcken ab z 16.
            AegisBuildings.Headquarters(t, new Vector3(-11.5f, 0, 6f), 90);
            AegisBuildings.Barracks(t, new Vector3(11.5f, 0, 2f), -90);
            AegisBuildings.Hangar(t, new Vector3(12.5f, 0, 13f), -90);
            AegisBuildings.Barracks(t, new Vector3(-11.5f, 0, 16f), 90);
            AegisBuildings.WatchTower(t, new Vector3(-8.2f, 0, -3.5f), 25);
            AegisBuildings.WatchTower(t, new Vector3(8.2f, 0, 9f), -155);
            AegisBuildings.WallWithGate(t, new Vector3(0, 0, 21f), 0, 20f);

            for (int i = 0; i < 5; i++)
            {
                float z = -4f + i * 5.5f;
                AegisBuildings.StreetLamp(t, new Vector3(-6.1f, 0, z), 90);
                AegisBuildings.StreetLamp(t, new Vector3(6.1f, 0, z + 2.7f), -90);
            }

            // Fahrzeuge sichtbar am Straßenrand, Laufbereich (x -7,7..7,7 / z -7..-2,9) bleibt frei
            AegisVehicles.Humvee(t, new Vector3(4.6f, 0, 1.5f), 0);
            AegisVehicles.Truck(t, new Vector3(-4.6f, 0, 7f), 180);
            AegisVehicles.Apc(t, new Vector3(4.5f, 0, 12f), 0);
            AegisVehicles.Humvee(t, new Vector3(-4.6f, 0, -1f), 180);

            // Props/Stationsdetails: Laufbereich bleibt frei, Stationen erkennbar
            AegisProps.FillBase(t);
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
            AegisProps.FillHeadquarters(t);
        }
    }
}
