using System;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // The Supernova level modifier, unlocked by the Supernova anomaly (Sunlight + Time), then on most systems; often around a Neutron Star, never around a Black
    // Hole or a Dyson Sphere; never with Alien Hive (its egg replaces the core) or Starfall (no core). Seeded once; Inspector
    // edits stay (including the sun and structure lists it joins when first seeded).
    public static class SupernovaTools
    {
        public const string Id = "supernova";
        const string Icon = "Assets/EcoSphere/Art/UI/Modifiers/supernova-v1.png", Rumble = "Assets/EcoSphere/Audio/rumble.mp3", Sound = "Assets/EcoSphere/Audio/supernova.mp3";
        const string Explosion = "Assets/EcoSphere/Data/Effects/explosion.asset", ModifierPath = "Assets/EcoSphere/Data/Worlds/Modifiers/supernova.asset";
        const string Image = "Assets/EcoSphere/Art/Anomalies/supernova-discovery-v1.png";
        public const string AnomalyText = "Time has caught up with the stars, and their light is burning out. From now on, some worlds you discover may have an unstable core.";
        public const string ModifierText = "This world's core is unstable. Every shot that makes no match cracks it further. After five, it explodes and the world is lost.";
        public const float Chance = .08f;

        // The icon as a 256px sprite, and the explosion sound relinked on an existing modifier; runs before anything validates the catalog.
        public static void PrepareAssets()
        {
            AnomalyTools.ImportImage(Icon);
            var supernova = AssetDatabase.LoadAssetAtPath<SupernovaModifierDefinition>(ModifierPath);
            if (supernova && !supernova.explosionSound) { supernova.explosionSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Sound); EditorUtility.SetDirty(supernova); AssetDatabase.SaveAssets(); }
        }
        // Run with -supernovaSmoke (DEV mode): configures the catalog, then opens the System screen.
        public static void Smoke() { WorldCatalogTools.Configure(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SystemSceneTools.ScenePath); EditorApplication.isPlaying = true; }

        // Runs after DysonTools.Configure (the Dyson Sphere lists it as Never) and the sun types.
        public static void Seed(WorldCatalog catalog)
        {
            AnomalyTools.ImportImage(Image);
            var anomaly = AnomalyTools.Ensure(catalog, Id, "Supernova", AnomalyText, Image, ElementId.Sunlight, ElementId.Time);
            var supernova = AssetDatabase.LoadAssetAtPath<SupernovaModifierDefinition>(ModifierPath);
            if (!supernova)
            {
                supernova = ScriptableObject.CreateInstance<SupernovaModifierDefinition>();
                supernova.id = Id; supernova.displayName = "Supernova"; supernova.description = ModifierText; supernova.proceduralChance = Chance;
                supernova.icon = AssetDatabase.LoadAssetAtPath<Sprite>(Icon); supernova.requiresCluster = true; supernova.ownRollStream = true;
                supernova.rumbleSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Rumble);
                supernova.explosion = AssetDatabase.LoadAssetAtPath<BlastEffect>(Explosion);
                supernova.explosionSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Sound);
                if (catalog.Modifier("alien-hive") is WorldModifierDefinition hive) supernova.excludes.Add(hive);
                AssetDatabase.CreateAsset(supernova, ModifierPath);
                // Where it is likelier or never appears: the sun types' and the Dyson Sphere's own lists (shown in their info popups too).
                Join(catalog.Sun(NeutronStarTools.Id)?.info.often, supernova);
                Join(catalog.Sun(BlackHoleTools.SunId)?.info.never, supernova);
                Join(catalog.Structure(DysonTools.Id)?.info.never, supernova);
            }
            if (!supernova.unlockedBy) { supernova.unlockedBy = anomaly; EditorUtility.SetDirty(supernova); }   // also gates one seeded before the anomaly
            if (!catalog.proceduralModifiers.Contains(supernova)) catalog.proceduralModifiers.Add(supernova);
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        }

        // Adds it once, dropping dead entries (a modifier asset that was rebuilt leaves one behind).
        static void Join(System.Collections.Generic.List<WorldModifierDefinition> list, WorldModifierDefinition modifier)
        {
            if (list == null) return;
            list.RemoveAll(entry => !entry);
            if (!list.Contains(modifier)) list.Add(modifier);
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Supernova: " + message); }
            var catalog = WorldCatalog.Current;
            var supernova = catalog.Modifier(Id) as SupernovaModifierDefinition;
            var anomaly = catalog.Anomaly(Id);
            Expect(supernova && supernova.HasGameplay && supernova.unlockedBy == anomaly && supernova.proceduralChance > 0 && supernova.requiresCluster && !supernova.requiresStar,
                "Supernova is a playable level modifier, unlocked by the Supernova anomaly, that needs the cluster's core");
            var pairs = System.Linq.Enumerable.ToList(anomaly.Pairs);
            Expect(pairs.Count == 1 && pairs[0] == (ElementId.Sunlight, ElementId.Time), "the anomaly is Sunlight + Time");
            Expect(anomaly.image && anomaly.image.texture.name == "supernova-discovery-v1" && anomaly.image.texture.width <= 256 && anomaly.image.texture.height <= 256,
                "the discovery shows the supernova-discovery image (256px max)");
            supernova.Validate();
            Expect(supernova.icon.texture.name == "supernova-v1" && supernova.icon.texture.width <= 256 && supernova.icon.texture.height <= 256, "Supernova uses its 256px icon");
            Expect(supernova.rumbleSound.name == "rumble" && supernova.explosion && supernova.explosionSound.name == "supernova",
                "each unmatched shot plays rumble; the core explodes in the Bomb's blast to the supernova sound");
            Expect(supernova.RollsAfterOthers, "it rolls on its own stream, so adding it never reshuffles other worlds' modifiers");
            Expect(supernova.unmatchedShotsToExplode == 5, "the core explodes on the fifth shot without a match");
            Expect(supernova.Excludes(catalog.Modifier("alien-hive") as WorldModifierDefinition), "never with Alien Hive (its egg replaces the core)");
            var neutron = catalog.Sun(NeutronStarTools.Id); var blackHole = catalog.Sun(BlackHoleTools.SunId); var dyson = catalog.Structure(DysonTools.Id);
            Expect(neutron.info.often.Contains(supernova) && neutron.oftenChanceScale > 1 && !blackHole.Allows(supernova) && !dyson.Allows(supernova) &&
                catalog.Sun(catalog.defaultSunTypeId).Allows(supernova), "often around a Neutron Star, never around a Black Hole or a Dyson Sphere, possible around stars");
            Expect(blackHole.NeverModifiers(catalog).Contains(supernova) && dyson.info.never.Contains(supernova), "the info popups list it under Never for both");
            Expect(!neutron.info.often.Exists(m => !m) && !blackHole.info.never.Exists(m => !m) && !dyson.info.never.Exists(m => !m), "the lists it joined hold no empty entries");

            // Through the real generation path, with every sun type and the Dyson Sphere unlocked, outside DEV mode (which owns
            // every anomaly): none before the Supernova anomaly is discovered, then the usual chances.
            var settings = Resources.Load<DevelopmentSettings>("DevelopmentSettings"); bool previousDev = settings.devModeEnabled;
            int[] worlds = new int[3], with = new int[3];   // 0: plain stars, 1: neutron stars, 2: black holes and Dyson systems
            int locked = 0, lockedWorlds = 0;
            try
            {
                settings.devModeEnabled = false;
                var before = new PlayerProfile { universeSeed = 4242 };
                foreach (var unlock in new[] { neutron.unlockedBy, blackHole.unlockedBy, dyson.unlockedBy }) before.unlockedAnomalies.Add(unlock.id);
                Expect(!supernova.IsAvailableTo(before), "Supernova is locked until its anomaly is discovered");
                for (int number = 2; number <= 200; number++)
                    foreach (var world in WorldGeneration.GetOrCreate(before, catalog, number).worlds)
                        if (world.IsProcedural) { lockedWorlds++; if (world.modifiers.Contains(Id)) locked++; }
                Expect(lockedWorlds > 0 && locked == 0, $"no Supernova before its anomaly ({locked} of {lockedWorlds} worlds)");
                Generate();
            }
            finally { settings.devModeEnabled = previousDev; }
            void Generate()
            {
            var profile = new PlayerProfile { universeSeed = 4242 };
            foreach (var unlock in new[] { neutron.unlockedBy, blackHole.unlockedBy, dyson.unlockedBy, anomaly }) profile.unlockedAnomalies.Add(unlock.id);
            Expect(supernova.IsAvailableTo(profile), "discovering the anomaly unlocks Supernova");
            for (int number = 2; number <= 500; number++)
            {
                var system = WorldGeneration.GetOrCreate(profile, catalog, number);
                int kind = system.sunTypeId == neutron.id ? 1 : system.sunTypeId == blackHole.id || system.structureId == dyson.id ? 2 : 0;
                foreach (var world in system.worlds)
                {
                    if (!world.IsProcedural || world.modifiers.Contains("starfall") || world.modifiers.Contains("alien-hive")) continue;
                    worlds[kind]++; if (world.modifiers.Contains(Id)) with[kind]++;
                }
            }
            }
            float star = with[0] / (float)Mathf.Max(1, worlds[0]), neutronShare = with[1] / (float)Mathf.Max(1, worlds[1]);
            Expect(with[2] == 0 && worlds[2] > 0, $"no Supernova around black holes or Dyson Spheres ({with[2]} of {worlds[2]} worlds)");
            Expect(Mathf.Abs(star - supernova.proceduralChance) < .035f, $"about {supernova.proceduralChance:0%} of star worlds (got {star:0.0%} of {worlds[0]})");
            Expect(neutronShare > star * 1.4f, $"likelier around a neutron star ({neutronShare:0.0%} of {worlds[1]} worlds against {star:0.0%})");
            Debug.Log($"ECOSPHERE_SUPERNOVA_DATA_PASSED: locked until Sunlight + Time (none of {lockedWorlds} worlds), then on {star:0.0%} of star worlds, {neutronShare:0.0%} around neutron stars, none around black holes or Dyson Spheres; " +
                $"explodes on unmatched shot {supernova.unmatchedShotsToExplode} with rumble and the Bomb's blast");
        }
    }
}
