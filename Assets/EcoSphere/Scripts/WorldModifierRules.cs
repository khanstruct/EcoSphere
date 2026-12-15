using System.Collections.Generic;
namespace EcoSphere
{
    // Rules between a world's modifiers, applied once its modifiers are rolled (WorldGeneration) or set by hand (checks).
    public static class WorldModifierRules
    {
        // In order:
        // - mutually exclusive modifiers (WorldModifierDefinition.excludes): the one rolled later is dropped;
        // - a modifier that replaces the rotating cluster (Starfall) drops the ones that need it (requiresCluster) and records its
        //   board's sphere count in the world's rules, so par and star thresholds follow the real board;
        // - no more than WorldCatalog.maximumModifiersPerWorld (3): those rolled later are dropped;
        // - each remaining modifier applies its own rule changes (ApplyRules, e.g. Frozen Cluster stops the rotation).
        public static void Apply(WorldRecord world, WorldCatalog catalog)
        {
            var present = new List<WorldModifierDefinition>();
            foreach (string id in world.modifiers)
            {
                var modifier = catalog.Modifier(id);
                if (present.Exists(earlier => earlier.Excludes(modifier))) continue;
                present.Add(modifier);
            }
            WorldModifierDefinition layout = present.Find(modifier => modifier.ReplacesCluster);
            if (layout) present.RemoveAll(modifier => modifier.requiresCluster);
            if (present.Count > catalog.maximumModifiersPerWorld) present.RemoveRange(catalog.maximumModifiersPerWorld, present.Count - catalog.maximumModifiersPerWorld);
            if (layout && !present.Contains(layout)) layout = null;
            world.rules.startingSpheres = layout ? layout.BoardSpheres : 0;
            world.modifiers.RemoveAll(id => !present.Exists(modifier => modifier.id == id));
            foreach (var modifier in present) modifier.ApplyRules(world.rules);
        }
    }
}
