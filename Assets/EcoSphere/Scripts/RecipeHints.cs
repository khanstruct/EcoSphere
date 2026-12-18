using System;
using System.Collections.Generic;

namespace EcoSphere
{
    // One line of the Catalogue: two elements and what they make, either a sphere (a recipe-book recipe) or a pair unlock (an
    // anomaly or upgrade, PairUnlocks; one line per element pair that unlocks it). Keys are RecipeProgress.Key, unique across both
    // (PairUnlocks.Validate), so saved hints keep working.
    public sealed class CatalogueRecipe
    {
        public readonly ElementId first, second;
        public readonly ElementRecipe recipe;          // the sphere recipe, or null
        public readonly PairUnlockDefinition unlock;   // the anomaly or upgrade, or null
        CatalogueRecipe(ElementId first, ElementId second, ElementRecipe recipe, PairUnlockDefinition unlock)
        { this.first = first; this.second = second; this.recipe = recipe; this.unlock = unlock; }

        public bool IsUnlock => unlock != null;
        public SphereDefinition Sphere => recipe?.output;
        public string Key => RecipeProgress.Key(first, second);
        public string ResultName => IsUnlock ? unlock.displayName : recipe.output.displayName;
        // Found: the recipe was made (RecipeProgress.Found), or the unlock is owned (any of its pairs counts).
        public bool Found(PlayerProfile profile) => IsUnlock ? unlock.IsOwnedBy(profile) : RecipeProgress.Found(profile, recipe);
        public bool ResultOwned(PlayerProfile profile) => IsUnlock ? unlock.IsOwnedBy(profile) : ProfileService.Owns(profile, recipe.output.id);

        // Every line: the recipe book's sphere recipes in book order, then each pair unlock's pairs (anomalies, then upgrades).
        public static List<CatalogueRecipe> All
        {
            get
            {
                var all = new List<CatalogueRecipe>();
                foreach (var recipe in SphereCatalog.Current.recipeBook.recipes)
                    if (recipe != null && recipe.output) all.Add(new CatalogueRecipe(recipe.first, recipe.second, recipe, null));
                foreach (var unlock in PairUnlocks.All)
                    foreach (var (a, b) in unlock.Pairs) all.Add(new CatalogueRecipe(a, b, null, unlock));
                return all;
            }
        }
        // The Catalogue's Total Recipes count: lines found (sphere recipes and pair unlocks).
        public static int FoundCount(PlayerProfile profile)
        {
            int found = 0;
            foreach (var recipe in All) if (recipe.Found(profile)) found++;
            return found;
        }
    }

    // The catalogue's hint rule, shared by world completion (which pays hints out) and the Catalogue screen (which shows them).
    // Every WorldCatalog.starsPerRecipeHint stars the player earns, across all worlds, pays one hint: the star counter starts
    // over and one hidden part of an undiscovered recipe is revealed. A part is an ingredient (shown only if its element's
    // sphere is owned) or the result (shown only if the result is owned, so never an undiscovered anomaly). When nothing qualifies, the hint is spent with
    // nothing revealed. A discovered recipe (RecipeProgress.Found) shows every part, so hints never go to one.
    public static class RecipeHints
    {
        public enum Part { First, Second, Result }
        public static readonly Part[] Parts = { Part.First, Part.Second, Part.Result };

        public static int StarsPerHint => WorldCatalog.Current.starsPerRecipeHint;
        public static string PartKey(CatalogueRecipe recipe, Part part) => recipe.Key + "#" + (int)part;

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
        public static ElementId Ingredient(CatalogueRecipe recipe, Part part) => part == Part.Second ? recipe.second : recipe.first;

        public static bool IsRevealed(PlayerProfile profile, CatalogueRecipe recipe, Part part) =>
            recipe.Found(profile) || profile.revealedRecipeParts.Contains(PartKey(recipe, part));

        // Whether a hint may reveal this part now.
        public static bool CanReveal(PlayerProfile profile, CatalogueRecipe recipe, Part part)
        {
            if (IsRevealed(profile, recipe, part)) return false;
            return part == Part.Result ? recipe.ResultOwned(profile) : ElementUnlocked(profile, Ingredient(recipe, part));
        }

        public static List<(CatalogueRecipe recipe, Part part)> Eligible(PlayerProfile profile)
        {
            var eligible = new List<(CatalogueRecipe, Part)>();
            foreach (var recipe in CatalogueRecipe.All)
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
