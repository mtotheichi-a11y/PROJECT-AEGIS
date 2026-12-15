using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using AegisWorld;

namespace DeadWorld
{
    // One session holds a working copy. Leaving via Esc never writes the campaign.
    internal sealed class Studio : IDisposable
    {
        private readonly Campaign state;
        private readonly int[] looks, tints, builds, muscle;
        private readonly GameObject room = new("AEGIS · Atelier");
        private readonly Transform pivot;
        private Transform atelier, skyline, local;
        private int stage;
        private readonly Camera camera;
        private readonly Light key, edge, fill, top;
        private Component photoVolume;
        private Transform leftEye, rightEye;
        private Light previousSun;
        private float cachedFocus = -1f, cachedAperture = -1f;
        private object depthOfField;
        private FieldInfo dofFocus, dofAperture;
        private readonly List<Material> paint = new();
        private readonly Texture2D[] photos = new Texture2D[8];
        private readonly string[] shots = {"Ganzkörper","Halbnah","Porträt"};
        private readonly string[] lights = {"Aurora","Abend","Eis"};
        private readonly string[] moves = {"Atmung","Showtime","Patrouille","Sprint","Bereit","Deckung","Seitgang","Mimik"};
        // Einheitliches Design: Farben kommen aus AegisUiTheme.
        private static readonly Color Ink = AegisUiTheme.Ink;
        private static readonly Color Ice = AegisUiTheme.Accent;
        private static readonly Color Tint = AegisUiTheme.PanelLight;
        private int id, shot, light, move;
        // Anime <-> Realistischer (0..1) und After-Dark-Stil (0 aus,
        // 1 Leder Schwarz, 2 Neon Nacht, 3 Samt Weinrot). Nur Studio:
        // Materialien werden geklont, Kampagne/Kampf bleiben unveraendert.
        private float realism;
        private int darkStyle;
        private static readonly string[] DarkStyles =
            {"Aus","Leder Schwarz","Neon Nacht","Samt Weinrot"};
        private static readonly Color[] CharAccents =
        {
            new(.42f,.78f,.85f), new(.85f,.66f,.46f), new(.47f,.81f,.75f),
            new(.58f,.73f,.51f), new(.81f,.55f,.62f), new(.40f,.48f,.32f),
            new(.33f,.39f,.32f), new(.45f,.46f,.35f)
        };
        private readonly List<Material> actorMats = new();
        private readonly List<Color> actorBaseColors = new();
        private readonly List<Material> actorOriginals = new();
        private Vector3 actorBaseScale = Vector3.one;
        private float angle = 14, zoom = 1, startX;
        private bool spin, drag, hidden;
        private GameObject actor;
        private Animation player;
        private GUIStyle label;
        private float W,H;
        private bool Tall => Screen.height > Screen.width;
        private float Factor => Tall ? Screen.width/640f : Mathf.Min(Screen.width/1250f, Screen.height/700f);

        public Studio(Campaign campaign)
        {
            state = campaign;
            looks = (int[])state.looks.Clone();
            tints = (int[])state.accents.Clone();
            builds = (int[])state.builds.Clone();
            muscle = (int[])state.muscle.Clone();
            id = state.active;
            for (int i=0;i<photos.Length;i++)
                photos[i]=Resources.Load<Texture2D>("Portraits/"+Actors.Key(i));
            pivot = Child("Drehteller");
            camera = Child("Atelierkamera").gameObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.nearClipPlane = .05f;
            camera.farClipPlane = 32;
            camera.fieldOfView = 28;
            camera.allowMSAA = !state.lowQuality;
            camera.allowHDR = true;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            key = Lamp("Softbox",new Vector3(33,-32,0));
            edge = Lamp("Saum",new Vector3(21,143,0));
            fill = Lamp("Füllung",new Vector3(16,54,0));
            top = Lamp("Haarlicht",new Vector3(58,168,0));
            key.shadows = state.lowQuality ? LightShadows.None : LightShadows.Soft;
            key.shadowStrength = .72f;
            key.shadowBias = .03f;
            key.shadowNormalBias = .28f;
            previousSun = RenderSettings.sun;
            RenderSettings.sun = key;
            ConfigureCamera(camera, state.lowQuality);
            if (!state.lowQuality && GraphicsSettings.currentRenderPipeline) SetupPhotoVolume();
            LightScene();
            Stage();
            CreateBackdrop();
            Choose(id);
            Frame(true);
        }

