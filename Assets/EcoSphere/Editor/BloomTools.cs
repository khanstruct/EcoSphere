using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // The Bloom modifier, unlocked by the Bloom anomaly (Forest + Forest). Seeded once; Inspector edits stay.
    public static class BloomTools
    {
        const string Icon = "Assets/EcoSphere/Art/UI/Modifiers/bloom-v1.png";
        const string Petal = "Assets/EcoSphere/Art/Effects/flower-petal-v1.png";
        const string Sound = "Assets/EcoSphere/Audio/blossom-grow.mp3";
        const string ModifierPath = "Assets/EcoSphere/Data/Worlds/Modifiers/bloom.asset";
        public const string ModifierText = "Life won't stop growing here. Every few shots the core blooms, pushing the cluster outward and growing new spheres around it.";
        public const float Chance = .15f;
        // Never on the same world: Ice Age (frost on a growing cluster) and Alien Hive (its egg is the core). Starfall drops Bloom (it needs the cluster).
        static readonly string[] Excluded = { "ice-age", "alien-hive" };

        // The icon and the petal as 256px transparent sprites; runs before anything validates the catalog.
        public static void PrepareAssets() { AnomalyTools.ImportImage(Icon); AnomalyTools.ImportImage(Petal); }

        // Runs after AnomalyTools.Configure (the Bloom anomaly), HiveTools.Seed and IceAgeTools.Seed (its exclusions).
        public static void Seed(WorldCatalog catalog)
        {
            var anomaly = catalog.Anomaly("bloom") ?? throw new Exception("Bloom: the Bloom anomaly must exist first");
            var bloom = AssetDatabase.LoadAssetAtPath<BloomModifierDefinition>(ModifierPath);
            if (!bloom)
            {
                bloom = ScriptableObject.CreateInstance<BloomModifierDefinition>();
                bloom.id = "bloom"; bloom.displayName = "Bloom"; bloom.description = ModifierText; bloom.proceduralChance = Chance;
                bloom.icon = AssetDatabase.LoadAssetAtPath<Sprite>(Icon); bloom.unlockedBy = anomaly;
                bloom.petal = AssetDatabase.LoadAssetAtPath<Sprite>(Petal); bloom.growSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Sound);
                bloom.requiresCluster = true;   // Starfall has no core to bloom from
                foreach (string id in Excluded) bloom.excludes.Add(catalog.Modifier(id) ?? throw new Exception("Bloom: " + id + " must exist first"));
                AssetDatabase.CreateAsset(bloom, ModifierPath);
            }
            if (!catalog.proceduralModifiers.Contains(bloom)) catalog.proceduralModifiers.Add(bloom);
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Bloom: " + message); }
            var catalog = WorldCatalog.Current;
            var bloom = catalog.Modifier("bloom") as BloomModifierDefinition;
            Expect(bloom && bloom.HasGameplay && bloom.unlockedBy == catalog.Anomaly("bloom") && bloom.proceduralChance > 0, "Bloom is a playable modifier unlocked by the Bloom anomaly");
            bloom.Validate();
            Expect(bloom.icon.texture.name == "bloom-v1" && bloom.petal.texture.name == "flower-petal-v1", "Bloom uses its icon and the flower petal");
            foreach (var texture in new[] { bloom.icon.texture, bloom.petal.texture }) Expect(texture.width <= 256 && texture.height <= 256, texture.name + " stays within 256px");
            Expect(bloom.growSound.name == "blossom-grow" && Mathf.Approximately(bloom.BloomDuration, bloom.growSound.length), "the bloom plays blossom-grow and lasts as long as it");
            Expect(Mathf.Abs(bloom.PetalStagger * 5 + bloom.PetalGrowSeconds - bloom.BloomDuration) < 1e-4f, "the last petal finishes as the sound ends");
            Expect(bloom.shotsPerBloom == 5, "the core blooms every 5 shots");

            // Compatibility: never with Starfall, Ice Age or Alien Hive; every other playable modifier keeps it.
            foreach (var other in catalog.proceduralModifiers)
            {
                if (!other || other == bloom || !other.HasGameplay) continue;
                var world = new WorldRecord { rules = catalog.proceduralRules.Copy() }; world.modifiers.AddRange(new[] { other.id, "bloom" });
                WorldModifierRules.Apply(world, catalog);
                bool apart = other.id == "starfall" || Array.IndexOf(Excluded, other.id) >= 0;
                Expect(world.modifiers.Contains("bloom") != apart, other.id + (apart ? " never shares a world with Bloom" : " plays alongside Bloom"));
                if (Array.IndexOf(Excluded, other.id) >= 0) Expect(bloom.Excludes(other) && other.Excludes(bloom), other.id + " and Bloom exclude each other");
            }

            // Wedges: every ring-r cell is in exactly one wedge, r cells to each.
            var cells = new List<Vector2Int>();
            for (int x = -4; x <= 4; x++) for (int y = -4; y <= 4; y++) { var c = new Vector2Int(x, y); int r = BloomRules.Ring(c); if (r >= 1 && r <= 4) cells.Add(c); }
            for (int r = 1; r <= 4; r++)
                for (int k = 0; k < 6; k++) Expect(cells.FindAll(c => BloomRules.Ring(c) == r && BloomRules.Wedge(c) == k).Count == r, "ring " + r + " gives wedge " + k + " " + r + " cells");
            // A full three-ring cluster blooms: everyone moves one ring out, no two land together, ring 1 empties for the new spheres,
            // and with them everything is still held by the core.
            var board = new BoardRules(); foreach (var c in cells) if (BloomRules.Ring(c) <= 3) board.Cells.Add(c, SphereIds.Fire);
            board.Smogged.Add(new Vector2Int(2, 0));
            var moves = BloomRules.Push(board.Cells.Keys);
            var targets = new HashSet<Vector2Int>(moves.Values);
            Expect(moves.Count == board.Cells.Count && targets.Count == moves.Count, "every sphere moves, and no two to the same cell");
            foreach (var move in moves) Expect(BloomRules.Ring(move.Value) == BloomRules.Ring(move.Key) + 1, "each sphere moves exactly one ring out");
            board.MoveSpheres(moves);
            Expect(board.Smogged.SetEquals(new[] { new Vector2Int(3, 0) }), "marks ride their spheres");
            foreach (var d in BoardRules.Directions) { Expect(!board.Cells.ContainsKey(d), "ring 1 is empty for the new spheres"); board.Cells.Add(d, SphereIds.Water); }
            Expect(board.Disconnected().Count == 0, "after the bloom every sphere is still held by the core");
            Expect(string.Join(",", BloomRules.PetalOrder(0, 60)) == "1,0,5,4,3,2" && string.Join(",", BloomRules.PetalOrder(-60, 60)) == "2,1,0,5,4,3",
                "petals start at the top right and go clockwise, whichever way the cluster has turned");
            Debug.Log("ECOSPHERE_BLOOM_DATA_PASSED: Bloom unlocks from the Bloom anomaly at " + bloom.proceduralChance.ToString("0%") + " per new world; never with Starfall, Ice Age or Alien Hive");
        }

        // Run with -bloomSmoke (DEV mode).
        public static void Smoke() { WorldCatalogTools.Configure(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SystemSceneTools.ScenePath); EditorApplication.isPlaying = true; }
    }
}
