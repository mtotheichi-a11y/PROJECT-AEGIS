using UnityEngine;

namespace AegisWorld
{
    // Attach once per actual root, including rebuilt HQ scenes.
    public static class AegisWorldSpawner
    {
        public static void DecorateWorld(Transform root)
        {
            if (root.Find("AEGIS Gebäude und Fahrzeuge")) return;
            var t = new GameObject("AEGIS Gebäude und Fahrzeuge").transform;
            t.SetParent(root, false);

            // Betretbare Gebaeude mit Innenraeumen (Gefechtsstand, Sanitaet,
            // Werkstatt, Quartier, Hangar) statt solider Kulissen.
            AegisInteriors.BuildAll(t);
            AegisBuildings.Barracks(t, new Vector3(-11.5f, 0, 16f), 90);
            AegisBuildings.WatchTower(t, new Vector3(-10.2f, 0, -6.8f), 25);
            AegisBuildings.WatchTower(t, new Vector3(16.8f, 0, 9f), -155);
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

            // Charlie-Showcase: nur die Szene am Tor ausbauen
            AegisGateScene.Build(t);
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
            AegisModels.Add(t,"cargo",new Vector3(4.5f,0,-10.05f));
            AegisModels.Add(t,"cargo",new Vector3(4.5f,.56f,-10.05f));
            AegisProps.FillHeadquarters(t);
        }
    }
}
