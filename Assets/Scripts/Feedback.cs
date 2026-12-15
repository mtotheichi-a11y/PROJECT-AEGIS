using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace DeadWorld
{
    // One finite pulse at a time. Only stop a motor started by this game.
    internal static class Rumble
    {
        private static int active=-1;
        private static bool unavailable;
        private static float end, retry;
        [StructLayout(LayoutKind.Sequential)]
        private struct Motors { public ushort low, high; }
        [DllImport("xinput1_4.dll",EntryPoint="XInputSetState")]
        private static extern uint Send(uint player,ref Motors motors);
        public static void Stop()
        {
            end=0;
            if(active<0)return;
            Motors off=default;
            try { Send((uint)active,ref off); }
            catch (Exception) { unavailable=true; }
            active=-1;
        }
        public static void Tick()
        {
            if(active>=0 && Time.realtimeSinceStartup>=end)Stop();
        }
        public static bool Pulse(int strength,float low,float high,float duration)
        {
            if(strength<=0||unavailable||Application.platform!=RuntimePlatform.WindowsPlayer||
               !Application.isFocused||Time.realtimeSinceStartup<retry)return false;
            float factor=strength==1?30000:54000;
            var motors=new Motors{low=(ushort)(low*factor),high=(ushort)(high*factor)};
            try
            {
                for(int i=active<0?0:active;i<4;i++)
                {
                    if(Send((uint)i,ref motors)!=0)continue;
                    active=i;
                    end=Time.realtimeSinceStartup+Mathf.Min(.25f,duration);
                    return true;
                }
                active=-1;
                retry=Time.realtimeSinceStartup+2;
            }
            catch(DllNotFoundException){unavailable=true;}
            catch(EntryPointNotFoundException){unavailable=true;}
            return false;
        }
    }

    internal sealed class Signals
    {
        private readonly AudioSource source;
        private readonly AudioClip[] clips=new AudioClip[3];
        public Signals(GameObject camera)
        {
            camera.AddComponent<AudioListener>();
            source=camera.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.spatialBlend=0;
            const int rate=24000;
            for(int i=0;i<clips.Length;i++)
            {
                float duration=i==0?.085f:i==1?.195f:.223f;
                var data=new float[(int)(rate*duration)];
                double f=i==0?875:i==1?1110:158;
                for(int j=0;j<data.Length;j++)
                {
                    double t=(double)j/rate;
                    double a=Math.Min(1,t*680)*Math.Exp(-5*t/duration);
                    double p=2*Math.PI*f*t*(1-.18*t/duration);
                    data[j]=(float)(a*(.54*Math.Sin(p)+.20*Math.Sin((i==1?1.5:2.17)*p)));
                }
                var clip=clips[i]=AudioClip.Create("AEGIS-"+i,data.Length,1,rate,false);
                clip.SetData(data,0);
            }
        }
        public void Play(int i)
        {
            if(source&&source.isActiveAndEnabled)source.PlayOneShot(clips[i],i==0?.24f:.31f);
        }
        public void Dispose()
        {
            foreach(var clip in clips)if(clip)UnityEngine.Object.Destroy(clip);
        }
    }

    public sealed partial class DeadWorldGame
    {
        private void OnApplicationFocus(bool focus)
        {
#if UNITY_EDITOR
            if (Reviewing) return;
#endif
            if(focus)return;
            Rumble.Stop();
            if(defense!=null)defense.paused=true;
        }
        private void OnApplicationPause(bool suspended){if(suspended)Rumble.Stop();}
        private void OnApplicationQuit()=>Rumble.Stop();

        private void DrawFeedback(Defense d)
        {
            float hurt=Mathf.Clamp01(d.Hurt*3);
            for(int i=0;i<5 && hurt>0;i++)
            {
                Color tint=new(1,.04f,.09f,.12f*hurt);
                float e=6+i*9;
                Fill(new Rect(0,0,e,720),tint);Fill(new Rect(1280-e,0,e,720),tint);
                Fill(new Rect(0,0,1280,e),tint);Fill(new Rect(0,720-e,1280,e),tint);
            }
            foreach(var hit in d.Numbers)
            {
                if(hit.life<=0)continue;
                Vector3 v=world.Camera.WorldToViewportPoint(hit.spot);
                if(v.z<=0)continue;
                float x=v.x*1280,y=(1-v.y)*720;
                Color ink=hit.kill?Gold:hit.ally?Blue:Color.white;
                ink.a=Mathf.Clamp01(hit.life*4);
                if(hit.life>.54f&&!hit.ally)
                {
                    var mx=GUI.matrix;
                    GUIUtility.RotateAroundPivot(45,new Vector2(x,y));
                    for(int i=-1;i<=1;i+=2)
                    {
                        Fill(new Rect(x+13*i-5,y-1.6f,10,3.2f),ink);
                        Fill(new Rect(x-1.6f,y+13*i-5,3.2f,10),ink);
                    }
                    GUI.matrix=mx;
                }
                Text(new Rect(x-65,y-55-(.72f-hit.life)*56,130,38),hit.text,hit.kill?24:19,ink,true);
            }
            for(int i=0;i<3;i++)
            {
                var a=d.Friends[i];if(!a)continue;
                var p=world.Camera.WorldToViewportPoint(a.position+Vector3.up*(Actors.Heights[d.FriendIds[i]]+.13f));
                if(p.z<=0||p.x<.03f||p.x>.97f||p.y>.54f)continue;
                Text(new Rect(1280*p.x-60,720*(1-p.y)-16,120,21),Campaign.Team[d.FriendIds[i]],14,Blue,true);
            }
        }
    }
}
