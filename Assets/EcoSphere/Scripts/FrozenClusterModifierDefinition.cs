using UnityEngine;
namespace EcoSphere
{
    // Frozen Cluster (the Stationary Cluster): the cluster never turns between shots. Its world's rules carry the effect
    // (ApplyRules, via WorldModifierRules); in play, the turn that would have rotated the cluster becomes an attempt to turn that
    // strains a few degrees, trembles, and snaps back (EcoSphereFrozenCluster). It needs the cluster, so Starfall worlds drop
    // it, and it never shares a world with Continuous Rotation.
    [CreateAssetMenu(menuName="EcoSphere/Frozen Cluster Modifier")]
    public sealed class FrozenClusterModifierDefinition : WorldModifierDefinition
    {
        public override bool HasGameplay => true;
        public override void ApplyRules(WorldRules rules) { rules.rotationDegrees = 0; }

        [Header("Attempted turn")]
        [Tooltip("How far the cluster strains before snapping back, in degrees; the sign is the direction (positive: the usual turn).")] public float strainDegrees=4;
        [Range(.2f,.9f),Tooltip("Share of the attempt spent straining; the rest is the snap back.")] public float strainShare=.6f;
        [Range(0,.5f),Tooltip("The tremble while straining, as a fraction of the strain.")] public float tremble=.12f;
        [Min(.05f),Tooltip("How long the attempt lasts when there is no sound; with one, it lasts exactly as long as the sound.")] public float strainSeconds=.6f;
        [Tooltip("Played during the attempted turn; the attempt lasts exactly as long as this sound.")] public AudioClip strainSound;

        public float StrainDuration => strainSound ? strainSound.length : strainSeconds;
        // The cluster's angle away from rest at progress p (0..1): it eases out to the strain with a growing tremble, then snaps
        // back with a small damped wobble, ending at exactly 0. Never beyond strainDegrees*(1+tremble).
        public float StrainAngle(float p)
        {
            p=Mathf.Clamp01(p);
            if(p<strainShare)
            {
                float q=p/strainShare;
                return strainDegrees*(1-(1-q)*(1-q)+tremble*q*Mathf.Sin(q*Mathf.PI*14));
            }
            float r=(p-strainShare)/(1-strainShare);
            return strainDegrees*Mathf.Exp(-5*r)*Mathf.Cos(r*Mathf.PI*3.5f)*(1-r);
        }

        public override void Validate()
        {
            base.Validate();
            if(!strainSound || Mathf.Abs(strainDegrees)<.5f || Mathf.Abs(strainDegrees)>15 || strainSeconds<.05f)
                throw new System.InvalidOperationException("Invalid Frozen Cluster configuration: "+name);
        }
    }
}
