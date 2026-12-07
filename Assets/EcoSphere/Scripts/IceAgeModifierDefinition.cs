using UnityEngine;
namespace EcoSphere
{
    // Ice Age: after every shot that makes no match, one sphere is affected. With frost already on the board, a frosted sphere
    // is more likely to freeze into a snowball than a new sphere is to frost over. A frosted sphere behaves normally; a snowball
    // has lost its type: it never matches, gives no points or elements, and a shot that hits one shatters it and flies on.
    // Rules: IceAgeRules. In play: EcoSphereIceAge.
    [CreateAssetMenu(menuName="EcoSphere/Ice Age Modifier")]
    public sealed class IceAgeModifierDefinition : WorldModifierDefinition
    {
        public override bool HasGameplay => true;
        [Range(0,1),Tooltip("With frost on the board: the chance a frosted sphere freezes into a snowball instead of a new sphere frosting over.")]
        public float snowballChance=.65f;
        [Header("Frost")]
        public Sprite frostOverlay;
        [Min(.5f),Tooltip("The overlay's width as a multiple of the sphere's diameter.")] public float frostSize=1.04f;
        [Min(.05f),Tooltip("Seconds for frost to spread over a sphere.")] public float frostSeconds=.35f;
        [Tooltip("Played as a sphere frosts over, and as a frosted sphere freezes into a snowball.")] public AudioClip freezeSound;
        [Header("Snowball")]
        public Texture2D snowballSurface;
        public Color snowballTint=Color.white;
        [Tooltip("Played as a snowball breaks (hit by a shot, broken away or struck by a laser).")] public AudioClip snowballSound;
        public SphereBurst snowballBurst=SphereBurst.Shatter;
        public Color snowballBurstColor=Color.white;

        public override void Validate()
        {
            base.Validate();
            if(!frostOverlay || !snowballSurface || !freezeSound || !snowballSound || snowballChance<0 || snowballChance>1 || frostSeconds<.05f || snowballBurstColor.a<=0)
                throw new System.InvalidOperationException("Invalid Ice Age configuration: "+name);
        }
    }
}
