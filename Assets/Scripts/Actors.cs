using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using AegisWorld;

namespace DeadWorld
{
    internal static class Actors
    {
        public static readonly float[] Heights = {1.75f,1.69f,1.72f,1.80f,1.84f,1.66f,1.90f,1.87f};
        // Median boot elevation relative to Atmung in the three deployed clips.
        static readonly float[] BootOffsetMM={2.7f,2.5f,3,4.2f,3.7f,2.7f,3.2f,3.4f};
        public static float BootOffset(int id)=>BootOffsetMM[id]*.001f;
        public static readonly string[] Outfits = {"Einsatz","After Dark","15.8","VRoid"};
        public static readonly Color[] Colors = {Color.white, new(.25f,.89f,1), new(1,.38f,.46f), new(1,.72f,.28f), new(.72f,.50f,1)};
        [Serializable] private class Surface { public string name = ""; public float[] linear = null; public float roughness = .6f; }
        [Serializable] private class Palette { public Surface[] materials = null; }
        private static readonly Dictionary<string,Dictionary<string,Material>> Cache = new();
        private static readonly CharacterMaterials Original = new();
        public static string Key(int id) => Campaign.Team[Mathf.Clamp(id,0,Campaign.Team.Length-1)].ToLowerInvariant();
        public static bool Available(int id, int look) => look switch {
            0 => true, 1 => Campaign.HasNight(id), 2 => id < 5,
            3 => Resources.Load<GameObject>("AvatarOverrides/" + Key(id)) != null, _ => false
        };
        public static string Path(int id, int look) => look switch {
            2 => "Characters/" + Key(id) + "_refined",
            3 => "AvatarOverrides/" + Key(id),
            _ => "Aegis/" + Key(id) + (look == 1 ? "_night" : "")
        };

        // FBX files may have Blender's exported rig prefix on a take.
        public static string Clip(Animation player, string token)
        {
            if (player == null) return null;
            foreach (AnimationState take in player)
                if (take.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0) return take.name;
            return null;
        }
        public static bool Play(Animation player, string token, bool immediate = false)
        {
            string key = Clip(player, token);
            if (key == null) return false;
            player[key].wrapMode = WrapMode.Loop;
            if (immediate) { player.Play(key); player[key].time = 0; player.Sample(); }
            else player.CrossFade(key, .22f);
            return true;
        }

        public static GameObject Create(Transform pivot, int id, int look, int tint, int width, int muscle, bool crew = false)
        {
            id = Mathf.Clamp(id, 0, Campaign.Team.Length - 1);
            look = Mathf.Clamp(look, 0, Outfits.Length - 1);
            tint = Mathf.Clamp(tint, 0, Colors.Length - 1);
            if (!Available(id, look)) look = 0;
            GameObject prefab = Resources.Load<GameObject>(Path(id, look));
            if (!prefab && look != 0) return Create(pivot,id,0,tint,width,muscle,crew);
            if (!prefab && id < 5) { look = 2; prefab = Resources.Load<GameObject>(Path(id, look)); }
            if (!prefab) { Debug.LogError("Fehlendes Modell " + Key(id)); return null; }
            var actor = Object.Instantiate(prefab, pivot, false);
            actor.name = Campaign.Team[id] + " · " + Outfits[look];
            if (look == 2) Original.Apply(actor, Key(id));
            if (look < 2) Paint(actor, Path(id,look), look == 1, tint);
            Animation animation = actor.GetComponentInChildren<Animation>();
            Play(animation, "Atmung", true);
            // Handle an FBX axis conversion in either the root object or the armature.
            if (look < 2)
            {
                var bones = actor.GetComponentsInChildren<Transform>();
                Transform head = bones.FirstOrDefault(b => b.name == "head");
                Transform eye = bones.FirstOrDefault(b => b.name == "eye.L");
                if (head && eye && pivot.InverseTransformVector(eye.position-head.position).z < 0)
                    actor.transform.localRotation = Quaternion.Euler(0,180,0) * actor.transform.localRotation;
            }
            if (look == 1) SetMuscle(actor, muscle);
            // Fit the sampled geometry, not the combined animation bounds.
            Bounds bounds = BoundsIn(actor,pivot);
            if (bounds.size.y > .05f)
            {
                float size = Heights[id] / bounds.size.y;
                float shape = look < 2 ? 1f + width*.01f : 1;
                Vector3 scale = new Vector3(shape,1,shape)*size;
                actor.transform.localScale = Vector3.Scale(actor.transform.localScale,scale);
                actor.transform.localPosition = Vector3.Scale(actor.transform.localPosition -
                    new Vector3(bounds.center.x,bounds.min.y,bounds.center.z),scale);
            }
            if (!crew) AegisCombatFx.AttachWeapon(actor, id);
            AegisGpu.AttachSpringBones(actor);
            return actor;
        }

