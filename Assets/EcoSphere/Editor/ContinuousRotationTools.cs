using System;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // The Continuous Rotation level modifier, unlocked by the Continuous Rotation anomaly (Wind + Wind), then on a few worlds:
    // the cluster turns steadily instead of once per round. Never with Frozen Cluster (its own exclusion), never on Starfall
    // worlds (it needs the cluster). Seeded once; Inspector edits stay.
    public static class ContinuousRotationTools
    {
        public const string Id = "continuous-rotation";
        const string Icon = "Assets/EcoSphere/Art/UI/Modifiers/continuous-rotation-v1.png", Image = "Assets/EcoSphere/Art/Anomalies/continuous-rotation-discovery-v1.png";
        const string ModifierPath = "Assets/EcoSphere/Data/Worlds/Modifiers/continuous-rotation.asset";
        public const string AnomalyText = "The winds have risen and will not settle. From now on, some worlds you discover may never stop turning.";
        public const string ModifierText = "This world's cluster never stops turning. It rotates slowly and steadily, even while you aim.";
        public const float Chance = .06f;

        // The icon and discovery image as 256px sprites; runs before anything validates the catalog.
        public static void PrepareAssets() { AnomalyTools.ImportImage(Icon); AnomalyTools.ImportImage(Image); }
        // Run with -continuousRotationSmoke (DEV mode): configures the catalog, then opens the System screen.
        public static void Smoke() { WorldCatalogTools.Configure(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SystemSceneTools.ScenePath); EditorApplication.isPlaying = true; }

        // Runs before FrozenClusterTools.Seed, which excludes it.
        public static void Seed(WorldCatalog catalog)
        {
            var anomaly = AnomalyTools.Ensure(catalog, Id, "Continuous Rotation", AnomalyText, Image, ElementId.Wind, ElementId.Wind);
            var rotation = AssetDatabase.LoadAssetAtPath<ContinuousRotationModifierDefinition>(ModifierPath);
            if (!rotation)
            {
                rotation = ScriptableObject.CreateInstance<ContinuousRotationModifierDefinition>();
                rotation.id = Id; rotation.displayName = "Continuous Rotation"; rotation.description = ModifierText; rotation.proceduralChance = Chance;
                rotation.icon = AssetDatabase.LoadAssetAtPath<Sprite>(Icon); rotation.requiresCluster = true;   // rolls in the main stream, where its placeholder always took a roll
                AssetDatabase.CreateAsset(rotation, ModifierPath);
            }
            if (!rotation.unlockedBy) { rotation.unlockedBy = anomaly; EditorUtility.SetDirty(rotation); }
            if (!catalog.proceduralModifiers.Contains(rotation)) catalog.proceduralModifiers.Add(rotation);
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Continuous Rotation: " + message); }
            var catalog = WorldCatalog.Current;
            var rotation = catalog.Modifier(Id) as ContinuousRotationModifierDefinition;
            var anomaly = catalog.Anomaly(Id);
            Expect(rotation && rotation.HasGameplay && rotation.unlockedBy == anomaly && rotation.proceduralChance > 0 && rotation.proceduralChance <= .1f && rotation.requiresCluster,
                "Continuous Rotation is a playable level modifier with a small chance, unlocked by its anomaly, that needs the cluster");
            rotation.Validate();
            var pairs = System.Linq.Enumerable.ToList(anomaly.Pairs);
            Expect(pairs.Count == 1 && pairs[0] == (ElementId.Wind, ElementId.Wind), "the anomaly is Wind + Wind");
            Expect(!SphereCatalog.Current.recipeBook.TryCombine(ElementId.Wind, ElementId.Wind, out _), "Wind + Wind unlocks no sphere");
            Expect(anomaly.image && anomaly.image.texture.name == "continuous-rotation-discovery-v1" && anomaly.image.texture.width <= 256 && anomaly.image.texture.height <= 256,
                "the discovery shows the continuous-rotation-discovery image (256px max)");
            Expect(rotation.icon.texture.name == "continuous-rotation-v1" && rotation.icon.texture.width <= 256 && rotation.icon.texture.height <= 256, "it uses its 256px icon");
            Expect(!rotation.RollsAfterOthers, "it rolls in the main stream, where its placeholder already took a roll, so making it playable reshuffles nothing");
            Expect(rotation.Excludes(catalog.Modifier("frozen-cluster")), "never with Frozen Cluster");
            var world = new WorldRecord { rules = catalog.proceduralRules.Copy() }; world.modifiers.Add(Id); WorldModifierRules.Apply(world, catalog);
            Expect(world.rules.rotationDegrees == 0 && !Mathf.Approximately(catalog.proceduralRules.rotationDegrees, 0), "its worlds drop the per-round turn");

            // Through the real generation path, outside DEV mode (which owns every anomaly): none before the anomaly, then a few,
            // never with Frozen Cluster or Starfall.
            var settings = Resources.Load<DevelopmentSettings>("DevelopmentSettings"); bool previousDev = settings.devModeEnabled;
            int locked = 0, lockedWorlds = 0, worlds = 0, with = 0, clashes = 0;
            try
            {
                settings.devModeEnabled = false;
                var before = new PlayerProfile { universeSeed = 5151 };
                Expect(!rotation.IsAvailableTo(before), "it is locked until its anomaly is discovered");
                for (int number = 2; number <= 150; number++)
                    foreach (var w in WorldGeneration.GetOrCreate(before, catalog, number).worlds)
                        if (w.IsProcedural) { lockedWorlds++; if (w.modifiers.Contains(Id)) locked++; }
                var profile = new PlayerProfile { universeSeed = 5151 };
                profile.unlockedAnomalies.Add(anomaly.id);
                foreach (var other in new[] { "frozen-cluster", "starfall" }) if (catalog.Anomaly(other)) profile.unlockedAnomalies.Add(other);
                Expect(rotation.IsAvailableTo(profile), "discovering the anomaly unlocks it");
                for (int number = 2; number <= 400; number++)
                    foreach (var w in WorldGeneration.GetOrCreate(profile, catalog, number).worlds)
                    {
                        if (!w.IsProcedural) continue;
                        bool has = w.modifiers.Contains(Id);
                        if (has && (w.modifiers.Contains("frozen-cluster") || w.modifiers.Contains("starfall"))) clashes++;
                        if (w.modifiers.Contains("starfall")) continue;
                        worlds++; if (has) with++;
                    }
            }
            finally { settings.devModeEnabled = previousDev; }
            Expect(lockedWorlds > 0 && locked == 0, $"none before its anomaly ({locked} of {lockedWorlds} worlds)");
            Expect(clashes == 0, $"never with Frozen Cluster or Starfall ({clashes} worlds)");
            float share = with / (float)Mathf.Max(1, worlds);
            Expect(with > 0 && share < rotation.proceduralChance * 2, $"on a few worlds once unlocked ({share:0.0%} of {worlds})");
            Debug.Log($"ECOSPHERE_CONTINUOUS_ROTATION_DATA_PASSED: locked until Wind + Wind (none of {lockedWorlds} worlds), then on {share:0.0%} of {worlds} worlds, never with Frozen Cluster or Starfall; {rotation.degreesPerSecond} degrees a second");
        }
    }
}
