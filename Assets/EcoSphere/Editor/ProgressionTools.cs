using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace EcoSphere.Editor
{
    // Normal-play progression: starting from the spheres a new player has (available at start, placed naturally by
    // predefined worlds, or occurring naturally), walks every recipe and checks that each sphere can be discovered.
    // A pair needs both elements in a world's top two, so an element only counts once some owned sphere gives it as its
    // largest contribution (a sphere that always gives more of something else can never put it in the top two).
    public static class ProgressionTools
    {
        // Whether this sphere can put the element first (its largest contribution, ties allowed).
        static bool Leads(SphereDefinition sphere, ElementId element)
        {
            int most = 0, amount = 0;
            foreach (var entry in sphere.contributions) { most = Mathf.Max(most, entry.amount); if (entry.element == element) amount += entry.amount; }
            return amount > 0 && amount == most;
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Progression: " + message); }
            var spheres = SphereCatalog.Current; var worlds = WorldCatalog.Current; var book = spheres.recipeBook;
            var owned = new HashSet<SphereDefinition>();
            foreach (var sphere in spheres.spheres)
                if (sphere && sphere.AmmoEligible && (sphere.availableAtStart || sphere.OccursNaturally)) owned.Add(sphere);
            foreach (var world in worlds.predefinedWorlds)
                if (world) foreach (var natural in world.naturalSpheres) owned.Add(spheres.Get(natural.sphereId));
            var start = string.Join(", ", owned.Select(s => s.displayName));

            // Discover in rounds: each round's recipes use only what the previous rounds made available.
            var order = new List<string>();
            for (int round = 1; ; round++)
            {
                bool CanLead(ElementId element) => owned.Any(sphere => Leads(sphere, element));
                var found = new List<SphereDefinition>();
                foreach (var recipe in book.recipes)
                    if (recipe.output && !owned.Contains(recipe.output) && !found.Contains(recipe.output) && CanLead(recipe.first) && CanLead(recipe.second))
                        found.Add(recipe.output);
                if (found.Count == 0) break;
                foreach (var sphere in found) owned.Add(sphere);
                order.Add(round + ": " + string.Join(", ", found.Select(s => s.displayName)));
            }
            var missing = spheres.spheres.Where(s => s && s.AmmoEligible && !owned.Contains(s)).Select(s => s.displayName).ToList();
            Expect(missing.Count == 0, "unreachable in normal play from " + start + ": " + string.Join(", ", missing));

            // Recipes with an ingredient no sphere leads with can never be made (another recipe may still reach the sphere).
            var dead = book.recipes.Where(r => r.output && !(spheres.spheres.Any(s => s && Leads(s, r.first)) && spheres.spheres.Any(s => s && Leads(s, r.second))))
                .Select(r => r.first + " + " + r.second + " -> " + r.output.displayName).ToList();
            if (dead.Count > 0) Debug.LogWarning("ECOSPHERE_PROGRESSION_DEAD_RECIPES: an ingredient never leads any sphere, so these can never be made: " + string.Join("; ", dead));
            Debug.Log("ECOSPHERE_PROGRESSION_PASSED: every sphere reachable from " + start + " in " + order.Count + " rounds | " + string.Join(" | ", order));
        }
    }
}
