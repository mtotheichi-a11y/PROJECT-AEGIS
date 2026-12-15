using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadWorld
{
    internal sealed class World
    {
        public readonly Transform Root = new GameObject("Stützpunkt Nord").transform;
        public readonly Camera Camera;
        public readonly Signals Audio;
        public readonly Transform Player;
        public readonly Vector3[] Points = {
            new(-5,0,-5), new(-3,0,-5), new(3,0,-5), new(0,0,-4), new(5,0,-5), new(7,0,-5)
        };
        private readonly Light sun;
        private readonly Light rim;
        private enum Finish { Concrete, Asphalt, Glass, LitWindow, Paint, Metal, Signal }
        private readonly Dictionary<(Color, Finish, Vector2), Material> materials = new();
        private Material road;
        private readonly Material skyDome;
        public Campaign State;
        private GameObject model;
        private Animation animation;
        private Animator animator;
        private string currentClip;
        private bool motionParameter, guardParameter;
        private Transform visual;
        private float recoil;

        public World()
        {
            Camera = new GameObject("Einsatzkamera").AddComponent<Camera>();
            Camera.transform.SetParent(Root);
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.fieldOfView = 52;
            skyDome = AegisWorld.AegisModels.Sky(Camera);
            Audio=new Signals(Camera.gameObject);
            Camera.nearClipPlane = .05f;
            Camera.farClipPlane = 105;
            Player = new GameObject("Einsatzfigur").transform;
            Player.SetParent(Root);
            sun = Illuminate("Abendsonne", new Vector3(43, -28), new Color(1f, .88f, .72f), 1.55f);
            sun.shadows = LightShadows.Soft;
            rim = Illuminate("Konturlicht", new Vector3(27, 154), new Color(.54f, .75f, 1f), .38f);
            Build();
            AegisWorld.AegisWorldSpawner.DecorateWorld(Root);
        }

        private void Build()
        {
            Box(new(0,-.22f,12), new(90,.42f,100), new(.28f,.32f,.36f));
            Box(new(0,-.084f,14), new(11,.16f,52), new(.34f,.38f,.42f), Finish.Asphalt);
            for (int i = 0; i < 13; i++)
                Box(new(0,.01f,4 + i * 2.8f), new(.085f,.014f,1.08f), new(.72f,.60f,.37f), Finish.Paint);
            var random = new System.Random(143);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(new(side*5.8f,.08f,13), new(1.15f,.20f,50), new(.34f,.37f,.40f));
                for (int block = 0; block < 7; block++)
                {
                    float height = 3 + random.Next(8);
                    Vector3 center = new(side*(20 + random.Next(4)), height/2, 8 + block*5.3f);
                    Box(center, new(5,height,4.2f), new(.27f,.31f,.34f));
                    for (int floor = 1; floor < height - .3f; floor += 2)
                        for (int window = -1; window <= 1; window++)
                        {
                            bool lit = (floor+block+window)%4==0;
                            Box(center + new Vector3(window*1.35f, floor-center.y, -2.13f),
                                new(.67f,.83f,.05f), lit ? new(.65f,.48f,.25f) : new(.10f,.18f,.23f),
                                lit ? Finish.LitWindow : Finish.Glass);
                        }
                }
                for (int i = 0; i < 3; i++)
                    Box(new(side*(2.5f+i*.65f), .41f, 1.65f), new(.64f,.81f,.42f), new(.41f,.42f,.37f));
            }
            Box(new(0,.12f,-5), new(16,.25f,4.2f), new(.25f,.31f,.34f));
            for (int i = 0; i < Points.Length; i++)
            {
                Box(Points[i] + Vector3.up*.48f, new(1.18f,.72f,.89f), new(.24f,.34f,.39f), Finish.Metal);
                Box(Points[i] + new Vector3(0,.89f,.15f), new(.58f,.13f,.08f), new(.23f,.83f,.76f), Finish.Signal);
            }
        }

        public void SetWeather(int weather, bool low)
        {
            weather = Mathf.Clamp(weather, 0, 2);
            Studio.ConfigureCamera(Camera, low);
            if (road)
            {
                float gloss = weather == 1 ? .63f : .19f;
                if (road.HasProperty("_Smoothness")) road.SetFloat("_Smoothness", gloss);
                if (road.HasProperty("_Glossiness")) road.SetFloat("_Glossiness", gloss);
            }
            Color ambient = weather == 0 ? new Color(.58f,.65f,.72f) : new Color(.60f,.65f,.70f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambient;
            RenderSettings.ambientEquatorColor = ambient * .72f;
            RenderSettings.ambientGroundColor = ambient * .4f;
            RenderSettings.ambientIntensity = 1.15f;
            Color sky = weather == 0 ? new(.37f,.46f,.55f) : weather == 1 ? new(.24f,.31f,.38f) : new(.51f,.56f,.60f);
            Camera.backgroundColor = sky;
            skyDome.SetColor("_TopColor", weather==0 ? new Color(.15f,.35f,.59f) : sky*.78f);
            skyDome.SetColor("_HorizonColor",sky);
            skyDome.SetColor("_GroundColor",sky*.78f);
            skyDome.SetColor("_SunColor",new Color(1f,.77f,.54f)*(weather==0 ? 1f : .07f));
            skyDome.SetVector("_SunDirection",-sun.transform.forward);
            skyDome.SetFloat("_Cover",weather==0 ? .29f : weather==1 ? .99f : .8f);
            sun.color=weather==0 ? new Color(1f,.88f,.72f) : new Color(.73f,.84f,1f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = sky;
            RenderSettings.fogDensity = new[] { .007f, .016f, .040f }[weather];
            sun.intensity = weather == 0 ? 1.55f : .95f;
            rim.enabled = !low;
            sun.shadows = low ? LightShadows.None : LightShadows.Soft;
#if !UNITY_7000_0_OR_NEWER
            if (!GraphicsSettings.currentRenderPipeline) QualitySettings.shadowDistance = low ? 24 : 55;
#endif
            QualitySettings.antiAliasing = low ? 0 : 4;
            Application.targetFrameRate = low ? 30 : 60;
        }

        public void ShowCharacter(int index,bool deployed=false)
        {
            if (model) { model.SetActive(false); UnityEngine.Object.Destroy(model); }
            visual = Player.Find("Figurenbewegung");
            if (!visual)
            {
                visual = new GameObject("Figurenbewegung").transform;
                visual.SetParent(Player, false);
            }

            model = Actors.Create(visual, index, deployed ? 0 : State.looks[index], State.accents[index], State.builds[index], State.muscle[index]);
            if (model == null)
            {
                animation = null;
                animator = null;
                return;
            }
            animation = model.GetComponentInChildren<Animation>();
            animator = model.GetComponentInChildren<Animator>();
            motionParameter = guardParameter = false;
            if (animator)
            {
                animator.applyRootMotion = false;
                foreach (AnimatorControllerParameter parameter in animator.parameters)
                {
                    motionParameter |= parameter.name == "Moving" && parameter.type == AnimatorControllerParameterType.Bool;
                    guardParameter |= parameter.name == "Guard" && parameter.type == AnimatorControllerParameterType.Bool;
                }
            }
            currentClip = null;
            Animate(false, false, false, 0);
        }

        public void Strafe(float speed)
        {
            if (!animation || currentClip!="Seitgang") return;
            string name=Actors.Clip(animation,"Seitgang");
            if(name!=null)animation[name].speed=Mathf.Sign(speed)*1.5f;
        }
        public void FireKick() => recoil = 1;

        public void Animate(bool moving, bool guard, bool deployed, float delta)
        {
            if (!visual) return;
            string requested = deployed ? (guard ? "Deckung" : moving ? "Seitgang" : "Bereit") : moving ? "Patrouille" : "Atmung";
            if (animation && requested != currentClip)
            {
                string selected = null;
                foreach (AnimationState clip in animation)
                {
                    if (clip.name.IndexOf(requested, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    selected = clip.name;
                    break;
                }
                if (selected != null)
                {
                    animation[selected].wrapMode = WrapMode.Loop;
                    animation.CrossFade(selected, .18f);
                }
                currentClip = requested;
            }
            if (animator && motionParameter) animator.SetBool("Moving", moving);
            if (animator && guardParameter) animator.SetBool("Guard", guard || deployed);
            recoil = Mathf.MoveTowards(recoil, 0, delta * 6);
            Vector3 position = new(0, 0, -.018f * recoil);
            visual.localPosition = Vector3.Lerp(visual.localPosition, position, 1-Mathf.Exp(-11*delta));
            visual.localRotation = Quaternion.Euler(-1.6f*recoil, 0, 0);
        }

        private Light Illuminate(string name, Vector3 rotation, Color color, float intensity)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(Root);
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(rotation);
            light.color = color;
            light.intensity = intensity;
            return light;
        }

        private void Box(Vector3 at, Vector3 size, Color tint, Finish finish = Finish.Concrete)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(Root, false);
            body.transform.localPosition = at;
            body.transform.localScale = size;
            bool horizontal = size.y < size.z;
            Vector2 tile = new Vector2(Mathf.Max(1f, size.x / 3f),
                Mathf.Max(1f, (horizontal ? size.z : size.y) / 3f));
            var key = (tint, finish, tile);
            if (!materials.TryGetValue(key, out Material material))
            {
                bool urp = GraphicsSettings.currentRenderPipeline != null;
                Shader shader = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard") ?? Shader.Find("Standard");
                material = new Material(shader);
                bool window = finish == Finish.Glass || finish == Finish.LitWindow;
                string set = finish == Finish.Asphalt ? "Asphalt" : finish == Finish.Metal ? "Metal" :
                    finish == Finish.Concrete ? "Concrete" : null;
                Color color = tint;
                if (set != null)
                {
                    var albedo = Resources.Load<Texture2D>("AEGIS_Textures/" + set + "_Albedo");
                    var normal = Resources.Load<Texture2D>("AEGIS_Textures/" + set + "_Normal");
                    if (albedo)
                    {
                        material.mainTexture = albedo;
                        material.mainTextureScale = tile;
                        color = Color.Lerp(tint, Color.white, finish == Finish.Asphalt ? .85f : .55f);
                    }
                    if (normal && material.HasProperty("_BumpMap"))
                    {
                        material.SetTexture("_BumpMap", normal);
                        material.SetFloat("_BumpScale", .48f);
                        material.EnableKeyword("_NORMALMAP");
                    }
                }
                material.color = color;
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
                float gloss = window ? .82f : finish == Finish.Metal ? .46f : .17f;
                if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", gloss);
                if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", gloss);
                if (finish == Finish.Metal) material.SetFloat("_Metallic", .58f);
                if (finish == Finish.Asphalt) road = material;
                if (finish == Finish.LitWindow || finish == Finish.Signal)
                {
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor", finish == Finish.Signal ?
                        new Color(.07f, 1.22f, 1.04f) : new Color(.76f, .39f, .14f));
                }
                materials.Add(key, material);
            }
            body.GetComponent<Renderer>().sharedMaterial = material;
        }

        public void ReleaseMaterials()
        {
            foreach (var m in materials.Values) UnityEngine.Object.Destroy(m);
            materials.Clear();
            UnityEngine.Object.Destroy(skyDome);
        }
    }
}
