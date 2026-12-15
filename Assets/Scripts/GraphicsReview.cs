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
            yield return CaptureReview("01-Start");
            OpenStudio();
            for (int i=0; i<Campaign.Team.Length; ++i)
            {
                studio.ReviewPose(i,0,2,0);
                yield return CaptureReview("02-" + Actors.Key(i));
            }
            studio.ReviewPose(1,0,2,1);
            yield return CaptureReview("03-Sophia-Realismus");
            studio.ReviewPose(1,0,0,1);
            yield return CaptureReview("04-Ganzkoerper");
            studio.ReviewPose(1,1,1,.5f);
            yield return CaptureReview("05-After-Dark");
            CloseStudio(false);
            OpenPost();
            yield return CaptureReview("06-HQ");
            ExitPost();
            var room = new Vector3(-10.6f,0,-.5f);
            world.Player.position = room + new Vector3(1.3f,.25f,-.5f);
            world.Camera.transform.position = room + new Vector3(0,7.2f,-4.4f);
            world.Camera.transform.LookAt(room + Vector3.forward*.45f);
            yield return new WaitForSeconds(.35f);
            yield return CaptureReview("07-Besatzung");
            PreviewCamera();
            yield return new WaitForSeconds(.25f);

            OpenGallery();
            for (int i=0; i<Machine.Names.Length; i++)
            {
                if (i!=0) DisplayMachine(i);
                gallery.Body.transform.position = Vector3.zero;
                yield return CaptureReview("08-" + Machine.Assets[i]);
            }
            CloseGallery();
            NewDrive();
            for (int i=0; i<PassDrive.Names.Length; i++)
            {
                drive.Select(i);
                drive.ReviewAngle();
                yield return CaptureReview("09-" + PassDrive.Names[i]);
            }
            LeavePass();

            state.weather = 0;
            world.SetWeather(0,false);
            defense = new Defense(world, state);
            defense.Tick(1f/60,0,false,false,null);
            yield return CaptureReview("10-Arena-Klar");
            state.weather = 2;
            world.SetWeather(2,false);
            defense.Tick(1f/60,0,false,false,null);
            yield return CaptureReview("11-Arena-Nebel");
            state.weather = 1;
            world.SetWeather(1,false);
            for (int i=0; i<45; i++)
            {
                defense.Tick(1f/60,0,false,false,null);
                yield return null;
            }
            yield return new WaitForSeconds(1f);
            yield return CaptureReview("12-Arena-Regen");
            File.WriteAllText(Path.Combine(reviewDir,"Fertig.txt"),"Bilder gespeichert. Bitte Sichtprüfung vor dem EXE-Build durchführen.");
        }

        IEnumerator CaptureReview(string label)
        {
            File.AppendAllText(Path.Combine(reviewDir,"Test.txt"),label+"\n");
            yield return null;
            yield return null;
            yield return new WaitForEndOfFrame();
            if (Camera.allCamerasCount == 0) throw new InvalidDataException(label+": keine Kamera");
            var image = new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            try
            {
                image.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);
                var data = image.GetPixels32();
                int pink = 0, min = 765, max = 0;
                for (int i=0; i<data.Length; i+=17)
                {
                    var c=data[i];
                    int light=c.r+c.g+c.b;
                    min=Mathf.Min(min,light); max=Mathf.Max(max,light);
                    if (c.r>245 && c.b>245 && c.g<12) pink++;
                }
                File.WriteAllBytes(Path.Combine(reviewDir,label+".png"),image.EncodeToPNG());
                if (max-min < 12 || pink*17 > data.Length/50)
                    throw new InvalidDataException(label+": fast einfarbiges Bild oder auffällige Magenta-Flächen.");
            }
            finally { Destroy(image); }
        }
    }
}
#endif
