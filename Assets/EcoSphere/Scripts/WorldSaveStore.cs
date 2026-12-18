using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    public static class WorldSaveStore
    {
        // Only migration knows the obsolete flat completion list and Stone flag.
        [Serializable] sealed class LegacySave { public bool stoneUnlocked; public List<LegacyCompletion> worlds; }
        [Serializable] sealed class LegacyCompletion
        {
            public int system=1,planet;
            public float seaLevel,rotation,stoneRuggedness,iceCoverage,fireHeat,atmosphereStrength,atmosphereWidth;
            public Color atmosphereColor;
            public PlanetStats planetStats;
            public List<int> discoveries;
            public List<DiscoveryRecord> discoveryDetails;
            public CompletedWorld Convert()=>new CompletedWorld{system=system,planet=planet,seaLevel=seaLevel,rotation=rotation,
                planetStats=planetStats ?? PlanetStats.Legacy(stoneRuggedness,iceCoverage,fireHeat,atmosphereColor,atmosphereStrength,atmosphereWidth),
                discoveries=discoveries ?? new List<int>(),discoveryDetails=discoveryDetails ?? new List<DiscoveryRecord>()};
        }
        public static PlayerProfile Load(string path)
        {
            if(!File.Exists(path))return new PlayerProfile{universeSeed=Guid.NewGuid().GetHashCode()&int.MaxValue};
            return Deserialize(File.ReadAllText(path));
        }
        public static PlayerProfile Deserialize(string json)
        {
            var save=JsonUtility.FromJson<PlayerProfile>(json);
            if(save==null || save.systems==null || save.placedPredefinedWorlds==null || save.unlockedSpheres==null || save.version<1 || save.version>2)
                throw new InvalidDataException("Invalid EcoSphere player profile");
            save.unlockedAnomalies=save.unlockedAnomalies ?? new List<string>();   // saves from before anomalies
            save.powerups=save.powerups ?? new List<string>();   // saves from before power-ups
            save.unlockedUpgrades=save.unlockedUpgrades ?? new List<string>();   // saves from before upgrades
            save.foundRecipes=save.foundRecipes ?? new List<string>();   // saves from before recipe circles
            save.candidates=save.candidates ?? new List<SystemRecord>();   // saves from before the Galaxy map
            save.seenLessons=save.seenLessons ?? new List<string>();   // saves from before one-time lessons
            save.newPowerups=save.newPowerups ?? new List<string>();   // saves from before new power-up dots
            save.newSpheres=save.newSpheres ?? new List<int>();   // saves from before new sphere dots
            save.shownTips=save.shownTips ?? new List<string>();   // saves from before Results tips
            save.lastTip=save.lastTip ?? "";
            if(save.version==1)
            {
                var legacy=JsonUtility.FromJson<LegacySave>(json);
                if(legacy.stoneUnlocked && !save.unlockedSpheres.Contains(SphereIds.Stone))save.unlockedSpheres.Add(SphereIds.Stone);
                if(legacy.worlds!=null)foreach(var old in legacy.worlds)
                {
                    var system=save.systems.Find(s=>s.number==old.system);
                    if(system==null || old.planet<0 || old.planet>=system.worlds.Count)throw new InvalidDataException("Legacy completion has no planet");
                    var planet=system.worlds[old.planet];planet.completion=old.Convert();
                    planet.completion.score=planet.highestScore;planet.completion.terrainSeed=planet.seed;
                }
                foreach(var system in save.systems)foreach(var planet in system.worlds)
                {
                    var definition=WorldCatalog.Current.Find(planet.predefinedId);
                    if(definition && (planet.naturalSpheres==null || planet.naturalSpheres.Count==0))
                    {
                        planet.naturalSpheres=new List<NaturalSpherePlacement>();
                        foreach(var natural in definition.naturalSpheres)planet.naturalSpheres.Add(natural.Copy());
                    }
                }
                save.version=2;
            }
            if(string.IsNullOrEmpty(save.id))save.id=Guid.NewGuid().ToString("N");
            if(save.audio==null)save.audio=new AudioPreferences();
            if(save.revealedRecipeParts==null)save.revealedRecipeParts=new List<string>();
            var numbers=new HashSet<int>();var ids=new HashSet<string>();
            foreach(var system in save.systems)
            {
                if(system==null || !numbers.Add(system.number))throw new InvalidDataException("Invalid or duplicate system");
                LoadSystem(system,ids);
            }
            // The trail is ordered by system number; pending candidates must lead on from its newest system.
            save.systems.Sort((a,b)=>a.number.CompareTo(b.number));
            int frontier=save.systems.Count==0 ? 0 : save.systems[save.systems.Count-1].number;
            if(save.candidates.Count>0 && (save.candidates.Count!=WorldCatalog.Current.CandidateCount(frontier+1) || !save.candidates.TrueForAll(candidate=>candidate!=null && candidate.number==frontier+1 && candidate.worlds!=null)))
                save.candidates.Clear();   // stale or damaged: offered again from the seed
            // Candidates are not on the trail yet: each has its own planet ids (the three share one system number).
            foreach(var candidate in save.candidates)LoadSystem(candidate,new HashSet<string>());
            return save;
        }

        // Validates and normalizes one saved system (on the trail or a pending candidate).
        static void LoadSystem(SystemRecord system,HashSet<string> ids)
        {
            if(system==null || system.number<1 || system.worlds==null)throw new InvalidDataException("Invalid system");
            system.turn=Mathf.Clamp(system.turn,-1,1);
            if(string.IsNullOrEmpty(system.id))system.id="system:"+system.number;
            if(string.IsNullOrEmpty(system.displayName))system.displayName="System "+system.number.ToString("D2");
            for(int i=0;i<system.worlds.Count;i++)
            {
                var planet=system.worlds[i];
                if(planet==null || string.IsNullOrEmpty(planet.id) || !ids.Add(planet.id))throw new InvalidDataException("Invalid or duplicate planet");
                if(planet.naturalSpheres==null)planet.naturalSpheres=new List<NaturalSpherePlacement>();
                if(planet.modifiers==null)planet.modifiers=new List<string>();
                var completion=planet.completion;if(completion==null)continue;
                // JsonUtility cannot write null: an unfinished world's completion is saved as an empty placeholder. Every real
                // completion records its world's terrain seed (PlanetProgressService.Complete, v1 migration); placeholders do not.
                if(completion.terrainSeed!=planet.seed){planet.completion=null;continue;}
                completion.system=system.number;completion.planet=i;
                completion.discoveries=completion.discoveries ?? new List<int>();completion.discoveryDetails=completion.discoveryDetails ?? new List<DiscoveryRecord>();completion.anomalyDiscoveries=completion.anomalyDiscoveries ?? new List<string>();
            }
        }
        public static string Serialize(PlayerProfile data)=>JsonUtility.ToJson(data,true);
        public static void Save(string path,PlayerProfile data)=>ProfileSaveStore.Write(path,Serialize(data));
    }
}
