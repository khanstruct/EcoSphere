using System;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // The Smog modifier, unlocked by the Smog anomaly (Industry + Industry or Mining + Coal). Seeded once; Inspector edits stay.
    public static class SmogTools
    {
        const string Icon = "Assets/EcoSphere/Art/UI/Modifiers/smog-v1.png", Cloud = "Assets/EcoSphere/Art/Effects/smog-cloud-v1.png";
        const string Sound = "Assets/EcoSphere/Audio/smog.mp3";
        const string ModifierPath = "Assets/EcoSphere/Data/Worlds/Modifiers/smog.asset";
        public const string ModifierText = "Smog hides some spheres. Land a sphere beside a covered one to clear it; covered spheres still match. A shot that makes no match and clears no smog lets the smog spread to a neighboring sphere.";
        public const float Chance = .15f;

        // The icon and cloud as 256px transparent sprites, and the spread sound on an existing modifier; runs before anything
        // validates the catalog (an existing Smog modifier validates all three).
        public static void PrepareAssets()
        {
            AnomalyTools.ImportImage(Icon); AnomalyTools.ImportImage(Cloud);
            var smog = AssetDatabase.LoadAssetAtPath<SmogModifierDefinition>(ModifierPath);
            if (smog && !smog.spreadSound) { smog.spreadSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Sound); EditorUtility.SetDirty(smog); AssetDatabase.SaveAssets(); }
        }

        // Runs after AnomalyTools.Configure (the Smog anomaly) and before DysonTools.Configure (Dyson systems often have Smog).
        public static void Seed(WorldCatalog catalog)
        {
            var anomaly = catalog.Anomaly("smog") ?? throw new Exception("Smog: the Smog anomaly must exist first");
            var smog = AssetDatabase.LoadAssetAtPath<SmogModifierDefinition>(ModifierPath);
            if (!smog)
            {
                smog = ScriptableObject.CreateInstance<SmogModifierDefinition>();
                smog.id = "smog"; smog.displayName = "Smog"; smog.description = ModifierText; smog.proceduralChance = Chance;
                smog.icon = AssetDatabase.LoadAssetAtPath<Sprite>(Icon); smog.cloud = AssetDatabase.LoadAssetAtPath<Sprite>(Cloud); smog.unlockedBy = anomaly;
                smog.spreadSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Sound);
                AssetDatabase.CreateAsset(smog, ModifierPath);
            }
            if (!catalog.proceduralModifiers.Contains(smog)) catalog.proceduralModifiers.Add(smog);
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Smog: " + message); }
            var catalog = WorldCatalog.Current;
            var smog = catalog.Modifier("smog") as SmogModifierDefinition;
            Expect(smog && smog.HasGameplay && smog.unlockedBy == catalog.Anomaly("smog") && smog.proceduralChance > 0, "Smog is a playable modifier unlocked by the Smog anomaly");
            smog.Validate();
            Expect(smog.icon.texture.name == "smog-v1" && smog.cloud.texture.name == "smog-cloud-v1", "Smog uses its icon and the smog-cloud effect");
            foreach (var sprite in new[] { smog.icon, smog.cloud }) Expect(sprite.texture.width <= 256 && sprite.texture.height <= 256, "art stays within 256px");
            Expect(smog.spreadSound && smog.spreadSound.name == "smog", "spreading smog plays the smog sound");
            Expect(smog.minimumClouds >= 4 && smog.maximumClouds <= 5, "each covered sphere has 4 or 5 clouds");
            var dyson = catalog.Structure(DysonTools.Id);
            Expect(dyson != null && dyson.info.often.Contains(smog), "Dyson Sphere systems often have Smog");

            // Rules on a small board: Fire core-side, a line of spheres down one direction.
            var board = new BoardRules(); var d = BoardRules.Directions[0];
            for (int i = 1; i <= 4; i++) board.Cells.Add(d * i, SphereIds.Fire);
            SmogRules.Populate(board, 2, 2, 7);
            Expect(board.Smogged.Count == 2 && !board.Smogged.Contains(Vector2Int.zero), "the starting cover takes its count and never the core");
            board.Smogged.Clear(); board.Smogged.Add(d);
            var random = new System.Random(1);
            Expect(!SmogRules.TrySpread(board, random, true, false, out _, out _) && !SmogRules.TrySpread(board, random, false, true, out _, out _) && board.Smogged.Count == 1,
                "no spread after a match, or after a shot that cleared smog");
            Expect(SmogRules.TrySpread(board, random, false, false, out var from, out var to) && from == d && to == d * 2 && board.Smogged.Contains(d * 2),
                "a shot with no match spreads one cloud to an uncovered neighbor");
            board.Infested.Add(d * 3);
            Expect(!SmogRules.TrySpread(board, random, false, false, out _, out _), "nothing spreads when every neighbor is covered, infested or empty");
            Debug.Log("ECOSPHERE_SMOG_DATA_PASSED: Smog unlocks from the Smog anomaly at " + smog.proceduralChance.ToString("0%") + " per new world");
        }

        // Run with -smogSmoke (DEV mode).
        public static void Smoke() { WorldCatalogTools.Configure(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SystemSceneTools.ScenePath); EditorApplication.isPlaying = true; }
    }
}