        private Transform Child(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(room.transform,false);
            return t;
        }
        private Light Lamp(string name,Vector3 r)
        {
            var lamp=Child(name).gameObject.AddComponent<Light>();
            lamp.type=LightType.Directional;
            lamp.transform.localRotation=Quaternion.Euler(r);
            return lamp;
        }
        private void LightScene()
        {
            // Foto-Look: warmes Hauptlicht, dezenter Saum statt Neon-Flut,
            // Haarlicht von oben hinten trennt die Silhouette vom Hintergrund.
            key.color=light==2?new Color(.86f,.93f,1):new Color(1,.90f,.80f);
            key.intensity=Mathf.Lerp(1.32f,1.48f,realism);
            edge.color=light==1?new Color(1,.48f,.30f):new Color(.35f,.80f,1);
            edge.intensity=Mathf.Lerp(.81f,.58f,realism)*(darkStyle==2?1.38f:1f);
            fill.color=stage==0 && light==0?new Color(1,.55f,.68f):light==1?new Color(1,.66f,.52f):new Color(.62f,.75f,1);
            fill.intensity=Mathf.Lerp(.34f,.42f,realism);
            top.color=light==1?new Color(1,.78f,.60f):new Color(.92f,.97f,1);
            top.intensity=Mathf.Lerp(.50f,.62f,realism);
            camera.backgroundColor=light==1?new Color(.105f,.066f,.1f):new Color(.032f,.066f,.105f);
            Color ambient=light==2?new Color(.40f,.52f,.66f):new Color(.40f,.43f,.54f);
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=ambient;
            RenderSettings.ambientEquatorColor=ambient*.72f;
            RenderSettings.ambientGroundColor=ambient*.38f;
            RenderSettings.ambientIntensity=Mathf.Lerp(.78f,.62f,realism);
            RenderSettings.reflectionIntensity=1f;
        }

        // Studio-Volume per Reflection (keine harte URP-Typ-Abhaengigkeit):
        // Tiefenschaerfe auf den Char, dezente Farbgrade, Bloom, Vignette.
        // Wirkt nur, solange das Studio existiert (Kind von room).
        private void SetupPhotoVolume()
        {
            try
            {
                Type volumeType = Type.GetType(
                    "UnityEngine.Rendering.Volume, Unity.RenderPipelines.Core.Runtime");
                Type profileType = Type.GetType(
                    "UnityEngine.Rendering.VolumeProfile, Unity.RenderPipelines.Core.Runtime");
                if (volumeType == null || profileType == null) return;
                var host = Child("Foto-Volume").gameObject;
                photoVolume = host.AddComponent(volumeType);
                var profile = ScriptableObject.CreateInstance(profileType);
                profile.name = "AEGIS Studio Foto";
                SetMember(photoVolume, "profile", profile);
                SetMember(photoVolume, "isGlobal", true);
                SetMember(photoVolume, "priority", 10f);
                SetMember(photoVolume, "weight", 1f);
                MethodInfo add = profileType.GetMethod("Add", new[] { typeof(Type), typeof(bool) });
                if (add == null) return;
                depthOfField = AddOverride(add, profile,
                    "UnityEngine.Rendering.Universal.DepthOfField, Unity.RenderPipelines.Universal.Runtime");
                if (depthOfField != null)
                {
                    SetVolumeValue(depthOfField, "mode", 2); // URP: 0 Off, 1 Gaussian, 2 Bokeh
                    SetVolumeValue(depthOfField, "focusDistance", 4f);
                    SetVolumeValue(depthOfField, "aperture", 4f);
                    SetVolumeValue(depthOfField, "focalLength", 48f);
                    SetVolumeValue(depthOfField, "bladeCount", 7);
                    dofFocus = depthOfField.GetType().GetField("focusDistance");
                    dofAperture = depthOfField.GetType().GetField("aperture");
                }
                object color = AddOverride(add, profile,
                    "UnityEngine.Rendering.Universal.ColorAdjustments, Unity.RenderPipelines.Universal.Runtime");
                if (color != null)
                {
                    SetVolumeValue(color, "postExposure", .10f);
                    SetVolumeValue(color, "contrast", 7f);
                    SetVolumeValue(color, "saturation", 7f);
                }
                object bloom = AddOverride(add, profile,
                    "UnityEngine.Rendering.Universal.Bloom, Unity.RenderPipelines.Universal.Runtime");
                if (bloom != null)
                {
                    SetVolumeValue(bloom, "threshold", 1.05f);
                    SetVolumeValue(bloom, "intensity", .16f);
                    SetVolumeValue(bloom, "scatter", .6f);
                }
                object vignette = AddOverride(add, profile,
                    "UnityEngine.Rendering.Universal.Vignette, Unity.RenderPipelines.Universal.Runtime");
                if (vignette != null)
                {
                    SetVolumeValue(vignette, "intensity", .18f);
                    SetVolumeValue(vignette, "smoothness", .5f);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AEGIS] Studio-Foto-Volume nicht aktiv: " + e.Message);
            }
        }
        // AEGIS creates its cameras after scene load. Editor camera settings do not reach them.
        internal static void ConfigureCamera(Camera cam, bool low)
        {
            if (!GraphicsSettings.currentRenderPipeline) return;
            Type type = Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
            if (type == null) return;
            var data = cam.GetComponent(type) ?? cam.gameObject.AddComponent(type);
            cam.allowHDR = !low;
            cam.allowMSAA = false;
            SetMember(data, "renderPostProcessing", !low);
            SetMember(data, "antialiasing", low ? 0 : 2);
            if (!low) SetMember(data, "antialiasingQuality", 2);
        }

