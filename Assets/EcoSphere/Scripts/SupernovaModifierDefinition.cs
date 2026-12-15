using UnityEngine;
namespace EcoSphere
{
    // Supernova: the core is unstable. Every shot that makes no match shakes it harder, cracks it further and plays a rumble; at
    // `unmatchedShotsToExplode` it explodes, flinging the whole cluster off the screen, and the level is lost. A power-up sphere
    // never counts. The cracks are drawn in code (no art). The explosion plays its own sound, then the Creation Failed voice.
    // In play: EcoSphereSupernova.
    [CreateAssetMenu(menuName="EcoSphere/Supernova Modifier")]
    public sealed class SupernovaModifierDefinition : WorldModifierDefinition
    {
        public override bool HasGameplay => true;
        [Header("Pressure")]
        [Min(1),Tooltip("Shots without a match before the core explodes.")] public int unmatchedShotsToExplode=5;
        [Tooltip("Played each time a shot makes no match.")] public AudioClip rumbleSound;
        [Header("Shaking")]
        [Min(0),Tooltip("How far the core jolts after each unmatched shot, in sphere radii per stage (stage 1 is the first unmatched shot).")] public float shakePerStage=.04f;
        [Min(.05f),Tooltip("How long that jolt lasts, easing out.")] public float shakeSeconds=.9f;
        [Min(0),Tooltip("A constant tremble between shots, in sphere radii per stage.")] public float tremblePerStage=.008f;
        [Min(1),Tooltip("Shakes per second.")] public float shakeFrequency=38;
        [Header("Cracks (drawn in code)")]
        [Min(1),Tooltip("New cracks each stage; some branch from earlier ones.")] public int cracksPerStage=2;
        [Range(0,1),Tooltip("Chance a new crack branches from an existing one rather than starting near the centre.")] public float branchChance=.5f;
        [Range(2,20),Tooltip("Jagged segments from a crack's start to the rim.")] public int crackSegments=6;
        [Range(0,90),Tooltip("How far each segment may turn from heading outward, in degrees.")] public float crackJag=38;
        [Min(.001f),Tooltip("Crack width in sphere radii at stage 1; later stages widen every crack.")] public float crackWidth=.08f;
        [Min(0),Tooltip("Extra width per stage, in sphere radii.")] public float crackWidthPerStage=.02f;
        [Tooltip("The crack's dark edge.")] public Color crackEdgeColor=new Color(.12f,.03f,.01f,.95f);
        [Tooltip("The molten light inside a crack at stage 1.")] public Color crackGlowColor=new Color(1,.55f,.15f,1);
        [Tooltip("The light inside the cracks at the last stage before it explodes.")] public Color crackHotColor=new Color(1,.96f,.8f,1);
        [Header("Explosion")]
        [Tooltip("The core's explosion animation (the Bomb's blast; its own sound is left out).")] public BlastEffect explosion;
        [Tooltip("Played as the core explodes, before the Creation Failed voice.")] public AudioClip explosionSound;
        [Min(1),Tooltip("The explosion's size in sphere diameters.")] public float explosionDiameters=6;
        [Min(.1f),Tooltip("Speed the spheres are flung at, in world units per second (random between the two).")] public Vector2 flingSpeed=new Vector2(9,16);
        [Min(0),Tooltip("Spin of a flung sphere, degrees per second (random up to this).")] public float flingSpin=540;
        [Min(.2f),Tooltip("How long the flung spheres fly before they are gone (they leave the screen well before).")] public float flingSeconds=1.6f;
        public string failMessage="SUPERNOVA · NO REWARDS · R TO RESTART";

        // The crack light at a stage (1 .. unmatchedShotsToExplode - 1), from glowing orange to near white.
        public Color GlowAt(int stage)=>Color.Lerp(crackGlowColor,crackHotColor,unmatchedShotsToExplode<=2 ? 1 : (stage-1f)/(unmatchedShotsToExplode-2f));
        public float WidthAt(int stage)=>crackWidth+crackWidthPerStage*(stage-1);

        public override void Validate()
        {
            base.Validate();
            if(!rumbleSound || !explosion || !explosionSound || unmatchedShotsToExplode<1 || cracksPerStage<1 || flingSpeed.x<=0 || flingSpeed.y<flingSpeed.x || !requiresCluster)
                throw new System.InvalidOperationException("Invalid Supernova configuration: "+name);
        }
    }
}
