using System;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public sealed class PlanetProgressService
    {
        PlayerProfile Data=>GameServices.Profile.Active;
        public WorldResult Pending {get=>GameServices.Session.PendingResults;private set=>GameServices.Session.PendingResults=value;}
        public bool PersistenceEnabled=>GameServices.Profile.PersistenceEnabled;
        public string SavePath=>GameServices.Profile.SavePath;
        void Save()=>GameServices.Profile.Save();
        public void ResetSession()=>GameServices.Reset();
        public CompletedWorld Find(int system,int planet)=>GameServices.Profile.FindCompletion(system,planet);
        public bool TryOpenCompletedResults(int system, int planet)
        {
            var completed = Find(system, planet);
            if (completed == null) return false;
            Data.currentSystem = system;
            // Viewing results never repeats discovery rewards or replaces the completed world's state.
            Pending = new WorldResult { world = completed, revisiting = true };
            Save();
            return true;
        }
        public int CurrentSystem => Mathf.Max(1, Data.currentSystem);

        public SystemRecord GetSystem(int number)=>GameServices.Profile.GetSystem(number);
        // Every world of the system is complete.
        public bool IsSystemComplete(int system)
        {
            if(!GameServices.Profile.TryGetSystem(system,out var record) || record.worlds.Count==0)return false;
            foreach(var world in record.worlds)if(world.completion==null)return false;
            return true;
        }
        public void VisitSystem(int system)=>GameServices.Profile.VisitSystem(system);
        // The Galaxy offers the next system's three paths once every world of the newest system is complete (DEV mode too).
        public bool CanChooseNextSystem=>IsSystemComplete(GameServices.Profile.Frontier);
        public IReadOnlyList<SystemRecord> NextSystemCandidates=>CanChooseNextSystem ? GameServices.Profile.NextCandidates() : Array.Empty<SystemRecord>();
        public SystemRecord ChooseNextSystem(int branch)
        {
            if(!CanChooseNextSystem)throw new InvalidOperationException("The newest system is not complete");
            return GameServices.Profile.ChooseNextSystem(branch);
        }
        public bool IsSphereAvailable(int type)=>GameServices.Profile.OwnsSphere(type);
        public int AvailableSphereCount => ProfileService.OwnedSphereCount(Data);
        public bool SystemIntroductionSeen => Data.systemIntroductionSeen;
        public void FinishSystemIntroduction() { Data.systemIntroductionSeen = true; Save(); }

        public int SetupTutorialStep(string worldId) => Data.setupTutorials?.Find(entry=>entry.worldId==worldId)?.step ?? 0;
        public void AdvanceSetupTutorial(string worldId)
        {
            if(Data.setupTutorials==null) Data.setupTutorials=new List<SetupTutorialProgress>();
            var progress=Data.setupTutorials.Find(entry=>entry.worldId==worldId);
            if(progress==null) { progress=new SetupTutorialProgress { worldId=worldId }; Data.setupTutorials.Add(progress); }
            progress.step++; Save();
        }

        public PredefinedWorld TutorialDefinition(CompletedWorld world) => WorldCatalog.Current.Find(WorldLevels.Get(world.system,world.planet).predefinedId);
        public void FinishDiscoveryTutorial(CompletedWorld world) { world.discoveryTutorialSeen=true; Save(); }
        public void FinishNextWorldTutorial(CompletedWorld world) { world.nextWorldTutorialSeen=true; Save(); }
        public bool TryGetNextWorldTutorial(int system,out CompletedWorld source,out PredefinedWorld definition,out int target)
        {
            source=null; definition=null; target=-1;
            if(DevelopmentMode.Enabled)return false;
            var generated=GetSystem(system);
            foreach(var completed in Data.CompletedPlanets)
            {
                if(completed.system!=system || !completed.discoveryTutorialSeen || completed.nextWorldTutorialSeen)continue;
                var authored=TutorialDefinition(completed);
                if(!authored || string.IsNullOrWhiteSpace(authored.nextWorldTutorialMessage))continue;
                int index=generated.worlds.FindIndex(world=>world.predefinedId==authored.nextWorldTutorialTarget);
                if(index<0 || Find(system,index)!=null || AvailableSphereCount<generated.worlds[index].RequiredSpheres)continue;
                source=completed; definition=authored; target=index; return true;
            }
            return false;
        }

        void Discover(DiscoveryRecord discovery)
        {
            if(!GameServices.Profile.GrantSphere(discovery.sphereId))return;
            Pending.discoveries.Add(discovery.sphereId);Pending.discoveryDetails.Add(discovery);
        }
        // channelCount: element bars that competed (sets the recipe thresholds). bonusScore: points outside the
        // element totals (e.g. ricochets) that count toward the rating but never toward element shares.
        public WorldResult Complete(int system, int planet, float seaLevel, float rotation, IReadOnlyCollection<int> releasedNaturalSpheres, IReadOnlyList<double> elements = null, IReadOnlyList<ElementId> leaderOrder = null, int channelCount = 0, double bonusScore = 0)
        {
            if (TryOpenCompletedResults(system, planet)) return Pending;
            var record = WorldLevels.Get(system,planet);
            double levelScore = LevelScore.Combine(new ElementComposition(elements).Total, bonusScore);
            record.highestScore = Math.Max(record.highestScore,levelScore);
            var world = new CompletedWorld { system = system, planet = planet, seaLevel = seaLevel, rotation = rotation, score=levelScore, terrainSeed=record.seed, terrainStyleId=record.terrainStyleId };
            if(elements!=null)
            {
                world.SetStats(PlanetStatCalculator.Evaluate(elements,PlanetClimate.For(record)));   // the world's climate modifiers
                if(DevelopmentMode.Enabled)
                {
                    double total=0;for(int i=0;i<elements.Count;i++)total+=Math.Max(0,elements[i]);
                    double ice=(int)ElementId.Ice<elements.Count ? elements[(int)ElementId.Ice] : 0;
                    double fire=(int)ElementId.Fire<elements.Count ? elements[(int)ElementId.Fire] : 0;
                    double sunlight=(int)ElementId.Sunlight<elements.Count ? elements[(int)ElementId.Sunlight] : 0;
                    Debug.Log($"ECOSPHERE_PLANET_CLIMATE total={total}, Ice={ice}, Fire={fire}, Sunlight={sunlight}, temperature={world.planetStats.Temperature}, frozen={world.planetStats.IceCoverage}, fullFreezeAt={world.planetStats.fullyFrozenAt}");
                }
            }
            record.completion=world;
            // Completing the newest system's last world offers the next system's three paths (made and saved now, so what the
            // player is shown cannot change); Results then goes to the Galaxy, which announces them once.
            if(IsSystemComplete(system) && system==GameServices.Profile.Frontier){GameServices.Profile.NextCandidates();GameServices.Session.NewSystemAvailable=true;}

            Data.currentSystem = system;
            Pending = new WorldResult { world = world };
            if(releasedNaturalSpheres!=null)
                foreach(int type in releasedNaturalSpheres)
                    if(record.naturalSpheres.Exists(natural=>natural.sphereId==type))
                        Discover(new DiscoveryRecord{sphereId=type,kind=DiscoveryKind.Natural});
            // Use the same standings as the visualizer, including its incumbent-on-tie order.
            if (elements != null && record.rules.recipeDiscoveries)
            {
                var standings = new ElementStandings(); standings.Update(elements,leaderOrder,channelCount);
                // Every qualifying recipe is recorded (it fills a recipe circle). One that unlocks its sphere is a discovery; a new
                // recipe for a sphere already owned is announced as one too (once per sphere per world).
                foreach (var recipe in SphereCatalog.Current.recipeBook.recipes)
                {
                    if (!recipe.output || !ElementRecipeBook.Qualifies(recipe,standings)) continue;
                    bool owned = GameServices.Profile.OwnsSphere(recipe.output.id), found = GameServices.Profile.RecordRecipe(recipe);
                    var discovery = new DiscoveryRecord{sphereId=recipe.output.id,kind=owned ? DiscoveryKind.NewRecipe : DiscoveryKind.Recipe,first=recipe.first,second=recipe.second};
                    if (!owned) Discover(discovery);
                    else if (found && !Pending.discoveries.Contains(discovery.sphereId)) { Pending.discoveries.Add(discovery.sphereId); Pending.discoveryDetails.Add(discovery); }
                }
                // Pair unlocks (anomalies and upgrades) use the same pair rule; each kind owns its ownership rule (DEV owns them all,
                // so nothing is rediscovered).
                foreach (var unlock in PairUnlocks.All)
                    if (unlock.Qualifies(standings) && GameServices.Profile.GrantUnlock(unlock))
                        Pending.anomalies.Add(unlock.id);
            }
            world.discoveries.AddRange(Pending.discoveries);
            world.anomalyDiscoveries.AddRange(Pending.anomalies);
            world.discoveryDetails.AddRange(Pending.discoveryDetails);
            Save();
            return Pending;
        }

        public void ClearPending() { Pending = null; }
    }
}
