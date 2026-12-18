using System;
using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    [Serializable]
    public sealed class WorldRecord
    {
        public string id, predefinedId, displayName, gameplayScene;
        public int seed;
        public string terrainStyleId="barren-v1";
        public CompletedWorld completion;
        public bool IsComplete=>completion!=null;
        public List<NaturalSpherePlacement> naturalSpheres=new List<NaturalSpherePlacement>();
        public double highestScore;
        public int EarnedStars => rules.StarsForScore(highestScore);
        public WorldRules rules = new WorldRules();
        public List<string> modifiers = new List<string>();
        public bool IsProcedural => string.IsNullOrEmpty(predefinedId);
        public string GameplayScene => IsProcedural && string.IsNullOrWhiteSpace(gameplayScene) ? WorldCatalog.Current.proceduralGameplayScene : gameplayScene;
        public int RequiredSpheres => IsProcedural ? Mathf.Max(4, rules.requiredSpheres) : rules.requiredSpheres;
        public IEnumerable<WorldModifierDefinition> ModifierDefinitions
        {
            // Only implemented modifiers: placeholders saved on older worlds stay hidden and inactive.
            get{foreach(string id in modifiers){var modifier=WorldCatalog.Current.Modifier(id);if(modifier && modifier.HasGameplay)yield return modifier;}}
        }
    }

    [Serializable]
    public sealed class SystemRecord
    {
        public int number, seed;
        public string id,displayName,sunTypeId="yellow-star";
        // The path taken from the previous system's sun on the Galaxy map: -1 left, 0 straight, +1 right (see
        // WorldGeneration.Candidates). Saves from before branching have none and read as straight, so they show as one line.
        public int turn;
        // A structure around the star (WorldCatalog.sunStructures, e.g. a Dyson Sphere); empty for none.
        public string structureId;
        // The boss standing in place of a sun on a boss system (WorldCatalog.bosses); empty for an ordinary system.
        public string bossId;
        public bool IsBoss=>!string.IsNullOrEmpty(bossId);
        public bool IsComplete=>worlds.Count>0 && worlds.TrueForAll(planet=>planet.IsComplete);
        public List<WorldRecord> worlds = new List<WorldRecord>();
    }

}
