using System.Collections;
using UnityEngine;
namespace EcoSphere
{
    // Frozen Cluster in play (definition: FrozenClusterModifierDefinition). The world's rules already hold the cluster still;
    // where the turn would rotate it, the cluster tries to turn instead, a reminder that the ice holds it.
    public sealed partial class EcoSpherePrototype
    {
        FrozenClusterModifierDefinition frozenCluster;
        internal float LastStrainSeconds {get;private set;}   // measured, from the sound starting to the cluster settling
        internal float LastStrainPeak {get;private set;}      // the furthest the cluster got, in degrees

        void ApplyFrozenCluster()
        {
            if(preparedWorld==null)return;
            foreach(var modifier in preparedWorld.ModifierDefinitions)if(modifier is FrozenClusterModifierDefinition definition)frozenCluster=definition;
            if(frozenCluster)frozenCluster.Validate();
        }

        // The attempted turn: strains, trembles and snaps back to exactly where it was, lasting as long as its sound.
        IEnumerator AttemptFrozenTurn()
        {
            if(!frozenCluster)yield break;
            status.text="CLUSTER FROZEN";
            float duration=frozenCluster.StrainDuration,started=Time.time,peak=0;
            if(levelAudio)levelAudio.PlayEffect(frozenCluster.strainSound);
            while(Time.time<started+duration)
            {
                float angle=frozenCluster.StrainAngle((Time.time-started)/duration);peak=Mathf.Max(peak,Mathf.Abs(angle));
                cluster.rotation=Quaternion.Euler(0,0,spinAngle+angle);
                yield return null;
            }
            cluster.rotation=Quaternion.Euler(0,0,spinAngle);
            LastStrainSeconds=Time.time-started;LastStrainPeak=peak;
        }
    }
}