        private static object AddOverride(MethodInfo add, object profile, string typeName)
        {
            Type t = Type.GetType(typeName);
            return t == null ? null : add.Invoke(profile, new object[] { t, true });
        }
        private static void SetMember(object target, string name, object value)
        {
            if (target == null) return;
            Type t = target.GetType();
            PropertyInfo prop = t.GetProperty(name);
            if (prop != null && prop.CanWrite)
            {
                object v = prop.PropertyType.IsEnum
                    ? Enum.ToObject(prop.PropertyType, value) : value;
                prop.SetValue(target, v);
                return;
            }
            FieldInfo field = t.GetField(name);
            if (field != null)
            {
                object v = field.FieldType.IsEnum
                    ? Enum.ToObject(field.FieldType, value) : value;
                field.SetValue(target, v);
            }
        }
        private static void SetVolumeValue(object component, string fieldName, object value)
        {
            FieldInfo field = component.GetType().GetField(fieldName);
            object param = field?.GetValue(component);
            if (param == null) return;
            SetMember(param, "overrideState", true);
            PropertyInfo valueProp = param.GetType().GetProperty("value");
            if (valueProp != null && valueProp.CanWrite)
            {
                object v = valueProp.PropertyType.IsEnum
                    ? Enum.ToObject(valueProp.PropertyType, value) : value;
                valueProp.SetValue(param, v);
            }
        }
        private void UpdatePhotoFocus(float distance)
        {
            if (depthOfField == null) return;
            float focus = Mathf.Max(.3f, distance);
            float aperture = Mathf.Lerp(7.1f, 4.8f, realism) + (shot == 0 ? 2f : 0f);
            if (Mathf.Abs(focus - cachedFocus) < .002f && Mathf.Abs(aperture - cachedAperture) < .01f) return;
            cachedFocus = focus;
            cachedAperture = aperture;
            SetMember(dofFocus?.GetValue(depthOfField), "value", focus);
            SetMember(dofAperture?.GetValue(depthOfField), "value", aperture);
        }
        private Material Finish(Color c, float metal=0, float emission=0, float smooth=.46f)
        {
            Shader shader=GraphicsSettings.currentRenderPipeline
                ? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")
                : Shader.Find("Standard");
            var mat=new Material(shader) {color=c};
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor",c);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic",metal);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness",smooth);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness",smooth);
            if (emission>0) {mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",c*emission);}
            paint.Add(mat);
            return mat;
        }
        private void Part(PrimitiveType kind,Vector3 p,Vector3 size,Material finish,float tilt=0)
        {
            var part=GameObject.CreatePrimitive(kind);
            part.transform.SetParent(atelier ? atelier : room.transform,false);
            part.transform.localPosition=p;
            part.transform.localScale=size;
            part.transform.localRotation=Quaternion.Euler(0,0,tilt);
            Object.Destroy(part.GetComponent<Collider>());
            part.GetComponent<Renderer>().sharedMaterial=finish;
        }
        private void Hoop(float radius,float y,float depth,Material mat,float width,bool flat)
        {
            var ring=Child("Lichtring").gameObject.AddComponent<LineRenderer>();
            if (atelier) ring.transform.SetParent(atelier,false);
            ring.sharedMaterial=mat;
            ring.shadowCastingMode=ShadowCastingMode.Off;
            ring.useWorldSpace=false;
            ring.startWidth=ring.endWidth=width;
            ring.loop=true;
            ring.positionCount=144;
            for(int i=0;i<144;i++)
            {
                float a=i*Mathf.PI/72, q=radius*Mathf.Sin(a);
                ring.SetPosition(i,new(radius*Mathf.Cos(a),flat?y:y+q,flat?q:depth));
            }
        }
        private void Stage()
        {
            Material graphite=Finish(new(.105f,.147f,.22f),.5f,0,.58f);
            Material steel=Finish(new(.22f,.33f,.43f),.72f,0,.7f);
            Material glow=Finish(new(.2f,.78f,.87f),.1f,1.35f);
            Material copper=Finish(new(.92f,.52f,.26f),.4f,.78f);
            Part(PrimitiveType.Cylinder,new(0,-.076f,0),new(2.36f,.076f,2.36f),graphite);
            Part(PrimitiveType.Cylinder,new(0,-.22f,0),new(18,.065f,18),steel);
            Hoop(1.09f,.003f,0,glow,.008f,true);
            Hoop(.96f,.003f,0,steel,.016f,true);
            atelier=Child("Atelier");
            Hoop(1.18f,1.21f,1.34f,steel,.056f,false);
            Hoop(1.12f,1.21f,1.31f,glow,.009f,false);
            for (int s=-1;s<=1;s+=2)
            {
                for (int i=0;i<5;i++)
                {
                    float x=s*(1.68f+.48f*i);
                    Part(PrimitiveType.Cube,new(x,1.6f,2.3f),new(.43f,4.7f,.42f),graphite,-s*13);
                    Part(PrimitiveType.Cube,new(x-s*.2f,1.6f,2.06f),new(.013f,4.45f,.014f),i==0?glow:steel,-s*13);
                }
                for(int i=0;i<8;i++)
                    Part(PrimitiveType.Cube,new(s*(1.63f+.066f*i),.38f,1.3f),new(.033f,.066f,.015f),copper,-28);
            }
        }

