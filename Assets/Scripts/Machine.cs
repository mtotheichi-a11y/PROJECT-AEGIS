using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DeadWorld
{
    // Geometry is immutable. Only the joint transforms belong to the instance.
    public sealed class Machine
    {
        public static readonly string[] Names = { "Wächter", "Läufer", "Koloss", "Spucker", "Bastion", "Manta" };
        public static readonly string[] Assets = { "sentinel", "runner", "colossus", "spore", "bastion", "manta" };
        public static readonly float[] Heights = { 1.82f, 1.69f, 2.25f, 1.9f, 2.19f, 1.65f };
        private static readonly float[] Scales = { 1f, .90f, 1.26f, .98f, 1.17f, 1.06f };
        private sealed class Part
        {
            public string name;
            public int parent;
            public Vector3 offset;
            public Mesh mesh;
        }
        private static readonly Part[][] cache = new Part[Assets.Length][];
        private static Material ceramic;
        private static Vector3 Point(BinaryReader r) => new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        private static Part[] Load(int kind)
        {
            TextAsset file = Resources.Load<TextAsset>("Nordpass/"+Assets[kind]);
            if (!file) throw new InvalidDataException(Assets[kind]);
            using var r = new BinaryReader(new MemoryStream(file.bytes));
            if (r.ReadInt32()!=0x31474541) throw new InvalidDataException(file.name);
            var parts = new Part[r.ReadInt32()];
            if (parts.Length != (kind==3||kind==5 ? 25 : 13)) throw new InvalidDataException("Gelenke fehlen");
            for(int i=0;i<parts.Length;i++)
            {
                var part = parts[i] = new Part { name=r.ReadString(), parent=r.ReadInt32(), offset=Point(r) };
                int nv=r.ReadInt32(), ni=r.ReadInt32();
                if (part.parent >= i || part.parent < -1 || nv<0 || nv>65535 || ni<0 || ni%3!=0 || ni>200000)
                    throw new InvalidDataException(part.name);
                if (nv==0) continue;
                var pos=new Vector3[nv]; var normal=new Vector3[nv]; var colors=new Color[nv];
                for(int v=0; v<nv; v++)
                {
                    pos[v]=Point(r); normal[v]=Point(r);
                    colors[v]=new Color(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                }
                var triangles = new int[ni];
                for(int j=0;j<ni;j++) triangles[j]=r.ReadUInt16();
                part.mesh=new Mesh { name=part.name, vertices=pos, normals=normal, colors=colors, triangles=triangles };
                part.mesh.RecalculateBounds();
            }
            if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException(file.name);
            return parts;
        }
        public static void DisposeAssets()
        {
            foreach(var parts in cache)
                if(parts!=null) foreach(var p in parts) if(p.mesh) Object.Destroy(p.mesh);
            Array.Clear(cache,0,cache.Length);
            if(ceramic) Object.Destroy(ceramic);
        }
        private readonly Dictionary<string,Transform> nodes=new();
        private readonly Transform[] hips=new Transform[2], knees=new Transform[2], ankles=new Transform[2],
            shoulders=new Transform[2], elbows=new Transform[2], wings=new Transform[2], fronds=new Transform[16];
        private readonly Transform waist, thorax, mask;
        private readonly Renderer armor;
        private readonly MaterialPropertyBlock flash=new();
        public readonly GameObject Body;
        public readonly int Kind;
        private float clock, phase, speedBlend, lastFlash;

        public Machine(Transform parent,int kind,bool scene)
        {
            Kind=kind;
            if(!ceramic)ceramic=new Material(Resources.Load<Shader>("Nordpass/Machine"));
            Body = new GameObject(Names[kind]);
            Body.transform.SetParent(parent,false);
            Body.transform.localScale=Vector3.one*Scales[kind];
            var parts=cache[kind] ??= Load(kind);
            var joints=new Transform[parts.Length];
            for(int i=0;i<parts.Length;i++)
            {
                Part def=parts[i];
                var child=new GameObject(def.name);
                var t=joints[i]=child.transform;
                nodes.Add(def.name,t);
                t.SetParent(def.parent<0 ? Body.transform : joints[def.parent],false);
                t.localPosition=def.offset;
                if(!def.mesh)continue;
                child.AddComponent<MeshFilter>().sharedMesh=def.mesh;
                child.AddComponent<MeshRenderer>().sharedMaterial=ceramic;
            }
            waist=nodes["Waist"]; thorax=nodes["Thorax"]; mask=nodes["Mask"];
            armor=thorax.GetComponent<Renderer>();
            AegisWorld.AegisModels.Add(mask,"crest"+kind);
            for(int i=0;i<2;i++)
            {
                string side=i==0?"L":"R";
                hips[i]=nodes["Hip"+side]; knees[i]=nodes["Knee"+side];
                if(kind!=3&&kind!=5)
                {
                    shoulders[i]=nodes["Shoulder"+side]; elbows[i]=nodes["Elbow"+side]; ankles[i]=nodes["Foot"+side];
                }
                else
                {
                    wings[i]=nodes["Wing"+side];
                    for(int j=0;j<8;j++) fronds[i*8+j]=nodes["Frond"+side+(j/4)+(j%4)];
                }
            }
            if(scene)
            {
                var shape=Body.AddComponent<CapsuleCollider>();
                shape.height=kind==5?.94f:1.77f;
                shape.center=new Vector3(0,kind==5?1.24f:.885f,0);
                shape.radius=kind==2||kind==4?.43f:kind==5?.46f:.33f;
                clock=phase=UnityEngine.Random.value*6.28f;
            }
            Animate(0,0,0,false);
        }

        public void Animate(float dt,float travel,float reaction,bool near)
        {
            clock+=dt;
            float pulse=Mathf.Sin(clock*3.1f);
            if(reaction!=lastFlash)
            {
                lastFlash=reaction;
                flash.SetFloat("_Flash",reaction);
                armor.SetPropertyBlock(flash);
            }
            if(Kind==3||Kind==5)
            {
                waist.localPosition=Vector3.up*(.95f+.085f*pulse);
                thorax.localRotation=Quaternion.Euler(7-reaction*12,6*Mathf.Sin(clock*1.8f),3*Mathf.Cos(clock*2.9f));
                mask.localRotation=Quaternion.Euler(-7+3*pulse,0,0);
                for(int i=0;i<2;i++)
                {
                    float sign=2*i-1;
                    wings[i].localRotation=Quaternion.Euler(0,0,sign*(Kind==5?24:11)*Mathf.Sin(clock*5.9f));
                    hips[i].localRotation=Quaternion.Euler(0,0,sign*7*pulse);
                    knees[i].localRotation=Quaternion.Euler(-16+9*pulse,0,0);
                    for(int j=0;j<8;j++)
                    {
                        float t=clock*3.4f-(j%4)*.82f+(j/4)*1.6f+i*.7f;
                        fronds[i*8+j].localRotation=Quaternion.Euler(12*Mathf.Sin(t)+5,0,sign*(11*Mathf.Cos(t)+6*(j/4)));
                    }
                }
                return;
            }
            float stride=Kind==1?.305f:Kind==2?.225f:.245f;
            phase+=travel*Mathf.PI/(stride*2*Scales[Kind]);
            speedBlend=Mathf.MoveTowards(speedBlend,travel>.0001f?1:0,dt*8);
            float twist=Mathf.Sin(phase)*speedBlend;
            float height=.85f-(Kind==1?.068f:Kind==2?.024f:0)+twist*twist*.041f-speedBlend*.049f+.007f*pulse*(1-speedBlend);
            waist.localPosition=Vector3.up*height;
            float lunge=near?Mathf.Max(0,Mathf.Sin(clock*6.7f)):0;
            float lean=(Kind==1?18:Kind==2?7:3)+4*speedBlend+10*lunge-12*reaction;
            thorax.localRotation=Quaternion.Euler(lean,11*twist,-2*twist);
            mask.localRotation=Quaternion.Euler(-lean*.74f+2*pulse,-10*twist,0);
            for(int i=0;i<2;i++)
            {
                float side=i*2-1, a=phase+i*Mathf.PI, swing=Mathf.Cos(a)*speedBlend;
                float z=Mathf.Lerp(side*.097f,-Mathf.Cos(a)*stride,speedBlend);
                float lift=Mathf.Max(0,Mathf.Sin(a))*speedBlend*(Kind==1?.214f:Kind==2?.092f:.129f);
                float dy=height-.098f-lift;
                float d=Mathf.Clamp(Mathf.Sqrt(dy*dy+z*z),.02f,.8049f);
                float flex=Mathf.Acos(Mathf.Clamp((.16f+d*d-.405f*.405f)/(.8f*d),-1f,1f));
                float hip=-Mathf.Atan2(z,dy)-flex;
                float knee=Mathf.PI-Mathf.Acos(Mathf.Clamp((.16f+.405f*.405f-d*d)/(.8f*.405f),-1f,1f));
                hips[i].localRotation=Quaternion.Euler(hip*Mathf.Rad2Deg,0,0);
                knees[i].localRotation=Quaternion.Euler(knee*Mathf.Rad2Deg,0,0);
                ankles[i].localRotation=Quaternion.Euler((-hip-knee+lift*1.52f)*Mathf.Rad2Deg,0,0);
                shoulders[i].localRotation=Quaternion.Euler(7-37*swing-34*lunge+2*pulse,0,side*(Kind==0?11:15));
                elbows[i].localRotation=Quaternion.Euler((Kind==1?-45:Kind==2?-19:-28)-15*speedBlend-9*swing,-10*side,0);
            }
        }
    }
}
