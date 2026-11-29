using UnityEngine;
namespace EcoSphere
{
    // How much aiming help a level gives: 0 no targeting line, 1 the normal line (default), 2 the full line with an outline
    // where the sphere will land. Modifiers (Dark Matter) and power-ups shift it; the sum is clamped to what is built.
    public static class TargetingLevel
    {
        public const int None = 0, Normal = 1, Full = 2;
        // Level 2 (full line and landing outline) arrives with its power-up; until then the scale stops at Normal.
        public const int HighestBuilt = Normal;
        public static int For(WorldRecord world)
        {
            int level = Normal;
            if (world != null) foreach (var modifier in world.ModifierDefinitions) if (modifier is TargetingModifierDefinition targeting) level += targeting.targetingShift;
            return Mathf.Clamp(level, None, HighestBuilt);
        }
    }

    // A modifier that changes the level's targeting (TargetingLevel), e.g. Dark Matter hides the line (-1).
    [CreateAssetMenu(menuName = "EcoSphere/Targeting Modifier")]
    public sealed class TargetingModifierDefinition : WorldModifierDefinition
    {
        [Range(-2, 2), Tooltip("Shift to the targeting level (0 none, 1 normal, 2 full with landing outline).")] public int targetingShift = -1;
        public override bool HasGameplay => targetingShift != 0;
        public override void Validate()
        {
            base.Validate();
            if (targetingShift == 0) throw new System.InvalidOperationException("A targeting modifier must shift the targeting level: " + name);
        }
    }
}