        private void CreateBackdrop()
        {
            var panel=GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(panel.GetComponent<Collider>());
            skyline=panel.transform;
            skyline.SetParent(room.transform,false);
            var skylineMaterial=new Material(Resources.Load<Shader>("Aegis/Skyline"));
            Texture2D neon=Resources.Load<Texture2D>("Aegis/Neon");
            if (neon) { neon.anisoLevel=8; neon.filterMode=FilterMode.Trilinear; }
            skylineMaterial.mainTexture=neon;
            if (skylineMaterial.HasProperty("_Brightness"))
                skylineMaterial.SetFloat("_Brightness",.8f);
            paint.Add(skylineMaterial);
            var surface=panel.GetComponent<MeshRenderer>();
            surface.sharedMaterial=skylineMaterial;
            surface.shadowCastingMode=ShadowCastingMode.Off;
            atelier.gameObject.SetActive(false);

            GameObject prefab=Resources.Load<GameObject>("Kulisse/Studio");
            if (!prefab) return;
            local=Child("Eigene Kulisse");
            Object.Instantiate(prefab,local,false);
            var renderers=local.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length==0) {local.gameObject.SetActive(false);local=null;return;}
            Bounds b=renderers[0].bounds;
            foreach(var r in renderers) b.Encapsulate(r.bounds);
            float s=11/Mathf.Max(.01f,Mathf.Max(b.size.x,b.size.z));
            local.localScale=Vector3.one*s;
            local.localPosition=new Vector3(-b.center.x*s,1.2f-b.center.y*s,1.55f-b.min.z*s);
            local.gameObject.SetActive(false);
        }
        private void NextStage()
        {
            stage=(stage+1)%(local?3:2);
            skyline.gameObject.SetActive(stage!=1);
            atelier.gameObject.SetActive(stage==1);
            if (local) local.gameObject.SetActive(stage==2);
            LightScene();
        }

