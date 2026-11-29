using System;
namespace EcoSphere.Editor
{
    // Shared check for modifiers that need a star (WorldModifierDefinition.requiresStar): through the real WorldGeneration
    // path, systems around a star roll the modifier and systems around a sun that is not a star (the black hole) never do.
    public static class StarRequirementTools
    {
        const int Systems = 60;

        public static void Validate(WorldCatalog catalog, WorldModifierDefinition modifier)
        {
            void Expect(bool value, string message) { if (!value) throw new Exception(modifier.displayName + ": " + message); }
            var star = catalog.Sun(catalog.defaultSunTypeId);
            var notStar = catalog.sunTypes.Find(sun => !sun.isStar);
            Expect(modifier.requiresStar && star != null && star.isStar && notStar != null && modifier.AllowsSun(star) && !modifier.AllowsSun(notStar),
                "needs a star: any star qualifies, a sun that is not a star does not");
            Expect(Count(catalog, modifier, star.id) > 0 && Count(catalog, modifier, notStar.id) == 0,
                "star systems roll it; " + notStar.displayName + " systems never do");
        }

        // Generates the systems with every system's sun set to sunTypeId, for a profile that has the modifier unlocked.
        static int Count(WorldCatalog catalog, WorldModifierDefinition modifier, string sunTypeId)
        {
            string previous = catalog.defaultSunTypeId; int count = 0;
            try
            {
                catalog.defaultSunTypeId = sunTypeId;
                var profile = new PlayerProfile { universeSeed = 4242 };
                if (modifier.unlockedBy) profile.unlockedAnomalies.Add(modifier.unlockedBy.id);
                for (int number = 1; number <= Systems; number++)
                    foreach (var world in WorldGeneration.GetOrCreate(profile, catalog, number).worlds) if (world.modifiers.Contains(modifier.id)) count++;
            }
            finally { catalog.defaultSunTypeId = previous; }
            return count;
        }
    }
}
