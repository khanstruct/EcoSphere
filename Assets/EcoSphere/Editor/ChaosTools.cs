using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // The Chaos modifier, unlocked by the Chaos anomaly (Magic + Void). Seeded once; Inspector edits stay.
    public static class ChaosTools
    {
        const string Icon = "Assets/EcoSphere/Art/UI/Modifiers/chaos-v1.png";
        const string Sound = "Assets/EcoSphere/Audio/chaos.mp3";
        const string ModifierPath = "Assets/EcoSphere/Data/Worlds/Modifiers/chaos.asset";
        public const string ModifierText = "Chaos grips this world. After every shot, the spheres shuffle into new places. Spheres the shuffle brings together don't match until a shot joins them.";
        public const float Chance = .15f;

        // The icon as a 256px transparent sprite, and the shuffle sound on an existing modifier; runs before anything validates
        // the catalog (an existing Chaos modifier validates both).
        public static void PrepareAssets()
        {
            AnomalyTools.ImportImage(Icon);
            var chaos = AssetDatabase.LoadAssetAtPath<ChaosModifierDefinition>(ModifierPath);
            if (chaos && !chaos.shuffleSound) { chaos.shuffleSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Sound); EditorUtility.SetDirty(chaos); AssetDatabase.SaveAssets(); }
        }

        // Runs after AnomalyTools.Configure (the Chaos anomaly).
        public static void Seed(WorldCatalog catalog)
        {
            var anomaly = catalog.Anomaly("chaos") ?? throw new Exception("Chaos: the Chaos anomaly must exist first");
            var chaos = AssetDatabase.LoadAssetAtPath<ChaosModifierDefinition>(ModifierPath);
            if (!chaos)
            {
                chaos = ScriptableObject.CreateInstance<ChaosModifierDefinition>();
                chaos.id = "chaos"; chaos.displayName = "Chaos"; chaos.description = ModifierText; chaos.proceduralChance = Chance;
                chaos.icon = AssetDatabase.LoadAssetAtPath<Sprite>(Icon); chaos.unlockedBy = anomaly;
                chaos.shuffleSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Sound);
                AssetDatabase.CreateAsset(chaos, ModifierPath);
            }
            if (!catalog.proceduralModifiers.Contains(chaos)) catalog.proceduralModifiers.Add(chaos);
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Chaos: " + message); }
            var catalog = WorldCatalog.Current;
            var chaos = catalog.Modifier("chaos") as ChaosModifierDefinition;
            Expect(chaos && chaos.HasGameplay && chaos.unlockedBy == catalog.Anomaly("chaos") && chaos.proceduralChance > 0, "Chaos is a playable modifier unlocked by the Chaos anomaly");
            chaos.Validate();
            Expect(chaos.icon && chaos.icon.texture.name == "chaos-v1" && chaos.icon.texture.width <= 256 && chaos.icon.texture.height <= 256, "Chaos uses its 256px icon");
            Expect(chaos.shuffleSound && chaos.shuffleSound.name == "chaos" && Mathf.Approximately(chaos.ShuffleDuration, chaos.shuffleSound.length), "the shuffle plays the chaos sound and lasts as long as it");
            Expect(!chaos.requiresCluster && !chaos.ReplacesCluster, "Chaos works on any board, Starfall's rows included");

            // Rules on a small board: a line of four from the core, the second infested and the third under smog, and a Moon
            // floating on its own beyond a gap.
            BoardRules Board()
            {
                var b = new BoardRules(); var d = BoardRules.Directions[0];
                b.Cells.Add(d, SphereIds.Fire); b.Cells.Add(d * 2, SphereIds.Water); b.Cells.Add(d * 3, SphereIds.Ice); b.Cells.Add(d * 4, SphereIds.Void);
                b.Cells.Add(d * 6, SphereIds.Moon); b.Infested.Add(d * 2); b.Smogged.Add(d * 3);
                return b;
            }
            var dir = BoardRules.Directions[0]; var moon = dir * 6;
            var board = Board();
            var cells = ChaosRules.Shufflable(board);
            Expect(cells.SetEquals(new[] { dir, dir * 2, dir * 3, dir * 4 }), "the shuffle takes the spheres held by the core, not a freed sphere floating alone");
            bool movedAny = false;
            for (int seed = 1; seed <= 6; seed++)
            {
                board = Board();
                var moves = ChaosRules.Shuffle(board, ChaosRules.Shufflable(board), new System.Random(seed));
                Expect(moves.Keys.ToHashSet().SetEquals(cells) && moves.Values.ToHashSet().SetEquals(cells), "every shuffled sphere lands in one of the same cells");
                Expect(board.Cells.Count == 5 && board.Cells[moon] == SphereIds.Moon, "the floating Moon stays put");
                Expect(board.Cells.Values.OrderBy(t => t).SequenceEqual(new[] { SphereIds.Fire, SphereIds.Water, SphereIds.Ice, SphereIds.Void, SphereIds.Moon }.OrderBy(t => t)), "the same types and amounts");
                Expect(board.Infested.Count == 1 && board.Infested.Contains(moves[dir * 2]) && board.Cells[moves[dir * 2]] == SphereIds.Water, "an alien rides its sphere");
                Expect(board.Smogged.Count == 1 && board.Smogged.Contains(moves[dir * 3]) && board.Cells[moves[dir * 3]] == SphereIds.Ice, "smog rides its sphere");
                movedAny |= moves.Any(move => move.Key != move.Value);
            }
            Expect(movedAny, "shuffles move spheres");
            // A natural sphere never lands touching the core: it trades its landing cell with a sphere free to go there.
            var natural = dir * 2; var landed = new HashSet<Vector2Int>(); bool wouldTouch = false;
            for (int seed = 1; seed <= 60; seed++)
            {
                BoardRules Ringed()
                {
                    var built = new BoardRules(); built.Cells[Vector2Int.zero] = SphereIds.Core;
                    foreach (var d in BoardRules.Directions) { built.Cells[d] = SphereIds.Fire; built.Cells[d * 2] = SphereIds.Water; }
                    built.Cells[natural] = SphereIds.Spirit; return built;
                }
                var ringed = Ringed(); var free = Ringed(); wouldTouch |= NaturalOccurrence.TouchesCore(ChaosRules.Shuffle(free, ChaosRules.Shufflable(free), new System.Random(seed))[natural]);
                var moves = ChaosRules.Shuffle(ringed, ChaosRules.Shufflable(ringed), new System.Random(seed), cell => cell == natural);
                Expect(!NaturalOccurrence.TouchesCore(moves[natural]) && ringed.Cells[moves[natural]] == SphereIds.Spirit, "a natural sphere never shuffles next to the core (seed " + seed + ")");
                Expect(ringed.Cells.Count == 13 && ringed.Cells.Values.Count(t => t == SphereIds.Fire) == 6, "every other sphere still shuffles");
                landed.Add(moves[natural]);
            }
            Expect(wouldTouch, "without the rule a natural sphere would sometimes land next to the core");
            Expect(landed.Count >= 3, "a natural sphere still moves among the cells clear of the core");
            Debug.Log("ECOSPHERE_CHAOS_DATA_PASSED: Chaos unlocks from the Chaos anomaly at " + chaos.proceduralChance.ToString("0%") + " per new world, shuffling every " + chaos.shotsPerShuffle + " shot(s)");
        }

        // Run with -chaosSmoke (DEV mode).
        public static void Smoke() { WorldCatalogTools.Configure(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SystemSceneTools.ScenePath); EditorApplication.isPlaying = true; }
    }
}
