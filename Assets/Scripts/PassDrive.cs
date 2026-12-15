using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace DeadWorld
{
    // Self-contained practice circuit. Longitude follows the mountain road.
    internal sealed class PassDrive
    {
        private readonly GameObject route = new("Nordpass");
        private readonly Camera camera;
        private readonly Material sky;
        private readonly Transform[] cars = new Transform[4];
        private readonly List<Transform>[] tires = {new(),new(),new(),new()};
        private readonly AegisWorld.AegisPassCarFx[] carFx = new AegisWorld.AegisPassCarFx[4];
        private readonly Dictionary<Color,Material> paint = new();
        private readonly Mesh ground;
        private const float Radius = 48;
        private const float Loop = Radius*Mathf.PI*2;
        private float path, lateral, speed, steering, roll;
        private readonly Color snow=new(.75f,.84f,.91f), glass=new(.08f,.18f,.25f);
        public int Current {get;private set;}
        public float Kmh=>Mathf.Abs(speed)*3.6f;
        public float Height=>cars[Current].position.y;
        public static readonly string[] Names={"Lynx","Atlas","Falke","Boreas"};
        private static readonly float[] Caps={21,16,30,19};
        private static readonly float[] Acceleration={6,4,8,5};
        private readonly float boost;
        public string Name=>Names[Current];
        public int Laps=>Mathf.Max(0,Mathf.FloorToInt(path/Loop));
        public float Progress=>Mathf.Repeat(path,Loop)/Loop;
        private static Vector3 Road(float distance,float offset)
        {
            float a=distance/Radius;
            float radius=Radius+offset;
            return new Vector3(Mathf.Cos(a)*radius,9.5f*(1-Mathf.Cos(a)),Mathf.Sin(a)*radius);
        }
        private Material Surface(Color color)
        {
            if(paint.TryGetValue(color,out var mat))return mat;
            Shader shader=GraphicsSettings.currentRenderPipeline
                ? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")
                : Shader.Find("Standard");
            mat=new Material(shader){color=color};
            if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",color);
            if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",.4f);
            paint.Add(color,mat);
            return mat;
        }
        private Transform Prop(Transform parent,Vector3 position,Vector3 scale,Color color,PrimitiveType shape=PrimitiveType.Cube)
        {
            var item=GameObject.CreatePrimitive(shape);
            item.transform.SetParent(parent,false);
            item.transform.localPosition=position;
            item.transform.localScale=scale;
            item.GetComponent<Collider>().enabled=false;
            item.GetComponent<Renderer>().sharedMaterial=Surface(color);
            return item.transform;
        }
        public PassDrive(int garage)
        {
            boost=1+garage*.05f;
            camera = new GameObject("Verfolger").AddComponent<Camera>();
            camera.transform.SetParent(route.transform);
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new(.44f,.67f,.83f);
            camera.farClipPlane=270;
            camera.fieldOfView=57;
            Studio.ConfigureCamera(camera,false);
            var sun=new GameObject("Passlicht").AddComponent<Light>();
            sun.type=LightType.Directional;
            sun.shadows=LightShadows.Soft;
            sun.transform.SetParent(route.transform,false);
            sun.transform.rotation=Quaternion.Euler(49,33,0);
            sun.intensity=1.1f;
            sky = AegisWorld.AegisModels.Sky(camera);
            sky.SetColor("_TopColor",new Color(.23f,.46f,.72f));
            sky.SetColor("_HorizonColor",new Color(.68f,.78f,.88f));
            sky.SetFloat("_Cover",.53f);
            sky.SetVector("_SunDirection",-sun.transform.forward);
            ground=BuildRoad();
            AegisWorld.AegisNordpassLandscape.Decorate(route.transform,camera,Road,Loop);
            for(int i=0;i<cars.Length;i++)BuildCar(i);
            Select(0);
        }
        private Mesh BuildRoad()
        {
            var points=new List<Vector3>();
            var faces=new[]{new List<int>(),new List<int>(),new List<int>(),new List<int>()};
            float[] offsets={-45,-7,-5.7f,-5.48f,5.48f,5.7f,7,67};
            int[] materials={3,1,2,0,2,1,3};
            void Strip(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int mat)
            {
                int n=points.Count;
                points.AddRange(new[]{a,b,c,d});
                faces[mat].AddRange(new[]{n,n+1,n+2,n+1,n+3,n+2});
            }
            for(int i=0;i<180;i++)
            {
                float a=i*Loop/180,b=(i+1)*Loop/180;
                for(int j=0;j<7;j++)
                    Strip(Road(a,offsets[j]),Road(b,offsets[j]),Road(a,offsets[j+1]),Road(b,offsets[j+1]),materials[j]);
                if(i%3==0)
                {
                    Vector3 up=Vector3.up*.015f;
                    Strip(Road(a,-.08f)+up,Road(b,-.08f)+up,Road(a,.08f)+up,Road(b,.08f)+up,2);
                }
                if(i%4==0)
                {
                    for(int s=-1;s<=1;s+=2)
                    {
                        Vector3 marker=Road(a,6.45f*s);
                        Prop(route.transform,marker+Vector3.up*.42f,new(.16f,.86f,.16f),glass);
                        Prop(route.transform,marker+Vector3.up*.79f,new(.19f,.15f,.19f),i%12==0?Color.yellow:snow);
                    }
                }
            }
            var m=new Mesh{name="Nordpass · 302 m",vertices=points.ToArray(),subMeshCount=4};
            for(int j=0;j<4;j++) m.SetTriangles(faces[j],j);
            m.RecalculateNormals();
            m.RecalculateBounds();
            route.AddComponent<MeshFilter>().sharedMesh=m;
            route.AddComponent<MeshRenderer>().sharedMaterials=new[]{Surface(new(.15f,.18f,.2f)),Surface(new(.4f,.35f,.31f)),Surface(new(.93f,.79f,.42f)),Surface(snow)};
            return m;
        }
        private void BuildCar(int id)
        {
            bool heavy=id==1;
            var car=cars[id]=new GameObject(Names[id]).transform;
            car.SetParent(route.transform,false);
            bool coupe=id==2, rescue=id==3;
            float length=heavy?4.5f:rescue?4.88f:coupe?4.03f:3.74f;
            AegisWorld.AegisModels.Add(car, "car"+id);
            for(int s=-1;s<=1;s+=2)
            {
                foreach(float axle in heavy?new[]{-1.49f,-.48f,1.47f}:rescue?new[]{-1.61f,1.59f}:new[]{-1.16f,1.15f})
                {
                    var hub=new GameObject("Rad").transform;
                    hub.SetParent(car,false);
                    hub.localPosition=new(s*.94f,.403f,axle);
                    tires[id].Add(hub);
                    AegisWorld.AegisModels.Add(hub,"wheel");
                }
            }
            carFx[id]=AegisWorld.AegisNordpassLandscape.EnhanceCar(car,id,length);
        }
#if UNITY_EDITOR
        internal void ReviewAngle()
        {
            var car = cars[Current];
            camera.transform.position = car.TransformPoint(new Vector3(3.2f,1.9f,5.7f));
            camera.transform.LookAt(car.position + Vector3.up*.92f);
        }
#endif
        public void Select(int id)
        {
            Current=id;
            for(int i=0;i<cars.Length;i++)cars[i].gameObject.SetActive(i==id);
            path=lateral=speed=steering=roll=0;
            Pose(0);
        }
        public void Tick(float dt,float throttle,float axis,bool brake)
        {
            dt=Mathf.Min(dt,.075f);
            float slope=(Road(path+1,0).y-Road(path-1,0).y)*.5f;
            float cap=Caps[Current];
            float target=throttle*cap*(throttle<0?.35f:1)*Mathf.Clamp(1-slope*Mathf.Sign(throttle),.7f,1.2f);
            if(Mathf.Abs(lateral)>4.4f)target*=.7f;
            speed=Mathf.MoveTowards(speed,brake?0:target,dt*(brake?16:Acceleration[Current]*boost));
            steering=Mathf.MoveTowards(steering,axis,3*dt);
            float travel=speed*dt;
            path+=travel*Radius/(Radius+lateral);
            lateral=Mathf.Clamp(lateral+travel*steering*(Current==2?.43f:Current==1?.28f:.37f),-5,5);
            roll+=travel/.4f*Mathf.Rad2Deg;
            if(carFx[Current]!=null)carFx[Current].SetSpeed(Mathf.Abs(speed)/cap);
            AegisWorld.AegisAudio.Drive(Mathf.Clamp01(Mathf.Abs(speed)/cap));
            Pose(dt);
        }
        private void Pose(float dt)
        {
            Transform car=cars[Current];
            car.position=Road(path,lateral);
            Vector3 tangent=Road(path+1,lateral)-Road(path-1,lateral);
            car.rotation=Quaternion.LookRotation(tangent)*Quaternion.Euler(0,steering*15,-steering*speed*.12f);
            foreach(var tire in tires[Current]) tire.localRotation=Quaternion.Euler(roll,tire.localPosition.z>0?steering*18:0,0);
            Vector3 behind=Road(path-7,lateral*.9f)+Vector3.up*3.1f;
            camera.transform.position=dt==0?behind:Vector3.Lerp(camera.transform.position,behind,1-Mathf.Exp(-11*dt));
            camera.transform.LookAt(Road(path+4,lateral*.81f)+Vector3.up);
        }
        public void Dispose()
        {
            AegisWorld.AegisAudio.Drive(0f);
            AegisWorld.AegisNordpassLandscape.Restore();
            route.SetActive(false);
            Object.Destroy(route);Object.Destroy(ground);Object.Destroy(sky);
            foreach(Material mat in paint.Values) Object.Destroy(mat);
        }
    }
}
