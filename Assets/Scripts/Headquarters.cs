using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace DeadWorld
{
    // A separate orthographic construction view. Only its own camera is active here.
    internal sealed class Headquarters
    {
        private readonly Transform tile=new GameObject("Gefechtsstand Nord").transform;
        private readonly Transform[] structures=new Transform[7];
        private readonly Dictionary<(Color,Vector2),Material> palette=new();
        private readonly Campaign state;
        private readonly Camera camera;
        private readonly Color steel=new(.22f,.31f,.42f),wall=new(.64f,.71f,.76f),trim=new(.93f,.52f,.14f),
            light=new(.25f,.94f,1),glass=new(.04f,.19f,.29f),asphalt=new(.105f,.16f,.2f);
        private readonly bool oldFog;
        private float angle;
        private static Vector3 Plot(int i)=>i==6?Vector3.zero:new Vector3((i%3-1)*7.6f,0,i<3?6:-6);
        public Vector2 Label(int i)
        {
            Vector3 p=camera.WorldToViewportPoint(Plot(i)+new Vector3(0,0,-1.98f));
            return new Vector2(908*p.x,62+(1-p.y)*598);
        }
        public void Angle(int d)
        {
            angle=Mathf.Clamp(angle+10*d,-20,20);
            camera.transform.position=Quaternion.Euler(0,angle,0)*new Vector3(0,24,-19);
            camera.transform.LookAt(new Vector3(0,.64f,0));
            camera.orthographicSize=Mathf.Max(10.25f,14.4f/camera.aspect);
        }
        public Headquarters(Campaign state)
        {
            this.state=state;
            oldFog=RenderSettings.fog;
            RenderSettings.fog=false;
            camera=new GameObject("Bauansicht").AddComponent<Camera>();
            camera.transform.SetParent(tile,false);
            Studio.ConfigureCamera(camera, state.lowQuality);
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.orthographic=true;
            camera.rect=new Rect(0,60/720f,908/1280f,598/720f);
            camera.backgroundColor=asphalt;
            Angle(0);
            var sun=new GameObject("Morgenlicht").AddComponent<Light>();
            sun.transform.SetParent(tile,false);
            sun.transform.rotation=Quaternion.Euler(47,-38,0);
            sun.type=LightType.Directional;
            sun.shadows=state.lowQuality?LightShadows.None:LightShadows.Soft;
            sun.intensity=1.22f;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.42f,.5f,.62f);
            RenderSettings.ambientEquatorColor=new Color(.3f,.36f,.44f);
            RenderSettings.ambientGroundColor=new Color(.14f,.16f,.19f);
            RenderSettings.ambientIntensity=.9f;
            Box(tile,0,-.21f,0,85,.36f,85,new(.12f,.205f,.215f));
            Box(tile,0,-.12f,0,24,.24f,18,asphalt);
            for(int s=-1;s<=1;s+=2)
            {
                Box(tile,s*11.7f,.28f,0,.24f,.56f,18,steel);
                Box(tile,0,.27f,s*8.94f,23.5f,.54f,.27f,steel);
                Box(tile,s*3.82f,.02f,0,1.56f,.05f,17.6f,steel);
                Box(tile,0,.02f,s*3,23.2f,.05f,1.22f,steel);
                for(int n=-7;n<=7;n++)
                    Box(tile,n*1.39f,.055f,s*3,.72f,.02f,.068f,trim);
                for(int n=-3;n<=3;n++)
                {
                    Box(tile,s*11.66f,.49f,n*2.83f,.43f,1,.43f,wall);
                    Box(tile,s*11.66f,1.04f,n*2.83f,.43f,.12f,.43f,light);
                }
                for(int n=0;n<10;n++)
                {
                    float r=2.3f+Mathf.Sin(n+3*s);
                    Box(tile,s*(13.6f+n%3),.15f,n*2.9f-13,r,r*1.68f,r,new(.12f,.27f,.24f),PrimitiveType.Sphere);
                }
            }
            for(int i=0;i<7;i++)Refresh(i);
            AegisWorld.AegisWorldSpawner.DecorateHeadquarters(tile);
        }
        private Transform Box(Transform host,float x,float y,float z,float w,float h,float d,Color c,PrimitiveType type=PrimitiveType.Cube)
        {
            var obj=GameObject.CreatePrimitive(type);
            obj.GetComponent<Collider>().enabled=false;
            var t=obj.transform;
            t.SetParent(host,false);
            t.localPosition=new(x,y,z);
            t.localScale=new(w,h,d);
            string set = c == asphalt ? "Asphalt" : c == wall ? "Concrete" : c == steel ? "Metal" :
                (c.r < .2f && c.g > .2f && c.b < .3f) ? "Ground" : null;
            // Keep the material scale proportional to the longest visible face.
            Vector2 tileSize = set == null ? Vector2.one : new Vector2(
                Mathf.Max(1f, Mathf.Round(w / 2.5f)),
                Mathf.Max(1f, Mathf.Round(Mathf.Max(h,d) / 2.5f)));
            if(!palette.TryGetValue((c,tileSize),out var m))
            {
                Shader shader=GraphicsSettings.currentRenderPipeline
                    ? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")
                    : Shader.Find("Standard");
                m=new Material(shader){color=c};
                if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);
                if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.35f);
                if(c==light||c==trim){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*.68f);}
                if (set != null)
                {
                    string path = "AEGIS_Textures/" + set;
                    var albedo = Resources.Load<Texture2D>(path + "_Albedo");
                    var normal = Resources.Load<Texture2D>(path + "_Normal");
                    var mask = Resources.Load<Texture2D>(path + "_MetallicSmoothness");
                    if (albedo)
                    {
                        Color tint = Color.Lerp(Color.white,c,.35f);
                        m.color = tint;
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor",tint);
                        m.mainTexture = albedo;
                        m.mainTextureScale = tileSize;
                    }
                    if (normal && m.HasProperty("_BumpMap"))
                    {
                        m.SetTexture("_BumpMap", normal);
                        m.SetFloat("_BumpScale", .55f);
                        m.EnableKeyword("_NORMALMAP");
                    }
                    if (mask && m.HasProperty("_MetallicGlossMap"))
                    {
                        m.SetTexture("_MetallicGlossMap", mask);
                        m.EnableKeyword(GraphicsSettings.currentRenderPipeline ? "_METALLICSPECGLOSSMAP" : "_METALLICGLOSSMAP");
                        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", c == steel ? .86f : .63f);
                    }
                }
                palette.Add((c,tileSize),m);
            }
            obj.GetComponent<Renderer>().sharedMaterial=m;
            return t;
        }
        public void Refresh(int i)
        {
            if(structures[i]){structures[i].gameObject.SetActive(false);Object.Destroy(structures[i].gameObject);}
            int kind=i==6?6:state.plots[i]-1, lv=i==6?state.command:state.ranks[i];
            var t=structures[i]=new GameObject("Baufeld "+(i+1)).transform;
            t.SetParent(tile,false);
            t.localPosition=Plot(i);
            Box(t,0,.07f,0,5.94f,.14f,4.52f,steel);
            for(int s=-1;s<=1;s+=2)
            {
                Box(t,0,.155f,2.1f*s,5.8f,.04f,.073f,lv==0?wall:light);
                Box(t,2.83f*s,.155f,0,.073f,.04f,4.26f,lv==0?wall:light);
            }
            if(lv==0)
            {
                Box(t,0,.17f,0,1.38f,.06f,.24f,wall);
                Box(t,0,.17f,0,.24f,.06f,1.38f,wall);
                return;
            }
            float y=1.14f+lv*.28f;
            Color accent=kind==1?new(.24f,.6f,.37f):kind==2?new(.83f,.12f,.18f):kind==4||kind==6?light:trim;
            Box(t,0,y/2,0,4.55f,y,3.08f,kind==1?glass:wall);
            Box(t,0,y-.37f,0,4.64f,.38f,3.18f,glass);
            Box(t,0,y,0,4.79f,.18f,3.29f,steel);
            Box(t,0,y+.112f,-1.54f,4.4f,.08f,.1f,accent);
            for(int j=0;j<lv;j++)Box(t,-2+j*.37f,y+.13f,1.34f,.23f,.16f,.27f,light);
            for(int s=-1;s<=1;s+=2)Box(t,s*2.21f,y*.5f,-1.55f,.19f,y,.17f,steel);
            if (kind!=0 && kind!=3)
                AegisWorld.AegisModels.Add(t,"entry",new Vector3(0,.15f,-1.575f),180).localScale = new Vector3(.65f,y*.35f,.48f);
            if (kind==6 || kind==4)
                AegisWorld.AegisModels.Add(t,"vent",new Vector3(1.76f,y+.09f,-.36f)).localScale=Vector3.one*.67f;
            if(kind==0||kind==3)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    Box(t,s*1.05f,y*.38f,-1.58f,1.68f,y*.69f,.12f,asphalt);
                    for(int j=0;j<3;j++)Box(t,s*1.05f,.37f+j*.19f,-1.65f,1.58f,.064f,.08f,steel);
                    if(kind==0)
                    {
                        Box(t,s*1.54f,y+.7f,.53f,.52f,.85f,.52f,steel,PrimitiveType.Cylinder);
                        Box(t,s*1.54f,y+1.35f,.53f,.55f,.09f,.55f,trim,PrimitiveType.Cylinder);
                    }
                }
                if(kind==3)for(int j=0;j<3;j++)
                    AegisWorld.AegisModels.Add(t,"solar",new Vector3(-1.48f+1.5f*j,y+.09f,0),90);
            }
            if(kind==1)for(int j=0;j<4;j++)
            {
                Box(t,-1.63f+j*1.09f,y,0,1.02f,.87f,2.56f,accent,PrimitiveType.Cylinder).localRotation=Quaternion.Euler(90,0,0);
            }
            if(kind==2)
            {
                Box(t,0,y+.13f,0,.56f,.12f,2.06f,accent);
                Box(t,0,y+.13f,0,2.06f,.12f,.56f,accent);
            }
            if(kind==4||kind==6)
            {
                Box(t,0,y+.28f,0,2.41f,.59f,1.86f,glass);
                Box(t,0,y+.63f,0,2.67f,.14f,2.02f,wall);
                Box(t,0,y+.77f,0,1.66f,1.66f,1.66f,kind==6?wall:light,PrimitiveType.Sphere);
                Box(t,-1.72f,y+.92f,.62f,.095f,1.96f,.095f,steel);
                Box(t,-1.72f,y+1.96f,.62f,.17f,.17f,.17f,trim);
            }
            if(kind==5)for(int s=-1;s<=1;s+=2)
            {
                Box(t,1.07f*s,y+.68f,0,1.22f,.67f,1.22f,steel,PrimitiveType.Cylinder);
                for(int j=0;j<3;j++)Box(t,1.07f*s,y+.4f+j*.41f,0,1.32f,.067f,1.32f,light,PrimitiveType.Cylinder);
            }
        }
        public void Dispose()
        {
            RenderSettings.fog=oldFog;
            tile.gameObject.SetActive(false);
            Object.Destroy(tile.gameObject);
            foreach(var m in palette.Values)Object.Destroy(m);
        }
    }
}
