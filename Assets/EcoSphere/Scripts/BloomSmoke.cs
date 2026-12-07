using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real pointer shots on a Bloom level: nothing for four shots; after the fifth, six petals grow out of the core from the top
        // right going clockwise to the blossom-grow sound (lasting as long as it), each wedge moves one cell outward with its
        // spheres, new spheres of the types in play fill ring 1 without matching, and the petals fall away like leaves.
        internal IEnumerator CheckBloom()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Bloom: "+message);}
            Expect(bloom,"the level carries Bloom");
            while(!ready || armBusy)yield return null;
            // Two rings of the level's own types; the test shots use types not on the board, so nothing matches.
            var ring=new List<(int x,int y,int type,bool infested)>();var types=new[]{SphereIds.Fire,SphereIds.Void,SphereIds.Ice,SphereIds.Water};
            // A gap at (1,-1) and (2,-2) leaves (2,-1) held only by (1,0), across the seam between wedges 0 and 5: the bloom cuts it off.
            var gap=new[]{new Vector2Int(1,-1),new Vector2Int(2,-2)};var seamHeld=new Vector2Int(2,-1);
            int n=0;for(int x=-2;x<=2;x++)for(int y=-2;y<=2;y++){var c=new Vector2Int(x,y);int r=BloomRules.Ring(c);if(r>=1 && r<=2 && Array.IndexOf(gap,c)<0)ring.Add((x,y,types[n++%types.Length],false));}
            SetTestBoard("Bloom",ring.ToArray());
            int sounds=0;void Count(AudioClip clip){if(clip==bloom.growSound)sounds++;}
            levelAudio.EffectPlayed+=Count;
            var shotTypes=new[]{SphereIds.Sunlight,SphereIds.Stone,SphereIds.Sunlight,SphereIds.Stone,SphereIds.Air};
            for(int shot=0;shot<shotTypes.Length;shot++)
            {
                // Alternate the far left and far right sides, so the shots never stack a column toward the cannon that the bloom
                // would then push into it.
                Vector2Int side=default;float best=float.NegativeInfinity;float sign=shot%2==0 ? -1 : 1;
                foreach(var cell in board.Cells.Keys){float x=sign*cluster.TransformPoint(BoardRules.Position(cell)).x;if(x>best){best=x;side=cell;}}
                yield return RealShot(shotTypes[shot],side);
                if(shot<shotTypes.Length-1){while(!ready && !failed)yield return null;Expect(!failed,"the test shots keep the level alive");Expect(Blooms==0 && sounds==0,$"nothing blooms after {shot+1} shot(s)");}
            }
            // The fifth shot: watch the petals grow.
            while(growingPetals==0)yield return null;
            for(float t=0;t<bloom.BloomDuration*.55f;t+=Time.deltaTime)yield return null;
            CaptureGameplay("Bloom-growing.png");
            while(Blooms==0)yield return null;
            Expect(sounds==1 && Mathf.Abs(LastBloomSeconds-bloom.growSound.length)<.1f,$"the bloom plays blossom-grow once and lasts as long as it ({LastBloomSeconds:0.00}s for {bloom.growSound.length:0.00}s)");
            float spin=cluster.eulerAngles.z;
            Expect(Mathf.Abs(Mathf.DeltaAngle(LastPetalOrder[0]*60+spin,bloom.firstPetalDegrees))<=30.01f,"the first petal grows toward the top right");
            for(int i=1;i<6;i++)
            {
                Expect(Mathf.Abs(Mathf.DeltaAngle(LastPetalOrder[i-1]*60,LastPetalOrder[i]*60)+60)<.01f,"the petals follow clockwise");
                Expect(Mathf.Abs(LastPetalStarts[i]-LastPetalStarts[i-1]-bloom.PetalStagger)<.08f,"each petal starts after the one before");
            }
            // What the seams cut off, worked out from the board as it was: the pushed spheres plus a full ring 1, minus what the
            // core no longer holds. The seam-held sphere is among it.
            var expected=new BoardRules();foreach(var move in BloomRules.Push(LastBloomBefore.Keys))expected.Cells[move.Value]=LastBloomBefore[move.Key];
            foreach(var d in BoardRules.Directions)expected.Cells[d]=SphereIds.Fire;
            var cut=expected.Disconnected();var seamTo=seamHeld+BoardRules.Directions[BloomRules.Wedge(seamHeld)];
            Expect(cut.Contains(seamTo),"the sphere held only across a seam is cut off");
            Expect(LastBloomReleased==cut.Count && score>LastBloomScoreBefore,$"what the seams cut off ({cut.Count}) falls away as a breakaway ({LastBloomReleased})");
            foreach(var c in cut)Expect(!board.Cells.ContainsKey(c) && !visuals.ContainsKey(c),$"the cut-off sphere at {c} is gone");
            // Every other sphere moved one cell out along its wedge, keeping its type; its model sits in its new cell.
            foreach(var entry in LastBloomBefore)
            {
                if(entry.Key==Vector2Int.zero)continue;
                var to=entry.Key+BoardRules.Directions[BloomRules.Wedge(entry.Key)];
                if(cut.Contains(to))continue;
                Expect(board.Cells.TryGetValue(to,out int type) && type==entry.Value,$"the sphere at {entry.Key} moved out to {to}");
                Expect(Vector2.Distance(visuals[to].transform.localPosition,BoardRules.Position(to))<.01f,$"the model at {to} sits in its cell");
            }
            var inPlay=new HashSet<int>();foreach(var entry in LastBloomBefore)if(Definition(entry.Value).AmmoEligible)inPlay.Add(entry.Value);
            foreach(var d in BoardRules.Directions)Expect(board.Cells.TryGetValue(d,out int grown) && inPlay.Contains(grown) && visuals.ContainsKey(d),"a new sphere of a type in play grows beside the core");
            var loose=board.Disconnected();
            Expect(board.Cells.Count==LastBloomBefore.Count+6-cut.Count && loose.Count==0,$"six new spheres, and everything left is held by the core ({LastBloomBefore.Count}->{board.Cells.Count}; loose {string.Join(" ",loose)})");
            Expect(score-LastBloomScoreBefore==cut.Count*ElementScoring.Breakaway,$"growing makes no match: only the cut-off spheres score, as a breakaway ({score-LastBloomScoreBefore})");
            // The petals fall like leaves, swaying, rocking and fading out before the bottom.
            Expect(FallingPetals.Count==6,"all six petals fall together");
            var startY=new List<float>();foreach(var petal in FallingPetals)startY.Add(petal.transform.position.y);
            float rocked=0;bool captured=false;
            while(FallingPetals.Count>0)
            {
                foreach(var petal in FallingPetals)
                {
                    if(!petal)continue;
                    Expect(petal.transform.position.y-Radius>Bottom || petal.color.a<.05f,"a petal fades before it reaches the bottom");
                    rocked=Mathf.Max(rocked,Mathf.Abs(Mathf.DeltaAngle(petal.transform.eulerAngles.z,0)));
                }
                if(!captured && FallingPetals.Count>0 && FallingPetals[0] && FallingPetals[0].color.a<.9f){CaptureGameplay("Bloom-falling.png");captured=true;}
                yield return null;
            }
            Expect(GameObject.Find("Bloom petal 1")==null,"the petals are gone once they have fallen");
            levelAudio.EffectPlayed-=Count;
            while(!ready && !failed)yield return null;
            Expect(!failed,"a bloom that keeps clear of the edges leaves the level in play");
            CaptureGameplay("Bloom-after.png");
            Debug.Log($"ECOSPHERE_BLOOM: bloomed after shot 5 in {LastBloomSeconds:0.00}s; petals {string.Join(",",LastPetalOrder)}; {board.Cells.Count} spheres");
        }
    }

    public sealed class BloomSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-bloomSmoke"))new GameObject("Bloom checks").AddComponent<BloomSmoke>();}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            var record=TestWorlds.Plain(1,3,"Bloom");record.modifiers.Add("bloom");WorldModifierRules.Apply(record,WorldCatalog.Current);   // as a world that rolled it
            FindAnyObjectByType<SystemView>().OpenPlanet(3);yield return null;yield return null;
            if(!GameObject.Find("bloom"))throw new Exception("Bloom: setup must list the Bloom modifier");
            var prep=FindAnyObjectByType<LevelPrepView>();prep.ChooseForTest(SphereIds.Fire,SphereIds.Void,SphereIds.Ice,SphereIds.Water);
            if(!prep.Begin.interactable)throw new Exception("Bloom: setup cannot begin");
            prep.Begin.onClick.Invoke();yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();
            for(float t=0;t<1.5f;t+=Time.deltaTime)yield return null;
            yield return game.CheckBloom();
            Debug.Log("ECOSPHERE_BLOOM_PASSED: Forest + Forest unlocks Bloom levels: every 5 shots the core blooms, pushing the cluster out and growing new spheres");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
