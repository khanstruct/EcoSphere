using System.Collections.Generic;

namespace EcoSphere
{
    // Recipe circles, the one rule for them (setup tiles, Results, and the coming Collection scene all read it):
    // - Gold: one per recipe that makes the sphere (a starting sphere with none shows one, already filled). A recipe fills its
    //   circle once found (PlayerProfile.foundRecipes); a natural discovery gives the sphere but fills none.
    // - Green: filled once every recipe and pair unlock (anomaly, upgrade) that uses the sphere's own element as an ingredient
    //   is found, so it has nothing left to give. Spheres with no element of their own (boosters) start with it filled.
    // - Storage: a player can store one power-up per owned sphere whose gold circles are all filled (1 to start: Void; Fire's
    //   Spark + Oil circle starts empty).
    // DEV owns everything, so every circle is filled there.
    public static class RecipeProgress
    {
        public static string Key(ElementId first, ElementId second) => first <= second ? (int)first + "+" + (int)second : (int)second + "+" + (int)first;
        public static string Key(ElementRecipe recipe) => Key(recipe.first, recipe.second);

        public static List<ElementRecipe> RecipesFor(SphereDefinition sphere)
        {
            var recipes = new List<ElementRecipe>();
            foreach (var recipe in SphereCatalog.Current.recipeBook.recipes) if (recipe.output == sphere) recipes.Add(recipe);
            return recipes;
        }

        public static bool Found(PlayerProfile profile, ElementRecipe recipe) => DevelopmentMode.Enabled || profile.foundRecipes.Contains(Key(recipe));

        // How many gold circles the sphere shows, and how many are filled.
        public static int GoldCircles(SphereDefinition sphere) => System.Math.Max(1, RecipesFor(sphere).Count);
        public static int GoldFilled(PlayerProfile profile, SphereDefinition sphere)
        {
            var recipes = RecipesFor(sphere);
            if (recipes.Count == 0) return ProfileService.Owns(profile, sphere.id) ? 1 : 0;   // a starting (or recipe-less) sphere
            if (DevelopmentMode.Enabled) return recipes.Count;
            int filled = 0;
            foreach (var recipe in recipes) if (Found(profile, recipe)) filled++;
            return filled;
        }
        public static bool AllRecipesFound(PlayerProfile profile, SphereDefinition sphere) =>
            ProfileService.Owns(profile, sphere.id) && GoldFilled(profile, sphere) == GoldCircles(sphere);

        public static bool GreenFilled(PlayerProfile profile, SphereDefinition sphere)
        {
            if (DevelopmentMode.Enabled || !sphere.HasNamesake) return true;
            var element = sphere.namesakeElement;
            foreach (var recipe in SphereCatalog.Current.recipeBook.recipes)
                if ((recipe.first == element || recipe.second == element) && !Found(profile, recipe)) return false;
            foreach (var unlock in PairUnlocks.All)
                foreach (var (a, b) in unlock.Pairs)
                    if ((a == element || b == element) && !unlock.IsOwnedBy(profile)) return false;
            return true;
        }

        // Power-up storage: one slot per owned sphere with all its recipes found.
        public static int StorageSlots(PlayerProfile profile)
        {
            int slots = 0;
            foreach (var sphere in SphereCatalog.Current.spheres)
                if (sphere && sphere.AmmoEligible && AllRecipesFound(profile, sphere)) slots++;
            return slots;
        }
    }
}
