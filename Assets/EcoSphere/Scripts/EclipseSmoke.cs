using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real pointer shots on a level with Eclipse: normal first shot, a blind second shot (dark board and background,
        // black sun disc, night planet, cannon/ammo/aim still shown), then light again once the blind shot has resolved.
        internal IEnumerator CheckEclipse()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Eclipse: "+message);}
            Expect(eclipse,"the level must carry the Eclipse modifier");
            Vector2Int AnyCell(){foreach(var cell in board.Cells.Keys)if(cell.y<0)return cell;foreach(var cell in board.Cells.Keys)return cell;return default;}
            IEnumerator Shoot(){var target=AnyCell();int type=loadedType;yield return RealShot(type,target);while(!ready)yield return null;yield return new WaitForSeconds(eclipse.fadeSeconds+.3f);}
            float nightDim()=>Shader.GetGlobalFloat("_PlanetNightLightDim");
            while(!ready || armBusy)yield return null;
            yield return new WaitForSeconds(.3f);
            Expect(EclipseDarkness==0 && !eclipseShade.enabled && nightDim()==0,"the first shot is taken in daylight");
            CaptureGameplay("Eclipse-day.png");
            // A ringed planet (a Dust composition, settled at once) with its ring tilted to sweep its near half down across the
            // cluster: by day the ring shows but stays behind the cluster's spheres.
            var ring=planet.GetComponent<PlanetSurface>().Ring;
            yield return ShowRing(ring);
            var day=RingCoverage(ring,"Eclipse-day-ring.png");
            Expect(day.covered>=2 && day.changed>2000,$"the ring shows by day and crosses the cluster ({day.changed} ring pixels, {day.covered} spheres on its band; opacity {ring.Opacity} of {ring.TargetOpacity}, band {ring.Band.enabled})");
            Expect(day.onSpheres<=day.spherePixels/100,$"the ring stays behind the cluster ({day.onSpheres} of {day.spherePixels} sphere pixels changed)");
            int darkenings=0;void Count(AudioClip clip){if(clip==eclipse.darkenSound)darkenings++;}
            levelAudio.EffectPlayed+=Count;
            yield return Shoot();
            Expect(darkenings==1,"the eclipse sound plays as the screen fades to darkness");
            Expect(shots==1 && EclipseBlind && EclipseDarkness>=1 && eclipseShade.enabled && eclipseShadeMaterial.GetFloat("_Darkness")>=eclipse.darkness-.001f,"after the first shot resolves, the next shot is blind");
            Expect(levelSun && Mathf.Approximately(levelSun.sharedMaterial.GetFloat("_Eclipse"),1) && levelSun.transform.position.z<EclipseShadeDepth && eclipseShade.sortingOrder<levelSun.sortingOrder,"the sun's disc goes black, with the sun in front of the shade so its corona shows");
            Expect(planet.position.z-planet.lossyScale.z*.5f>EclipseShadeDepth && nightDim()>0,"the planet stays behind the shade with the cluster, darkened to the night look");
            Expect(loaded && loaded.activeInHierarchy && aim.enabled && loaded.transform.position.z<EclipseShadeDepth,"the cannon, loaded sphere and aim line stay visible");
            CaptureGameplay("Eclipse-blind.png");
            Expect(levelSun.transform.position.z<EclipseShadeDepth,"the sun stays in front of the shade through a layout refit");
            // The ring goes dark with the rest of the planet.
            yield return ShowRing(ring);
            var blind=RingCoverage(ring,"Eclipse-blind-ring.png");
            Expect(blind.changed<=20,$"the eclipse hides the planet's ring ({blind.changed} pixels still show it)");
            Debug.Log($"ECOSPHERE_ECLIPSE_RING: by day {day.changed} ring pixels with {day.onSpheres} of {day.spherePixels} sphere pixels touched ({day.covered} spheres on the band); blind {blind.changed}");
            yield return Shoot();
            Expect(darkenings==1,"no eclipse sound as the light returns");
            levelAudio.EffectPlayed-=Count;
            Expect(shots==2 && !EclipseBlind && EclipseDarkness==0 && !eclipseShade.enabled && nightDim()==0,
                "once the blind shot resolves, the next shot is in daylight again");
            yield return Shoot();
            Expect(shots==3 && EclipseBlind && eclipseShade.enabled,"every other shot is blind");
            Debug.Log("ECOSPHERE_ECLIPSE: day, blind, day, blind across real shots");
        }

        // Gives the gameplay planet a full Dust ring through its real composition path, tilted so its near half sweeps down
        // across the cluster. The level recomposes its planet every frame (Update), so this applies it again after each one
        // (coroutines resume after Update), and the caller renders straight after, in the same frame.
        IEnumerator ShowRing(PlanetRing ring)
        {
            var totals=new double[ElementComposition.Capacity];totals[(int)ElementId.Dust]=1000;totals[(int)ElementId.Stone]=1000;
            var surface=planet.GetComponent<PlanetSurface>();
            for(float t=0;t<3;t+=Time.deltaTime){surface.ApplyComposition(totals);yield return null;}
            surface.ApplyComposition(totals);
            ring.Orientation=Quaternion.Euler(PlanetVisualStyle.Current.ringTiltDegrees.x,0,0);   // lower (near) half toward the cluster
            ring.Settle();
        }

        // Renders the gameplay view with and without the ring band: how many pixels the ring changes, how many of those fall on
        // cluster spheres lying on the ring's band (sampled inside each sphere's disc), and how many spheres the band crosses.
        (int changed,int onSpheres,int spherePixels,int covered) RingCoverage(PlanetRing ring,string file)
        {
            const int width=450,height=800;
            var target=new RenderTexture(width,height,24);target.Create();SetPreviewTarget(target);
            Texture2D Shot(bool shown)
            {
                ring.Band.enabled=shown;RenderPresentation();
                var old=RenderTexture.active;RenderTexture.active=target;
                var pixels=new Texture2D(width,height,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,width,height),0,0);pixels.Apply();
                RenderTexture.active=old;return pixels;
            }
            var with=Shot(true);var without=Shot(false);ring.Band.enabled=true;
            File.WriteAllBytes(Path.Combine(Application.dataPath,"../Logs/"+file),with.EncodeToPNG());
            File.WriteAllBytes(Path.Combine(Application.dataPath,"../Logs/"+Path.GetFileNameWithoutExtension(file)+"-without.png"),without.EncodeToPNG());
            var a=with.GetPixels();var b=without.GetPixels();
            bool Changed(int i)=>Mathf.Abs(a[i].r-b[i].r)+Mathf.Abs(a[i].g-b[i].g)+Mathf.Abs(a[i].b-b[i].b)>.03f;
            int changed=0;for(int i=0;i<a.Length;i++)if(Changed(i))changed++;
            // Spheres whose centres lie on the ring's band, found where the view ray through them meets the ring's plane.
            var style=PlanetVisualStyle.Current;var band=ring.Band.transform;
            float half=.5f*band.lossyScale.x,inner=half*style.ringInnerFraction*1.1f,outer=half*style.ringOuterFraction*.9f;
            var normal=band.rotation*Vector3.forward;var centre=band.position;
            int onSpheres=0,spherePixels=0,covered=0;
            // Sampled well inside each sphere's disc: .35 of the on-screen distance between neighbouring spheres.
            float spacing=float.MaxValue;
            foreach(var first in visuals.Values)foreach(var second in visuals.Values)
                if(first && second && first!=second)
                    spacing=Mathf.Min(spacing,((Vector2)view.WorldToScreenPoint(first.transform.position)-(Vector2)view.WorldToScreenPoint(second.transform.position)).magnitude);
            float radius=spacing*.35f;
            foreach(var visual in visuals.Values)
            {
                var appearance=visual ? visual.GetComponent<SphereAppearance>() : null;if(!appearance || !appearance.surface)continue;
                var p=visual.transform.position;
                var hit=p+view.transform.forward*(Vector3.Dot(centre-p,normal)/Vector3.Dot(view.transform.forward,normal));
                float reach=(hit-centre).magnitude;if(reach<inner || reach>outer)continue;
                covered++;
                Vector2 screen=view.WorldToScreenPoint(p);
                for(int y=Mathf.FloorToInt(screen.y-radius);y<=screen.y+radius;y++)
                    for(int x=Mathf.FloorToInt(screen.x-radius);x<=screen.x+radius;x++)
                    {
                        if(x<0 || y<0 || x>=width || y>=height || (new Vector2(x,y)-screen).magnitude>radius)continue;
                        spherePixels++;if(Changed(y*width+x))onSpheres++;
                    }
            }
            SetPreviewTarget(null);target.Release();Destroy(target);Destroy(with);Destroy(without);
            return (changed,onSpheres,spherePixels,covered);
        }
    }

    public sealed class EclipseSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-eclipseSmoke"))new GameObject("Eclipse checks").AddComponent<EclipseSmoke>();}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            var record=WorldLevels.Get(1,3);if(!record.modifiers.Contains("eclipse"))record.modifiers.Add("eclipse");   // as a world that rolled it
            FindAnyObjectByType<SystemView>().OpenPlanet(3);yield return null;yield return null;
            if(!GameObject.Find("eclipse"))throw new Exception("Eclipse: setup must list the Eclipse modifier");
            var prep=FindAnyObjectByType<LevelPrepView>();prep.ChooseForTest(SphereIds.Fire,SphereIds.Void,SphereIds.Ice,SphereIds.Water);
            if(!prep.Begin.interactable)throw new Exception("Eclipse: setup cannot begin");
            prep.Begin.onClick.Invoke();yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();
            for(float t=0;t<1.5f;t+=Time.deltaTime)yield return null;
            yield return game.CheckEclipse();
            Debug.Log("ECOSPHERE_ECLIPSE_PASSED: Sunlight + Moon unlocks Eclipse; real shots alternate day and blind after the first, with a dark board and background, black-disc sun with corona, night planet, and the cannon, ammo and aim still visible");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
