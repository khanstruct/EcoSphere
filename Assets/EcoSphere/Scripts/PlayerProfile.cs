using System;
using System.Collections.Generic;
namespace EcoSphere
{
    [Serializable]
    public sealed class PlayerProfile
    {
        public int version=2;
        // The player's name and profile sphere live in their DeviceProfile (DeviceProfiles.cs); this is their game progress,
        // which will be saved under that profile's id once progress is kept per profile.
        public string id=Guid.NewGuid().ToString("N");
        public int universeSeed,currentSystem=1;
        public AudioPreferences audio=new AudioPreferences();
        // The trail of systems the player chose, in order: System 1, 2, 3... (numbers are contiguous). currentSystem is the one
        // last visited.
        public List<SystemRecord> systems=new List<SystemRecord>();
        // The three systems offered after the newest system is complete (left, straight, right), saved when first offered so a
        // reload shows the same choice; cleared once one is chosen, and the other two are never saved as systems.
        public List<SystemRecord> candidates=new List<SystemRecord>();
        public List<int> unlockedSpheres=new List<int>();
        public List<string> unlockedAnomalies=new List<string>();
        // UpgradeDefinition ids (e.g. extra power-up slots) this profile has discovered.
        public List<string> unlockedUpgrades=new List<string>();
        // Recipes this profile has found (RecipeProgress.Key of their element pair): they fill the output sphere's gold circles.
        public List<string> foundRecipes=new List<string>();
        // Catalogue hints (RecipeHints): how many star milestones have been paid out, and the recipe parts they revealed
        // (RecipeHints.PartKey: a recipe's first or second ingredient, or its result).
        public int recipeHintsAwarded;
        public List<string> revealedRecipeParts=new List<string>();
        // Stored power-up ids, oldest first, up to RecipeProgress.StorageSlots; setup assigns some to the level's slots, and only a fired one is spent.
        public List<string> powerups=new List<string>();
        public List<string> placedPredefinedWorlds=new List<string>();
        public List<SetupTutorialProgress> setupTutorials=new List<SetupTutorialProgress>();
        // One-time lessons shown outside a level (e.g. the Results power-up bin's), by lesson id.
        public List<string> seenLessons=new List<string>();
        // Results tips (ResultsTipCatalog) shown in the current round of the deck, and the last one shown (TipDeck).
        public List<string> shownTips=new List<string>();
        public string lastTip="";
        // Power-up ids and sphere ids gained that the player hasn't clicked in setup yet; setup marks them with a red dot.
        public List<string> newPowerups=new List<string>();
        public List<int> newSpheres=new List<int>();
        public IEnumerable<CompletedWorld> CompletedPlanets
        {
            get{foreach(var system in systems)foreach(var planet in system.worlds)if(planet.completion!=null)yield return planet.completion;}
        }
    }
    [Serializable]
    public sealed class NaturalSpherePlacement
    {
        public int sphereId;
        public UnityEngine.Vector2Int cell;
        public NaturalSpherePlacement Copy()=>new NaturalSpherePlacement{sphereId=sphereId,cell=cell};
    }
}
