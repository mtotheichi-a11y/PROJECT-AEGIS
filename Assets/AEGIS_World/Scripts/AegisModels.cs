using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AegisWorld
{
    // One immutable, flat-shaded mesh per design, shared across scene instances.
    internal static class AegisModels
    {
        static readonly Dictionary<string,Mesh> meshes = new();
        static Material hard, matte;
        static void Load()
        {
            var data = Resources.Load<TextAsset>("Nordpass/Visuals");
            var shader = Resources.Load<Shader>("Nordpass/Machine");
            if (!data || !shader) throw new InvalidDataException("AEGIS: Visuals.bytes oder Machine.shader fehlt.");
            using var reader = new BinaryReader(new MemoryStream(data.bytes));
            if (reader.ReadInt32()!=0x31534956) throw new InvalidDataException("VIS1 erwartet");
            int count=reader.ReadInt32();
            if (count!=23) throw new InvalidDataException("Unvollständige Modellbibliothek");
            for (int i=0;i<count;i++)
            {
                string key=reader.ReadString();
                int n=reader.ReadInt32();
                if (n<1 || n>21845) throw new InvalidDataException(key);
                var positions=new Vector3[n*3];
                var colors=new Color[n*3];
                var triangles=new int[n*3];
                for(int j=0;j<n;j++)
                {
                    Color color = new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),reader.ReadByte());
                    color=color.linear;
                    for(int t=3*j;t<3*j+3;t++)
                    {
                        positions[t]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                        colors[t]=color;
                        triangles[t]=t;
                    }
                }
                var mesh=new Mesh {name=key,vertices=positions,colors=colors,triangles=triangles};
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                meshes.Add(key,mesh);
            }
            hard=new Material(shader);
            matte=new Material(shader);
            matte.SetFloat("_Matte",1);
        }

        public static Transform Add(Transform parent,string key,Vector3 position=default,float yaw=0)
        {
            if (!hard) Load();
            var obj=new GameObject(key);
            obj.transform.SetParent(parent,false);
            obj.transform.localPosition=position;
            obj.transform.localRotation=Quaternion.Euler(0,yaw,0);
            obj.AddComponent<MeshFilter>().sharedMesh=meshes[key];
            obj.AddComponent<MeshRenderer>().sharedMaterial=
                key.StartsWith("pine") || key.StartsWith("ridge") || key=="wheel" ? matte : hard;
            return obj.transform;
        }

        public static Material Sky(Camera camera)
        {
            var sky = new Material(Resources.Load<Shader>("AEGIS_EveningSky"));
            camera.clearFlags=CameraClearFlags.Skybox;
            camera.gameObject.AddComponent<Skybox>().material=sky;
            return sky;
        }

        public static void Dispose()
        {
            foreach(var mesh in meshes.Values) if(mesh) Object.Destroy(mesh);
            meshes.Clear();
            if(hard) Object.Destroy(hard);
            if(matte) Object.Destroy(matte);
            hard=matte=null;
        }
    }
}
