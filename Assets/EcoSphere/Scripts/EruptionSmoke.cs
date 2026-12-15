using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real pointer shots on small test boards (rotation held at 0): a missed shot makes the Volcano erupt Lava into a cell
        // beside it, never one touching the core, to the magma sound; the Lava is natural (never ammo) and its mark doesn't
        // outlive it; it can replace a sphere; a match, an infested Volcano and a power-up shot erupt nothing; a lost shot erupts.
        internal IEnumerator CheckEruption()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Eruption: "+message);}
            var volcano=Definition(SphereIds.Volcano);
            Expect(volcano.missEruption && volcano.missEruption.id==SphereIds.Lava && volcano.eruptSound && volcano.eruptSound.name=="magma","Volcano erupts Lava to magma");
            var played=new List<AudioClip>();levelAudio.EffectPlayed+=played.Add;
            void Board(params (int x,int y,int type,bool infested)[] cells){SetTestBoard("Eruption test",cells);board.Natural.Clear();}
            IEnumerator Shoot(int type,Vector2Int aimCell)
            {
                while(!ready || projectile || armBusy)yield return null;
                played.Clear();
                yield return RealShot(type,aimCell);
                while(!ready)yield return null;
            }
            var source=new Vector2Int(0,-2);
            void ExpectErupted(int before,string when)
            {
                Expect(EruptionCount==before+1 && LastEruption.HasValue,when+": the Volcano erupts once ("+(EruptionCount-before)+")");
                var (from,to)=LastEruption.Value;
                Expect(from==source && Array.IndexOf(BoardRules.Directions,to-from)>=0,when+": the Lava is beside the Volcano ("+to+")");
                Expect(!NaturalOccurrence.TouchesCore(to),when+": never beside the core ("+to+")");
                Expect(board.Cells.TryGetValue(to,out int type) && type==SphereIds.Lava && visuals[to].name.StartsWith(volcano.missEruption.displayName),when+": the cell now holds Lava");
                Expect(IsNaturalPlacement(to,SphereIds.Lava) && board.Natural.Contains(to),when+": the erupted Lava is natural");
                Expect(!new List<int>(ElementTypes()).Contains(SphereIds.Lava),when+": natural Lava is never offered as ammo");
                Expect(played.Contains(volcano.eruptSound),when+": the magma sound plays");
            }
            while(!ready || projectile || armBusy)yield return null;

            // 1. Misses: each makes the Volcano erupt Lava beside it, never beside the core (the Void holding it touches the core).
            Board((0,-1,SphereIds.Void,false),(0,-2,SphereIds.Volcano,false),(1,0,SphereIds.Fire,false));
            // A different type each time, so no three ever gather into a match.
            int[] misses={SphereIds.Stone,SphereIds.Fire,SphereIds.Void};
            for(int i=0;i<misses.Length;i++)
            {
                int before=EruptionCount;
                yield return Shoot(misses[i],new Vector2Int(1,0));
                Expect(lastMatch==0,"miss "+(i+1)+" makes no match");
                ExpectErupted(before,"miss "+(i+1));
                if(i==0)
                {
                    // The Volcano vibrates while the Lava swells out of it, then settles back on its cell.
                    var mountain=visuals[source];Vector3 home=BoardRules.Position(source);float moved=0;
                    Expect(Shaking.Contains(mountain),"the Volcano vibrates while it erupts");
                    for(int f=0;f<6;f++){moved=Mathf.Max(moved,Vector3.Distance(mountain.transform.localPosition,home));yield return null;}
                    Expect(moved>.005f && moved<=volcano.eruptShake*Radius*2+.001f,"it shakes a little around its cell ("+moved+")");
                    CaptureGameplay("Eruption.png");
                    yield return new WaitForSeconds(volcano.eruptSeconds+.1f);
                    Expect(!Shaking.Contains(mountain) && Vector3.Distance(mountain.transform.localPosition,home)<1e-4f,"it stops and settles back once the Lava is out");
                    var lava=visuals[LastEruption.Value.to];
                    Expect(lava.transform.localScale==Vector3.one && Vector3.Distance(lava.transform.localPosition,BoardRules.Position(LastEruption.Value.to))<1e-4f,"the Lava has reached its cell at full size");
                }
            }
            Expect(!loaded || loadedType!=SphereIds.Lava,"the cannon never loads natural Lava");

            // 2. Its mark goes with it: a natural Lava removed leaves no mark for whatever fills its cell.
            var gone=LastEruption.Value.to;board.Cells.Remove(gone);ForgetEmptyNatural();
            Expect(!board.Natural.Contains(gone),"a removed Lava's natural mark is forgotten");

            // 3. With every free cell beside it taken, the Lava replaces a sphere there.
            var stones=new[]{new Vector2Int(1,-2),new Vector2Int(-1,-1),new Vector2Int(-1,-2),new Vector2Int(0,-3),new Vector2Int(1,-3)};
            Board((0,-1,SphereIds.Void,false),(0,-2,SphereIds.Volcano,false),(1,0,SphereIds.Fire,false),
                (1,-2,SphereIds.Stone,false),(-1,-1,SphereIds.Stone,false),(-1,-2,SphereIds.Stone,false),(0,-3,SphereIds.Stone,false),(1,-3,SphereIds.Stone,false));
            int replacedBefore=EruptionCount;
            yield return Shoot(SphereIds.Fire,new Vector2Int(1,0));
            Expect(lastMatch==0,"two Fires make no match");
            ExpectErupted(replacedBefore,"full neighbours");
            Expect(Array.IndexOf(stones,LastEruption.Value.to)>=0,"the Lava replaces one of the Stones around the Volcano ("+LastEruption.Value.to+")");
            int left=0;foreach(var cell in stones)if(board.Cells.TryGetValue(cell,out int t) && t==SphereIds.Stone)left++;
            Expect(left==stones.Length-1,"exactly one Stone is replaced ("+left+" left)");
            yield return new WaitForSeconds(volcano.eruptSeconds+.1f);
            Expect(GameObject.Find("Eruption test "+LastEruption.Value.to)==null,"the replaced Stone is gone once the Lava covers it");
            CaptureGameplay("Eruption-replace.png");

            // 4. A shot that makes a match erupts nothing.
            Board((0,-1,SphereIds.Void,false),(1,-1,SphereIds.Void,false),(0,-2,SphereIds.Volcano,false),(1,0,SphereIds.Fire,false));
            int matchedBefore=EruptionCount;
            yield return Shoot(SphereIds.Void,new Vector2Int(1,-1));
            Expect(lastMatch>=3 && EruptionCount==matchedBefore && !played.Contains(volcano.eruptSound),"a matching shot erupts nothing");

            // 5. An infested Volcano doesn't erupt.
            Board((0,-1,SphereIds.Void,false),(0,-2,SphereIds.Volcano,true),(1,0,SphereIds.Fire,false));
            int infestedBefore=EruptionCount;
            yield return Shoot(SphereIds.Stone,new Vector2Int(1,0));
            Expect(lastMatch==0 && EruptionCount==infestedBefore,"an infested Volcano erupts nothing");

            // 6. A shot lost out the bottom is a miss too (exercised directly: the lost path calls this); a power-up's isn't.
            while(!ready || projectile || armBusy)yield return null;
            Board((0,-1,SphereIds.Void,false),(0,-2,SphereIds.Volcano,false),(1,0,SphereIds.Fire,false));
            int lostBefore=EruptionCount;played.Clear();
            ErodeAfterLostShot(SphereIds.Laser);
            Expect(EruptionCount==lostBefore,"a lost power-up shot erupts nothing");
            ErodeAfterLostShot(SphereIds.Stone);
            ExpectErupted(lostBefore,"lost shot");
            levelAudio.EffectPlayed-=played.Add;
        }
    }

    public sealed class EruptionSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-eruptionSmoke"))new GameObject("Eruption checks").AddComponent<EruptionSmoke>();}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            TestWorlds.Plain(1,3,"Eruption");
            FindAnyObjectByType<SystemView>().OpenPlanet(3);yield return null;yield return null;
            var prep=FindAnyObjectByType<LevelPrepView>();prep.ChooseForTest(SphereIds.Fire,SphereIds.Void,SphereIds.Stone,SphereIds.Volcano);
            if(!prep.Begin.interactable)throw new Exception("Eruption: setup cannot begin");
            prep.Begin.onClick.Invoke();yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();
            for(float t=0;t<1.5f;t+=Time.deltaTime)yield return null;
            yield return game.CheckEruption();
            Debug.Log("ECOSPHERE_ERUPTION_PASSED: real-shot misses make the Volcano erupt natural Lava beside it (never beside the core) to magma, never ammo, replacing a sphere when it must; no eruption on a match, from an infested Volcano or a power-up's lost shot; a lost shot erupts");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
