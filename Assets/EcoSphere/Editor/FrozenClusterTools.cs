using System;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // The Frozen Cluster modifier (the Stationary Cluster), unlocked by the Frozen Cluster anomaly (Glacier + Glacier). Seeded
    // once; Inspector edits stay.
    public static class FrozenClusterTools
    {
        const string Icon = "Assets/EcoSphere/Art/UI/Modifiers/static-cluster-v1.png";
        const string Sound = "Assets/EcoSphere/Audio/stationary-rotate.mp3";
        const string ModifierPath = "Assets/EcoSphere/Data/Worlds/Modifiers/frozen-cluster.asset";
        public const string ModifierText = "Ice has locked this world in place. The cluster doesn't turn between shots.";
        public const float Chance = .15f;

        // The icon as a 256px transparent sprite, and the attempted-turn sound on an existing modifier; runs before anything
        // validates the catalog (an existing Frozen Cluster modifier validates both).
        public static void PrepareAssets()
        {
            AnomalyTools.ImportImage(Icon);
            var frozen = AssetDatabase.LoadAssetAtPath<FrozenClusterModifierDefinition>(ModifierPath);
            if (frozen && !frozen.strainSound) { frozen.strainSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Sound); EditorUtility.SetDirty(frozen); AssetDatabase.SaveAssets(); }
        }

        // Runs after AnomalyTools.Configure (the Frozen Cluster anomaly) and after Continuous Rotation is added.
        public static void Seed(WorldCatalog catalog)
        {
            var anomaly = catalog.Anomaly("frozen-cluster") ?? throw new Exception("Frozen Cluster: the Frozen Cluster anomaly must exist first");
            var frozen = AssetDatabase.LoadAssetAtPath<FrozenClusterModifierDefinition>(ModifierPath);
            if (!frozen)
            {
                frozen = ScriptableObject.CreateInstance<FrozenClusterModifierDefinition>();
                frozen.id = "frozen-cluster"; frozen.displayName = "Frozen Cluster"; frozen.description = ModifierText; frozen.proceduralChance = Chance;
                frozen.icon = AssetDatabase.LoadAssetAtPath<Sprite>(Icon); frozen.unlockedBy = anomaly;
                frozen.strainSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Sound);
                frozen.requiresCluster = true;   // Starfall's rows never turn anyway
                var rotation = catalog.Modifier("continuous-rotation");
                if (rotation) frozen.excludes.Add(rotation);
                AssetDatabase.CreateAsset(frozen, ModifierPath);
            }
            if (!catalog.proceduralModifiers.Contains(frozen)) catalog.proceduralModifiers.Add(frozen);
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Frozen Cluster: " + message); }
            var catalog = WorldCatalog.Current;
            var frozen = catalog.Modifier("frozen-cluster") as FrozenClusterModifierDefinition;
            Expect(frozen && frozen.HasGameplay && frozen.unlockedBy == catalog.Anomaly("frozen-cluster") && frozen.proceduralChance > 0, "Frozen Cluster is a playable modifier unlocked by the Frozen Cluster anomaly");
            frozen.Validate();
            Expect(frozen.icon.texture.name == "static-cluster-v1" && frozen.icon.texture.width <= 256 && frozen.icon.texture.height <= 256, "Frozen Cluster uses the 256px static-cluster icon");
            Expect(frozen.requiresCluster, "Frozen Cluster needs the rotating cluster");
            Expect(frozen.strainSound && frozen.strainSound.name == "stationary-rotate" && Mathf.Approximately(frozen.StrainDuration, frozen.strainSound.length),
                "the attempted turn plays the stationary-rotate sound and lasts as long as it");
            float most = 0; for (int i = 0; i <= 200; i++) most = Mathf.Max(most, Mathf.Abs(frozen.StrainAngle(i / 200f)));
            Expect(frozen.StrainAngle(0) == 0 && Mathf.Abs(frozen.StrainAngle(1)) < 1e-4f && most > Mathf.Abs(frozen.strainDegrees) * .9f &&
                most <= Mathf.Abs(frozen.strainDegrees) * (1 + frozen.tremble) + 1e-4f, "the attempt starts and ends at rest and strains only a few degrees");
            var rotation = catalog.Modifier("continuous-rotation");
            Expect(rotation && frozen.Excludes(rotation) && rotation.Excludes(frozen), "Frozen Cluster and Continuous Rotation never share a world");

            float turn = catalog.proceduralRules.rotationDegrees;
            Expect(!Mathf.Approximately(turn, 0), "procedural worlds turn by default");
            WorldRecord World(params string[] ids) { var world = new WorldRecord { rules = catalog.proceduralRules.Copy() }; world.modifiers.AddRange(ids); WorldModifierRules.Apply(world, catalog); return world; }

            var alone = World("frozen-cluster");
            Expect(alone.modifiers.Contains("frozen-cluster") && alone.rules.rotationDegrees == 0, "a Frozen Cluster world doesn't turn");
            Expect(catalog.proceduralRules.rotationDegrees == turn, "the catalog's own rules are untouched");
            Expect(World("smog").rules.rotationDegrees == turn, "other worlds still turn");
            var first = World("frozen-cluster", "continuous-rotation"); var second = World("continuous-rotation", "frozen-cluster");
            Expect(first.modifiers.Contains("frozen-cluster") && !first.modifiers.Contains("continuous-rotation") &&
                second.modifiers.Contains("continuous-rotation") && !second.modifiers.Contains("frozen-cluster"), "of Frozen Cluster and Continuous Rotation, the one rolled first stays");
            // The world that kept Continuous Rotation spins steadily in place of its per-round turn (ContinuousRotationModifierDefinition).
            Expect(second.rules.rotationDegrees == 0 && System.Linq.Enumerable.Any(second.ModifierDefinitions, m => m is ContinuousRotationModifierDefinition) &&
                !System.Linq.Enumerable.Any(second.ModifierDefinitions, m => m is FrozenClusterModifierDefinition), "a world that dropped Frozen Cluster for Continuous Rotation spins instead");
            // Every other playable modifier: a board that replaces the cluster drops Frozen Cluster; the rest play alongside it
            // (except those it excludes, checked above: Continuous Rotation).
            foreach (var other in catalog.proceduralModifiers)
            {
                if (!other || other == frozen || !other.HasGameplay || frozen.Excludes(other)) continue;
                var world = World(other.id, "frozen-cluster");
                if (other.ReplacesCluster)
                    Expect(world.modifiers.Contains(other.id) && !world.modifiers.Contains("frozen-cluster") && world.rules.rotationDegrees == turn, other.id + " drops Frozen Cluster");
                else
                    Expect(world.modifiers.Contains(other.id) && world.modifiers.Contains("frozen-cluster") && world.rules.rotationDegrees == 0, other.id + " plays alongside Frozen Cluster");
            }
            Debug.Log("ECOSPHERE_FROZEN_DATA_PASSED: Frozen Cluster unlocks from the Frozen Cluster anomaly at " + frozen.proceduralChance.ToString("0%") + " per new world; never with Starfall or Continuous Rotation");
        }

        // Run with -frozenSmoke (DEV mode).
        public static void Smoke() { WorldCatalogTools.Configure(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SystemSceneTools.ScenePath); EditorApplication.isPlaying = true; }
    }
}
