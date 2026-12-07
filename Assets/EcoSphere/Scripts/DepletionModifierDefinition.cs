using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // Depletion: the level has a limited number of shots, shown on the cannon. Every sphere that breaks away (a snowball too)
    // gives one shot back, to the reload sound. Running out before the level is complete loses it. Power-up spheres (the Laser)
    // never use a shot. The count shows on a display panel at the bottom of the cannon, under scanlines. The starting shots follow the board's size and the other modifiers on the world. In play: EcoSphereDepletion.
    [CreateAssetMenu(menuName="EcoSphere/Depletion Modifier")]
    public sealed class DepletionModifierDefinition : WorldModifierDefinition
    {
        public override bool HasGameplay => true;
        [Header("Shots")]
        [Min(.05f),Tooltip("Starting shots per sphere the board starts with (36 for a three-ring cluster, 90 for Starfall).")]
        public float shotsPerSphere=.6f;
        [Min(1)] public int minimumShots=10;
        [Tooltip("Scales the starting shots on a world that also has another modifier (e.g. Alien Hive takes many more shots to clear).")]
        public List<ModifierChanceScale> shotsWith=new List<ModifierChanceScale>();
        [Min(1),Tooltip("Shots each sphere that breaks away gives back.")] public int shotsPerBreakaway=1;
        [Tooltip("Played when breakaway spheres give shots back.")] public AudioClip reloadSound;
        [Header("Counter")]
        [Tooltip("The display panel the count shows in, at the bottom centre of the cannon (it stays put as the cannon aims).")] public Sprite panel;
        [Tooltip("Drawn over the count to make it look digital; the same size as the panel.")] public Sprite scanlines;
        [Min(.2f),Tooltip("Panel width in world units (an ammo chamber is about 1.7).")] public float panelWidth=.95f;
        [Tooltip("Where the panel's centre sits: across from the cannon's centre line, up from the centre of the cradle sprite (world units).")] public Vector2 panelOffset=new Vector2(0,-.2f);
        [Min(.1f)] public float counterFontSize=4f;
        [Tooltip("Light, to read on the panel's dark screen.")] public Color counterColor=new Color(.93f,.96f,1);
        [Min(0),Tooltip("At or below this many shots the counter turns to the low color and pulses.")] public int lowShots=5;
        public Color lowColor=new Color(1,.36f,.24f);
        public Color refillColor=new Color(.55f,1,.6f);
        [Min(.1f),Tooltip("How long the +N refill callout rises and fades.")] public float refillSeconds=1.1f;

        // The shots a level starts with: shotsPerSphere for each starting sphere, scaled by the other modifiers on the world.
        public int StartingShots(int startingSpheres,ICollection<string> modifierIds)
        {
            float scale=1;
            foreach(var entry in shotsWith)if(entry.modifier && modifierIds.Contains(entry.modifier.id))scale*=entry.scale;
            return Mathf.Max(minimumShots,Mathf.RoundToInt(startingSpheres*shotsPerSphere*scale));
        }

        public override void Validate()
        {
            base.Validate();
            if(!reloadSound || !panel || !scanlines || shotsPerSphere<=0 || minimumShots<1 || shotsPerBreakaway<1)throw new System.InvalidOperationException("Invalid Depletion configuration: "+name);
        }
    }
}
