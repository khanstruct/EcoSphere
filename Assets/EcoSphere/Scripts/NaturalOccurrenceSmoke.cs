using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // A rolled natural sphere sits in its cell (where the level now holds it: Starfall lays it out and Chaos shuffles it), is
        // never offered as ammo, and counts as released when it falls away.
        internal void CheckNaturalPlacement(int sphereId,Vector2Int worldCell)
        {
            var natural=preparedWorld.naturalSpheres.Find(entry=>entry.sphereId==sphereId && entry.cell==worldCell);
            if(natural==null)throw new Exception("Natural occurrence: the world has no such natural sphere");
            var cell=NaturalCell(natural);
            if(!board.Cells.TryGetValue(cell,out int type) || type!=sphereId || !visuals.ContainsKey(cell))
                throw new Exception($"Natural occurrence: the rolled sphere {sphereId} is not on the board at {cell} (placed at {worldCell}; found {(board.Cells.ContainsKey(cell) ? board.Cells[cell].ToString() : "nothing")}; modifiers: {string.Join(", ",preparedWorld.modifiers)})");
            if(new List<int>(ElementTypes()).Contains(sphereId) || loadedType==sphereId || new List<int>(ammoRing.Chambers).Contains(sphereId))
                throw new Exception("Natural occurrence: a natural sphere was offered as ammo");
        }
        internal bool ReleasedNatural(int sphereId)=>releasedNaturalSpheres.Contains(sphereId);
    }

    // Run with SphereIntroTools.Smoke and -naturalSmoke (DEV mode; DEV is switched off where ownership matters).
    public sealed class NaturalOccurrenceSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-naturalSmoke"))new GameObject("Natural occurrence checks").AddComponent<NaturalOccurrenceSmoke>();}
        static void Expect(bool value,string message){if(!value)throw new Exception("Natural occurrence: "+message);}

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            var catalog=SphereCatalog.Current;var spirit=catalog.Get(SphereIds.Spirit);var bird=catalog.Get(SphereIds.Bird);var worlds=WorldCatalog.Current;
            var settings=Resources.Load<DevelopmentSettings>("DevelopmentSettings");bool previousDev=settings.devModeEnabled;
            float authoredChance=worlds.naturalOccurrenceChance,birdWeight=bird.naturalWeight;
            Expect(spirit.OccursNaturally && authoredChance>0 && authoredChance<1,"Spirit must occur naturally and the per-world chance must be authored");

            // 1. Generation, on throwaway profiles (the real save is untouched).
            List<(WorldRecord world,NaturalSpherePlacement natural)> Rolled(SystemRecord system)
            {
                var found=new List<(WorldRecord,NaturalSpherePlacement)>();
                foreach(var world in system.worlds)if(world.IsProcedural)foreach(var natural in world.naturalSpheres)found.Add((world,natural));
                return found;
            }
            SystemRecord Generate(PlayerProfile profile,int number)=>WorldGeneration.GetOrCreate(profile,worlds,number);
            try
            {
                settings.devModeEnabled=false;
                // At chance 1 the first procedural world in slot order takes it, and no other world in the system gets one.
                worlds.naturalOccurrenceChance=1;
                var system=Generate(new PlayerProfile{universeSeed=1234},3);var rolled=Rolled(system);
                Expect(rolled.Count==1 && rolled[0].world==system.worlds.Find(w=>w.IsProcedural) && catalog.Get(rolled[0].natural.sphereId).OccursNaturally,"chance 1 must give exactly the first procedural world one natural sphere");
                foreach(var world in system.worlds)if(!world.IsProcedural)Expect(!world.naturalSpheres.Exists(n=>catalog.Get(n.sphereId).OccursNaturally),"predefined worlds keep their authored placements only");
                // At the authored chance: never more than one per system, never touching the core, inside the cluster.
                worlds.naturalOccurrenceChance=authoredChance;bird.naturalWeight=1;
                var candidates=new List<int>();foreach(var sphere in catalog.spheres)if(sphere.OccursNaturally)candidates.Add(sphere.id);
                Expect(candidates.Count>=3,"the pick check needs several candidates (Spirit, Metal and the temporary Bird)");
                var picks=new Dictionary<int,int>();
                var profile=new PlayerProfile{universeSeed=99};int systemsWithOne=0,outerRing=0,lastHolding=-1000;const int Systems=200;
                int rest=worlds.naturalOccurrenceRestSystems;
                for(int number=1;number<=Systems;number++)
                {
                    var generated=Generate(profile,number);var found=Rolled(generated);
                    Expect(found.Count<=1,"system "+number+" has "+found.Count+" natural spheres");
                    // After a system holding one (the tutorial's Stone included), the next `rest` systems roll none.
                    if(found.Count>0)Expect(number-lastHolding>rest,"system "+number+" rolled a natural sphere only "+(number-lastHolding)+" system(s) after the last");
                    if(NaturalOccurrence.Holds(generated))lastHolding=number;
                    if(found.Count==0)continue;
                    systemsWithOne++;var cell=found[0].natural.cell;if(NaturalOccurrence.Ring(cell)==found[0].world.rules.clusterRings)outerRing++;
                    Expect(NaturalOccurrence.IsAllowedCell(cell,found[0].world.rules.clusterRings) && NaturalOccurrence.Ring(cell)>=2,"a natural sphere touches the core or leaves the cluster ("+cell+")");
                    Expect(candidates.Contains(found[0].natural.sphereId),"picked a sphere that doesn't occur naturally");
                }
                // The pick, sampled on its own (chance 1, fresh profiles, so the rest systems don't thin it): every unowned
                // candidate comes up, rare weights included.
                worlds.naturalOccurrenceChance=1;
                for(int seed=1;seed<=400;seed++)
                    foreach(var found in Rolled(Generate(new PlayerProfile{universeSeed=seed},3)))
                    {picks.TryGetValue(found.natural.sphereId,out int count);picks[found.natural.sphereId]=count+1;}
                worlds.naturalOccurrenceChance=authoredChance;
                int procedural=Generate(new PlayerProfile{universeSeed=1234},3).worlds.FindAll(w=>w.IsProcedural).Count;
                double perSystem=1-Math.Pow(1-authoredChance,procedural);
                double expected=Systems*perSystem/(1+rest*perSystem);   // each one is followed by `rest` systems that can't roll
                Expect(Math.Abs(systemsWithOne-expected)<expected*.5+5,"systems with a natural sphere: "+systemsWithOne+", expected about "+expected.ToString("0"));
                Expect(outerRing>0,"natural spheres may sit on the outer ring too");
                foreach(int id in candidates)Expect(picks.ContainsKey(id),"the pick must draw from every unowned candidate (never picked "+catalog.Get(id).displayName+")");
                var owner=new PlayerProfile{universeSeed=99};owner.unlockedSpheres.Add(SphereIds.Spirit);
                for(int number=1;number<=Systems;number++)foreach(var found in Rolled(Generate(owner,number)))Expect(found.natural.sphereId!=SphereIds.Spirit,"an owned sphere must not occur naturally");
                owner.unlockedSpheres.AddRange(candidates);worlds.naturalOccurrenceChance=1;
                Expect(Rolled(Generate(owner,Systems+1)).Count==0,"with every candidate owned nothing occurs naturally");
                bird.naturalWeight=birdWeight;
                // Deterministic, and the roll never reshuffles the rest of generation.
                var again=Generate(new PlayerProfile{universeSeed=1234},3);
                Expect(Rolled(again).Count==1 && Rolled(again)[0].natural.cell==rolled[0].natural.cell && Rolled(again)[0].world.id==rolled[0].world.id,"rolls must be deterministic per system");
                worlds.naturalOccurrenceChance=0;
                var none=Generate(new PlayerProfile{universeSeed=1234},3);
                Expect(Rolled(none).Count==0,"chance 0 must never place a natural sphere");
                for(int i=0;i<system.worlds.Count;i++)Expect(none.worlds[i].displayName==system.worlds[i].displayName && none.worlds[i].seed==system.worlds[i].seed,"natural rolls must not reshuffle world generation");
                worlds.naturalOccurrenceChance=1;settings.devModeEnabled=true;
                Expect(Rolled(Generate(new PlayerProfile{universeSeed=1234},3)).Count==0,"DEV owns every collectable sphere, so nothing occurs naturally");
            }
            finally{settings.devModeEnabled=previousDev;worlds.naturalOccurrenceChance=authoredChance;bird.naturalWeight=birdWeight;}

            // 2. Gameplay on a real world record: roll it in, play it through setup, a real shot and results.
            var record=WorldLevels.Get(1,2);record.rules.requiredSpheres=5;record.naturalSpheres.Clear();
            Vector2Int naturalCell;
            try{settings.devModeEnabled=false;NaturalOccurrence.Roll(new SystemRecord{seed=7},new[]{record},GameServices.Profile.Active,catalog,1);}
            finally{settings.devModeEnabled=previousDev;}
            int naturalId=record.naturalSpheres.Count==1 ? record.naturalSpheres[0].sphereId : -1;
            Expect(naturalId>=0 && catalog.Get(naturalId).OccursNaturally,"the roll did not place a natural sphere on the test world");
            naturalCell=record.naturalSpheres[0].cell;
            var view=FindAnyObjectByType<SystemView>();view.RefreshSystemHeading();view.OpenPlanet(2);yield return null;yield return null;
            var prep=FindAnyObjectByType<LevelPrepView>();
            prep.ChooseForTest(SphereIds.Fire,SphereIds.Ice,SphereIds.Water,SphereIds.Stone,SphereIds.Void);
            Expect(prep.Begin.interactable,"setup cannot begin");
            prep.Begin.onClick.Invoke();yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();
            yield return game.CheckNaturalIntro(naturalId,naturalCell);   // shown large under "Natural Element", then settles
            game.CheckNaturalPlacement(naturalId,naturalCell);
            yield return game.ExerciseProceduralShot();
            if(!game.ReleasedNatural(naturalId))game.CheckNaturalPlacement(naturalId,naturalCell);   // ammo stays clear after a real reload
            // 2b. A failed attempt grants nothing (not the natural sphere it broke free, no recipes) but keeps the power-ups it earned,
            // through a retry too.
            var earned=PowerupCatalog.Current.Get("bomb");
            settings.devModeEnabled=false;
            try
            {
                var profile=GameServices.Profile;profile.Active.powerups.Clear();   // DEV seeded one of each; outside DEV storage has its own size
                Expect(!profile.OwnsSphere(naturalId) && profile.Powerups.Count<profile.PowerupStorage,"the test profile must not own the natural sphere, and has room to store a power-up");
                int recipes=profile.Active.foundRecipes.Count,stored=profile.PowerupCount(earned.id),owned=profile.Active.unlockedSpheres.Count;
                game.FailAfterReleaseForSmoke(earned);
                Expect(game.Failed && game.ReleasedNatural(naturalId),"the natural sphere broke free and the level failed");
                for(float t=0;t<1.5f;t+=Time.unscaledDeltaTime)yield return null;
                Expect(GameServices.Session.Phase==GamePhase.Failed && SceneManager.GetActiveScene().name!="Results" && WorldLevels.Get(1,2).completion==null,"a failed level opens no results and completes nothing");
                Expect(!profile.OwnsSphere(naturalId) && profile.Active.unlockedSpheres.Count==owned,"failing never grants the natural sphere it broke free (or any sphere)");
                Expect(profile.Active.foundRecipes.Count==recipes,"failing records no recipes");
                Expect(profile.PowerupCount(earned.id)==stored+1,"a power-up earned before failing stays stored");
                var failedGame=game;
                GameServices.UI.Retry();
                float reload=Time.realtimeSinceStartup+20;
                while((!game || game==failedGame) && Time.realtimeSinceStartup<reload){yield return null;game=FindAnyObjectByType<EcoSpherePrototype>();}
                Expect(game && game!=failedGame,"retrying reloads the level");
                Expect(profile.PowerupCount(earned.id)==stored+1 && !profile.OwnsSphere(naturalId),"the earned power-up is still stored on the retry, and the natural sphere still undiscovered");
            }
            finally{settings.devModeEnabled=previousDev;}
            yield return game.CheckNaturalIntro(naturalId,naturalCell);   // the retry opens with the intro again
            game.CheckNaturalPlacement(naturalId,naturalCell);
            // Normal ownership for the reward: DEV would treat Spirit as already owned and suppress the discovery.
            settings.devModeEnabled=false;
            try
            {
                Expect(!GameServices.Profile.OwnsSphere(naturalId),"the test profile must not own the natural sphere yet");
                game.FinishProceduralForSmoke();
                Expect(game.ReleasedNatural(naturalId),"the natural sphere did not count as released");
                float deadline=Time.realtimeSinceStartup+25;
                while(SceneManager.GetActiveScene().name!="Results" && Time.realtimeSinceStartup<deadline)
                { var rating=FindAnyObjectByType<StarRatingPresentation>(); if(rating && rating.RevealComplete)rating.ContinueButton.onClick.Invoke(); yield return null; }
                var result=GameServices.Progress.Find(1,2);
                Expect(SceneManager.GetActiveScene().name=="Results" && result!=null,"results did not open");
                int index=result.discoveries.IndexOf(naturalId);
                Expect(index>=0 && result.discoveryDetails[index].kind==DiscoveryKind.Natural,"releasing the natural sphere must discover it as Natural");
                Expect(GameServices.Profile.OwnsSphere(naturalId),"the discovery must grant the natural sphere");
            }
            finally{settings.devModeEnabled=previousDev;}
            Debug.Log("ECOSPHERE_NATURAL_OCCURRENCE_PASSED: at most one per system (first procedural world to roll), weighted pick among unowned candidates, never touching the core, deterministic, no reshuffle, none when owned or in DEV, opens with the Natural Element intro, on the board but never ammo through a real shot, released and discovered as Natural on results");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
