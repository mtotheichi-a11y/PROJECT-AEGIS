using UnityEditor;
using UnityEngine;

namespace AegisWorld.Editor
{
    /// <summary>Editor-Vorschau: Gebäude/Fahrzeuge in der offenen Szene erzeugen oder entfernen.</summary>
    public static class AegisWorldMenu
    {
        [MenuItem("AEGIS/Gebäude und Fahrzeuge/Vorschau erzeugen")]
        private static void CreatePreview()
        {
            var root = new GameObject("AEGIS Vorschau Gebäude und Fahrzeuge").transform;
            Undo.RegisterCreatedObjectUndo(root.gameObject, "AEGIS Vorschau erzeugen");
            AegisBuildings.Headquarters(root, new Vector3(-8, 0, 0));
            AegisBuildings.Barracks(root, new Vector3(4, 0, 0));
            AegisBuildings.Hangar(root, new Vector3(-8, 0, 12), 180);
            AegisBuildings.WatchTower(root, new Vector3(11, 0, 8), 30);
            AegisBuildings.WallWithGate(root, new Vector3(0, 0, -9), 0, 20f);
            AegisBuildings.StreetLamp(root, new Vector3(-4, 0, -6));
            AegisVehicles.Truck(root, new Vector3(-6, 0, -14), 90);
            AegisVehicles.Humvee(root, new Vector3(0, 0, -14), 90);
            AegisVehicles.Apc(root, new Vector3(7, 0, -14), 90);
            Selection.activeTransform = root;
            Debug.Log("[AEGIS] Vorschau erzeugt: HQ, Baracke, Hangar, Wachturm, Mauer/Tor, Lampe, LKW, Geländewagen, Schützenpanzer.");
        }

        [MenuItem("AEGIS/Gebäude und Fahrzeuge/Vorschau entfernen")]
        private static void RemovePreview()
        {
            var go = GameObject.Find("AEGIS Vorschau Gebäude und Fahrzeuge");
            if (!go) { Debug.Log("[AEGIS] Keine Vorschau in der Szene."); return; }
            Undo.DestroyObjectImmediate(go);
        }
    }
}
