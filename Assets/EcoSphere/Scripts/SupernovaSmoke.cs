using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real pointer shots on a Supernova level: a matching shot leaves the core alone; each shot with no match raises the
        // stage, plays the rumble, jolts the core harder and adds cracks (code-drawn lines on the core, hotter each stage); the
        // fifth explodes the core (the blast), flings every sphere off the screen and loses the level.
        internal IEnumerator CheckSupernova()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Supernova: "+message);}
            Expect(supernova && coreSphere && coreSphere.activeSelf,"the level carries Supernova around a visible core");
            while(!ready || armBusy)yield return null;
            Expect(SupernovaStage==0 && SupernovaCracks==0 && !crackRoot,"the core starts whole");
            int rumbles=0;void Count(AudioClip clip){if(clip==supernova.rumbleSound)rumbles++;}
            levelAudio.EffectPlayed+=Count;
            const int F=SphereIds.Fire,S=SphereIds.Stone,V=SphereIds.Void;

            // 1. A shot that makes a match leaves the core alone.
            SetTestBoard("Supernova match",(0,-1,F,false),(1,-1,F,false),(0,1,S,false));
            yield return RealShot(F,new Vector2Int(1,-1));
            while(!ready && !failed)yield return null;
            Expect(lastMatch>=3 && SupernovaStage==0 && rumbles==0 && !crackRoot,"a matching shot doesn't strain the core");

            // 2. Four shots with no match: each raises the stage, rumbles, jolts harder and cracks the core further.
            var shakes=new List<float>();
            for(int stage=1;stage<supernova.unmatchedShotsToExplode;stage++)
            {
                SetTestBoard("Supernova miss "+stage,(0,-1,F,false),(0,1,S,false));
                yield return RealShot(V,new Vector2Int(0,-1));
                float most=0;
                while(!ready && !failed){most=Mathf.Max(most,CoreShake.magnitude/Radius);yield return null;}
                for(float t=0;t<.3f;t+=Time.deltaTime){most=Mathf.Max(most,CoreShake.magnitude/Radius);yield return null;}
                shakes.Add(most);
                Expect(!failed && lastMatch==0 && SupernovaStage==stage && rumbles==stage,$"unmatched shot {stage} raises the stage and rumbles (stage {SupernovaStage}, {rumbles} rumbles)");
                var lines=crackRoot ? crackRoot.GetComponentsInChildren<LineRenderer>() : new LineRenderer[0];
                Expect(crackRoot && crackRoot.IsChildOf(coreSphere.transform) && SupernovaCracks==stage*supernova.cracksPerStage && lines.Length==SupernovaCracks*2,
                    $"stage {stage} draws {stage*supernova.cracksPerStage} cracks on the core ({SupernovaCracks} cracks, {lines.Length} lines)");
                foreach(var line in lines)
                {
                    for(int i=0;i<line.positionCount;i++)Expect(((Vector2)line.GetPosition(i)).magnitude<=Radius*.95f,"a crack stays on the core's face");
                    if(line.name=="Crack glow"){Color want=supernova.GlowAt(stage),got=line.startColor;Expect(Mathf.Abs(want.r-got.r)+Mathf.Abs(want.g-got.g)+Mathf.Abs(want.b-got.b)<.03f,$"the cracks glow hotter each stage (stage {stage}: {got}, expected {want})");}
                }
                Expect(most>0,"the core shakes after an unmatched shot");
                if(stage==1)CaptureGameplay("Supernova-stage1.png");
            }
            Expect(shakes[shakes.Count-1]>shakes[0]*1.5f,$"each unmatched shot shakes the core harder ({string.Join(", ",shakes.ConvertAll(s=>s.ToString("0.000")))} radii)");
            CaptureGameplay("Supernova-stage4.png");

            // 3. The fifth: the core explodes, every sphere flies off the screen, and the level is lost.
            SetTestBoard("Supernova last",(0,-1,F,false),(0,1,S,false),(1,0,S,false),(-1,0,S,false));
            int spheres=board.Cells.Count+1;   // the shot settles before the core goes
            var flung=new List<GameObject>();foreach(var model in visuals.Values)flung.Add(model);
            var voices=new List<AudioClip>();void Voice(AudioClip clip)=>voices.Add(clip);levelAudio.VoiceQueued+=Voice;
            bool blastSound=false;void Blast(AudioClip clip){if(clip==supernova.explosion.sound)blastSound=true;}levelAudio.EffectPlayed+=Blast;
            yield return RealShot(V,new Vector2Int(0,-1));
            foreach(var model in visuals.Values)if(!flung.Contains(model))flung.Add(model);
            for(float t=0;t<5 && !SupernovaExploded;t+=Time.deltaTime)yield return null;
            Expect(SupernovaExploded && failed && status.text==supernova.failMessage && !coreSphere.activeSelf && rumbles==supernova.unmatchedShotsToExplode-1,
                "the fifth unmatched shot explodes the core and loses the level");
            levelAudio.VoiceQueued-=Voice;levelAudio.EffectPlayed-=Blast;
            Expect(voices.Count>=2 && voices[voices.Count-2]==supernova.explosionSound && voices[voices.Count-1]==levelAudio.creationFailed && !blastSound,
                $"the supernova sound plays, then Creation Failed (queued: {string.Join(", ",voices.ConvertAll(v=>v?v.name:"none"))}; blast sound {blastSound})");
            Expect(SupernovaFlung==spheres && board.Cells.Count==0 && visuals.Count==0,$"every sphere is flung away ({SupernovaFlung} of {spheres})");
            Expect(LastBlastEffect && LastBlastEffect.transform.lossyScale.x>Radius*2,"the core explodes in a large blast");
            for(float t=0;t<.25f;t+=Time.deltaTime)yield return null;
            CaptureGameplay("Supernova-explosion.png");
            for(float t=0;t<.5f;t+=Time.deltaTime)yield return null;
            foreach(var model in flung)if(model)
            {
                var screen=view.WorldToViewportPoint(model.transform.position);
                Expect(screen.x<-.05f || screen.x>1.05f || screen.y<-.05f || screen.y>1.05f || Vector2.Distance(model.transform.position,cluster.position)>Radius*12,
                    "the spheres fly out from the core towards the screen's edges");
            }
            for(float t=0;t<supernova.flingSeconds;t+=Time.deltaTime)yield return null;
            foreach(var model in flung)Expect(!model,"flung spheres are gone once off the screen");
            levelAudio.EffectPlayed-=Count;
            for(float t=0;t<3 && !LevelPopupOpen;t+=Time.unscaledDeltaTime)yield return null;
            ExpectCentredPopup(FailedTitle,RetryLabel,ContinueLabel,"Supernova");
            Debug.Log($"ECOSPHERE_SUPERNOVA: a match spares the core; unmatched shots 1-{supernova.unmatchedShotsToExplode-1} rumble, crack ({SupernovaCracks} cracks) and shake it harder " +
                $"({string.Join(", ",shakes.ConvertAll(s=>s.ToString("0.000")))} radii); shot {supernova.unmatchedShotsToExplode} explodes it and flings {SupernovaFlung} spheres away");
        }
    }

    public sealed class SupernovaSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-supernovaSmoke"))new GameObject("Supernova checks").AddComponent<SupernovaSmoke>();}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            var record=TestWorlds.Plain(1,3,"Supernova");record.modifiers.Add("supernova");
            WorldModifierRules.Apply(record,WorldCatalog.Current);
            FindAnyObjectByType<SystemView>().OpenPlanet(3);yield return null;yield return null;
            if(!GameObject.Find("supernova"))throw new Exception("Supernova: setup must list the Supernova modifier");
            var prep=FindAnyObjectByType<LevelPrepView>();prep.ChooseForTest(SphereIds.Fire,SphereIds.Void,SphereIds.Water,SphereIds.Stone);
            if(!prep.Begin.interactable)throw new Exception("Supernova: setup cannot begin");
            prep.Begin.onClick.Invoke();yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();
            for(float t=0;t<1.5f;t+=Time.deltaTime)yield return null;
            yield return game.CheckSupernova();
            Debug.Log("ECOSPHERE_SUPERNOVA_PASSED: unmatched shots crack and shake the core with a rumble; the fifth explodes it, flings the cluster off the screen and fails the level");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
