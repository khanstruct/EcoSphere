using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // Singularity in play (definition: SingularityModifierDefinition; rules: SingularityRules). After the shot resolves and Chaos
    // shuffles, before the cluster turns, the spheres slide inward one at a time, each to the singularity sound.
    public sealed partial class EcoSpherePrototype
    {
        SingularityModifierDefinition singularity;
        internal int SingularityMoves {get;private set;}   // spheres pulled inward this level
        internal int SingularitySounds {get;private set;}

        void ApplySingularity()
        {
            if(preparedWorld==null)return;
            foreach(var modifier in preparedWorld.ModifierDefinitions)if(modifier is SingularityModifierDefinition definition)singularity=definition;
            if(singularity)singularity.Validate();
        }

        IEnumerator SingularityTurn()
        {
            if(!singularity || starfall)yield break;
            var moves=SingularityRules.Pull(board,cell=>IsNaturalPlacement(cell,board.Cells[cell]));
            if(moves.Count==0)yield break;
            status.text="SINGULARITY";
            foreach(var (from,to) in moves)
            {
                RemapSphereObjects(new Dictionary<Vector2Int,Vector2Int>{{from,to}});
                SingularityMoves++;
                if(!visuals.TryGetValue(to,out var sphere) || !sphere)continue;
                sphere.name=Definition(board.Cells[to]).displayName+" "+to;
                if(levelAudio){levelAudio.PlayEffect(singularity.pullSound);SingularitySounds++;}
                yield return Pull(sphere.transform,from,to);
                for(float t=0;t<singularity.pauseBetween;t+=Time.deltaTime)yield return null;
            }
            RefreshFreedGlows();
        }

        // One sphere sliding a cell inward, with a short trail.
        IEnumerator Pull(Transform sphere,Vector2Int from,Vector2Int to)
        {
            float z=sphere.localPosition.z;
            Vector2 a=BoardRules.Position(from),b=BoardRules.Position(to);
            if(sphere.TryGetComponent<TrailRenderer>(out var leftover))DestroyImmediate(leftover);
            var trail=sphere.gameObject.AddComponent<TrailRenderer>();trail.sharedMaterial=lineMaterial;trail.sortingOrder=30;
            trail.time=.12f;trail.startWidth=Radius*.8f;trail.endWidth=0;trail.minVertexDistance=.03f;
            var faded=singularity.trailColor;faded.a=0;trail.startColor=singularity.trailColor;trail.endColor=faded;
            for(float t=0;sphere && t<singularity.moveSeconds;t+=Time.deltaTime)
            {
                float p=t/singularity.moveSeconds;p=p*p*(3-2*p);
                var point=Vector2.Lerp(a,b,p);sphere.localPosition=new Vector3(point.x,point.y,z);
                yield return null;
            }
            if(!sphere)yield break;
            sphere.localPosition=new Vector3(b.x,b.y,z);trail.emitting=false;Destroy(trail,trail.time+.05f);
        }
    }
}
