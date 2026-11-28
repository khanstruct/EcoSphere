using UnityEngine;

namespace EcoSphere
{
    // An unlockable discovery separate from spheres. It qualifies from an element pair by the same rule as sphere recipes
    // (ElementRecipeBook.Qualifies) and is announced on Results after any sphere discoveries. Unlocking it makes the
    // things that name it in their `unlockedBy` (e.g. WorldModifierDefinition) available in future systems.
    [CreateAssetMenu(menuName = "EcoSphere/Anomaly")]
    public sealed class AnomalyDefinition : ScriptableObject
    {
        public string id, displayName;
        [TextArea, Tooltip("Shown to the player when the anomaly is discovered on Results.")]
        public string discoveryText;
        [Tooltip("Shown on the Results discovery panel.")] public Sprite image;
        [Tooltip("The two elements that must lead a completed world, as for a sphere recipe.")]
        public ElementId first, second;

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(displayName) || string.IsNullOrWhiteSpace(discoveryText) || !image ||
                !ElementIds.IsActive(first) || !ElementIds.IsActive(second))
                throw new System.InvalidOperationException("Invalid anomaly: " + name);
        }
    }
}
