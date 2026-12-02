using System;
using System.Collections.Generic;
namespace EcoSphere
{
    [Serializable]
    public sealed class PlayerProfile
    {
        public int version=2;
        public string id=Guid.NewGuid().ToString("N"),displayName="Player";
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
        // Held power-up ids, oldest first (at most PowerupCatalog.maximumHeld); they carry over between levels and systems.
        public List<string> powerups=new List<string>();
        public List<string> placedPredefinedWorlds=new List<string>();
        public bool systemIntroductionSeen;
        public List<SetupTutorialProgress> setupTutorials=new List<SetupTutorialProgress>();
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
