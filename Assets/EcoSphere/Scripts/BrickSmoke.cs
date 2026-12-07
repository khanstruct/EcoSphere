using System;
using System.Collections;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real pointer Brick shots: the first sphere hit is smashed and the Brick takes its cell, with no points, elements, match or
        // breakaway; Crystal and Glass shatter and Sand slips away with their own sounds; Brick, Metal, the core and an infested
        // sphere are hit normally (the alien is knocked off); a match the Brick then makes counts only its own spheres.
        internal IEnumerator CheckBrick()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Brick: "+message);}
            var brick=Definition(SphereIds.Brick);
            Expect(brick.smashesOnImpact && brick.smashSound,"Brick smashes");
            while(!ready || armBusy)yield return null;
            AudioClip heard=null;int sounds=0;void Count(AudioClip clip){if(clip==brick.smashSound || clip==Definition(SphereIds.Crystal).smashedSound || clip==Definition(SphereIds.Sand).smashedSound){heard=clip;sounds++;}}
            levelAudio.EffectPlayed+=Count;
            var target=new Vector2Int(1,-1);   // just below and right of the core: the first sphere a shot from the cannon meets
            var holder=new Vector2Int(1,0);

            // 1. Smashable spheres: smashed with their sound, the Brick takes the cell; no points, elements, match or breakaway.
            foreach(var (type,sound) in new[]{(SphereIds.Fire,brick.smashSound),(SphereIds.Crystal,Definition(SphereIds.Crystal).smashedSound),
                (SphereIds.Glass,Definition(SphereIds.Glass).smashedSound),(SphereIds.Sand,Definition(SphereIds.Sand).smashedSound)})
            {
                SetTestBoard("Brick target",(target.x,target.y,type,false),(holder.x,holder.y,SphereIds.Stone,false),(2,-1,SphereIds.Void,false));
                int smashed=SpheresSmashed,scoreBefore=score;var totals=(double[])Elements.Totals.Clone();sounds=0;heard=null;
                yield return RealShot(SphereIds.Brick,target);
                while(!ready)yield return null;
                string name=Definition(type).displayName;
                Expect(SpheresSmashed==smashed+1 && board.Cells.TryGetValue(target,out int now) && now==SphereIds.Brick && board.Cells.Count==3,$"the Brick smashes {name} and takes its cell");
                Expect(sounds==1 && heard==sound,$"smashing {name} plays {sound.name}");
                Expect(lastMatch==0 && lastRelease==0 && score==scoreBefore && Same(totals),$"a smashed {name} gives no points or elements and is neither a match nor a breakaway");
                if(type==SphereIds.Fire)CaptureGameplay("Brick-smash.png");
            }

            // 2. Spheres hit normally: Brick and Metal resist, the core is the core, an infested sphere loses its alien and stays.
            foreach(var (type,infested) in new[]{(SphereIds.Brick,false),(SphereIds.Metal,false),(SphereIds.Fire,true)})
            {
                SetTestBoard("Brick resisted",(target.x,target.y,type,infested),(holder.x,holder.y,SphereIds.Stone,false));
                int smashed=SpheresSmashed;sounds=0;
                yield return RealShot(SphereIds.Brick,target);
                while(!ready)yield return null;
                string name=(infested ? "an infested " : "")+Definition(type).displayName;
                Expect(SpheresSmashed==smashed && sounds==0 && board.Cells.TryGetValue(target,out int still) && still==type && board.Cells.Count==3,$"the Brick settles beside {name} without smashing it");
                Expect(!infested || !board.Infested.Contains(target),"the alien is knocked off as usual");
            }
            SetTestBoard("Brick core",(0,1,SphereIds.Stone,false),(-1,1,SphereIds.Void,false));
            int beforeCore=SpheresSmashed;
            yield return RealShotAt(SphereIds.Brick,()=>cluster.TransformPoint(Vector3.zero));
            while(!ready)yield return null;
            bool beside=false;foreach(var d in BoardRules.Directions)if(board.Cells.TryGetValue(d,out int t) && t==SphereIds.Brick)beside=true;
            Expect(SpheresSmashed==beforeCore && beside && board.Cells.Count==3,"the Brick settles against the core");

            // 3. A Brick that smashes into a match: only the three Bricks count; the smashed Fire adds nothing.
            SetTestBoard("Brick match",(target.x,target.y,SphereIds.Fire,false),(holder.x,holder.y,SphereIds.Brick,false),(2,-1,SphereIds.Brick,false),(0,1,SphereIds.Stone,false));
            int matchScore=score;var before=(double[])Elements.Totals.Clone();
            yield return RealShot(SphereIds.Brick,target);
            while(!ready)yield return null;
            var expected=new ElementLedger((double[])before.Clone());for(int i=0;i<3;i++)expected.Add(brick,ElementScoring.MatchRate(3));
            Expect(lastMatch==3 && score==matchScore+3*ElementScoring.MatchRate(3) && Same(expected.Totals) && !board.Cells.ContainsKey(target),"the Bricks match as usual and the smashed Fire adds nothing");
            levelAudio.EffectPlayed-=Count;
            Debug.Log($"ECOSPHERE_BRICK: {SpheresSmashed} spheres smashed; Brick, Metal, the core and infested spheres resisted");

            bool Same(double[] other){for(int i=0;i<other.Length;i++)if(Math.Abs(other[i]-Elements.Totals[i])>1e-9)return false;return true;}
        }
    }

    public sealed class BrickSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-brickSmoke"))new GameObject("Brick checks").AddComponent<BrickSmoke>();}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            var record=TestWorlds.Plain(1,3,"Brick");record.modifiers.Add("alien-infestation");   // aliens to knock off an infested sphere
            WorldModifierRules.Apply(record,WorldCatalog.Current);
            FindAnyObjectByType<SystemView>().OpenPlanet(3);yield return null;yield return null;
            var prep=FindAnyObjectByType<LevelPrepView>();prep.ChooseForTest(SphereIds.Brick,SphereIds.Fire,SphereIds.Stone,SphereIds.Void);
            if(!prep.Begin.interactable)throw new Exception("Brick: setup cannot begin");
            prep.Begin.onClick.Invoke();yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();
            for(float t=0;t<1.5f;t+=Time.deltaTime)yield return null;
            yield return game.CheckBrick();
            Debug.Log("ECOSPHERE_BRICK_PASSED: Brick smashes the first sphere it hits (Brick, Metal, the core and infested spheres excepted) with no points, match or breakaway");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
