using System;
using System.Collections;
using System.IO;
using UnityEngine;
namespace EcoSphere
{
    // Run with PlanetRainbowTools.Smoke and -planetRainbowSmoke (DEV mode). On the live gameplay planet: no rainbow without
    // light and water together; one, then two, then three as RainbowPotential rises; drifting with the clouds; dimmed at night;
    // and the same layout in a completed-world preview.
    public sealed class PlanetRainbowSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-planetRainbowSmoke"))new GameObject("Planet rainbow checks").AddComponent<PlanetRainbowSmoke>();}
        static void Expect(bool value,string message){if(!value)throw new Exception("Planet rainbows: "+message);}
        static Color32[] Render(Camera camera,RenderTexture target,string file=null)
        {
            camera.Render();var old=RenderTexture.active;RenderTexture.active=target;
            var pixels=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);pixels.Apply();RenderTexture.active=old;
            if(file!=null)File.WriteAllBytes(Path.Combine(Application.dataPath,"../Logs/"+file),pixels.EncodeToPNG());
            var result=pixels.GetPixels32();Destroy(pixels);return result;
        }
        IEnumerator Start()
        {
            yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();game.enabled=false;
            foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))canvas.enabled=false;
            var surface=FindAnyObjectByType<PlanetSurface>();var rainbows=surface.Rainbows;var style=PlanetVisualStyle.Current;
            Expect(rainbows,"the gameplay planet has no rainbow shell");
            surface.SetFeatureSeed(1234);
            var camera=game.GameplayView;camera.orthographic=true;camera.aspect=1;camera.orthographicSize=surface.transform.lossyScale.x*.75f;
            var target=new RenderTexture(512,512,24);target.Create();camera.targetTexture=target;
            var shell=rainbows.GetComponent<Renderer>();
            // A rainbow's own light: the render with its shell minus the same frame without it.
            long Contribution(string file=null)
            {
                var with=Render(camera,target,file);bool was=shell.enabled;shell.enabled=false;var without=Render(camera,target);shell.enabled=was;
                long sum=0;for(int p=0;p<with.Length;p++)sum+=Mathf.Max(0,with[p].r-without[p].r)+Mathf.Max(0,with[p].g-without[p].g)+Mathf.Max(0,with[p].b-without[p].b);
                return sum;
            }
            // The rainbows may be anywhere around the planet: look from eight sides, with the sun behind the camera so each
            // side is in daylight, and keep the brightest.
            Light sun=null;foreach(var light in FindObjectsByType<Light>(FindObjectsSortMode.None))if(light.type==LightType.Directional)sun=light;
            Expect(sun,"the scene has a sun");var sunRotation=sun.transform.rotation;
            void Look(int angle){camera.transform.position=surface.transform.position+Quaternion.Euler(0,angle,0)*new Vector3(0,0,-15);camera.transform.LookAt(surface.transform.position);sun.transform.rotation=camera.transform.rotation;}
            int bestAngle=0;
            long Best(string file=null)
            {
                long best=0;
                for(int angle=0;angle<360;angle+=45)
                {
                    Look(angle);
                    long c=Contribution();if(c>best){best=c;bestAngle=angle;}
                }
                Look(bestAngle);
                if(file!=null)Render(camera,target,file);
                return best;
            }
            IEnumerator Set(float sunlight,float moisture,float rainbow=0)
            {
                surface.Stats.Clear();surface.Stats[PlanetStat.Sunlight]=sunlight;surface.Stats[PlanetStat.Moisture]=moisture;surface.Stats[PlanetStat.Rainbow]=rainbow;
                yield return new WaitForSeconds(2.5f);
            }

            yield return Set(1,0);
            Expect(!rainbows.ShellEnabled && rainbows.VisibleCount==0,"sunlight without water makes no rainbow");
            yield return Set(0,1);
            Expect(!rainbows.ShellEnabled && rainbows.VisibleCount==0,"water without sunlight makes no rainbow");

            Expect(rainbows.Layout.Count==style.rainbowStarts.Length,"the planet has a place for each rainbow");
            yield return Set(1,1);
            Expect(rainbows.VisibleCount==1 && rainbows.IntensityOf(1)==0,"full sunlight and water alone give one subtle rainbow ("+rainbows.IntensityOf(0)+")");
            // The Rainbow stat (the Rainbow element) builds them up.
            yield return Set(0,0,.15f);
            Expect(rainbows.VisibleCount==1 && rainbows.IntensityOf(0)>.2f && rainbows.IntensityOf(0)<.9f,"a little light and water makes one faint rainbow ("+rainbows.IntensityOf(0)+")");
            long faint=Best("Planet-rainbow-one.png");
            Expect(faint>0,"the faint first rainbow shows on its lit side");
            yield return Set(0,0,.42f);
            Expect(rainbows.IntensityOf(0)>.95f && rainbows.IntensityOf(1)>.05f && rainbows.IntensityOf(1)<.9f && rainbows.IntensityOf(2)==0,
                $"once the first is nearly full, a second builds ({rainbows.IntensityOf(0):0.00}, {rainbows.IntensityOf(1):0.00})");
            long two=Best("Planet-rainbow-two.png");
            Expect(two>faint,$"the first at full with a second building is brighter ({faint} -> {two})");
            yield return Set(0,0,1);
            Expect(rainbows.VisibleCount==3,"plenty of light and water makes three rainbows, and no more");
            long full=Best("Planet-rainbow-three.png");
            Expect(full>faint && full>0,$"rainbows show on the lit side, brighter as they build ({faint} -> {full})");

            // Drifting with the clouds.
            var block=new MaterialPropertyBlock();shell.GetPropertyBlock(block);float drift=block.GetFloat("_Drift");
            yield return new WaitForSeconds(1f);shell.GetPropertyBlock(block);
            var clouds=surface.GetComponentInChildren<PlanetClouds>();
            Expect(clouds && block.GetFloat("_Drift")!=drift && Mathf.Abs(block.GetFloat("_Drift")-clouds.Phase)<.01f,"rainbows move in pace with the clouds");

            // Darkness: the Results night look (and an Eclipse) fades them.
            long day=Contribution("Planet-rainbow-day.png");
            PlanetDayNight.ApplyToPlanetOnly(1);
            long night=Contribution("Planet-rainbow-night.png");
            PlanetDayNight.ApplyToPlanetOnly(0);
            Expect(day>0 && night<day*.2f,$"rainbows fade in darkness (day {day}, night {night})");

            sun.transform.rotation=sunRotation;
            // A completed world's preview (Results, System) places the same rainbows from the world's seed.
            var go=new GameObject("Rainbow preview",typeof(RectTransform),typeof(UnityEngine.UI.RawImage));var preview=go.AddComponent<SpherePreview>();
            preview.surfaceMaterial=surface.GetComponent<Renderer>().sharedMaterial;var stats=new PlanetStats();stats[PlanetStat.Rainbow]=1;
            preview.planetStats=stats;preview.featureSeed=1234;yield return null;yield return null;
            Expect(preview.Rainbows && preview.Rainbows.VisibleCount==3 && preview.Rainbows.Layout[0].longitude==rainbows.Layout[0].longitude,"the preview shows the same rainbows");
            camera.targetTexture=null;target.Release();Destroy(target);
            Debug.Log($"ECOSPHERE_PLANET_RAINBOW_PASSED: none without light and water; 1, 2, 3 rainbows as they build (light {faint} -> {full}); drift with clouds; night {night} vs day {day}; previews match");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
