using UnityEngine;
namespace EcoSphere
{
    // Alien Hive: a few aliens to start, and an egg in place of the core that hatches a new alien every few shots
    // (HiveCycle). The aliens themselves (art, animation, overlay, sounds, knock-off rules) are the Alien Infestation species.
    [CreateAssetMenu(menuName="EcoSphere/Hive Modifier")]
    public sealed class HiveModifierDefinition : WorldModifierDefinition
    {
        public override bool HasGameplay => true;   // implemented by EcoSphereHive
        [Tooltip("The species that hatches; its look, sounds and rules are shared with Alien Infestation.")]
        public InfestationModifierDefinition aliens;
        [Min(0),Tooltip("Aliens on the cluster at the start (fewer than an infestation).")] public int minimumInfested=3,maximumInfested=5;
        [Tooltip("The egg by stage, seen from above: closed, open (eyes inside), wide open (an alien waiting on it).")]
        public Sprite closedEgg,openEgg,wideOpenEgg;
        [Range(.3f,1),Tooltip("The egg's width as a fraction of its sprite canvas; the egg is drawn a core sphere wide.")]
        public float eggCanvasFraction=.7f;
        [Header("Eyes in the open egg")]
        public Color eyeColor=new Color(1,.12f,.06f);
        [Range(.01f,.3f),Tooltip("Each eye's size as a fraction of the egg's width.")] public float eyeSize=.07f;
        [Range(0,.5f),Tooltip("Distance between the eyes as a fraction of the egg's width.")] public float eyeSpacing=.16f;
        [Min(.5f)] public float blinkInterval=3;
        [Range(0,.9f),Tooltip("Random variation of the blink interval.")] public float blinkVariation=.4f;
        [Min(.02f)] public float blinkSeconds=.14f;
        [Min(.05f),Tooltip("Seconds for a hatched alien's leap onto a sphere.")] public float leapSeconds=.5f;
        [Header("Sounds")]
        [Tooltip("Each time the egg changes stage (opening, closing, or struck shut).")] public AudioClip stageSound;
        [Tooltip("A hatched alien crawling onto a sphere beside the egg.")] public AudioClip crawlSound;
        [Tooltip("A hatched alien leaping onto a sphere farther from the egg.")] public AudioClip leapSound;

        public Sprite EggFor(HiveCycle.Stage stage)=>stage==HiveCycle.Stage.Closed ? closedEgg : stage==HiveCycle.Stage.Open ? openEgg : wideOpenEgg;

        public override void Validate()
        {
            base.Validate();
            if(!aliens || maximumInfested<minimumInfested || !stageSound || !crawlSound || !leapSound || !closedEgg || !openEgg || !wideOpenEgg || blinkSeconds>=blinkInterval*(1-blinkVariation))
                throw new System.InvalidOperationException("Invalid hive configuration: "+name);
            aliens.Validate();
        }
    }

    // The egg's state, advanced once per turn after the shot resolves: closed -> open -> wide open (an alien waits on it)
    // -> the alien leaps onto a sphere and the egg closes again. A shot that settles beside the core strikes the egg:
    // it closes at once (knocking off a waiting alien) and does not advance at the end of that turn.
    public sealed class HiveCycle
    {
        public enum Stage { Closed, Open, WideOpen }
        public Stage Current {get;private set;}
        bool struck;
        public bool AlienWaiting=>Current==Stage.WideOpen;
        // Returns whether an alien was waiting (and is knocked off).
        public bool Strike(){bool knocked=AlienWaiting;Current=Stage.Closed;struck=true;return knocked;}
        // Returns whether the waiting alien hatches (leaps) this turn.
        public bool Advance()
        {
            if(struck){struck=false;return false;}
            bool hatch=AlienWaiting;Current=hatch ? Stage.Closed : Current+1;return hatch;
        }
        public void CopyFrom(HiveCycle other){Current=other.Current;struck=other.struck;}
    }
}
