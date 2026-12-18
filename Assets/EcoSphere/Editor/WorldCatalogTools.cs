using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace EcoSphere.Editor
{
    public static class WorldCatalogTools
    {
        const string Folder = "Assets/EcoSphere/Data/Worlds/";
        const string CatalogPath = "Assets/EcoSphere/Resources/WorldCatalog.asset";

        [MenuItem("EcoSphere/Configure Worlds")]
        public static void Configure()
        {
            Directory.CreateDirectory(Folder + "Modifiers");
            Directory.CreateDirectory("Assets/EcoSphere/Resources");
            AssetDatabase.Refresh();
            var catalog = AssetDatabase.LoadAssetAtPath<WorldCatalog>(CatalogPath);
            if (!catalog)
            {
                catalog = ScriptableObject.CreateInstance<WorldCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            AddWorld(catalog, "genesis-alpha", "Genesis Alpha", "Tutorial1", 0, 2, true, 1000000);
            // Genesis Beta teaches the natural Stone discovery only, so it awards no recipes.
            AddWorld(catalog, "genesis-beta", "Genesis Beta", "FirstLight", 1, 3, false, 3000000);
            // Seeds come before any step that validates the whole catalog, so new fields are relinked first.
            DysonTools.Backfill(catalog);
            SmogTools.PrepareAssets();
            StarfallTools.PrepareAssets();
            ChaosTools.PrepareAssets();
            FrozenClusterTools.PrepareAssets();
            IceAgeTools.PrepareAssets();
            DefenseGridTools.PrepareAssets();
            BloomTools.PrepareAssets();
            DepletionTools.PrepareAssets();
            SupernovaTools.PrepareAssets();
            SingularityTools.PrepareAssets();
            ContinuousRotationTools.PrepareAssets();
            EclipseTools.Seed(catalog);
            BlackHoleTools.Seed(catalog);
            NeutronStarTools.Seed(catalog);   // after the Black Hole: sun types roll in list order
            DarkMatterTools.Seed(catalog);
            SystemGenerationTools.Seed(catalog);   // star colors
            var aliens = InfestationTools.EnsureModifier(catalog);
            HiveTools.Seed(catalog, aliens);   // Alien Egg / Alien Hive share the infestation species
            BossTools.Seed(catalog);   // boss systems; the Brood World plays the Alien Hive (after it)
            LaserTools.Configure();   // the Laser drawn as a flat badge
            PowerupTools.Seed(aliens);   // the Laser power-up, awarded by the alien breakaway
            NaturalIntroTools.Seed();   // the natural-element voice that opens a level holding a natural sphere
            OutlinedTextTools.Configure();   // the natural-element title's outlined text material
            PlayAreaTools.Configure();   // the violet smoke border on the ricochet walls
            ClimateModifierTools.Configure(catalog);   // Close to the Sun and Far From the Sun
            AnomalyTools.Configure(catalog);
            ContinuousRotationTools.Seed(catalog);   // Continuous Rotation, unlocked by the Continuous Rotation anomaly (before Frozen Cluster, which excludes it)
            SmogTools.Seed(catalog);   // the Smog modifier, unlocked by the Smog anomaly
            StarfallTools.Seed(catalog);   // Starfall levels, unlocked by the Starfall anomaly
            ChaosTools.Seed(catalog);   // the Chaos modifier, unlocked by the Chaos anomaly
            FrozenClusterTools.Seed(catalog);   // Frozen Cluster, unlocked by the Frozen Cluster anomaly (after Continuous Rotation)
            IceAgeTools.Seed(catalog);   // Ice Age, unlocked by the Ice Age anomaly (after the sun-distance modifiers)
            DefenseGridTools.Seed(catalog);   // Defense Grid, unlocked by the Defense Grid anomaly (before Dyson systems list it as often)
            BloomTools.Seed(catalog);   // Bloom, unlocked by the Bloom anomaly (after Ice Age and Alien Hive, which it excludes)
            DepletionTools.Seed(catalog);   // Depletion, unlocked by the Depletion anomaly (after the modifiers it scales with, before Dyson systems list it as often)
            DysonTools.Configure(catalog);   // Dyson Sphere systems, unlocked by the Dyson Sphere anomaly
            SupernovaTools.Seed(catalog);   // after the Dyson Sphere and the sun types, whose lists it joins
            SingularityTools.Seed(catalog);   // Singularity, unlocked by Gravity + Sunlight (also joins the sun and Dyson lists)
            EclipseTools.Validate();
            HiveTools.Validate();
            BossTools.Validate();
            SmogTools.Validate();
            StarfallTools.Validate();
            ChaosTools.Validate();
            FrozenClusterTools.Validate();
            ContinuousRotationTools.Validate();
            IceAgeTools.Validate();
            DefenseGridTools.Validate();
            BloomTools.Validate();
            DepletionTools.Validate();
            BlackHoleTools.Validate();
            NeutronStarTools.Validate();
            DarkMatterTools.Validate();
            PowerupTools.Validate();
            LaserTools.Validate();
            BombTools.Validate();
            PrismaticTools.Validate();
            MorphTools.Validate();
            PlasmaBeamTools.Validate();
            ArcBeamTools.Validate();
            NaturalIntroTools.Validate();
            OutlinedTextTools.Validate();
            PlayAreaTools.Validate();
            DysonTools.Validate();
            SupernovaTools.Validate();
            SingularityTools.Validate();
            SystemGenerationTools.Validate();
            catalog.ratingStar=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/EcoSphere/Art/UI/world-rating-star-v1.png");
            if(string.IsNullOrWhiteSpace(catalog.proceduralGameplayScene))catalog.proceduralGameplayScene=WorldLevels.ProceduralSceneName;
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
            catalog.Validate();
            Debug.Log("ECOSPHERE_WORLD_CATALOG_CONFIGURED: Genesis Alpha/Beta, guaranteed slots, procedural requirements and modifier pool");
        }

        static void AddWorld(WorldCatalog catalog, string id, string label, string scene, int slot, int spheres, bool recipes, int excess)
        {
            string path = Folder + id + ".asset";
            var world = AssetDatabase.LoadAssetAtPath<PredefinedWorld>(path);
            if (!world)
            {
                world = ScriptableObject.CreateInstance<PredefinedWorld>();
                world.id = id; world.displayName = label; world.gameplayScene = scene;
                world.guaranteedSystem = 1; world.guaranteedSlot = slot;
                world.rules.requiredSpheres = spheres; world.rules.recipeDiscoveries = recipes; world.rules.abundanceGoal = excess;
                if(scene=="FirstLight")world.naturalSpheres.Add(new NaturalSpherePlacement{sphereId=SphereIds.Stone,cell=StoneTutorialLayout.StoneCell(GameplayGeometry.DefaultClusterRings)});
                AssetDatabase.CreateAsset(world, path);
            }
            if (!catalog.predefinedWorlds.Contains(world)) catalog.predefinedWorlds.Add(world);
        }

        static void AddModifier(WorldCatalog catalog, string id, string label, string description, string icon, bool requiresCluster = false)
        {
            string path = Folder + "Modifiers/" + id + ".asset";
            var modifier = AssetDatabase.LoadAssetAtPath<WorldModifierDefinition>(path);
            if (!modifier)
            {
                modifier = ScriptableObject.CreateInstance<WorldModifierDefinition>();
                modifier.id = id; modifier.displayName = label; modifier.description = description;
                modifier.icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/EcoSphere/Art/UI/Modifiers/" + icon);
                AssetDatabase.CreateAsset(modifier, path);
            }
            if (modifier.requiresCluster != requiresCluster) { modifier.requiresCluster = requiresCluster; EditorUtility.SetDirty(modifier); }
            if (!catalog.proceduralModifiers.Contains(modifier)) catalog.proceduralModifiers.Add(modifier);
        }

        [MenuItem("EcoSphere/Validate World Generation")]
        public static void Validate()
        {
            int checks = 0;
            void Expect(bool value, string message) { if (!value) throw new Exception("World generation: " + message); checks++; }
            var catalog = WorldCatalog.Current; catalog.Validate();
            var save = new PlayerProfile { universeSeed = 7261 };
            var later = WorldGeneration.GetOrCreate(save, catalog, 12);
            Expect(later.worlds.TrueForAll(world => world.IsProcedural && world.RequiredSpheres >= 4), "later systems must not receive tutorials or low requirements");
            var first = WorldGeneration.GetOrCreate(save, catalog, 1);
            Expect(first.worlds[0].displayName == "Genesis Alpha" && first.worlds[0].RequiredSpheres == 2 && first.worlds[0].gameplayScene == "Tutorial1", "guaranteed Alpha slot");
            Expect(first.worlds[1].displayName == "Genesis Beta" && first.worlds[1].RequiredSpheres == 3 && first.worlds[1].gameplayScene == "FirstLight", "guaranteed Beta slot");
            Expect(save.placedPredefinedWorlds.Count == 2, "placement must claim tutorials before they are completed");
            Expect(ReferenceEquals(first, WorldGeneration.GetOrCreate(save, catalog, 1)), "revisit must reuse its saved system");
            // Placeholder modifiers (no gameplay yet) are never placed on new worlds and never shown, even on a world saved with one.
            var modifierCheck = new PlayerProfile { universeSeed = 4242 };
            bool anyPlaceholder = false;
            for (int number = 2; number <= 60; number++)
                foreach (var world in WorldGeneration.GetOrCreate(modifierCheck, catalog, number).worlds)
                    foreach (string id in world.modifiers) if (!catalog.Modifier(id).HasGameplay) anyPlaceholder = true;
            Expect(!anyPlaceholder, "placeholder modifiers must not be placed on new worlds");
            var placeholder = catalog.proceduralModifiers.Find(modifier => modifier && !modifier.HasGameplay);
            if (placeholder)
            {
                var saved = new WorldRecord(); saved.modifiers.Add(placeholder.id);
                Expect(!new List<WorldModifierDefinition>(saved.ModifierDefinitions).Exists(modifier => modifier == placeholder), "a placeholder saved on an older world must stay hidden");
            }
            Expect(((WorldModifierDefinition)catalog.Modifier("alien-infestation")).HasGameplay, "the alien infestation is implemented");
            // No world carries more than maximumModifiersPerWorld level modifiers, even with every anomaly unlocked.
            int cap = catalog.maximumModifiersPerWorld, most = 0, worlds = 0;
            Expect(cap == 3, "a world allows at most 3 modifiers");
            var everything = new PlayerProfile { universeSeed = 9090 };
            foreach (var anomaly in catalog.anomalies) everything.unlockedAnomalies.Add(anomaly.id);
            for (int number = 2; number <= 400; number++)
                foreach (var world in WorldGeneration.GetOrCreate(everything, catalog, number).worlds)
                {
                    if (!world.IsProcedural) continue;
                    worlds++; most = Mathf.Max(most, world.modifiers.Count);
                    Expect(world.modifiers.Count <= cap, world.displayName + " has " + world.modifiers.Count + " modifiers: " + string.Join(", ", world.modifiers));
                }
            // The rule itself: of four compatible modifiers, the first three rolled stay, with their rules.
            var compatible = new List<WorldModifierDefinition>();
            foreach (var modifier in catalog.proceduralModifiers)
                if (modifier && modifier.HasGameplay && !modifier.ReplacesCluster && !modifier.requiresCluster && !compatible.Exists(other => other.Excludes(modifier) || modifier.Excludes(other)))
                    compatible.Add(modifier);
            Expect(compatible.Count > cap, "enough compatible modifiers to test the cap");
            var crowded = new WorldRecord { rules = catalog.proceduralRules.Copy() };
            for (int i = 0; i <= cap; i++) crowded.modifiers.Add(compatible[i].id);
            WorldModifierRules.Apply(crowded, catalog);
            Expect(crowded.modifiers.Count == cap && !crowded.modifiers.Contains(compatible[cap].id), "the modifier past the cap is dropped");
            // Authored worlds are held to it too.
            var authored = UnityEngine.Object.Instantiate(catalog);
            var heavy = ScriptableObject.CreateInstance<PredefinedWorld>(); heavy.id = "heavy-test"; heavy.displayName = "Heavy Test"; heavy.gameplayScene = "Tutorial1";
            for (int i = 0; i <= cap; i++) heavy.modifiers.Add(compatible[i]);
            authored.predefinedWorlds.Add(heavy);
            bool refused = false; try { authored.Validate(); } catch (InvalidOperationException) { refused = true; }
            Expect(refused, "an authored world with more than " + cap + " modifiers is refused");
            UnityEngine.Object.DestroyImmediate(authored); UnityEngine.Object.DestroyImmediate(heavy);
            Debug.Log("ECOSPHERE_MODIFIER_CAP_PASSED: " + worlds + " worlds with every anomaly unlocked, at most " + most + " modifiers (cap " + cap + ")");
            var identical = WorldGeneration.GetOrCreate(new PlayerProfile { universeSeed = 7261 }, catalog, 1);
            for (int i = 0; i < first.worlds.Count; i++) Expect(first.worlds[i].displayName == identical.worlds[i].displayName, "deterministic creation");
            for (int number = 2; number <= 250; number++)
            {
                var system = WorldGeneration.GetOrCreate(save, catalog, number);
                var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var world in system.worlds)
                {
                    Expect(world.IsProcedural && world.RequiredSpheres >= 4, "procedural minimum or authored uniqueness violated");
                    Expect(names.Add(world.displayName), "duplicate names within a system");
                }
            }
            var testCatalog = UnityEngine.Object.Instantiate(catalog);
            var conditional = ScriptableObject.CreateInstance<PredefinedWorld>();
            conditional.id = "conditional-test"; conditional.displayName = "Conditional Test"; conditional.gameplayScene = "Tutorial1";
            conditional.minimumSystem = 5; conditional.appearanceChance = 1;
            conditional.requiredUnlockedSpheres.Add(SphereIds.Sunlight); conditional.requiredCompletedWorlds.Add("genesis-alpha");
            testCatalog.predefinedWorlds.Add(conditional);
            testCatalog.minimumProceduralSpheres = 4; testCatalog.maximumProceduralSpheres = 6;
            var never = UnityEngine.Object.Instantiate(catalog.proceduralModifiers[0]); never.proceduralChance = 0;
            // An implemented modifier (placeholders are never placed), moved off its guaranteed slot so only the chance applies.
            // (another one than `never`, which may itself be implemented: Continuous Rotation)
            var always = UnityEngine.Object.Instantiate(catalog.proceduralModifiers.Find(modifier => modifier && modifier.HasGameplay && modifier.id != never.id)); always.proceduralChance = 1; always.guaranteedSystem = 0;
            testCatalog.proceduralModifiers = new List<WorldModifierDefinition> { never, always };
            var conditionalSave = new PlayerProfile { universeSeed = 17 };
            WorldGeneration.GetOrCreate(conditionalSave, testCatalog, 1);
            var blocked = WorldGeneration.GetOrCreate(conditionalSave, testCatalog, 5);
            Expect(blocked.worlds.TrueForAll(world => world.IsProcedural), "prerequisite condition must block appearance");
            conditionalSave.unlockedSpheres.Add(SphereIds.Sunlight);
            conditionalSave.systems.Find(system=>system.number==1).worlds[0].completion=new CompletedWorld { system = 1, planet = 0 };
            var eligible = WorldGeneration.GetOrCreate(conditionalSave, testCatalog, 6);
            Expect(eligible.worlds.FindAll(world => world.predefinedId == conditional.id).Count == 1, "eligible conditional world did not appear");
            var next = WorldGeneration.GetOrCreate(conditionalSave, testCatalog, 7);
            Expect(next.worlds.TrueForAll(world => world.IsProcedural), "placed conditional world reappeared before completion");
            foreach (var world in next.worlds)
            {
                Expect(world.RequiredSpheres >= 4 && world.RequiredSpheres <= 6, "configured requirement range");
                Expect(world.modifiers.Count == 1 && world.modifiers[0] == always.id, "per-world variable modifier list");
            }
            string originalName = first.worlds[2].displayName;
            testCatalog.nameOpenings = new[] { "Changed" };
            Expect(WorldGeneration.GetOrCreate(save, testCatalog, 1).worlds[2].displayName == originalName, "editing generation renamed an existing planet");
            var invalid = new WorldRecord(); invalid.rules.requiredSpheres = 1;
            Expect(invalid.RequiredSpheres == 4, "record-level minimum must protect procedural requirements");
            string path = Path.GetFullPath("Logs/WorldGeneration-roundtrip.json");
            WorldSaveStore.Save(path, conditionalSave);
            var restored = WorldSaveStore.Load(path);
            Expect(restored.systems.Count == conditionalSave.systems.Count && restored.placedPredefinedWorlds.Contains(conditional.id), "save round trip lost systems or reservations");
            Expect(WorldGeneration.GetOrCreate(restored, testCatalog, 8).worlds.TrueForAll(world => world.IsProcedural), "load permitted a duplicate predefined world");
            Expect(restored.systems.Find(system => system.number == 7).worlds[0].modifiers[0] == always.id, "save round trip lost modifiers");
            WorldSaveStore.Save(path, restored); // Also exercise atomic replacement of an existing save.
            UnityEngine.Object.DestroyImmediate(testCatalog); UnityEngine.Object.DestroyImmediate(conditional);
            UnityEngine.Object.DestroyImmediate(never); UnityEngine.Object.DestroyImmediate(always);
            Debug.Log("ECOSPHERE_WORLD_GENERATION_CHECKS_PASSED " + checks + ": guaranteed tutorials, 250 systems, deterministic names, unique placements, conditional appearances, 4+ spheres, modifiers, atomic save/load");
        }

        public static void ConfigureAndValidate()
        {
            SphereCatalogTools.Configure(); Configure(); Validate();
        }

        public static void PreparationSmoke()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SystemSceneTools.ScenePath);
            EditorApplication.isPlaying = true;
        }

        public static void DevelopmentProgressCheck()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SystemSceneTools.ScenePath);
            EditorApplication.isPlaying = true;
        }

        public static void SystemTutorialSmoke()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SystemSceneTools.ScenePath);
            EditorApplication.isPlaying = true;
        }
    }
}
