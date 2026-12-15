using System;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // A discovery unlocked by two elements leading a completed world, by the same rule as sphere recipes
    // (ElementRecipeBook.Qualifies), and announced on Results after any sphere discoveries with its image and text.
    // Anomalies (new world modifiers and suns) and upgrades (more power-up slots or ammo chambers) are the kinds; PairUnlocks lists them all.
    [Serializable]
    public struct ElementPairEntry { public ElementId first, second; }

    public abstract class PairUnlockDefinition : ScriptableObject
    {
        public string id, displayName;
        [TextArea, Tooltip("Shown to the player when it is discovered on Results.")]
        public string discoveryText;
        [Tooltip("Shown on the Results discovery panel.")] public Sprite image;
        [Tooltip("The two elements that must lead a completed world, as for a sphere recipe.")]
        public ElementId first, second;
        [Tooltip("Other element pairs that also unlock it (e.g. Smog: Industry + Industry or Mining + Coal).")]
        public List<ElementPairEntry> alsoUnlockedBy = new List<ElementPairEntry>();

        public IEnumerable<(ElementId first, ElementId second)> Pairs
        {
            get
            {
                yield return (first, second);
                if (alsoUnlockedBy != null) foreach (var pair in alsoUnlockedBy) yield return (pair.first, pair.second);
            }
        }
        // Whether any of its pairs leads this completed world, by the sphere recipe rule.
        public bool Qualifies(ElementStandings standings)
        {
            foreach (var (a, b) in Pairs) if (ElementRecipeBook.Qualifies(a, b, standings)) return true;
            return false;
        }

        // The Results panel's heading and the voice played with it (none is fine).
        public abstract string DiscoveryTitle { get; }
        public virtual AudioClip DiscoveryVoice => null;
        // The name line under the image; null leaves it out, so the discovery text sits directly under the image.
        public virtual string DiscoveryName => displayName;
        // The one ownership rule for this kind (DEV owns every one); Unlock records it on the profile.
        public abstract bool IsOwnedBy(PlayerProfile profile);
        internal abstract void Unlock(PlayerProfile profile);

        public virtual void Validate()
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(displayName) || string.IsNullOrWhiteSpace(discoveryText) || !image ||
                !ElementIds.IsActive(first) || !ElementIds.IsActive(second))
                throw new InvalidOperationException("Invalid " + DiscoveryTitle + ": " + name);
            foreach (var (a, b) in Pairs)
                if (!ElementIds.IsActive(a) || !ElementIds.IsActive(b)) throw new InvalidOperationException(displayName + " has an invalid element pair");
        }
    }

    // Every pair unlock in the game, wherever its kind is listed (anomalies on WorldCatalog, upgrades on PowerupCatalog).
    public static class PairUnlocks
    {
        public static IEnumerable<PairUnlockDefinition> All
        {
            get
            {
                foreach (var anomaly in WorldCatalog.Current.anomalies) if (anomaly) yield return anomaly;
                foreach (var upgrade in PowerupCatalog.Current.upgrades) if (upgrade) yield return upgrade;
            }
        }
        public static PairUnlockDefinition Find(string id)
        {
            foreach (var unlock in All) if (unlock.id == id) return unlock;
            return null;
        }
        // Ids are unique across every kind, and no two unlocks (or an unlock and a sphere recipe) share an element pair.
        public static void Validate()
        {
            var ids = new HashSet<string>(); var pairs = new HashSet<(ElementId, ElementId)>();
            foreach (var recipe in SphereCatalog.Current.recipeBook.recipes) pairs.Add(Pair(recipe.first, recipe.second));
            foreach (var unlock in All)
            {
                unlock.Validate();
                if (!ids.Add(unlock.id)) throw new InvalidOperationException("Duplicate discovery id " + unlock.id);
                foreach (var (a, b) in unlock.Pairs)
                    if (!pairs.Add(Pair(a, b))) throw new InvalidOperationException(unlock.displayName + "'s " + a + " + " + b + " is already used by a recipe or another discovery");
            }
        }
        static (ElementId, ElementId) Pair(ElementId a, ElementId b) => a <= b ? (a, b) : (b, a);
    }
}
