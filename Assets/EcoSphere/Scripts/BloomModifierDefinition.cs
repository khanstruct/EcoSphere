using UnityEngine;
namespace EcoSphere
{
    // Bloom: every few shots six petals grow out of the core, one after another from the top right going clockwise, each pushing
    // its wedge of the cluster one cell outward (BloomRules). New spheres of the types still in play grow beneath them, and the
    // petals fall away like leaves. Growing never makes a match. The bloom lasts exactly as long as its sound. In play: EcoSphereBloom.
    [CreateAssetMenu(menuName="EcoSphere/Bloom Modifier")]
    public sealed class BloomModifierDefinition : WorldModifierDefinition
    {
        public override bool HasGameplay => true;
        [Min(1)] public int shotsPerBloom=5;
        [Header("Petals")]
        public Sprite petal;
        [Min(.3f),Tooltip("A petal's width in sphere diameters.")] public float petalSize=1.15f;
        [Range(0,360),Tooltip("The screen angle the first petal grows toward (60 = top right); the rest follow clockwise.")] public float firstPetalDegrees=60;
        [Range(.1f,1),Tooltip("Share of the bloom each petal takes to slide out; the rest staggers their starts so the last finishes as the sound ends.")]
        public float petalGrowShare=.4f;
        [Tooltip("Played as the petals grow; the bloom lasts exactly as long.")] public AudioClip growSound;
        [Tooltip("Used when there is no grow sound.")] [Min(.2f)] public float bloomSeconds=1.6f;
        [Header("Falling petals")]
        [Min(.2f)] public float fallSeconds=2.2f;
        [Min(.1f),Tooltip("Downward drift, units per second.")] public float fallSpeed=1.4f;
        [Min(0),Tooltip("How far a petal sways side to side.")] public float swayDistance=.35f;
        [Min(.1f),Tooltip("Sways per second.")] public float swayRate=.9f;
        [Range(0,90),Tooltip("How far a petal rocks either way as it sways.")] public float rockDegrees=30;
        [Range(0,1),Tooltip("Share of the fall before the petal starts fading.")] public float fadeFrom=.35f;

        public float BloomDuration=>growSound ? growSound.length : bloomSeconds;
        public float PetalGrowSeconds=>BloomDuration*petalGrowShare;
        public float PetalStagger=>(BloomDuration-PetalGrowSeconds)/(BoardRules.Directions.Length-1);

        public override void Validate()
        {
            base.Validate();
            if(!petal || !growSound || !requiresCluster || shotsPerBloom<1 || fadeFrom>=1)throw new System.InvalidOperationException("Invalid Bloom configuration: "+name);
        }
    }
}
