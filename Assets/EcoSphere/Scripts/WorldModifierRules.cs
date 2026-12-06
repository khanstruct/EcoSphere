using System.Collections.Generic;
namespace EcoSphere
{
    // Rules between a world's modifiers, applied once its modifiers are rolled (WorldGeneration) or set by hand (checks).
    public static class WorldModifierRules
    {
        // A modifier that replaces the rotating cluster (Starfall) drops the ones that need it (requiresCluster) and records its
        // board's sphere count in the world's rules, so par and star thresholds follow the real board.
        public static void Apply(WorldRecord world, WorldCatalog catalog)
        {
            WorldModifierDefinition layout = null;
            var present = new List<WorldModifierDefinition>();
            foreach (string id in world.modifiers) { var modifier = catalog.Modifier(id); present.Add(modifier); if (modifier.ReplacesCluster) layout = modifier; }
            world.rules.startingSpheres = layout ? layout.BoardSpheres : 0;
            if (!layout) return;
            foreach (var modifier in present) if (modifier.requiresCluster) world.modifiers.Remove(modifier.id);
        }
    }
}
