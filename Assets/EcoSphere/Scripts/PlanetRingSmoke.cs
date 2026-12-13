using System;
using System.Collections;
using System.IO;
using UnityEngine;
namespace EcoSphere
{
    // Run with PlanetMoonTools.Smoke and -planetRingSmoke. Real compositions through ApplyComposition on the gameplay planet:
    // a world without Dust has no ring; Dust fades a ring in slowly (partly shown after a second, fully after its appear time),
    // tilted so it shows as an ellipse, never edge-on; Dust tints it pale purple, Ice bluer and whiter, Fire and Plasma red,
    // Sunlight orange. Captures the real gameplay view (Logs/Planet-ring-gameplay.png) and each tint (Logs/Planet-ring-*.png).
    public sealed class PlanetRingSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-planetRingSmoke"))new GameObject("Planet ring checks").AddComponent<PlanetRingSmoke>();}
        static void Expect(bool value,string message){if(!value)throw new Exception("Planet ring: "+message);}
        static void Apply(PlanetSurface surface,params (ElementId element,double amount)[] parts)
        {
            var totals=new double[ElementComposition.Capacity];foreach(var (element,amount) in parts)totals[(int)element]=amount;
            surface.ApplyComposition(totals);
        }
        IEnumerator Start()
        {
            yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();game.enabled=false;   // the level would re-apply its own composition
            var surface=FindAnyObjectByType<PlanetSurface>();surface.rotationSpeed=0;
            var ring=surface.Ring;Expect(ring,"the gameplay planet has no ring object");
            var style=PlanetVisualStyle.Current;

            // 1. Dust fades the ring in slowly, in the real gameplay view.
            Apply(surface,(ElementId.Dust,1000),(ElementId.Stone,1000));
            yield return new WaitForSeconds(1);
            float early=ring.Opacity,goal=ring.TargetOpacity;
            Expect(goal>.5f && early>0 && early<goal*.5f,"the ring must start fading in, slowly (after 1s "+early+" of "+goal+")");
            yield return new WaitForSeconds(style.ringAppearSeconds+1);
            Expect(Mathf.Abs(ring.Opacity-ring.TargetOpacity)<.01f && ring.Band.enabled,"the ring must finish fading in ("+ring.Opacity+")");
            game.CaptureGameplay("Planet-ring-gameplay.png");

            // 2. The planet and its ring alone, framed to measure the ring outside the globe's disk.
            foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))canvas.enabled=false;
            var camera=game.GameplayView;camera.transform.position=surface.transform.position+new Vector3(0,0,-15);camera.transform.rotation=Quaternion.identity;
            camera.orthographic=true;camera.aspect=1;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
            camera.orthographicSize=surface.transform.lossyScale.x*1.1f;
            var target=new RenderTexture(256,256,24);target.Create();camera.targetTexture=target;
            var terrain=surface.GetComponent<Renderer>();
            float diskPixels=.5f*surface.transform.lossyScale.x/camera.orthographicSize*128*1.06f;   // the globe and a little rim
            (int count,Color mean) Measure(string file)
            {
                foreach(var other in FindObjectsByType<Renderer>(FindObjectsSortMode.None))if(other!=terrain && other!=ring.Band)other.enabled=false;
                camera.Render();var old=RenderTexture.active;RenderTexture.active=target;
                var pixels=new Texture2D(256,256,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,256,256),0,0);pixels.Apply();RenderTexture.active=old;
                File.WriteAllBytes(Path.Combine(Application.dataPath,"../Logs/"+file),pixels.EncodeToPNG());
                int count=0;Color sum=Color.clear;
                for(int y=0;y<256;y++)for(int x=0;x<256;x++)
                {
                    if(new Vector2(x-127.5f,y-127.5f).magnitude<=diskPixels)continue;
                    var c=pixels.GetPixel(x,y);if(c.r+c.g+c.b<.12f)continue;
                    count++;sum+=c;
                }
                Destroy(pixels);
                return (count,count>0 ? sum/count : Color.clear);
            }
            IEnumerator World(params (ElementId element,double amount)[] parts)
            {
                Apply(surface,parts);yield return new WaitForSeconds(3);ring.Settle();yield return null;
            }
            var dust=Measure("Planet-ring-dust.png");
            Expect(dust.count>1500,"the Dust ring must show well beyond the globe ("+dust.count+" pixels)");
            Expect(dust.mean.b>dust.mean.g && dust.mean.r>dust.mean.g,"Dust tints the ring pale purple ("+dust.mean+")");
            // Gravity makes the same Dust ring more visible.
            yield return World((ElementId.Dust,250),(ElementId.Stone,1750));float faint=ring.TargetOpacity;var faintPixels=Measure("Planet-ring-faint.png");
            yield return World((ElementId.Dust,250),(ElementId.Gravity,500),(ElementId.Stone,1250));float boosted=ring.TargetOpacity;var boostedPixels=Measure("Planet-ring-gravity.png");
            Expect(faint>0 && boosted>faint*1.3f && boostedPixels.mean.grayscale>faintPixels.mean.grayscale,"Gravity must make a Dust ring more visible ("+faint+" -> "+boosted+")");
            yield return World((ElementId.Gravity,1000),(ElementId.Stone,1000));
            Expect(ring.TargetOpacity==0,"Gravity alone draws no ring");
            yield return World((ElementId.Dust,1000),(ElementId.Stone,1000));
            // A random tilt that is never edge-on: an ellipse, its narrow side at least cos(76°) of its width.
            var normal=ring.Orientation*Vector3.back;
            Expect(Mathf.Abs(normal.z)>=Mathf.Cos(style.ringTiltDegrees.y*Mathf.Deg2Rad)-1e-3f && Mathf.Abs(normal.z)<.9f,"the ring must be tilted but never edge-on ("+normal+")");

            yield return World((ElementId.Dust,600),(ElementId.Ice,600),(ElementId.Stone,800));var ice=Measure("Planet-ring-ice.png");
            yield return World((ElementId.Dust,600),(ElementId.Fire,600),(ElementId.Stone,800));var fire=Measure("Planet-ring-fire.png");
            yield return World((ElementId.Dust,600),(ElementId.Plasma,600),(ElementId.Stone,800));var plasma=Measure("Planet-ring-plasma.png");
            yield return World((ElementId.Dust,600),(ElementId.Sunlight,600),(ElementId.Stone,800));var sun=Measure("Planet-ring-sunlight.png");
            Expect(ice.mean.b>=ice.mean.r && ice.mean.g>dust.mean.g*.98f,"Ice turns the ring blue-white ("+ice.mean+")");
            Expect(fire.mean.r>fire.mean.g*1.3f && plasma.mean.r>plasma.mean.g*1.3f,"Fire and Plasma turn the ring red ("+fire.mean+", "+plasma.mean+")");
            Expect(sun.mean.r>sun.mean.g && sun.mean.g>sun.mean.b*1.15f,"Sunlight turns the ring orange ("+sun.mean+")");

            // 3. Another world seed tilts it another way; a world without Dust has none.
            var first=ring.Orientation;surface.SetFeatureSeed(surface.FeatureSeed+7919);yield return null;
            Expect(Quaternion.Angle(first,ring.Orientation)>1,"another world must tilt its ring another way");
            yield return World((ElementId.Stone,2000));var none=Measure("Planet-ring-none.png");
            Expect(none.count==0 && !ring.Band.enabled,"a world without Dust has no ring ("+none.count+" pixels)");
            camera.targetTexture=null;target.Release();Destroy(target);

            // 4. Completed-world previews (Results, System) show the ring at once, tinted, and zoom out to keep it in frame.
            SpherePreview Preview(float ringStat,int seed)
            {
                var go=new GameObject("Ring preview",typeof(RectTransform),typeof(UnityEngine.UI.RawImage));var preview=go.AddComponent<SpherePreview>();
                preview.surfaceMaterial=terrain.sharedMaterial;preview.featureSeed=seed;
                var stats=new PlanetStats();stats[PlanetStat.Ring]=ringStat;stats[PlanetColorTrait.Ring]=new Color(1,.4f,.35f,.8f);preview.planetStats=stats;return preview;
            }
            var ringed=Preview(1,surface.FeatureSeed);var bare=Preview(0,surface.FeatureSeed);yield return null;yield return null;
            Expect(ringed.Ring && ringed.Ring.Band.enabled && Mathf.Approximately(ringed.Ring.Opacity,ringed.Ring.TargetOpacity) && ringed.Ring.Tint.g<.8f,"a ringed world's preview shows its tinted ring at once");
            Expect(ringed.Ring.Orientation==ring.Orientation,"the preview tilts the ring as the gameplay planet does for the same seed");
            float reach=ringed.Ring.Extent*ringed.Ring.transform.parent.lossyScale.x;
            Expect(ringed.PreviewCamera.orthographicSize>=reach && ringed.PreviewCamera.orthographicSize>1,"a ringed preview zooms out to keep the ring in frame");
            Expect(bare.Ring && !bare.Ring.Band.enabled && Mathf.Approximately(bare.PreviewCamera.orthographicSize,1),"a ringless preview keeps its framing");
            ringed.PreviewCamera.Render();var previous=RenderTexture.active;var texture=(RenderTexture)ringed.GetComponent<UnityEngine.UI.RawImage>().texture;RenderTexture.active=texture;
            var shot=new Texture2D(texture.width,texture.height,TextureFormat.RGBA32,false);shot.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);shot.Apply();RenderTexture.active=previous;
            File.WriteAllBytes(Path.Combine(Application.dataPath,"../Logs/Planet-ring-preview.png"),shot.EncodeToPNG());Destroy(shot);
            Debug.Log("ECOSPHERE_PLANET_RING_PASSED: fades in over "+style.ringAppearSeconds+"s ("+early.ToString("0.00")+" after 1s); one Dust sphere "+faint.ToString("0.00")+", with Gravity "+boosted.ToString("0.00")+"; ring pixels Dust "+dust.count+
                ", none without Dust; mean colors Dust "+Hex(dust.mean)+", Ice "+Hex(ice.mean)+", Fire "+Hex(fire.mean)+", Plasma "+Hex(plasma.mean)+", Sunlight "+Hex(sun.mean)+" (Logs/Planet-ring-*.png)");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
        static string Hex(Color color)=>"#"+ColorUtility.ToHtmlStringRGB(color);
    }
}
