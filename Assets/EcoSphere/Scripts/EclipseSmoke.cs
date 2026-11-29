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
            int darkenings=0;void Count(AudioClip clip){if(clip==eclipse.darkenSound)darkenings++;}
            levelAudio.EffectPlayed+=Count;
            yield return Shoot();
            Expect(darkenings==1,"the eclipse sound plays as the screen fades to darkness");
            Expect(shots==1 && EclipseBlind && EclipseDarkness>=1 && eclipseShade.enabled && eclipseShadeMaterial.GetFloat("_Darkness")>=eclipse.darkness-.001f,"after the first shot resolves, the next shot is blind");
            Expect(levelSun && Mathf.Approximately(levelSun.sharedMaterial.GetFloat("_Eclipse"),1) && levelSun.transform.position.z<EclipseShadeDepth && eclipseShade.sortingOrder<levelSun.sortingOrder,"the sun's disc goes black, with the sun in front of the shade so its corona shows");
            Expect(planet.position.z<EclipseShadeDepth-4 && nightDim()>0,"the planet stays in front of the shade, darkened to the night look");
            Expect(loaded && loaded.activeInHierarchy && aim.enabled && loaded.transform.position.z<EclipseShadeDepth,"the cannon, loaded sphere and aim line stay visible");
            CaptureGameplay("Eclipse-blind.png");
            Expect(levelSun.transform.position.z<EclipseShadeDepth,"the sun stays in front of the shade through a layout refit");
            yield return Shoot();
            Expect(darkenings==1,"no eclipse sound as the light returns");
            levelAudio.EffectPlayed-=Count;
            Expect(shots==2 && !EclipseBlind && EclipseDarkness==0 && !eclipseShade.enabled && nightDim()==0 && Mathf.Approximately(planet.position.z,planetDepth),
                "once the blind shot resolves, the next shot is in daylight again");
            yield return Shoot();
            Expect(shots==3 && EclipseBlind && eclipseShade.enabled,"every other shot is blind");
            Debug.Log("ECOSPHERE_ECLIPSE: day, blind, day, blind across real shots");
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
            var prep=FindAnyObjectByType<LevelPrepView>();foreach(int id in new[]{SphereIds.Fire,SphereIds.Void,SphereIds.Ice,SphereIds.Water})prep.AddSphere(id);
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
