using UnityEngine;

namespace EcoSphere
{
    // Eclipse: after the first shot, every other shot is fired blind. The background and cluster fade to black while the
    // UI, visualizer, cannon, ammo, chambers and aim line stay visible; the level sun's disc goes black, leaving its corona.
    // The screen returns once the blind shot has resolved (see EcoSphereEclipse).
    [CreateAssetMenu(menuName = "EcoSphere/Eclipse Modifier")]
    public sealed class EclipseModifierDefinition : WorldModifierDefinition
    {
        [Tooltip("Material for the black plane (EcoSphere/Eclipse Shade).")] public Material shadeMaterial;
        [Min(.01f), Tooltip("Seconds to fade to and from darkness.")] public float fadeSeconds = .4f;
        [Range(0, 1), Tooltip("How dark the eclipse gets (1 = fully black).")] public float darkness = 1;
        [Min(1), Tooltip("Shots per cycle: 2 makes every other shot blind, starting with the second.")] public int cycle = 2;
        [Tooltip("Played as the screen starts to fade into darkness.")] public AudioClip darkenSound;
        public override bool HasGameplay => true;
        // Shots already fired (0 before the first): the shot about to be fired is blind when it is the cycle's last.
        public bool IsBlind(int shotsFired) => shotsFired % cycle == cycle - 1;
        public override void Validate()
        {
            base.Validate();
            if (!shadeMaterial || !darkenSound || darkness <= 0 || cycle < 2) throw new System.InvalidOperationException("Invalid eclipse modifier: " + name);
        }
    }
}
