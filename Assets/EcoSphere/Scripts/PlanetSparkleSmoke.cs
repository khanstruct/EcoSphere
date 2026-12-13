using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace EcoSphere
{
    // Run with PlanetMoonTools.Smoke and -planetSparkleSmoke. Renders the gameplay planet (the shared terrain shader) alone and counts
    // glints: pixels that brighten sharply between frames while the globe holds still. Real compositions: none without Diamond,
    // many on a Diamond and Stone world, fewer from one Diamond sphere among four, and none once an ocean covers the land.
    public sealed class PlanetSparkleSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-planetSparkleSmoke"))new GameObject("Planet sparkle checks").AddComponent<PlanetSparkleSmoke>();}
        static void Expect(bool value,string message){if(!value)throw new Exception("Planet sparkles: "+message);}
        static Color32[] Capture(Camera camera,RenderTexture target,string file=null)
        {
            camera.Render();var old=RenderTexture.active;RenderTexture.active=target;
            var pixels=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);pixels.Apply();RenderTexture.active=old;
            if(file!=null)File.WriteAllBytes(Path.Combine(Application.dataPath,"../Logs/"+file),pixels.EncodeToPNG());
            var result=pixels.GetPixels32();Destroy(pixels);return result;
        }
        // Distinct pixels that, in some frame, are much brighter than in the frame before (a glint switching on).
        static IEnumerator CountGlints(Camera camera,RenderTexture target,string prefix,Action hide,Action<int> done)
        {
            var lit=new HashSet<int>();hide();Color32[] previous=Capture(camera,target);
            for(int i=0;i<24;i++)
            {
                yield return new WaitForSeconds(.25f);
                hide();var frame=Capture(camera,target,prefix!=null && i%6==0 ? prefix+"-"+i/6+".png" : null);
                for(int p=0;p<frame.Length;p++)
                    if(frame[p].r+frame[p].g+frame[p].b-(previous[p].r+previous[p].g+previous[p].b)>150)lit.Add(p);
                previous=frame;
            }
            done(lit.Count);
        }
        IEnumerator Start()
        {
            yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();game.enabled=false;
            foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))canvas.enabled=false;
            var surface=FindAnyObjectByType<PlanetSurface>();surface.rotationSpeed=0;
            var camera=game.GameplayView;camera.transform.position=surface.transform.position+new Vector3(0,0,-15);camera.transform.rotation=Quaternion.identity;
            camera.orthographic=true;camera.aspect=1;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
            // The terrain alone: the board, play-area smoke and the planet's drifting cloud shell would count as glints. Hidden
            // every frame, since the planet re-enables its shells as the stats change.
            var terrain=surface.GetComponent<Renderer>();
            void HideOthers(){foreach(var other in FindObjectsByType<Renderer>(FindObjectsSortMode.None))if(other!=terrain)other.enabled=false;}
            HideOthers();
            camera.orthographicSize=surface.transform.lossyScale.x*.65f;
            var target=new RenderTexture(512,512,24);target.Create();camera.targetTexture=target;

            // Real compositions through ApplyComposition, the path gameplay uses (stats and sea level together).
            IEnumerator World(string file,Action<int> done,params (ElementId element,double amount)[] parts)
            {
                var totals=new double[ElementComposition.Capacity];foreach(var (element,amount) in parts)totals[(int)element]=amount;
                surface.ApplyComposition(totals);yield return new WaitForSeconds(4f);
                yield return CountGlints(camera,target,file,HideOthers,done);
            }
            int none=0,land=0,few=0,sea=0;
            yield return World(null,n=>none=n,(ElementId.Stone,2000));
            yield return World("Planet-sparkle",n=>land=n,(ElementId.Diamond,1000),(ElementId.Stone,1000));
            float landStat=surface.Stats.Sparkle;
            yield return World(null,n=>few=n,(ElementId.Diamond,250),(ElementId.Stone,1750));   // one Diamond sphere among four
            float fewStat=surface.Stats.Sparkle;
            yield return World("Planet-sparkle-ocean",n=>sea=n,(ElementId.Diamond,600),(ElementId.Ocean,1400));
            float seaCover=surface.WaterCoverage;
            camera.targetTexture=null;target.Release();Destroy(target);
            Expect(none==0,"glints on a world without Diamond ("+none+" pixels)");
            Expect(land>=20,"too few glints on a Diamond and Stone world ("+land+" pixels, Sparkle "+landStat+")");
            Expect(few>0 && few<=land && fewStat>.15f,"one Diamond sphere among four must glint, less ("+few+" pixels, Sparkle "+fewStat+")");
            Expect(seaCover>.95f && sea<land/10,"glints must stay on land; an ocean world still glints ("+sea+" vs "+land+" pixels, water "+seaCover+")");
            Debug.Log("ECOSPHERE_PLANET_SPARKLE_PASSED: glinting pixels: Stone world "+none+", Diamond + Stone "+land+", one Diamond sphere of four "+few+" (Sparkle "+fewStat.ToString("0.00")+"), ocean world "+sea+" (Logs/Planet-sparkle-*.png)");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
