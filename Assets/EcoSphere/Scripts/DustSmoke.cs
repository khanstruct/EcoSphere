using System;
using System.Collections;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real pointer Dust shots: against a sphere of another type, or the core, the shot crumbles in flight (a burst, the dust
        // sound, a lost shot, the board untouched) unless the cell it settles into touches Dust; against Dust it attaches, and three
        // Dust match as usual.
        internal IEnumerator CheckDust()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Dust: "+message);}
            var dust=Definition(SphereIds.Dust);
            Expect(dust.crumblesOnOtherContact && dust.crumbleSound,"Dust crumbles");
            while(!ready || armBusy)yield return null;
            int sounds=0;void Count(AudioClip clip){if(clip==dust.crumbleSound)sounds++;}
            levelAudio.EffectPlayed+=Count;
            var target=new Vector2Int(1,-1);   // just below and right of the core: the first sphere a shot from the cannon meets
            var holder=new Vector2Int(1,0);

            // 1. Other types crumble the shot: no attachment, a burst where it fell apart, the dust sound, a lost shot.
            foreach(var type in new[]{SphereIds.Fire,SphereIds.Stone,SphereIds.Crystal})
            {
                SetTestBoard("Dust target",(target.x,target.y,type,false),(holder.x,holder.y,SphereIds.Stone,false));
                int crumbled=CrumbledShots,lostBefore=lost,scoreBefore=score;sounds=0;
                yield return RealShot(SphereIds.Dust,target);
                while(!ready)yield return null;
                string name=Definition(type).displayName;
                Expect(CrumbledShots==crumbled+1 && lost==lostBefore+1 && sounds==1,$"a Dust shot crumbles against {name} with the dust sound");
                Expect(LastCrumbleBurst && board.Cells.Count==2 && !board.Cells.ContainsValue(SphereIds.Dust) && score==scoreBefore,$"the crumbled shot leaves a burst and an unchanged board ({name})");
                if(type==SphereIds.Fire){for(int i=0;i<4;i++)yield return null;CaptureGameplay("Dust-crumble.png");}
            }
            // 2. The core crumbles it too.
            SetTestBoard("Dust core",(0,1,SphereIds.Stone,false),(-1,1,SphereIds.Void,false));
            int beforeCore=CrumbledShots;
            yield return RealShotAt(SphereIds.Dust,()=>cluster.TransformPoint(Vector3.zero));
            while(!ready)yield return null;
            Expect(CrumbledShots==beforeCore+1 && !board.Cells.ContainsValue(SphereIds.Dust),"a Dust shot crumbles against the core");

            // 3. Dust settles against Dust without crumbling.
            SetTestBoard("Dust on dust",(target.x,target.y,SphereIds.Dust,false),(holder.x,holder.y,SphereIds.Stone,false));
            int beforeSettle=CrumbledShots;sounds=0;
            yield return RealShot(SphereIds.Dust,target);
            while(!ready)yield return null;
            int dustCount=0;foreach(var cell in board.Cells)if(cell.Value==SphereIds.Dust)dustCount++;
            Expect(CrumbledShots==beforeSettle && sounds==0 && dustCount==2,"a Dust shot settles against Dust");

            // 4. Striking another type is fine when the cell it settles into also touches Dust: Fire with Dust on both sides, so
            // either cell below the Fire touches one.
            SetTestBoard("Dust beside dust",(target.x,target.y,SphereIds.Fire,false),(0,-1,SphereIds.Dust,false),(2,-1,SphereIds.Dust,false),(holder.x,holder.y,SphereIds.Stone,false));
            int beforeBeside=CrumbledShots;sounds=0;var placed=new System.Collections.Generic.HashSet<Vector2Int>(board.Cells.Keys);
            yield return RealShot(SphereIds.Dust,target);
            while(!ready)yield return null;
            Vector2Int? landed=null;foreach(var cell in board.Cells)if(!placed.Contains(cell.Key) && cell.Value==SphereIds.Dust)landed=cell.Key;
            Expect(CrumbledShots==beforeBeside && sounds==0 && landed.HasValue && (landed.Value-target).sqrMagnitude<=2 && board.Cells.TryGetValue(target,out int fire) && fire==SphereIds.Fire,
                "a Dust shot that strikes Fire but settles beside Dust stays (landed "+landed+")");
            if(landed.HasValue)CaptureGameplay("Dust-beside-dust.png");

            // 5. Three Dust match as usual.
            SetTestBoard("Dust match",(target.x,target.y,SphereIds.Dust,false),(holder.x,holder.y,SphereIds.Dust,false),(0,1,SphereIds.Stone,false));
            int matchScore=score;
            yield return RealShot(SphereIds.Dust,target);
            while(!ready)yield return null;
            Expect(lastMatch==3 && score>matchScore && !board.Cells.ContainsValue(SphereIds.Dust),"three Dust match");
            levelAudio.EffectPlayed-=Count;
            Debug.Log($"ECOSPHERE_DUST: {CrumbledShots} Dust shots crumbled (Fire, Stone, Crystal, the core); Dust settled on Dust, beside Dust after striking Fire, and matched");
        }
    }

    public sealed class DustSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-dustSmoke"))new GameObject("Dust checks").AddComponent<DustSmoke>();}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            var record=TestWorlds.Plain(1,3,"Dust");
            WorldModifierRules.Apply(record,WorldCatalog.Current);
            FindAnyObjectByType<SystemView>().OpenPlanet(3);yield return null;yield return null;
            var prep=FindAnyObjectByType<LevelPrepView>();prep.ChooseForTest(SphereIds.Dust,SphereIds.Fire,SphereIds.Stone,SphereIds.Void);
            if(!prep.Begin.interactable)throw new Exception("Dust: setup cannot begin");
            prep.Begin.onClick.Invoke();yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();
            for(float t=0;t<1.5f;t+=Time.deltaTime)yield return null;
            yield return game.CheckDust();
            Debug.Log("ECOSPHERE_DUST_PASSED: Dust shots crumble unless they settle touching Dust (burst, dust sound, lost shot), and attach and match beside Dust");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
