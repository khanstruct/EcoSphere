using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // The Defense Grid modifier, unlocked by the Defense Grid anomaly (Robot + Robot). Seeded once; Inspector edits stay.
    public static class DefenseGridTools
    {
        const string Icon = "Assets/EcoSphere/Art/UI/Modifiers/defense-grid-v1.png";
        const string Drone = "Assets/EcoSphere/Art/Creatures/defense-drone-v1.png";
        const string MoveSound = "Assets/EcoSphere/Audio/drone-move.mp3", HitSound = "Assets/EcoSphere/Audio/drone-hit.mp3", SpinSound = "Assets/EcoSphere/Audio/drone-spin.mp3";
        const string ModifierPath = "Assets/EcoSphere/Data/Worlds/Modifiers/defense-grid.asset";
        public const string ModifierText = "A defense drone patrols between your cannon and the cluster. It can't be destroyed, and every shot that hits it bounces off. Time your shots.";
        public const float Chance = .15f;

        // The icon and the drone as 256px transparent sprites, and the spin sound on an existing modifier; runs before anything
        // validates the catalog.
        public static void PrepareAssets()
        {
            AnomalyTools.ImportImage(Icon); AnomalyTools.ImportImage(Drone);
            var grid = AssetDatabase.LoadAssetAtPath<DefenseGridModifierDefinition>(ModifierPath);
            if (grid && !grid.spinSound) { grid.spinSound = AssetDatabase.LoadAssetAtPath<AudioClip>(SpinSound); EditorUtility.SetDirty(grid); AssetDatabase.SaveAssets(); }
        }

        // Runs after AnomalyTools.Configure (the Defense Grid anomaly) and before DysonTools.Configure (Dyson systems often have it).
        public static void Seed(WorldCatalog catalog)
        {
            var anomaly = catalog.Anomaly("defense-grid") ?? throw new Exception("Defense Grid: the Defense Grid anomaly must exist first");
            var grid = AssetDatabase.LoadAssetAtPath<DefenseGridModifierDefinition>(ModifierPath);
            if (!grid)
            {
                grid = ScriptableObject.CreateInstance<DefenseGridModifierDefinition>();
                grid.id = "defense-grid"; grid.displayName = "Defense Grid"; grid.description = ModifierText; grid.proceduralChance = Chance;
                grid.icon = AssetDatabase.LoadAssetAtPath<Sprite>(Icon); grid.unlockedBy = anomaly;
                grid.droneSprite = AssetDatabase.LoadAssetAtPath<Sprite>(Drone);
                grid.moveSound = AssetDatabase.LoadAssetAtPath<AudioClip>(MoveSound); grid.hitSound = AssetDatabase.LoadAssetAtPath<AudioClip>(HitSound);
                grid.spinSound = AssetDatabase.LoadAssetAtPath<AudioClip>(SpinSound);
                AssetDatabase.CreateAsset(grid, ModifierPath);
            }
            if (!catalog.proceduralModifiers.Contains(grid)) catalog.proceduralModifiers.Add(grid);
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Defense Grid: " + message); }
            var catalog = WorldCatalog.Current;
            var grid = catalog.Modifier("defense-grid") as DefenseGridModifierDefinition;
            Expect(grid && grid.HasGameplay && grid.unlockedBy == catalog.Anomaly("defense-grid") && grid.proceduralChance > 0, "Defense Grid is a playable modifier unlocked by the Defense Grid anomaly");
            grid.Validate();
            Expect(grid.icon.texture.name == "defense-grid-v1" && grid.droneSprite.texture.name == "defense-drone-v1", "Defense Grid uses its icon and the defense drone");
            foreach (var texture in new[] { grid.icon.texture, grid.droneSprite.texture })
                Expect(texture.width <= 256 && texture.height <= 256, texture.name + " stays within 256px");
            Expect(grid.moveSound.name == "drone-move" && grid.hitSound.name == "drone-hit" && grid.spinSound.name == "drone-spin", "a move plays drone-move, a hit drone-hit and a spin drone-spin");
            Expect(Mathf.Approximately(grid.pauseSeconds.x, .1f) && Mathf.Approximately(grid.pauseSeconds.y, 2), "pauses last 0.1 to 2 seconds");
            Expect(grid.spinTurns.x >= 2 && grid.spinSeconds.y < 1, "a spin makes several turns in under a second");
            float aspect = grid.droneSprite.bounds.size.y / grid.droneSprite.bounds.size.x;
            foreach (var circle in grid.hitCircles)
                Expect(Mathf.Abs(circle.offset.x) + circle.radius <= .5f && Mathf.Abs(circle.offset.y) + circle.radius <= aspect * .5f + .01f, "the drone's hit circles stay inside its picture");

            var structure = catalog.Structure("dyson-sphere");
            Expect(structure == null || structure.info.often.Contains(grid), "Dyson Sphere systems often have a Defense Grid");
            foreach (var other in catalog.proceduralModifiers)
            {
                if (!other || other == grid || !other.HasGameplay) continue;
                var world = new WorldRecord { rules = catalog.proceduralRules.Copy() }; world.modifiers.AddRange(new[] { other.id, "defense-grid" });
                WorldModifierRules.Apply(world, catalog);
                Expect(world.modifiers.Contains("defense-grid"), other.id + " plays alongside Defense Grid once both are on a world");
            }

            // Shots bounce off blockers: a shot straight up at a blocker comes back down; one that misses flies past; a blocker that
            // moved onto a shot heading out doesn't catch it again; the aim guide bounces too.
            var bounds = new ShotBounds(-4, 4, 6, -6); var blocker = new List<ShotBlocker> { new ShotBlocker(new Vector2(0, 0), .5f) };
            var hit = ProjectileSimulation.Sweep(new Vector2(0, -3), Vector2.up, 10, bounds, null, .8f, blocker);
            Expect(hit.Kind == ShotContactKind.Blocker && Mathf.Abs(hit.Distance - 2.5f) < 1e-4f && Vector2.Dot(hit.Normal, Vector2.down) > .999f, "a shot reaches the blocker's edge and bounces straight back");
            Expect(ProjectileSimulation.Sweep(new Vector2(1, -3), Vector2.up, 10, bounds, null, .8f, blocker).Kind == ShotContactKind.Wall, "a shot beside the blocker flies past it");
            Expect(ProjectileSimulation.Sweep(new Vector2(0, -.2f), Vector2.down, 10, bounds, null, .8f, blocker).Kind == ShotContactKind.Bottom, "a shot inside a blocker but heading out isn't caught again");
            Expect(ProjectileSimulation.Sweep(new Vector2(0, -.2f), Vector2.up, 10, bounds, null, .8f, blocker) is var inside && inside.Kind == ShotContactKind.Blocker && inside.Distance == 0,
                "a blocker moving onto a shot heading in bounces it at once");
            var path = ProjectileSimulation.Trace(new Vector2(0, -3), Vector2.up, 6, bounds, null, .8f, new List<Vector2>(), null, blocker);
            Expect(path.Count == 3 && path[2].y < path[1].y, "the aim guide bounces off a blocker");
            Debug.Log("ECOSPHERE_DEFENSE_DATA_PASSED: Defense Grid unlocks from the Defense Grid anomaly at " + grid.proceduralChance.ToString("0%") + " per new world; shots and the aim guide bounce off its drone");
        }

        // Run with -defenseSmoke (DEV mode).
        public static void Smoke() { WorldCatalogTools.Configure(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SystemSceneTools.ScenePath); EditorApplication.isPlaying = true; }
    }
}
