using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // Starfall levels, unlocked by the Starfall anomaly (Meteor + Constellation). Seeded once; Inspector edits stay.
    public static class StarfallTools
    {
        const string Icon = "Assets/EcoSphere/Art/UI/Modifiers/starfall-v1.png";
        const string Sound = "Assets/EcoSphere/Audio/starfall.mp3";
        const string ModifierPath = "Assets/EcoSphere/Data/Worlds/Modifiers/starfall.asset";
        public const string ModifierText = "Stars are falling on this world. Rows of spheres hang from the sky and descend every few shots, with more rows waiting above. Clear the screen to bring the rest down at once. Don't let any sphere reach the bottom line.";
        public const float Chance = .2f;

        // The icon as a 256px transparent sprite, and the descent sound on an existing modifier; runs before anything validates
        // the catalog (an existing Starfall modifier validates both).
        public static void PrepareAssets()
        {
            AnomalyTools.ImportImage(Icon);
            var starfall = AssetDatabase.LoadAssetAtPath<StarfallModifierDefinition>(ModifierPath);
            if (starfall) AssignSound(starfall);
        }
        static void AssignSound(StarfallModifierDefinition starfall)
        {
            if (starfall.descendSound) return;
            starfall.descendSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Sound); EditorUtility.SetDirty(starfall); AssetDatabase.SaveAssets();
        }

        // Runs after AnomalyTools.Configure (the Starfall anomaly).
        public static void Seed(WorldCatalog catalog)
        {
            var anomaly = catalog.Anomaly("starfall") ?? throw new Exception("Starfall: the Starfall anomaly must exist first");
            var starfall = AssetDatabase.LoadAssetAtPath<StarfallModifierDefinition>(ModifierPath);
            if (!starfall)
            {
                starfall = ScriptableObject.CreateInstance<StarfallModifierDefinition>();
                starfall.id = "starfall"; starfall.displayName = "Starfall"; starfall.description = ModifierText; starfall.proceduralChance = Chance;
                starfall.icon = AssetDatabase.LoadAssetAtPath<Sprite>(Icon); starfall.unlockedBy = anomaly;
                starfall.descendSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Sound);
                AssetDatabase.CreateAsset(starfall, ModifierPath);
            }
            if (!catalog.proceduralModifiers.Contains(starfall)) catalog.proceduralModifiers.Add(starfall);
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Starfall: " + message); }
            var catalog = WorldCatalog.Current;
            var starfall = catalog.Modifier("starfall") as StarfallModifierDefinition;
            Expect(starfall && starfall.HasGameplay && starfall.unlockedBy == catalog.Anomaly("starfall") && Mathf.Approximately(starfall.proceduralChance, Chance),
                "Starfall is a playable modifier unlocked by the Starfall anomaly, at 20% per new world");
            starfall.Validate();
            Expect(starfall.icon && starfall.icon.texture.name == "starfall-v1" && starfall.icon.texture.width <= 256 && starfall.icon.texture.height <= 256, "Starfall uses its 256px icon");
            Expect(starfall.visibleRows == 5 && starfall.waitingRows == 4, "5 rows on screen and 4 waiting");   // the descent rate is free to tune
            Expect(starfall.descendSound && starfall.descendSound.name == "starfall", "each descent plays the starfall sound");
            Expect(starfall.ReplacesCluster && starfall.BoardSpheres == StarfallModifierDefinition.Columns * 9, "Starfall's board is its rows");
            // The rows fit the playfield, with every other row shifted half a cell.
            float span = (StarfallModifierDefinition.Columns - 1) * GameplayGeometry.CellSpacing + GameplayGeometry.CellSpacing * .5f + GameplayGeometry.SphereRadius * 2;
            Expect(span <= GameplayGeometry.PlayfieldWidth && span + GameplayGeometry.CellSpacing > GameplayGeometry.PlayfieldWidth, "as many columns as fit the playfield");
            Expect(StarfallLayout.Cell(StarfallLayout.FirstRow - 16, 0).y > 1, "no reachable Starfall cell is the core's cell or its neighbour");
            foreach (var id in new[] { "alien-hive", "continuous-rotation" }) Expect(catalog.Modifier(id).requiresCluster, id + " needs the rotating cluster");
            foreach (var id in new[] { "smog", "alien-infestation", "eclipse", "dark-matter", "close-to-sun", "far-from-sun" }) Expect(!catalog.Modifier(id).requiresCluster, id + " works on Starfall");

            // Rows: the procedural fill splits into the visible board and the rows waiting above, anchored on the ceiling.
            var board = new BoardRules(); var types = new[] { SphereIds.Fire, SphereIds.Water, SphereIds.Ice, SphereIds.Void };
            var waiting = StarfallLayout.Populate(board, starfall, types, 11, .5f, catalog.clusterGroups);
            Expect(board.Cells.Count == StarfallModifierDefinition.Columns * starfall.visibleRows && waiting.Count == starfall.waitingRows &&
                waiting.TrueForAll(row => row.Count == StarfallModifierDefinition.Columns), "the visible rows are on the board and the rest wait above");
            int ceiling = StarfallLayout.FirstRow + starfall.visibleRows - 1;
            board.Anchor = cell => cell.y == ceiling;
            Expect(board.Disconnected().Count == 0, "full rows all hang from the ceiling");
            var hanging = StarfallLayout.Cell(StarfallLayout.FirstRow, 3);
            foreach (var cell in StarfallLayout.Row(StarfallLayout.FirstRow + 1)) board.Cells.Remove(cell);
            Expect(board.Disconnected().Contains(hanging), "a row cut off from the ceiling breaks away");

            // A Starfall world drops modifiers that need the cluster and sets its par from the rows.
            var world = new WorldRecord { rules = catalog.proceduralRules.Copy() };
            world.modifiers.AddRange(new[] { "starfall", "alien-hive", "smog" });
            WorldModifierRules.Apply(world, catalog);
            Expect(!world.modifiers.Contains("alien-hive") && world.modifiers.Contains("smog") && world.rules.StartingCells == starfall.BoardSpheres &&
                world.rules.Par == ScoringSettings.Current.Par(starfall.BoardSpheres), "Starfall drops the Alien Hive, keeps Smog and scores par on its rows");
            Debug.Log("ECOSPHERE_STARFALL_DATA_PASSED: " + StarfallModifierDefinition.Columns + " columns x " + (starfall.visibleRows + starfall.waitingRows) + " rows at " + starfall.proceduralChance.ToString("0%") + " per new world");
        }

        // Run with -starfallSmoke (DEV mode).
        public static void Smoke() { WorldCatalogTools.Configure(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SystemSceneTools.ScenePath); EditorApplication.isPlaying = true; }
    }
}
