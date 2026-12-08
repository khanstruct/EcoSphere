using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // Chaos in play (definition: ChaosModifierDefinition; rules: ChaosRules). The turn order is: the shot resolves (matches,
    // breakaways, smog), the shuffle, then the cluster's rotation or Starfall's descent.
    public sealed partial class EcoSpherePrototype
    {
        ChaosModifierDefinition chaos;
        System.Random chaosRandom;
        int shotsSinceShuffle,activeShuffleFlights;
        internal int Shuffles {get;private set;}
        internal float LastShuffleSeconds {get;private set;}   // measured, from the sound starting to every sphere settling

        void ApplyChaos()
        {
            if(preparedWorld==null)return;
            foreach(var modifier in preparedWorld.ModifierDefinitions)if(modifier is ChaosModifierDefinition definition)chaos=definition;
            if(!chaos)return;
            chaos.Validate();chaosRandom=new System.Random(preparedWorld.seed^0xc4a05);
        }

        // Time Warp: the shots toward the next shuffle as a shot is fired, and putting them back.
        System.Action CaptureChaos()
        {
            if(!chaos)return null;
            int since=shotsSinceShuffle;
            return ()=>shotsSinceShuffle=since;
        }

        // The turn's shuffle, when one is due.
        IEnumerator ChaosTurn()
        {
            if(!chaos || ++shotsSinceShuffle<chaos.shotsPerShuffle)yield break;
            shotsSinceShuffle=0;
            yield return Shuffle();
        }

        // Moves every cell-keyed scene object riding on a sphere along with BoardRules.MoveSpheres, and natural spheres' places, so
        // releasing a moved natural sphere still counts.
        void RemapSphereObjects(IReadOnlyDictionary<Vector2Int,Vector2Int> moves)
        {
            BoardRules.RemapCells(visuals,moves);BoardRules.RemapCells(aliens,moves);BoardRules.RemapCells(smogCovers,moves);
            if(preparedWorld==null)return;
            var placed=new List<(NaturalSpherePlacement natural,Vector2Int to)>();
            foreach(var natural in preparedWorld.naturalSpheres)if(moves.TryGetValue(NaturalCell(natural),out var to))placed.Add((natural,to));
            foreach(var entry in placed)naturalCells[entry.natural]=entry.to;
        }

        IEnumerator Shuffle()
        {
            var cells=ChaosRules.Shufflable(board);
            if(cells.Count<2)yield break;
            status.text="CHAOS";
            // Natural spheres stay clear of the core, where they could never break away (none on Starfall, which has no core).
            var moves=ChaosRules.Shuffle(board,cells,chaosRandom,starfall ? null : (System.Predicate<Vector2Int>)(cell=>IsNaturalPlacement(cell,board.Cells[cell])));
            RemapSphereObjects(moves);
            Shuffles++;
            // The shuffle lasts exactly as long as its sound: each sphere leaves after its own small delay and flies for the
            // rest of that time, so they all settle together as the sound ends.
            float duration=chaos.ShuffleDuration,started=Time.time;
            if(levelAudio)levelAudio.PlayEffect(chaos.shuffleSound);
            foreach(var move in moves)
            {
                if(move.Key==move.Value || !visuals.TryGetValue(move.Value,out var sphere) || !sphere)continue;
                sphere.name=Definition(board.Cells[move.Value]).displayName+" "+move.Value;
                StartCoroutine(Fly(sphere.transform,move.Key,move.Value,started,duration));
            }
            while(activeShuffleFlights>0)yield return null;
            LastShuffleSeconds=Time.time-started;
            RefreshFreedGlows();
        }

        // A sphere's flight to its new cell, bowing out to one side with a short trail; it lands `duration` after `started`.
        IEnumerator Fly(Transform sphere,Vector2Int from,Vector2Int to,float started,float duration)
        {
            activeShuffleFlights++;
            try
            {
                float z=sphere.localPosition.z;
                Vector2 a=BoardRules.Position(from),b=BoardRules.Position(to);
                Vector2 side=Vector2.Perpendicular((b-a).normalized)*chaos.arc*(Random.value<.5f ? -1 : 1);
                if(sphere.TryGetComponent<TrailRenderer>(out var leftover))DestroyImmediate(leftover);   // a trail from a shuffle just before, still fading
                var trail=sphere.gameObject.AddComponent<TrailRenderer>();trail.sharedMaterial=lineMaterial;trail.sortingOrder=30;
                trail.time=.14f;trail.startWidth=Radius*.9f;trail.endWidth=0;trail.minVertexDistance=.03f;
                var faded=chaos.trailColor;faded.a=0;trail.startColor=chaos.trailColor;trail.endColor=faded;
                float leave=started+Random.Range(0,chaos.shuffleStagger),land=started+duration;
                while(sphere && Time.time<leave)yield return null;
                while(sphere && Time.time<land)
                {
                    float p=Mathf.SmoothStep(0,1,Mathf.InverseLerp(leave,land,Time.time));
                    Vector2 point=Vector2.Lerp(a,b,p)+side*Mathf.Sin(p*Mathf.PI);
                    sphere.localPosition=new Vector3(point.x,point.y,z);
                    yield return null;
                }
                if(!sphere)yield break;
                sphere.localPosition=new Vector3(b.x,b.y,z);trail.emitting=false;
                Destroy(trail,trail.time+.05f);
            }
            finally{activeShuffleFlights--;}
        }
    }
}
