using UnityEditor;
using UnityEngine;

namespace DeadWorld
{
    internal sealed class CharacterImport : AssetPostprocessor
    {
        // Some FBX exporters add a zero-weight curve to every take. Keep this slider under player control.
        private void OnPostprocessAnimation(GameObject root, AnimationClip clip)
        {
            if (!assetPath.StartsWith("Assets/Resources/Aegis/") || !assetPath.EndsWith("_night.fbx")) return;
            foreach(var binding in AnimationUtility.GetCurveBindings(clip))
                if (binding.type == typeof(SkinnedMeshRenderer) && binding.propertyName.EndsWith("Athletik"))
                    AnimationUtility.SetEditorCurve(clip,binding,null);
        }
        public override uint GetVersion() => 2;

        // Only repair the collapsed UVs on the two small iris discs of the AEGIS rigs.
        private void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith("Assets/Resources/Aegis/")) return;
            foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = renderer.sharedMesh;
                var slots = renderer.sharedMaterials;
                if (!mesh) continue;
                for (int i = 0; i < slots.Length && i < mesh.subMeshCount; i++)
                {
                    if (!slots[i] || slots[i].name != "Iris") continue;
                    var indices = mesh.GetIndices(i);
                    var uv = mesh.uv;
                    if (uv.Length != mesh.vertexCount || indices.Length < 6 ||
                        System.Array.Exists(indices, j => uv[j] != Vector2.zero)) continue;
                    var points = mesh.vertices;
                    // Some FBX exporters retain Z-up in the local bind pose.
                    var bounds = new Bounds(points[indices[0]], Vector3.zero);
                    foreach (int j in indices) bounds.Encapsulate(points[j]);
                    int vertical = bounds.size.y >= bounds.size.z ? 1 : 2;
                    var halves = new Bounds[2];
                    var seen = new bool[2];
                    foreach (int j in indices)
                    {
                        int side = points[j].x < bounds.center.x ? 0 : 1;
                        if (!seen[side]) halves[side] = new Bounds(points[j], Vector3.zero);
                        halves[side].Encapsulate(points[j]);
                        seen[side] = true;
                    }
                    if (System.Array.Exists(halves, b => b.size.x <= 0 || b.size[vertical] <= 0)) continue;
                    foreach (int j in indices)
                    {
                        var v = points[j];
                        var b = halves[v.x < bounds.center.x ? 0 : 1];
                        uv[j] = new Vector2((v.x-b.min.x)/b.size.x,
                            (v[vertical]-b.min[vertical])/b.size[vertical]);
                    }
                    mesh.uv = uv;
                }
            }
        }

        private void OnPreprocessModel()
        {
            bool aegis = assetPath.StartsWith("Assets/Resources/Aegis/");
            if ((!aegis && !assetPath.StartsWith("Assets/Resources/Characters/")) || !assetPath.EndsWith(".fbx")) return;
            var model = (ModelImporter)assetImporter;
            model.animationType = ModelImporterAnimationType.Legacy;
            model.importAnimation = true;
            if (aegis)
            {
                model.importNormals = ModelImporterNormals.Import;
                model.animationCompression = ModelImporterAnimationCompression.Off;
                model.importBlendShapeNormals = ModelImporterNormals.Calculate;
                model.generateSecondaryUV = false;
                model.preserveHierarchy = true;
            }
            model.importBlendShapes = true;
            model.importCameras = false;
            model.importLights = false;
            model.isReadable = false;
            model.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            model.materialLocation = ModelImporterMaterialLocation.InPrefab;
        }
    }
}
