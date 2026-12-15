using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DeadWorld
{
    public static class AegisTools
    {
        private const string Scene = "Assets/Scenes/DeadWorld.unity";
        private static readonly string[] Team = {"viki","sophia","mara","jonas","alex","lena","erik","tom"};
        [MenuItem("AEGIS/Charlie starten",false,0)]
        public static void Play()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(Scene);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("AEGIS/Import prüfen",false,1)]
        public static void Validate() => ValidateImport(true);

        internal static void ValidateImport(bool showResult)
        {
            // Check before enumerating folders. Git checkouts can lack entire binary directories.
            var expected = Team.Select(key => "Aegis/" + key + ".fbx")
                .Concat(new[] {"viki","sophia","mara","lena"}.Select(key => "Aegis/" + key + "_night.fbx"))
                .Concat(Team.Take(5).Select(key => "Characters/" + key + "_refined.fbx"))
                .Concat(Machine.Assets.Select(key => "Nordpass/" + key + ".bytes"))
                .Concat(new[] {"Nordpass/Visuals.bytes","Nordpass/gear.png","Nordpass/team.png","Nordpass/Bezirk.png"});
            var missing = expected.Where(path => !File.Exists("Assets/Resources/" + path)).ToArray();
            if (missing.Length > 0)
                throw new InvalidDataException("Unvollständiges Projekt. Unter Assets/Resources fehlen " +
                    missing.Length + " Pflichtdateien. Bitte vollständige BETA 1.1 entpacken.\n" +
                    string.Join("\n", missing));
            int files=0, takes=0;
            var dirs = new[]{"Assets/Resources/Aegis","Assets/Resources/Characters"};
            foreach(string path in dirs.SelectMany(dir=>Directory.EnumerateFiles(dir,"*.fbx")).Select(p=>p.Replace('\\','/')))
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if(!prefab || prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length==0)
                    throw new InvalidDataException("Skelett oder Geometrie fehlt in "+path);
                if (path.Contains("_night"))
                {
                    var meshes=prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(r=>r.sharedMesh);
                    if (!meshes.Any(m=>m && Enumerable.Range(0,m.blendShapeCount).Any(i=>m.GetBlendShapeName(i).EndsWith("Athletik"))))
                        throw new InvalidDataException("Muskelregler fehlt in "+path);
                    if (!AssetDatabase.LoadAssetAtPath<Texture2D>(path.Replace("_night.fbx","_dermis.png")))
                        throw new InvalidDataException("Hauttextur fehlt für "+path);
                }
                Animation animation=prefab.GetComponentInChildren<Animation>(true);
                if(!animation) throw new InvalidDataException("Legacy Animation fehlt in "+path);
                var clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).ToArray();
                string[] required = path.Contains("_refined") ? new[]{"Atmung","Patrouille","Bereit"} :
                    path.Contains("_night") ? new[]{"Atmung","Patrouille","Bereit","Sprint","Showtime"} :
                    new[]{"Atmung","Patrouille","Bereit","Sprint","Deckung","Seitgang"};
                foreach(string key in required)
                {
                    if(!clips.Any(c=>c.legacy && c.length>.05f && c.name.Contains(key)))
                        throw new InvalidDataException(path+" – fehlender Clip "+key);
                    takes++;
                }
                if (!path.Contains("_refined") && !File.Exists(Path.ChangeExtension(path,null)+"_palette.json"))
                    throw new InvalidDataException("Palette fehlt "+path);
                files++;
            }
            if(files!=17) throw new InvalidDataException("Erwartet werden 17 Modelle. Gefunden wurden "+files);
            foreach(string shader in new[]{"Silk","Archive","Skyline"})
            {
                var asset=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Aegis/"+shader+".shader");
                if(!asset||ShaderUtil.ShaderHasError(asset)) throw new InvalidDataException("Shader prüfen "+shader);
            }
            foreach (string key in Machine.Assets)
            {
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/Nordpass/"+key+".bytes");
                if(!asset||asset.bytes.Length<100000||BitConverter.ToInt32(asset.bytes,0)!=0x31474541)
                    throw new InvalidDataException("Gegnerdaten fehlen "+key);
            }
            foreach (string name in new[]{"gear","team"})
            {
                var atlas=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Nordpass/"+name+".png");
                if(!atlas || atlas.width<1024 || atlas.height<1024)throw new InvalidDataException("Atlas fehlt "+name);
            }
            if (!AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Nordpass/Bezirk.png"))
                throw new InvalidDataException("Stadtkarte fehlt.");
            var machineShader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Nordpass/Machine.shader");
            if(!machineShader || ShaderUtil.ShaderHasError(machineShader))throw new InvalidDataException("Shader für Gegner prüfen");
            string report="AEGIS   /   "+files+" Modelle und "+takes+" Pflichtclips geprüft.";
            Debug.Log(report);
            if(showResult && !Application.isBatchMode) EditorUtility.DisplayDialog("AEGIS",report,"OK");
        }
        [MenuItem("AEGIS/VRoid-Avatar zuordnen",false,20)]
        private static void Avatar()
        {
            GameObject asset=Selection.activeObject as GameObject;
            if(!asset || asset.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length==0)
            {
                EditorUtility.DisplayDialog("VRoid",
                    "Wähle die Wurzel des mit UniVRM importierten Avatars im Projekt oder in der Hierarchie aus.","OK");
                return;
            }
            var menu=new GenericMenu();
            foreach(string name in Team)
            {
                string key=name;
                menu.AddItem(new GUIContent(key),false,()=>Register(asset,key));
            }
            menu.ShowAsContext();
        }
        private static void Register(GameObject avatar,string key)
        {
            const string dir="Assets/Resources/AvatarOverrides";
            Directory.CreateDirectory(dir);
            AssetDatabase.Refresh();
            string path=dir+"/"+key+".prefab";
            if(File.Exists(path))
            {
                EditorUtility.DisplayDialog("AEGIS","Es besteht bereits eine Zuordnung. Verschiebe zuerst "+path+" im Projektfenster.","OK");
                return;
            }
            GameObject clone=UnityEngine.Object.Instantiate(avatar);
            try
            {
                clone.name=key;
                clone.SetActive(true);
                clone.transform.position=Vector3.zero;
                if(!PrefabUtility.SaveAsPrefabAsset(clone,path)) throw new IOException(path);
                Debug.Log("AEGIS   /   "+path+" ist unter VRoid verfügbar.");
            }
            finally { UnityEngine.Object.DestroyImmediate(clone); }
        }
        [MenuItem("AEGIS/Kulisse zuordnen",false,21)]
        private static void Backdrop()
        {
            var model=Selection.activeObject as GameObject;
            if(!model || !EditorUtility.IsPersistent(model) || model.GetComponentsInChildren<MeshRenderer>().Length==0)
            {
                EditorUtility.DisplayDialog("AEGIS","Ein importiertes 3D-Modell mit statischer Geometrie im Projektfenster auswählen.","OK");
                return;
            }
            const string dir="Assets/Resources/Kulisse";
            const string path=dir+"/Studio.prefab";
            Directory.CreateDirectory(dir);
            AssetDatabase.Refresh();
            if(File.Exists(path))
            {
                EditorUtility.DisplayDialog("AEGIS","Verschiebe zuerst die vorhandene Kulisse aus "+path+".","OK");
                return;
            }
            // Only static geometry and materials. No game logic or cameras from the selected prefab.
            GameObject Copy(Transform item,Transform parent)
            {
                var node=new GameObject(item.name);
                node.transform.SetParent(parent,false);
                node.transform.localPosition=item.localPosition;
                node.transform.localRotation=item.localRotation;
                node.transform.localScale=item.localScale;
                var mesh=item.GetComponent<MeshFilter>();
                var view=item.GetComponent<MeshRenderer>();
                if(mesh && mesh.sharedMesh && view && view.enabled)
                {
                    node.AddComponent<MeshFilter>().sharedMesh=mesh.sharedMesh;
                    node.AddComponent<MeshRenderer>().sharedMaterials=view.sharedMaterials;
                }
                foreach (Transform child in item) if (child.gameObject.activeSelf) Copy(child,node.transform);
                return node;
            }
            var copy=Copy(model.transform,null);
            try
            {
                if(!PrefabUtility.SaveAsPrefabAsset(copy,path)) throw new IOException(path);
                Debug.Log("AEGIS   /   Die Kulisse ist im Studio unter Eigene verfügbar.");
            }
            finally {UnityEngine.Object.DestroyImmediate(copy);}
        }
        // Keep the original batch entry point for existing Windows build scripts.
        public static void BuildWindows() => global::AegisExeBuild.BuildWindowsExe();
    }
}
