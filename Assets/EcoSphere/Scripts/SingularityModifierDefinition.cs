using UnityEngine;
namespace EcoSphere
{
    // Singularity: the core pulls the cluster inward. After every shot, each sphere held by the core, nearest first, moves into
    // an empty neighbouring cell one ring closer to the core, one sphere at a time, each to the singularity sound
    // (SingularityRules). Nothing is cut loose and nothing matches by moving. In play: EcoSphereSingularity.
    [CreateAssetMenu(menuName="EcoSphere/Singularity Modifier")]
    public sealed class SingularityModifierDefinition : WorldModifierDefinition
    {
        public override bool HasGameplay => true;
        [Tooltip("Played as each sphere starts moving inward.")] public AudioClip pullSound;
        [Min(.05f),Tooltip("How long one sphere takes to slide into its new cell.")] public float moveSeconds=.28f;
        [Min(0),Tooltip("Pause after each sphere settles before the next one moves.")] public float pauseBetween=.04f;
        [Tooltip("The short trail behind a moving sphere.")] public Color trailColor=new Color(.62f,.4f,1f,.75f);

        public override void Validate()
        {
            base.Validate();
            if(!pullSound || !requiresCluster || moveSeconds<.05f || pauseBetween<0)throw new System.InvalidOperationException("Invalid Singularity configuration: "+name);
        }
    }
}