#if UNITY_EDITOR
        internal void ReviewPose(int index, int outfit, int framing, float blend)
        {
            ResetView();
            hidden = true;
            looks[index] = outfit;
            shot = framing;
            realism = blend;
            Choose(index);
            if (!actor || !leftEye || !rightEye || looks[index] != outfit)
                throw new InvalidOperationException("Modell oder Augen fehlen: " + Actors.Key(index));
            Frame(true);
            foreach (Transform eye in new[] {leftEye, rightEye})
            {
                Vector3 v = camera.WorldToViewportPoint(eye.position);
                if (!(v.z > camera.nearClipPlane && v.x > 0 && v.x < 1 && v.y > 0 && v.y < 1))
                    throw new InvalidOperationException("Augen außerhalb des Bilds: " + Actors.Key(index));
            }
            if (!actorMats.Exists(m => m.HasProperty("_EyePart") && m.GetFloat("_EyePart") == 1f))
                throw new InvalidOperationException("Iris-Material fehlt: " + Actors.Key(index));
        }
#endif
        private void Choose(int index)
        {
            id=(index+Campaign.Team.Length)%Campaign.Team.Length;
            if(!Actors.Available(id,looks[id])) looks[id]=0;
            move=looks[id]==1?1:0;
            Load();
        }
        private void Load()
        {
            if(actor) {actor.SetActive(false); Object.Destroy(actor);}
            actor=Actors.Create(pivot,id,looks[id],tints[id],builds[id],muscle[id]);
            leftEye = rightEye = null;
            if (actor)
                foreach (var bone in actor.GetComponentsInChildren<Transform>(true))
                {
                    if (bone.name == "eye.L") leftEye = bone;
                    if (bone.name == "eye.R") rightEye = bone;
                }
            CloneActorMaterials();
            if (actor) actorBaseScale=actor.transform.localScale;
            ApplyLook();
            player=actor?actor.GetComponentInChildren<Animation>():null;
            if(!Actors.Play(player,moves[move],true)) {move=0;Actors.Play(player,moves[move],true);}
        }

        private void CloneActorMaterials()
        {
            foreach (var m in actorMats) Object.Destroy(m);
            actorMats.Clear(); actorBaseColors.Clear(); actorOriginals.Clear();
            if (!actor) return;
            var clones = new Dictionary<Material,Material>();
            foreach (var renderer in actor.GetComponentsInChildren<Renderer>())
            {
                Material[] slots = renderer.sharedMaterials;
                for (int i=0;i<slots.Length;i++)
                {
                    if (!slots[i]) continue;
                    if (!clones.TryGetValue(slots[i], out Material clone))
                    {
                        clone = new Material(slots[i]);
                        clones[slots[i]] = clone;
                        actorMats.Add(clone);
                        actorOriginals.Add(slots[i]);
                        actorBaseColors.Add(clone.HasProperty("_BaseColor")
                            ? clone.GetColor("_BaseColor") : clone.color);
                    }
                    slots[i] = clone;
                }
                renderer.sharedMaterials = slots;
            }
        }
        private static void SetF(Material m,string prop,float v)
        { if (m.HasProperty(prop)) m.SetFloat(prop,v); }
        private void ApplyLook()
        {
            if (!actor) return;
            // Proportionen nur dezent: realistischer = schmaler/hoeher.
            // Echte Proportionen brauchen neue Modelle (docs/ANIME_HQ_DE.md).
            actor.transform.localScale = new Vector3(
                actorBaseScale.x*(1f-.035f*realism),
                actorBaseScale.y*(1f+.02f*realism),
                actorBaseScale.z*(1f-.035f*realism));
            camera.fieldOfView = Mathf.Lerp(28f,23f,realism);
            Color accent = CharAccents[Mathf.Clamp(id,0,CharAccents.Length-1)];
            for (int i=0;i<actorMats.Count;i++)
            {
                Material m = actorMats[i];
                if (actorOriginals[i]) m.CopyPropertiesFromMaterial(actorOriginals[i]);
                Color baseColor = actorBaseColors[i];
                float type = m.HasProperty("_SurfaceType") ? m.GetFloat("_SurfaceType") : 0;
                bool skin = type > .5f && type < 1.5f;
                bool hair = type > 1.5f && type < 2.5f;
                bool eye = type > 3.5f && type < 4.5f;
                // After-Dark-Varianten: Material/Farbe, keine Nacktheit.
                // Vorhandene After-Dark-Modelle bleiben ueber die Outfit-
                // Buttons ("After Dark") waehlbar, wo vorhanden.
                Color c = baseColor;
                if (darkStyle == 1 && !skin && !eye)
                    c = Color.Lerp(baseColor, new Color(.03f,.04f,.06f), hair ? .35f : .78f);
                else if (darkStyle == 2 && !skin && !eye)
                    c = Color.Lerp(baseColor, new Color(.05f,.07f,.12f), hair ? .25f : .62f);
                else if (darkStyle == 3 && !skin && !eye && !hair)
                    c = Color.Lerp(baseColor, new Color(.30f,.06f,.11f), .55f);
                m.color = c;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                // Realismus-Regler: weicheres Licht statt Cel-Stufen,
                // mehr Wrap/SSS/Detail/Umgebung, weniger Rim.
                SetF(m,"_CelBlend", Mathf.Lerp(.78f,.16f,realism));
                SetF(m,"_Wrap", Mathf.Lerp(skin?.55f:.3f, skin?.85f:.55f, realism));
                SetF(m,"_SssStrength", skin ? Mathf.Lerp(.65f,1.05f,realism) : 0);
                SetF(m,"_DetailStrength", eye ? 0 : skin ? Mathf.Lerp(.10f,.26f,realism) : Mathf.Lerp(.55f,.9f,realism));
                SetF(m,"_EnvStrength", Mathf.Lerp(.45f,.85f,realism));
                SetF(m,"_RimStrength", eye ? 0 : skin ? .08f : darkStyle==2 ? .45f
                    : Mathf.Lerp(hair?.30f:.18f, hair?.16f:.08f, realism));
                if (m.HasProperty("_RimColor"))
                    m.SetColor("_RimColor", darkStyle==2 ? accent : new Color(.45f,.75f,.85f));
                if (m.HasProperty("_AccentColor")) m.SetColor("_AccentColor", accent);
                SetF(m,"_AccentStrength", darkStyle==0 ? .18f : .3f);
                SetF(m,"_EmissiveStrength", darkStyle==2 && !skin && !hair && !eye ? .14f : 0);
                if (darkStyle == 1 && !skin && !hair && !eye)
                { SetF(m,"_Smoothness",.62f); SetF(m,"_SurfaceType",5); }
                if (darkStyle == 3 && !skin && !hair && !eye)
                { SetF(m,"_Smoothness",.34f); SetF(m,"_SheenStrength",.6f); }
            }
            LightScene();
        }
        private void NextClip()
        {
            for(int i=0;i<moves.Length;i++)
            {
                move=(move+1)%moves.Length;
                if(Actors.Play(player,moves[move])) return;
            }
        }
        public void Apply()
        {
            state.looks=looks; state.accents=tints; state.builds=builds; state.muscle=muscle;
            state.active=id; state.squad[id]=true;
        }
        private void Frame(bool now)
        {
            pivot.localRotation = Quaternion.Euler(0,180+angle,0);
            float h = Actors.Heights[id] * (1f + .02f * realism);
            bool tracked = leftEye && rightEye;
            Vector3 eyes = tracked ? (leftEye.position + rightEye.position) * .5f : pivot.position + Vector3.up * (.905f*h);
            float frameHeight = h * (shot == 0 ? 1.21f : shot == 1 ? .75f : .385f);
            float factor = Tall && !hidden ? Mathf.Max(1.48f,1.0f/(camera.aspect*1.14f)) : 1f;
            // Keep the framing stable when changing the lens with the realism slider.
            float distance = frameHeight * zoom * factor / (2f * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f));
            float posY = shot == 0 ? h*.50f : shot == 1 ? h*.71f : eyes.y - .030f*h;
            if (Tall && !hidden) posY -= frameHeight * .17f;
            Vector3 at = new(0,posY,-distance);
            camera.transform.position=Vector3.Lerp(camera.transform.position,at,now?1:1-Mathf.Exp(-11*Time.unscaledDeltaTime));
            Vector3 eye=camera.transform.position;
            float height=(15f-eye.z)*2*Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f)*Mathf.Max(1f,camera.aspect*.5f);
            skyline.localPosition=new Vector3(0,eye.y,15);
            skyline.localScale=new Vector3(2*height,height,1);
            // Depth of field uses camera-space depth, including during zoom transitions.
            UpdatePhotoFocus(Vector3.Dot(eyes-eye,camera.transform.forward));
        }
        private void ResetView(){shot=0;angle=14;spin=false;zoom=1;}
        public void Tick()
        {
            if(Input.GetKeyDown(KeyCode.LeftArrow)) Choose(id-1);
            if(Input.GetKeyDown(KeyCode.RightArrow)) Choose(id+1);
            if(Input.GetKeyDown(KeyCode.Space)) NextClip();
            if(Input.GetKeyDown(KeyCode.R)) ResetView();
            if(Input.GetKeyDown(KeyCode.Tab)) hidden=!hidden;
            float px=Input.mousePosition.x/Screen.width, py=Input.mousePosition.y/Screen.height;
            if(Input.GetMouseButtonDown(0)&& (hidden || (Tall ? py>.37f && py<.9f : px>.265f && px<.75f && py>.16f)))
            {drag=true;startX=Input.mousePosition.x;spin=false;}
            if(!Input.GetMouseButton(0)) drag=false;
            if(drag){angle+=(startX-Input.mousePosition.x)*.34f/Factor;startX=Input.mousePosition.x;}
            zoom=Mathf.Clamp(zoom-Input.mouseScrollDelta.y*.075f,.67f,1.42f);
            if(spin) angle+=Time.unscaledDeltaTime*24;
            Frame(false);
        }

        private void Panel(Rect r,Color color) => AegisUiTheme.Fill(r,color);
        private void Text(Rect r,string value,int size,Color c,TextAnchor anchor=TextAnchor.MiddleLeft)
            => AegisUiTheme.Text(r,value,size,c,anchor==TextAnchor.MiddleCenter);
        private bool Button(Rect r,string value,bool selected=false)
            => AegisUiTheme.Key(r,value,Ice,selected,17);
        private void Adjust(int step)
        {
            builds[id]=Mathf.Clamp(builds[id]+step,-8,12);
            Load();
        }
        public int Draw()
        {
            label??=new GUIStyle(GUI.skin.label);
            float scale=Factor;
            W=Screen.width/scale;H=Screen.height/scale;
            Matrix4x4 old=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            int result=0;
            if(hidden)
            {
                if(Button(new Rect(W-115,20,90,35),"Menü")) hidden=false;
                GUI.matrix=old; return 0;
            }
            Panel(new Rect(0,0,W,68),new Color(.02f,.045f,.076f,.95f));
            Text(new Rect(28,0,170,67),"A E G I S",28,Ice);
            if(!Tall) Text(new Rect(193,0,420,67),"PROJECT AEGIS    /    CHARAKTERSTUDIO",15,Ink);
            if(Button(new Rect(Tall?143:W-567,14,Tall?103:176,40),stage==0?"Neon":stage==1?"Atelier":"Eigene")) NextStage();
            if(Button(new Rect(W-383,14,100,40),"Foto")) hidden=true;
            if(Button(new Rect(W-276,14,110,40),"Zurück")) result=-1;
            if(Button(new Rect(W-159,14,136,40),"Ins Team",true)) result=1;
            // Realismus + After Dark als eigene Leiste unter der Kopfzeile.
            float barX = Tall ? 16 : W-388;
            Panel(new Rect(barX,76,372,88),new Color(.018f,.047f,.079f,.89f));
            Text(new Rect(barX+12,80,220,24),"ANIME  ↔  REALISTISCHER",14,Ice);
            Text(new Rect(barX+300,80,60,24),Mathf.RoundToInt(realism*100)+" %",14,Ink,TextAnchor.MiddleCenter);
            float newRealism = GUI.HorizontalSlider(new Rect(barX+12,108,348,20),realism,0,1);
            if (Mathf.Abs(newRealism-realism) > .005f) { realism=newRealism; ApplyLook(); }
            if (Button(new Rect(barX+12,128,220,32),"After Dark: "+DarkStyles[darkStyle],darkStyle>0))
            { darkStyle=(darkStyle+1)%DarkStyles.Length; ApplyLook(); }
            if (Button(new Rect(barX+240,128,120,32),realism>.5f?"Anime":"Realistisch"))
            { realism=realism>.5f?0:.78f; ApplyLook(); }
            float y=Tall?H-404:Mathf.Max(110,H*.5f-210);
            float x=Tall?19:36;
            Panel(new Rect(x-12,y-8,292,276),new Color(.018f,.047f,.079f,.89f));
            Text(new Rect(x,y,270,24),"0"+(id+1)+"   /   "+Campaign.Roles[id].ToUpperInvariant(),16,Ice);
            Text(new Rect(x,y+21,280,62),Campaign.Team[id].ToUpperInvariant(),46,Ink);
            Text(new Rect(x,y+83,270,28),Mathf.RoundToInt(Actors.Heights[id]*100)+" cm    ·    "+Actors.Outfits[looks[id]],17,Ink);
            for(int i=0;i<4;i++) if(Actors.Available(id,i) && Button(new Rect(x+i%2*135,y+122+i/2*47,129,41),Actors.Outfits[i],looks[id]==i))
            {looks[id]=i; Choose(id);}
            if(looks[id]<2)
                for(int i=0;i<Actors.Colors.Length;i++)
                {
                    Rect r=new(x+i*54,y+225,45,24);
                    Panel(r,Actors.Colors[i]); if(tints[id]==i) Panel(new Rect(r.x,r.y+28,45,3),Ice);
                    if(GUI.Button(r,GUIContent.none,GUIStyle.none)){tints[id]=i;Load();}
                }
            x=W-(Tall?307:300);
            Panel(new Rect(x-12,y-8,272,276),new Color(.018f,.047f,.079f,.89f));
            Text(new Rect(x,y,245,24),"INSZENIERUNG",16,Ice);
            if(Button(new Rect(x,y+33,247,40),"Kamera   /   "+shots[shot])) {shot=(shot+1)%3;zoom=1;}
            if(Button(new Rect(x,y+80,247,40),"Licht   /   "+lights[light])) {light=(light+1)%3;LightScene();}
            if(player && Button(new Rect(x,y+127,153,40),moves[move])) NextClip();
            if(Button(new Rect(x+160,y+127,87,40),spin?"Stopp":"360°",spin)) spin=!spin;
            if(looks[id]<2)
            {
                if(Button(new Rect(x,y+176,42,38),"-")) Adjust(-2);
                Text(new Rect(x+43,y+176,161,39),"Körper   "+(100+builds[id])+" %",16,Ink,TextAnchor.MiddleCenter);
                if(Button(new Rect(x+205,y+176,42,38),"+")) Adjust(2);
            }
            if(looks[id]==1)
            {
                Text(new Rect(x,y+220,127,40),"Muskeln  "+muscle[id]+" %",16,Ice);
                int number=Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(x+128,y+233,118,20),muscle[id],0,100));
                if(number!=muscle[id]) {muscle[id]=number; Actors.SetMuscle(actor,number);}
            }
            else if(Button(new Rect(x,y+222,247,37),"Ansicht zurücksetzen")) ResetView();
            float cell=Mathf.Min((W-28)/8f,128), x0=(W-cell*8f)*.5f;
            for(int i=0;i<8;i++)
            {
                Rect rect=new(x0+i*cell,H-112,cell-4,98);
                Panel(rect,i==id?new Color(.11f,.26f,.31f):Tint);
                if(photos[i]) GUI.DrawTexture(new Rect(rect.x,rect.y,rect.width,67),photos[i],ScaleMode.ScaleAndCrop);
                Panel(new Rect(rect.x,rect.y,rect.width,3),i==id?Ice:Tint);
                Text(new Rect(rect.x,rect.y+67,rect.width,31),Campaign.Team[i],Tall?14:17,i==id?Ice:Ink,TextAnchor.MiddleCenter);
                if(GUI.Button(rect,GUIContent.none,GUIStyle.none)) Choose(i);
            }
            GUI.matrix=old;
            return result;
        }
        public void Dispose()
        {
            if (RenderSettings.sun == key) RenderSettings.sun = previousSun;
            room.SetActive(false);
            Object.Destroy(room);
            foreach(var mat in paint) Object.Destroy(mat);
            foreach(var mat in actorMats) Object.Destroy(mat);
        }
    }
}
