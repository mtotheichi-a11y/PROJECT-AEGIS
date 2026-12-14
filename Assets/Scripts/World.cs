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
        private readonly Dictionary<Color, Material> materials = new();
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
            Audio=new Signals(Camera.gameObject);
            Camera.nearClipPlane = .05f;
            Camera.farClipPlane = 105;
            Player = new GameObject("Einsatzfigur").transform;
            Player.SetParent(Root);
            sun = Illuminate("Abendsonne", new Vector3(43, -28), new Color(1f, .88f, .72f), 1.55f);
            sun.shadows = LightShadows.Soft;
            rim = Illuminate("Konturlicht", new Vector3(27, 154), new Color(.54f, .75f, 1f), .38f);
            Build();
        }

        private void Build()
        {
            Box(new(0,-.22f,12), new(90,.42f,100), new(.28f,.32f,.36f));
            Box(new(0,-.09f,14), new(11,.16f,52), new(.34f,.38f,.42f));
            for (int i = 0; i < 13; i++)
                Box(new(0,.01f,4 + i * 2.8f), new(.085f,.014f,1.08f), new(.72f,.60f,.37f));
            var random = new System.Random(143);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(new(side*5.8f,.08f,13), new(1.15f,.20f,50), new(.34f,.37f,.40f));
                Box(new(side*6.8f,1.25f,1.6f), new(3.2f,2.5f,.64f), new(.29f,.34f,.37f));
                for (int block = 0; block < 7; block++)
                {
                    float height = 3 + random.Next(8);
                    Vector3 center = new(side*(10 + random.Next(4)), height/2, 8 + block*5.3f);
                    Box(center, new(5,height,4.2f), new(.27f,.31f,.34f));
                    for (int floor = 1; floor < height - .3f; floor += 2)
                        for (int window = -1; window <= 1; window++)
                            Box(center + new Vector3(window*1.35f, floor-center.y, -2.13f),
                                new(.67f,.83f,.05f), (floor+block+window)%4==0 ? new(.65f,.48f,.25f) : new(.10f,.18f,.23f));
                }
                for (int i = 0; i < 3; i++)
                    Box(new(side*(2.5f+i*.65f), .41f, 1.65f), new(.64f,.81f,.42f), new(.41f,.42f,.37f));
            }
            Box(new(0,.12f,-5), new(16,.25f,4.2f), new(.25f,.31f,.34f));
            for (int i = 0; i < Points.Length; i++)
            {
                Box(Points[i] + Vector3.up*.48f, new(1.18f,.72f,.89f), new(.24f,.34f,.39f));
                Box(Points[i] + new Vector3(0,.89f,.15f), new(.58f,.13f,.08f), new(.23f,.83f,.76f));
            }
        }

        public void SetWeather(int weather, bool low)
        {
            weather = Mathf.Clamp(weather, 0, 2);
            Color ambient = weather == 0 ? new Color(.58f,.65f,.72f) : new Color(.60f,.65f,.70f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambient;
            RenderSettings.ambientEquatorColor = ambient * .72f;
            RenderSettings.ambientGroundColor = ambient * .4f;
            RenderSettings.ambientIntensity = 1.15f;
            Color sky = weather == 0 ? new(.37f,.46f,.55f) : weather == 1 ? new(.24f,.31f,.38f) : new(.51f,.56f,.60f);
            Camera.backgroundColor = sky;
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

        private void Box(Vector3 at, Vector3 size, Color tint) => Shape(PrimitiveType.Cube, at, size, tint, Root, true);

        private GameObject Shape(PrimitiveType type, Vector3 at, Vector3 size, Color tint, Transform parent, bool obstacle)
        {
            var body = GameObject.CreatePrimitive(type);
            body.transform.SetParent(parent, false);
            body.transform.localPosition = at;
            body.transform.localScale = size;
            if (!obstacle) body.GetComponent<Collider>().enabled = false;
            if (!materials.TryGetValue(tint, out Material material))
            {
                string shaderName = GraphicsSettings.currentRenderPipeline ? "Universal Render Pipeline/Lit" : "Standard";
                Shader shader = Shader.Find(shaderName) ?? Shader.Find("Standard");
                material = new Material(shader) { color = tint };
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint);
                if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .18f);
                if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", .23f);
                var detail = Resources.Load<Texture2D>("AEGIS_Textures/Concrete_Normal");
                if (detail && material.HasProperty("_BumpMap"))
                { material.SetTexture("_BumpMap", detail);
                  material.SetTextureScale("_BumpMap", new Vector2(4, 4));
                  material.SetFloat("_BumpScale", .45f); material.EnableKeyword("_NORMALMAP"); }
                materials.Add(tint, material);
            }
            body.GetComponent<Renderer>().sharedMaterial = material;
            return body;
        }
    }
}
