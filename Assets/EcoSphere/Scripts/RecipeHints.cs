using System;
using System.Collections.Generic;

namespace EcoSphere
{
    // The catalogue's hint rule, shared by world completion (which pays hints out) and the Catalogue screen (which shows them).
    // Every WorldCatalog.starsPerRecipeHint stars the player earns, across all worlds, pays one hint: the star counter starts
    // over and one hidden part of an undiscovered recipe is revealed. A part is an ingredient (shown only if its element's
    // sphere is owned) or the result (shown only if the result sphere is owned). When nothing qualifies, the hint is spent with
    // nothing revealed. A discovered recipe (RecipeProgress.Found) shows every part, so hints never go to one.
    public static class RecipeHints
    {
        public enum Part { First, Second, Result }
        public static readonly Part[] Parts = { Part.First, Part.Second, Part.Result };

        public static int StarsPerHint => WorldCatalog.Current.starsPerRecipeHint;
        public static string PartKey(ElementRecipe recipe, Part part) => RecipeProgress.Key(recipe) + "#" + (int)part;

        // Stars earned on every world (each world's best rating, WorldRecord.EarnedStars).
        public static int TotalStars(PlayerProfile profile)
        {
            int stars = 0;
            foreach (var system in profile.systems) foreach (var world in system.worlds) stars += world.EarnedStars;
            return stars;
        }
        // The catalogue's star counter: stars toward the next hint (0 to StarsPerHint - 1 once hints are paid).
        public static int StarsTowardNext(PlayerProfile profile) => Math.Max(0, TotalStars(profile) - profile.recipeHintsAwarded * StarsPerHint);

        // An element is unlocked when the sphere that represents it (its namesake) is owned.
        public static bool ElementUnlocked(PlayerProfile profile, ElementId element)
        {
            var sphere = SphereCatalog.Current.ElementAppearance(element);
            return sphere && ProfileService.Owns(profile, sphere.id);
        }
        public static ElementId Ingredient(ElementRecipe recipe, Part part) => part == Part.Second ? recipe.second : recipe.first;

        public static bool IsRevealed(PlayerProfile profile, ElementRecipe recipe, Part part) =>
            RecipeProgress.Found(profile, recipe) || profile.revealedRecipeParts.Contains(PartKey(recipe, part));

        // Whether a hint may reveal this part now.
        public static bool CanReveal(PlayerProfile profile, ElementRecipe recipe, Part part)
        {
            if (!recipe.output || IsRevealed(profile, recipe, part)) return false;
            return part == Part.Result ? ProfileService.Owns(profile, recipe.output.id) : ElementUnlocked(profile, Ingredient(recipe, part));
        }

        public static List<(ElementRecipe recipe, Part part)> Eligible(PlayerProfile profile)
        {
            var eligible = new List<(ElementRecipe, Part)>();
            foreach (var recipe in SphereCatalog.Current.recipeBook.recipes)
                foreach (var part in Parts)
                    if (CanReveal(profile, recipe, part)) eligible.Add((recipe, part));
            return eligible;
        }

        // Pays out every hint the profile's stars have earned; returns the parts revealed (fewer than the hints paid when nothing
        // qualified). The pick is seeded by the profile and the hint's number, so a hint is the same however often it is checked.
        // Callers save the profile.
        public static List<string> Award(PlayerProfile profile)
        {
            var revealed = new List<string>();
            int earned = TotalStars(profile) / StarsPerHint;
            while (profile.recipeHintsAwarded < earned)
            {
                profile.recipeHintsAwarded++;
                var eligible = Eligible(profile);
                if (eligible.Count == 0) continue;
                var random = new Random(unchecked(profile.universeSeed * 397 ^ profile.recipeHintsAwarded));
                var (recipe, part) = eligible[random.Next(eligible.Count)];
                string key = PartKey(recipe, part);
                profile.revealedRecipeParts.Add(key); revealed.Add(key);
            }
            return revealed;
        }
    }
}
