#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadWorld
{
    public sealed partial class DeadWorldGame
    {
        string reviewDir;
        bool Reviewing => !string.IsNullOrEmpty(reviewDir);

        IEnumerator ReviewGraphics()
        {
            yield return null;
            if (!GraphicsSettings.currentRenderPipeline ||
                GraphicsSettings.currentRenderPipeline.GetType().Name != "UniversalRenderPipelineAsset")
                throw new InvalidDataException("URP ist nicht aktiv.");
            state.automatic=false;
            for(int i=0;i<Campaign.Team.Length;i++)
            {
                state.active=i;
                GateSelection();
                string key=Actors.Key(i);
                world.Camera.transform.position=new Vector3(0,1.42f,-1.06f);
                world.Camera.transform.LookAt(new Vector3(0,Actors.Heights[i]-.24f,0));
                yield return CaptureReview(key+"-01-Portrait");
                world.Player.rotation=Quaternion.Euler(0,112,0);
                world.Camera.transform.position=new Vector3(0,1.1f,-2.62f);
                world.Camera.transform.LookAt(new Vector3(0,.96f,0));
                world.Animate(false,false,true,.2f);
                yield return new WaitForSeconds(.35f);
                yield return CaptureReview(key+"-02-Profil");
                world.Player.rotation=Quaternion.Euler(0,28,0);
                world.Animate(false,true,true,.2f);
                yield return new WaitForSeconds(.35f);
                yield return CaptureReview(key+"-03-Deckung");
            }
            state.active=0;
            defense=new Defense(world,state);
            defense.highCamera=true;
            for(int i=0;i<280;i++)
            {
                defense.Tick(1f/60,0,false,false,null);
                if(i%10==0)yield return null;
            }
            if (defense.Active.Count<2)throw new InvalidDataException("Welle 1 fehlt am Tor.");
            foreach(int weather in new[]{0,2,1})
            {
                state.weather=weather;
                world.SetWeather(weather,false);
                defense.Tick(1f/60,0,false,false,null);
                yield return new WaitForSeconds(weather==1?1.1f:.3f);
                yield return CaptureReview("Nordtor-"+Campaign.Weather[weather]);
            }
            // Shut the mission down while the scene and its services are still alive.
            defense.Clear();
            defense = null;
            yield return null;
            File.WriteAllText(Path.Combine(reviewDir,"Fertig.txt"),"Bilder gespeichert. Bitte Sichtprüfung vor dem EXE-Build durchführen.");
        }

        IEnumerator CaptureReview(string label)
        {
            File.AppendAllText(Path.Combine(reviewDir,"Test.txt"),label+"\n");
            // The first draw can request new URP variants. Require three quiet frames.
            var end = Time.realtimeSinceStartup + 25f;
            for (int attempt=0; attempt<4; attempt++)
            {
                int quiet = 0;
                while (quiet < 3)
                {
                    yield return null;
                    if (Time.realtimeSinceStartup > end)
                        throw new InvalidDataException(label + " – Shader-Kompilierung dauert zu lange.");
                    quiet = UnityEditor.ShaderUtil.anythingCompiling ? 0 : quiet + 1;
                }
                yield return new WaitForEndOfFrame();
                if (Camera.allCamerasCount == 0) throw new InvalidDataException(label + " – keine Kamera");
                string issue = ReadReviewFrame(label, attempt == 3);
                if (issue == null) yield break;
                File.AppendAllText(Path.Combine(reviewDir,"Test.txt"), label+" Durchlauf "+(attempt+1)+" – "+issue+"\n");
                if (attempt == 3) throw new InvalidDataException(label + " – " + issue);
                yield return new WaitForSecondsRealtime(.5f);
            }
        }

        string ReadReviewFrame(string label, bool last)
        {
            var image = new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            try
            {
                image.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);
                var data = image.GetPixels32();
                int pink = 0, cyan = 0, min = 765, max = 0;
                for (int i=0; i<data.Length; i+=17)
                {
                    var c=data[i];
                    int light=c.r+c.g+c.b;
                    min=Mathf.Min(min,light); max=Mathf.Max(max,light);
                    if (c.r>245 && c.b>245 && c.g<12) pink++;
                    if (c.r<14 && c.g>241 && c.b>241) cyan++;
                }
                string issue = max-min < 12 ? "Fast einfarbiges Bild" :
                    pink*17 > data.Length/50 ? "Magenta-Flächen" :
                    cyan*17 > data.Length/100 ? "Türkise Shader-Platzhalter" : null;
                if (issue == null || last)
                    File.WriteAllBytes(Path.Combine(reviewDir,label+".png"),image.EncodeToPNG());
                return issue;
            }
            finally { Destroy(image); }
        }
    }
}
#endif
