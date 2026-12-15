using UnityEngine;
namespace EcoSphere
{
    // Continuous Rotation: the cluster turns slowly and steadily throughout play instead of once per round. Its world's rules
    // drop the per-round turn (ApplyRules, via WorldModifierRules); in play the cluster spins on its own (EcoSphereContinuousRotation).
    // It needs the cluster, so Starfall worlds drop it, and it never shares a world with Frozen Cluster. Stasis holds the spin;
    // a Time Warp spins it backwards; a round passed without a shot (Orbit) speeds it up for a moment.
    [CreateAssetMenu(menuName="EcoSphere/Continuous Rotation Modifier")]
    public sealed class ContinuousRotationModifierDefinition : WorldModifierDefinition
    {
        public override bool HasGameplay => true;
        public override void ApplyRules(WorldRules rules) { rules.rotationDegrees = 0; }

        [Header("The spin")]
        [Range(-45,45),Tooltip("How fast the cluster turns, in degrees per second; the sign is the direction (positive: the way the usual turn goes).")]
        public float degreesPerSecond=8;
        [Header("A round passed without a shot (Orbit)")]
        [Min(1),Tooltip("How many times its usual speed the cluster reaches at the burst's peak (it eases up to it and back down).")]
        public float passedRoundSpeedup=8;
        [Min(0),Tooltip("How long the burst lasts, in seconds. 0: no burst.")]
        public float passedRoundSeconds=1;
        [Header("Time Warp")]
        [Range(0,2),Tooltip("How far the cluster spins backwards while a Time Warp rewinds a shot, in whole turns (0.75: three quarters of a turn).")]
        public float rewindTurns=.75f;

        public override void Validate()
        {
            base.Validate();
            if(Mathf.Abs(degreesPerSecond)<.5f || Mathf.Abs(degreesPerSecond)>45 || rewindTurns<0 || rewindTurns>2 || passedRoundSpeedup<1 || passedRoundSeconds<0)
                throw new System.InvalidOperationException("Invalid Continuous Rotation configuration: "+name);
        }
    }
}
