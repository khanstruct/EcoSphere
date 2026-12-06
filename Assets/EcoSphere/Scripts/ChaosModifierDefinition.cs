using UnityEngine;
namespace EcoSphere
{
    // Chaos: after a shot resolves (and before the cluster rotates), the spheres attached to the board shuffle into each other's
    // places: the same types and amounts in the same cells. Spheres that land together don't match; only a shot joins them.
    // Rules: ChaosRules. In play: EcoSphereChaos.
    [CreateAssetMenu(menuName="EcoSphere/Chaos Modifier")]
    public sealed class ChaosModifierDefinition : WorldModifierDefinition
    {
        public override bool HasGameplay => true;
        [Min(1),Tooltip("Shots between shuffles (lost shots count).")] public int shotsPerShuffle=1;
        [Header("Motion")]
        [Min(.05f),Tooltip("How long the shuffle lasts when there is no shuffle sound; with one, it lasts exactly as long as the sound.")] public float shuffleSeconds=.6f;
        [Min(0),Tooltip("Random delay spread between the spheres' departures (they all arrive together as the shuffle ends).")] public float shuffleStagger=.15f;
        [Min(0),Tooltip("How far each sphere bows out to the side on its way (world units).")] public float arc=.5f;
        [Header("Look and sound")]
        public Color trailColor=new Color(.78f,.52f,1f,.8f);
        [Tooltip("Played as the shuffle starts; the shuffle lasts exactly as long as this sound.")] public AudioClip shuffleSound;

        // Seconds from the first sphere leaving to every sphere settling.
        public float ShuffleDuration => shuffleSound ? shuffleSound.length : shuffleSeconds;

        public override void Validate()
        {
            base.Validate();
            if(shotsPerShuffle<1 || shuffleSeconds<.05f || shuffleStagger<0 || shuffleStagger>=ShuffleDuration || arc<0)throw new System.InvalidOperationException("Invalid Chaos configuration: "+name);
        }
    }
}
