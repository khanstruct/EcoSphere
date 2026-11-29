using System;
namespace EcoSphere.Editor
{
    // Shared check for modifiers that need a star (WorldModifierDefinition.requiresStar): through the real WorldGeneration
    // path, with the modifier and every unlockable sun (the black hole) unlocked, systems around a star roll the modifier
    // and systems around a sun that is not a star never do.
    public static class StarRequirementTools
    {
        const int Systems = 150;

        public static void Validate(WorldCatalog catalog, WorldModifierDefinition modifier)
        {
            void Expect(bool value, string message) { if (!value) throw new Exception(modifier.displayName + ": " + message); }
            var star = catalog.Sun(catalog.defaultSunTypeId);
            var notStar = catalog.sunTypes.Find(sun => !sun.isStar);
            Expect(modifier.requiresStar && star != null && star.isStar && notStar != null && modifier.AllowsSun(star) && !modifier.AllowsSun(notStar),
                "needs a star: any star qualifies, a sun that is not a star does not");
            var profile = new PlayerProfile { universeSeed = 4242 };
            if (modifier.unlockedBy) profile.unlockedAnomalies.Add(modifier.unlockedBy.id);
            foreach (var sun in catalog.sunTypes) if (sun.unlockedBy) profile.unlockedAnomalies.Add(sun.unlockedBy.id);
            int onStars = 0, nonStarSystems = 0;
            for (int number = 1; number <= Systems; number++)
            {
                var system = WorldGeneration.GetOrCreate(profile, catalog, number);
                bool isStar = catalog.Sun(system.sunTypeId).isStar;
                if (!isStar) nonStarSystems++;
                foreach (var world in system.worlds)
                {
                    if (!world.modifiers.Contains(modifier.id)) continue;
                    Expect(isStar, "appeared around " + catalog.Sun(system.sunTypeId).displayName);
                    onStars++;
                }
            }
            Expect(onStars > 0 && nonStarSystems > 0, $"star systems roll it ({onStars} worlds), and the check saw non-star systems ({nonStarSystems})");
        }
    }
}