        public static void SetMuscle(GameObject actor, float fraction)
        {
            if (!actor) return;
            foreach (var renderer in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                Mesh mesh = renderer.sharedMesh;
                if (!mesh) continue;
                for (int i = 0; i < mesh.blendShapeCount; ++i)
                    if (mesh.GetBlendShapeName(i).EndsWith("Athletik", StringComparison.OrdinalIgnoreCase))
                        renderer.SetBlendShapeWeight(i, Mathf.Clamp(fraction, 0, 100));
            }
        }

        private static Bounds BoundsIn(GameObject model, Transform root)
        {
            bool first = true;
            Bounds total = default;
            var baked = new Mesh();
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
                Bounds b;
                if (r is SkinnedMeshRenderer sk && sk.sharedMesh)
                {
                    sk.updateWhenOffscreen = true;
                    sk.BakeMesh(baked,false);
                    baked.RecalculateBounds();
                    b = baked.bounds;
                }
                else if (r is MeshRenderer) b = r.localBounds;
                else continue;
                Matrix4x4 toLocal = root.worldToLocalMatrix * r.localToWorldMatrix;
                for (int c=0;c<8;c++)
                {
                    Vector3 p = toLocal.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,
                        new Vector3((c&1)==0?-1:1,(c&2)==0?-1:1,(c&4)==0?-1:1)));
                    if (first) total = new Bounds(p,Vector3.zero); else total.Encapsulate(p);
                    first=false;
                }
            }
            Object.Destroy(baked);
            return total;
        }

        private static string Id(string key) => new string(key.Replace(" (Instance)","").Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
        private static void Paint(GameObject actor, string path, bool night, int tint)
        {
            string key = path + tint;
            if (!Cache.TryGetValue(key,out var map))
            {
                var source = Resources.Load<TextAsset>(path + "_palette");
                // Silk ist Built-in-Surface-Shader (unter URP pink): dann AEGIS-Cel-URP, sonst URP Lit.
                bool urp = GraphicsSettings.currentRenderPipeline != null;
                var shader = urp
                    ? Shader.Find("AEGIS/CharacterCelURP") ?? Shader.Find("Universal Render Pipeline/Lit")
                    : Resources.Load<Shader>("Aegis/Silk");
                if (!source || !shader) { Debug.LogWarning("Materialprofil fehlt " + path); return; }
                var skinMap = Resources.Load<Texture2D>(path.Replace("_night","")+"_dermis");
                var palette = JsonUtility.FromJson<Palette>(source.text).materials;
                map = new Dictionary<string,Material>();
                foreach (var s in palette ?? Array.Empty<Surface>())
                {
                    string name = Id(s.name);
                    bool trim = name == "velvet" || name == "uniformpiping" || name == "crystal";
                    bool skin = name=="skin" || name=="lips";
                    bool eye = name=="iris" || name=="sclera" || name=="pupil" || name=="catchlight";
                    bool brow = name=="brow";
                    var skinSurface = palette.FirstOrDefault(x=>x.name=="Skin");
                    var rgb = skin && skinMap && skinSurface != null ? skinSurface.linear : s.linear;
                    var color = rgb != null && rgb.Length >= 3 ? new Color(rgb[0],rgb[1],rgb[2]).gamma : Color.white;
                    if (!eye && !brow && !skin) color = Color.Lerp(color, Color.white, .18f); // weniger hart/überzeichnet
                    if (trim && tint > 0) color = Colors[tint];
                    var mat = new Material(shader) {name=s.name,color=color};
                    void SetF(string prop,float v){ if(mat.HasProperty(prop)) mat.SetFloat(prop,v); }
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor",color);
                    SetF("_Occlusion",1);
                    if (skin && skinMap)
                    {
                        mat.color = Color.white;
                        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor",Color.white);
                        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex",skinMap);
                        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap",skinMap);
                    }
                    bool fabric = name=="fieldjacket" || name=="pants" || name=="shortcoat" || name=="scarf" || name=="satin" || name=="velvet" || name=="onyx" || name=="stockings";
                    bool glow = name=="crystal" || name=="catchlight" || name=="uniformpiping";
                    bool alloy = name=="brushedbrass" || name=="titanium";
                    SetF("_Fabric",fabric ? 1:0);
                    SetF("_Shine",1f-s.roughness);
                    SetF("_Smoothness", skin ? .42f : name=="hair" ? .62f : alloy ? .72f : fabric ? .24f : Mathf.Clamp01(1f-s.roughness));
                    SetF("_SpecStrength", skin ? .22f : name=="hair" ? .75f : alloy ? .85f : .35f);
                    SetF("_CelSteps",3); SetF("_RimPower",3.6f);
                    SetF("_Face",skin && skinMap ? 1:0);
                    SetF("_Skin",skin ? 1:0);
                    SetF("_Hair",name=="hair" ? 1:0);
                    SetF("_Glow",name=="catchlight" ? .85f : glow ? .32f : 0);
                    SetF("_EmissiveStrength",name=="catchlight" ? .85f : glow ? .32f : 0);
                    SetF("_Alloy",alloy ? 1 : 0);
                    SetF("_Metallic",alloy ? .85f : 0);
                    SetF("_SurfaceType",eye ? 4 : skin || brow ? 1 : name=="hair" ? 2 : alloy ? 3 : 0);
                    if (eye)
                    {
                        SetF("_EyePart", name=="iris" ? 1 : name=="pupil" ? 2 : name=="catchlight" ? 3 : 0);
                        SetF("_DetailStrength",0);
                        SetF("_Smoothness",name=="sclera" ? .48f : .91f);
                        SetF("_SpecStrength",.08f);
                    }
                    if (skin)
                    {
                        SetF("_Wrap",.6f);
                        SetF("_DetailStrength",.18f);
                        SetF("_SpecStrength",name=="lips" ? .27f : .12f);
                        var pores = Resources.Load<Texture2D>("AEGIS_Textures/SkinDetail_Normal");
                        if (pores && mat.HasProperty("_DetailNormalMap")) mat.SetTexture("_DetailNormalMap",pores);
                    }
                    if (brow) SetF("_SpecStrength",0);
                    if (trim && tint > 0 && mat.HasProperty("_AccentColor"))
                    { mat.SetColor("_AccentColor",Colors[Mathf.Clamp(tint,0,Colors.Length-1)]); SetF("_AccentStrength",.38f); }
                    SetF("_RimStrength",eye || brow ? 0 : skin ? .09f : .32f); SetF("_ShadowStrength",.45f);
                    map[name] = mat;
                }
                Cache.Add(key,map);
            }
            foreach (var r in actor.GetComponentsInChildren<Renderer>())
            {
                Material[] slots = r.sharedMaterials;
                for (int i=0;i<slots.Length;i++)
                    if (slots[i] && map.TryGetValue(Id(slots[i].name),out var mat)) slots[i]=mat;
                r.sharedMaterials=slots;
            }
        }
        public static void Dispose()
        {
            foreach(var map in Cache.Values) foreach(Material m in map.Values) Object.Destroy(m);
            Cache.Clear();
        }
    }
}
