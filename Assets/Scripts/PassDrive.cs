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
        private readonly Transform[] cars = new Transform[4];
        private readonly List<Transform>[] tires = {new(),new(),new(),new()};
        private readonly AegisWorld.AegisPassCarFx[] carFx = new AegisWorld.AegisPassCarFx[4];
        private readonly Dictionary<Color,Material> paint = new();
        private readonly Mesh ground;
        private const float Radius = 48;
        private const float Loop = Radius*Mathf.PI*2;
        private float path, lateral, speed, steering, roll;
        private readonly Color snow=new(.75f,.84f,.91f), glass=new(.08f,.18f,.25f), rubber=new(.055f,.066f,.08f);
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
            var sun=new GameObject("Passlicht").AddComponent<Light>();
            sun.type=LightType.Directional;
            sun.shadows=LightShadows.Soft;
            sun.transform.SetParent(route.transform,false);
            sun.transform.rotation=Quaternion.Euler(49,33,0);
            sun.intensity=1.1f;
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
                if(i%6==0)
                {
                    float high=13+14*Mathf.Abs(Mathf.Sin(i*.73f));
                    var peak=Road(a,42+11*Mathf.Sin(i));
                    Prop(route.transform,peak,new(27,high*2,28),new(.32f,.42f,.52f),PrimitiveType.Sphere);
                    Prop(route.transform,peak+Vector3.up*(high*.78f),new(17,high*.52f,18),snow,PrimitiveType.Sphere);
                    var tree=Road(a,-15-i%14);
                    Prop(route.transform,tree+Vector3.up*2,new(.47f,4,.47f),rubber);
                    Prop(route.transform,tree+Vector3.up*4,new(3,3,3),new(.1f,.32f,.29f),PrimitiveType.Capsule);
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
            Color shell=heavy?new(.38f,.46f,.3f):coupe?new(.91f,.31f,.08f):rescue?snow:new(.18f,.36f,.51f);
            float length=heavy?4.5f:rescue?4.88f:coupe?4.03f:3.74f;
            Prop(car,new(0,.61f,0),new(1.84f,.57f,length),shell);
            if(coupe)
            {
                Prop(car,new(0,.96f,-.21f),new(1.59f,.61f,2.38f),glass,PrimitiveType.Sphere);
                Prop(car,new(0,1.18f,-.38f),new(1.32f,.22f,1.38f),shell,PrimitiveType.Sphere);
                Prop(car,new(0,1.14f,-1.85f),new(2.07f,.076f,.31f),rubber).localRotation=Quaternion.Euler(-9,0,0);
                for(int s=-1;s<=1;s+=2)
                {
                    Prop(car,new(s*.62f,.96f,-1.8f),new(.074f,.35f,.078f),glass);
                    Prop(car,new(s*.26f,.904f,1.24f),new(.12f,.018f,1.49f),rubber);
                    Prop(car,new(s*.92f,.38f,0),new(.11f,.16f,1.73f),rubber);
                }
            }
            else if(rescue)
            {
                Prop(car,new(0,1.29f,1.37f),new(1.77f,.81f,1.34f),glass);
                Prop(car,new(0,1.75f,1.35f),new(1.89f,.15f,1.54f),shell);
                Prop(car,new(0,1.39f,-.84f),new(1.92f,1.58f,3.21f),shell);
                Prop(car,new(0,1.19f,-.84f),new(1.951f,.33f,3.23f),new Color(.83f,.19f,.04f));
                for(int s=-1;s<=1;s+=2)
                {
                    Prop(car,new(s*.49f,1.75f,-2.458f),new(.62f,.46f,.054f),glass);
                    Prop(car,new(s*.66f,2.25f,-2.23f),new(.38f,.145f,.24f),new(.08f,.52f,1));
                }
                Prop(car,new(0,1.42f,-2.49f),new(.046f,1.43f,.04f),rubber);
            }
            else
            {
                Prop(car,new(0,1.08f,heavy?.85f:-.15f),new(1.67f,.55f,heavy?1.64f:2.28f),glass);
                Prop(car,new(0,1.42f,heavy?.85f:-.15f),new(1.76f,.16f,heavy?1.75f:2.38f),shell);
                if(heavy) Prop(car,new(0,1.05f,-.89f),new(1.84f,.6f,2.4f),shell);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Prop(car,new(s*.7f,.68f,-length/2),new(.33f,.14f,.065f),new(.96f,.09f,.07f));
                Prop(car,new(s*.66f,.66f,length/2),new(.41f,.15f,.066f),new(1,.95f,.71f));
                if(!coupe&&!rescue)Prop(car,new(s*.84f,1.09f,heavy?.75f:-.21f),new(.084f,.55f,.13f),shell);
                foreach(float axle in heavy?new[]{-1.49f,-.48f,1.47f}:rescue?new[]{-1.61f,1.59f}:new[]{-1.16f,1.15f})
                {
                    var hub=new GameObject("Rad").transform;
                    hub.SetParent(car,false);
                    hub.localPosition=new(s*.94f,.403f,axle);
                    tires[id].Add(hub);
                    Prop(hub,Vector3.zero,new(.8f,.14f,.8f),rubber,PrimitiveType.Cylinder).localRotation=Quaternion.Euler(0,0,90);
                    Prop(hub,new(s*.15f,0,0),new(.46f,.02f,.46f),shell,PrimitiveType.Cylinder).localRotation=Quaternion.Euler(0,0,90);
                    Prop(hub,new(s*.177f,0,0),new(.03f,.06f,.39f),glass);
                }
            }
            carFx[id]=AegisWorld.AegisNordpassLandscape.EnhanceCar(car,id,length);
        }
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
            Object.Destroy(route);Object.Destroy(ground);
            foreach(Material mat in paint.Values) Object.Destroy(mat);
        }
    }
}
