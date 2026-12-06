using System;
namespace EcoSphere
{
    // Append only (saved). NewRecipe: a recipe found for a sphere already owned (it fills another recipe circle).
    public enum DiscoveryKind { Natural, Recipe, NewRecipe }
    [Serializable]
    public sealed class DiscoveryRecord
    {
        public int sphereId;
        public DiscoveryKind kind;
        public ElementId first, second;
        // Shown with the element-combination reveal (a sphere unlocked by a recipe, or a new recipe for one already owned).
        public bool IsRecipe => kind == DiscoveryKind.Recipe || kind == DiscoveryKind.NewRecipe;
    }
}
