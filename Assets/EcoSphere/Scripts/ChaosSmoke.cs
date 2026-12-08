using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // A real pointer shot on a Chaos level: once it resolves (no match), the spheres held by the core shuffle into each
        // other's places, each model with its own type and alien, while a freed Moon floating alone stays put.
        internal IEnumerator CheckChaos()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Chaos: "+message);}
            Expect(chaos && Shuffles==0,"the level carries Chaos");
            while(!ready || armBusy)yield return null;
            var d=BoardRules.Directions;
            var ring=new[]{SphereIds.Fire,SphereIds.Water,SphereIds.Void,SphereIds.Stone,SphereIds.Fire,SphereIds.Water};
            var cells=new List<(int x,int y,int type,bool infested)>();
            for(int i=0;i<d.Length;i++)cells.Add((d[i].x,d[i].y,ring[i],false));
            var plant=d[0]*2;var moon=d[0]*4;   // a gap at d[0]*3 leaves the Moon floating on its own
            cells.Add((plant.x,plant.y,SphereIds.Plant,true));cells.Add((moon.x,moon.y,SphereIds.Moon,false));
            SetTestBoard("Chaos",cells.ToArray());
            Expect(board.Disconnected().Contains(moon) && board.Cells.ContainsKey(moon),"the Moon floats free and stays");
            var typeOf=new Dictionary<GameObject,int>();var cellOf=new Dictionary<GameObject,Vector2Int>();
            foreach(var pair in visuals){typeOf.Add(pair.Value,board.Cells[pair.Key]);cellOf.Add(pair.Value,pair.Key);}
            var plantModel=visuals[plant];var moonModel=visuals[moon];
            var counts=new Dictionary<int,int>();foreach(var type in board.Cells.Values)counts[type]=counts.TryGetValue(type,out int n) ? n+1 : 1;
            counts[SphereIds.Ice]=1;

            // Fire an Ice (nothing to match) at the lowest sphere, well away from the infested Plant.
            Vector2Int target=d[0];foreach(var cell in d)if(BoardRules.Position(cell).y<BoardRules.Position(target).y-.01f)target=cell;
            int sounds=0;void Count(AudioClip clip){if(clip==chaos.shuffleSound)sounds++;}
            levelAudio.EffectPlayed+=Count;
            yield return RealShot(SphereIds.Ice,target);
            while(activeShuffleFlights==0 && !ready)yield return null;
            for(float t=0;t<chaos.ShuffleDuration*.5f;t+=Time.deltaTime)yield return null;
            CaptureGameplay("Chaos-shuffle.png");
            while(!ready)yield return null;
            CaptureGameplay("Chaos-after.png");

            levelAudio.EffectPlayed-=Count;
            Expect(Shuffles==1 && lastMatch==0,"the shot made no match, and the board shuffled once after it");
            Expect(sounds==1,"the chaos sound plays with the shuffle");
            Expect(Mathf.Abs(LastShuffleSeconds-chaos.shuffleSound.length)<.1f,$"the shuffle lasts as long as the sound ({LastShuffleSeconds:0.00}s for a {chaos.shuffleSound.length:0.00}s sound)");
            var after=new Dictionary<int,int>();foreach(var type in board.Cells.Values)after[type]=after.TryGetValue(type,out int n) ? n+1 : 1;
            Expect(after.Count==counts.Count,"the same types after the shuffle");
            foreach(var pair in counts)Expect(after.TryGetValue(pair.Key,out int n) && n==pair.Value,"the same amount of each type after the shuffle");
            int moved=0;
            foreach(var pair in visuals)
            {
                Expect(pair.Value && ((Vector2)pair.Value.transform.localPosition-BoardRules.Position(pair.Key)).sqrMagnitude<.0001f,"every model settles on its new cell");
                if(typeOf.TryGetValue(pair.Value,out int type))
                {
                    Expect(type==board.Cells[pair.Key],"each model keeps its own type as it moves");
                    if(cellOf[pair.Value]!=pair.Key)moved++;
                }
                else Expect(board.Cells[pair.Key]==SphereIds.Ice,"the only new model is the shot");
            }
            Expect(moved>=2,"spheres moved to new places");
            Expect(visuals[moon]==moonModel && board.Cells[moon]==SphereIds.Moon,"the floating Moon stayed put");
            Expect(board.Infested.Count==1,"the alien is still there");
            foreach(var cell in board.Infested)Expect(visuals[cell]==plantModel && board.Cells[cell]==SphereIds.Plant,"the alien rode its Plant to its new place");
            Debug.Log($"ECOSPHERE_CHAOS: the board shuffled after the shot in {LastShuffleSeconds:0.00}s to a {chaos.shuffleSound.length:0.00}s sound; {moved} spheres moved with their types and alien, and the floating Moon stayed");

            // A natural sphere rides the shuffles but never lands touching the core, where it could never break away.
            var natural=d[1]*2;var full=new List<(int x,int y,int type,bool infested)>();
            foreach(var cell in d){full.Add((cell.x,cell.y,SphereIds.Fire,false));full.Add((cell.x*2,cell.y*2,SphereIds.Water,false));}
            full.RemoveAll(entry=>entry.x==natural.x && entry.y==natural.y);full.Add((natural.x,natural.y,SphereIds.Spirit,false));
            SetTestBoard("Chaos natural",full.ToArray());
            var placement=new NaturalSpherePlacement{sphereId=SphereIds.Spirit,cell=natural};preparedWorld.naturalSpheres.Add(placement);
            try
            {
                var spiritModel=visuals[natural];var places=new HashSet<Vector2Int>();
                for(int i=0;i<8;i++)
                {
                    yield return Shuffle();
                    Vector2Int at=default;foreach(var pair in visuals)if(pair.Value==spiritModel)at=pair.Key;
                    Expect(board.Cells[at]==SphereIds.Spirit && IsNaturalPlacement(at,SphereIds.Spirit),"the natural sphere is still tracked where it landed");
                    Expect(!NaturalOccurrence.TouchesCore(at),"a natural sphere never shuffles next to the core (landed at "+at+")");
                    places.Add(at);
                }
                Expect(places.Count>=2,"the natural sphere still moves with the shuffles");
            }
            finally{preparedWorld.naturalSpheres.Remove(placement);}
        }
    }

    public sealed class ChaosSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-chaosSmoke"))new GameObject("Chaos checks").AddComponent<ChaosSmoke>();}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            var record=WorldLevels.Get(1,3);record.modifiers.Clear();record.modifiers.Add("chaos");   // as a world that rolled it
            FindAnyObjectByType<SystemView>().OpenPlanet(3);yield return null;yield return null;
            if(!GameObject.Find("chaos"))throw new Exception("Chaos: setup must list the Chaos modifier");
            var prep=FindAnyObjectByType<LevelPrepView>();prep.ChooseForTest(SphereIds.Fire,SphereIds.Void,SphereIds.Ice,SphereIds.Water);
            if(!prep.Begin.interactable)throw new Exception("Chaos: setup cannot begin");
            prep.Begin.onClick.Invoke();yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();
            for(float t=0;t<1.5f;t+=Time.deltaTime)yield return null;
            yield return game.CheckChaos();
            Debug.Log("ECOSPHERE_CHAOS_PASSED: Magic + Void unlocks Chaos levels: the board shuffles after each shot, spheres keep their types, aliens and smog");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
