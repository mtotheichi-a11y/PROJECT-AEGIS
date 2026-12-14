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
