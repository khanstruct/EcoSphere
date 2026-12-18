using System;
using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // Owns the active profile and its object graph; scene objects never own progression data.
    public sealed class ProfileService
    {
        PlayerProfile active;
        readonly Dictionary<int,SystemRecord> systems=new Dictionary<int,SystemRecord>();
        public event Action Changed;
        // Whether progress is kept on disk (ProfileSaveStore.Enabled); where is up to the device profiles (DeviceProfileService.Load).
        public bool PersistenceEnabled=>ProfileSaveStore.Enabled;
        public string SavePath=>ProfileSaveStore.RosterPath;
        public PlayerProfile Active
        {
            get
            {
                if(active==null)
                {
                    active=NewProgress();   // until DeviceProfileService.Load hands over the saved progress
                    foreach(var system in active.systems)systems.Add(system.number,system);
                }
                return active;
            }
        }
        // A saved system, creating it when missing. Systems past the newest are reached straight ahead (the Galaxy's straight
        // branch, through ChooseNextSystem), so the trail never has gaps; the Galaxy map is how players pick other branches.
        public SystemRecord GetSystem(int number)
        {
            _=Active;number=Mathf.Max(1,number);
            if(systems.TryGetValue(number,out var found))return found;
            if(number>1 && number>Frontier)
            {
                while(Frontier<number)ChooseNextSystem(WorldGeneration.StraightIndex(NextCandidates()));
                return systems[number];
            }
            var system=WorldGeneration.GetOrCreate(Active,WorldCatalog.Current,number);systems.Add(number,system);Save();return system;
        }
        // The newest system on the trail (System 1 is created on first use).
        public int Frontier
        {
            get{_=Active;int newest=0;foreach(int number in systems.Keys)newest=Mathf.Max(newest,number);if(newest>0)return newest;GetSystem(1);return 1;}
        }
        // The systems on the trail, oldest first.
        public IReadOnlyList<SystemRecord> Trail
        {
            get{int newest=Frontier;var trail=new List<SystemRecord>();for(int number=1;number<=newest;number++)if(systems.TryGetValue(number,out var system))trail.Add(system);return trail;}
        }
        // The systems offered after the newest one (left, straight, right; only straight ahead to a boss). Made once from the universe seed and saved,
        // so a reload offers exactly the same suns; the caller decides when they may be offered.
        public IReadOnlyList<SystemRecord> NextCandidates()
        {
            int next=Frontier+1;
            if(HasPendingCandidates)return Active.candidates;
            Active.candidates.Clear();Active.candidates.AddRange(WorldGeneration.Candidates(Active,WorldCatalog.Current,next));Save();
            return Active.candidates;
        }
        public bool HasPendingCandidates=>Active.candidates.Count>0 && Active.candidates[0].number==Frontier+1 &&
            Active.candidates.Count==WorldCatalog.Current.CandidateCount(Frontier+1);
        // Saves the chosen candidate (its index in NextCandidates) as the next system (and the visited one); the others are discarded.
        public SystemRecord ChooseNextSystem(int index)
        {
            var candidates=NextCandidates();
            if(index<0 || index>=candidates.Count)throw new ArgumentOutOfRangeException(nameof(index));
            var chosen=candidates[index];
            WorldGeneration.Commit(Active,chosen);systems.Add(chosen.number,chosen);
            Active.candidates.Clear();Active.currentSystem=chosen.number;Save();
            return chosen;
        }
        // Fresh progress for a new player: a new universe (a fixed one in checks), and DEV's starting power-ups.
        public static PlayerProfile NewProgress()
        {
            var profile=new PlayerProfile{universeSeed=Application.isPlaying && !LaunchFlags.IsSmokeRun ? Guid.NewGuid().GetHashCode()&int.MaxValue :3187};
            StockDevelopmentPowerups(profile);return profile;
        }
        // Makes this the progress the game plays and shows (the current device profile's, see DeviceProfileService).
        public void Use(PlayerProfile profile)
        {
            active=profile ?? throw new ArgumentNullException(nameof(profile));systems.Clear();
            foreach(var system in active.systems)systems.Add(system.number,system);
            Changed?.Invoke();
        }
        // Swaps in another profile as if it had just been loaded (used to check reloads without touching disk saves).
        public void ReplaceForReload(PlayerProfile profile)=>Use(profile);
        // The system a profile is on (System 1 before it visits one).
        public static int CurrentSystem(PlayerProfile profile)=>Mathf.Max(1,profile.currentSystem);
        // How many worlds a profile has completed.
        public static int CompletedWorlds(PlayerProfile profile){int count=0;foreach(var _ in profile.CompletedPlanets)count++;return count;}
        public bool TryGetSystem(int number,out SystemRecord system){_=Active;return systems.TryGetValue(number,out system);}
        public CompletedWorld FindCompletion(int system,int planet)
        {
            if(!TryGetSystem(system,out var record) || planet<0 || planet>=record.worlds.Count)return null;
            return record.worlds[planet].completion;
        }
        public WorldRecord GetPlanet(int system,int index)
        {
            var record=GetSystem(system);if(index<0 || index>=record.worlds.Count)throw new ArgumentOutOfRangeException(nameof(index));return record.worlds[index];
        }
        // DEV begins every session with at least one of each power-up in storage.
        internal static void StockDevelopmentPowerups(PlayerProfile profile)
        {
            if(!DevelopmentMode.Enabled)return;
            foreach(var powerup in PowerupCatalog.Current.powerups)if(powerup && !profile.powerups.Contains(powerup.id))profile.powerups.Add(powerup.id);
        }
        public bool OwnsSphere(int id)=>Owns(Active,id);
        // The one ownership rule (collection, selection, discoveries, rewards and world generation): available at start,
        // unlocked on this profile, or any ammo-eligible sphere in DEV mode.
        // How many playable spheres the profile can take into a level (the shared ownership rule; DEV owns them all).
        public static int OwnedSphereCount(PlayerProfile profile)
        {
            int count=0;
            foreach(var sphere in SphereCatalog.Current.spheres)if(sphere.AmmoEligible && Owns(profile,sphere.id))count++;
            return count;
        }
        public static bool Owns(PlayerProfile profile,int id)
        {
            var sphere=SphereCatalog.Current.Get(id);
            return sphere.availableAtStart || profile.unlockedSpheres.Contains(id) || (DevelopmentMode.Enabled && sphere.AmmoEligible);
        }
        // The one anomaly ownership rule (generation, discoveries): unlocked on this profile, or every anomaly in DEV mode.
        public static bool OwnsAnomaly(PlayerProfile profile,string id)=>DevelopmentMode.Enabled || profile.unlockedAnomalies.Contains(id);
        public bool OwnsAnomaly(string id)=>OwnsAnomaly(Active,id);
        // The one upgrade ownership rule: discovered on this profile, or every upgrade in DEV mode.
        public static bool OwnsUpgrade(PlayerProfile profile,string id)=>DevelopmentMode.Enabled || profile.unlockedUpgrades.Contains(id);
        // Unlocks a pair discovery (anomaly or upgrade) the first time; false when it is already owned.
        internal bool GrantUnlock(PairUnlockDefinition unlock)
        {
            if(!unlock || unlock.IsOwnedBy(Active))return false;
            unlock.Unlock(Active);return true;
        }
        internal bool GrantAnomaly(string id)=>GrantUnlock(WorldCatalog.Current.Anomaly(id));
        // Power-up slots: the catalog's starting slots plus each owned slot upgrade's, at most the catalog's maximum.
        public static int PowerupSlots(PlayerProfile profile)
        {
            var catalog=PowerupCatalog.Current;int slots=catalog.startingSlots;
            foreach(var upgrade in catalog.upgrades)if(upgrade && upgrade.IsOwnedBy(profile))slots+=upgrade.powerupSlots;
            return Mathf.Min(slots,catalog.maximumSlots);
        }
        public int PowerupSlots()=>PowerupSlots(Active);
        // The ammo chambers beside the cannon on a world: its own, plus each owned upgrade's, on worlds that have chambers
        // (a world authored with none, such as a tutorial, stays without), at most AmmoRing.MaximumChambers.
        public static int AmmoChambers(PlayerProfile profile,WorldRules rules)
        {
            int chambers=rules?.ammoChambers ?? 0;if(chambers<=0)return 0;
            foreach(var upgrade in PowerupCatalog.Current.upgrades)if(upgrade && upgrade.IsOwnedBy(profile))chambers+=upgrade.ammoChambers;
            return Mathf.Min(chambers,AmmoRing.MaximumChambers);
        }
        public int AmmoChambers(WorldRules rules)=>AmmoChambers(Active,rules);
        // Stored power-ups, kept between levels and systems, up to the storage slots (RecipeProgress.StorageSlots).
        public IReadOnlyList<string> Powerups=>Active.powerups;
        public int PowerupStorage=>RecipeProgress.StorageSlots(Active);
        public int PowerupCount(string id){int count=0;foreach(var held in Active.powerups)if(held==id)count++;return count;}
        // Stores an earned power-up; false (and the power-up is lost) when storage is full.
        public bool GrantPowerup(PowerupDefinition powerup)
        {
            if(!powerup || Active.powerups.Count>=PowerupStorage)return false;
            Active.powerups.Add(powerup.id);
            if(!Active.newPowerups.Contains(powerup.id))Active.newPowerups.Add(powerup.id);
            Save();return true;
        }
        // Setup's red dots: power-ups stored and spheres gained that the player hasn't clicked in setup yet. Each mark lasts until its
        // own tile is clicked. DEV's starting stock and starting spheres are not new.
        public bool HasNewPowerups=>Active.newPowerups.Count>0;
        public bool IsNewPowerup(string id)=>Active.newPowerups.Contains(id);
        public void ClearNewPowerup(string id){if(Active.newPowerups.Remove(id))Save();}
        public void ClearNewPowerups(){if(Active.newPowerups.Count==0)return;Active.newPowerups.Clear();Save();}
        public bool HasNewSpheres=>Active.newSpheres.Count>0;
        public bool IsNewSphere(int id)=>Active.newSpheres.Contains(id);
        public void ClearNewSphere(int id){if(Active.newSpheres.Remove(id))Save();}
        // One-time lessons outside a level, by id: shown once per profile.
        public bool LessonSeen(string id)=>Active.seenLessons.Contains(id);
        public void MarkLessonSeen(string id){if(string.IsNullOrEmpty(id) || LessonSeen(id))return;Active.seenLessons.Add(id);Save();}
        // Deals the profile's next Results tip id from the catalog's deck (every tip once before any repeats); null with no tips.
        readonly System.Random tipRandom=new System.Random();
        public string NextTip(ResultsTipCatalog catalog)
        {
            if(!catalog)return null;
            var id=TipDeck.Next(catalog.Ids(),Active.shownTips,Active.lastTip,tipRandom);
            if(id==null)return null;
            Active.lastTip=id;Save();return id;
        }
        // Records a found recipe; true only the first time (never in DEV, which has every recipe).
        internal bool RecordRecipe(ElementRecipe recipe)
        {
            if(RecipeProgress.Found(Active,recipe))return false;
            Active.foundRecipes.Add(RecipeProgress.Key(recipe));return true;
        }
        // Spends one stored power-up of this id (when it is fired); false when none is stored.
        public bool SpendPowerup(string id)
        {
            int index=Active.powerups.IndexOf(id);if(index<0)return false;
            Active.powerups.RemoveAt(index);Save();return true;
        }
        // Puts back a power-up spent when it was loaded but never fired. It just left storage, so it always fits.
        // Puts back storage as it was saved earlier (Time Warp undoing a shot: power-ups it earned, or used since, are undone too).
        public void RestorePowerups(IEnumerable<string> held)
        {
            Active.powerups.Clear();Active.powerups.AddRange(held);
            Active.newPowerups.RemoveAll(id=>!Active.powerups.Contains(id));   // an undone award no longer marks a power-up gone from storage
            Save();
        }
        public void ReturnPowerup(string id){if(string.IsNullOrEmpty(id))return;Active.powerups.Add(id);Save();}
        public bool UnlockSphere(int id)
        {
            if(!GrantSphere(id))return false;Save();return true;
        }
        internal bool GrantSphere(int id)
        {
            var sphere=SphereCatalog.Current.Get(id);if(!sphere.selectable || OwnsSphere(id))return false;
            Active.unlockedSpheres.Add(id);Active.newSpheres.Add(id);return true;
        }
        public void VisitSystem(int number){Active.currentSystem=Mathf.Max(1,number);GetSystem(Active.currentSystem);Save();}
        // Writes the progress being played to its profile's file (DeviceProfileService.SaveId) when saving is on.
        public void Save(){if(PersistenceEnabled)ProfileSaveStore.SaveProgress(GameServices.DeviceProfiles.SaveId(Active),Active);Changed?.Invoke();}
    }
}
