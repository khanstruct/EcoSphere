using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // The Depletion modifier (formerly Limited Shots), unlocked by the Depletion anomaly (Oil + Oil). Seeded once; Inspector edits stay.
    public static class DepletionTools
    {
        const string Icon = "Assets/EcoSphere/Art/UI/Modifiers/depletion-v1.png", Discovery = "Assets/EcoSphere/Art/Anomalies/depletion-discovery-v1.png";
        const string Panel = "Assets/EcoSphere/Art/Cannon/ammo-display-panel-v1.png", Scanlines = "Assets/EcoSphere/Art/Cannon/ammo-display-panel-scanlines-v1.png";
        const string Sound = "Assets/EcoSphere/Audio/reload.mp3";
        const string ModifierPath = "Assets/EcoSphere/Data/Worlds/Modifiers/depletion.asset";
        public const string ModifierText = "Resources are running low here. You have only so many shots, and every sphere you break away gives one back. Run out before the world is complete and it's lost.";
        public const float Chance = .15f;
        // Starting shots scale with what else makes a world take more shots to clear (first guesses, to be tuned from play;
        // the DEV readout on every level shows what Depletion would have given it).
        static readonly (string id, float scale)[] ShotScales =
        {
            ("alien-hive", 1.5f), ("bloom", 1.5f), ("chaos", 1.2f), ("ice-age", 1.2f), ("defense-grid", 1.15f),
            ("alien-infestation", 1.15f), ("smog", 1.1f), ("dark-matter", 1.1f),
        };

        // The icon, the anomaly's discovery image and the counter's display panel and scanlines as 256px transparent sprites (both set on an
        // existing modifier); runs before anything validates the catalog.
        public static void PrepareAssets()
        {
            AnomalyTools.ImportImage(Icon); AnomalyTools.ImportImage(Discovery); AnomalyTools.ImportImage(Panel); AnomalyTools.ImportImage(Scanlines);
            var depletion = AssetDatabase.LoadAssetAtPath<DepletionModifierDefinition>(ModifierPath);
            if (depletion && (!depletion.panel || !depletion.scanlines))
            {
                if (!depletion.panel) depletion.panel = AssetDatabase.LoadAssetAtPath<Sprite>(Panel);
                if (!depletion.scanlines) depletion.scanlines = AssetDatabase.LoadAssetAtPath<Sprite>(Scanlines);
                EditorUtility.SetDirty(depletion); AssetDatabase.SaveAssets();
            }
        }

        // Runs after AnomalyTools.Configure (the Depletion anomaly), after the modifiers it scales with, and before
        // DysonTools.Configure (Dyson systems often have it).
        public static void Seed(WorldCatalog catalog)
        {
            var anomaly = catalog.Anomaly("depletion") ?? throw new Exception("Depletion: the Depletion anomaly must exist first");
            var depletion = AssetDatabase.LoadAssetAtPath<DepletionModifierDefinition>(ModifierPath);
            if (!depletion)
            {
                depletion = ScriptableObject.CreateInstance<DepletionModifierDefinition>();
                depletion.id = "depletion"; depletion.displayName = "Depletion"; depletion.description = ModifierText; depletion.proceduralChance = Chance;
                depletion.icon = AssetDatabase.LoadAssetAtPath<Sprite>(Icon); depletion.unlockedBy = anomaly;
                depletion.reloadSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Sound);
                depletion.panel = AssetDatabase.LoadAssetAtPath<Sprite>(Panel); depletion.scanlines = AssetDatabase.LoadAssetAtPath<Sprite>(Scanlines);
                foreach (var (id, scale) in ShotScales)
                    depletion.shotsWith.Add(new ModifierChanceScale(catalog.Modifier(id) ?? throw new Exception("Depletion: " + id + " must exist first"), scale));
                AssetDatabase.CreateAsset(depletion, ModifierPath);
            }
            if (!catalog.proceduralModifiers.Contains(depletion)) catalog.proceduralModifiers.Add(depletion);
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Depletion: " + message); }
            var catalog = WorldCatalog.Current;
            var depletion = catalog.Modifier("depletion") as DepletionModifierDefinition;
            Expect(depletion && depletion.HasGameplay && depletion.unlockedBy == catalog.Anomaly("depletion") && depletion.proceduralChance > 0, "Depletion is a playable modifier unlocked by the Depletion anomaly");
            var anomaly = catalog.Anomaly("depletion");
            Expect(anomaly.first == ElementId.Oil && anomaly.second == ElementId.Oil, "Oil + Oil discovers Depletion");
            depletion.Validate();
            Expect(depletion.icon.texture.name == "depletion-v1" && depletion.panel.texture.name == "ammo-display-panel-v1" &&
                depletion.scanlines.texture.name == "ammo-display-panel-scanlines-v1", "Depletion uses its icon and the ammo display panel with its scanlines");
            foreach (var texture in new[] { depletion.icon.texture, depletion.panel.texture, depletion.scanlines.texture }) Expect(texture.width <= 256 && texture.height <= 256, texture.name + " stays within 256px");
            Expect(depletion.reloadSound.name == "reload", "shots given back play reload");
            Expect(depletion.shotsPerBreakaway == 1, "each sphere that breaks away gives one shot back");

            // Starting shots follow the board: a three-ring cluster, Starfall's rows, and more where other modifiers slow a level.
            var none = new HashSet<string>();
            int plain = depletion.StartingShots(GameplayGeometry.CellCount(GameplayGeometry.DefaultClusterRings), none);
            var starfall = catalog.Modifier("starfall");
            int rows = depletion.StartingShots(starfall.BoardSpheres, new HashSet<string> { "starfall" });
            int hive = depletion.StartingShots(GameplayGeometry.CellCount(GameplayGeometry.DefaultClusterRings), new HashSet<string> { "alien-hive" });
            Expect(plain >= depletion.minimumShots && rows > plain && hive > plain, $"bigger boards and slower modifiers start with more shots ({plain} plain, {rows} Starfall, {hive} Alien Hive)");
            foreach (var entry in depletion.shotsWith) Expect(entry.modifier && entry.modifier.HasGameplay && entry.scale >= 1, entry.modifier ? entry.modifier.id + " only ever adds shots" : "a shot scale names a modifier");

            // Compatibility: plays alongside every other playable modifier; Dyson systems often have it.
            foreach (var other in catalog.proceduralModifiers)
            {
                if (!other || other == depletion || !other.HasGameplay) continue;
                var world = new WorldRecord { rules = catalog.proceduralRules.Copy() }; world.modifiers.AddRange(new[] { other.id, "depletion" });
                WorldModifierRules.Apply(world, catalog);
                Expect(world.modifiers.Contains("depletion"), other.id + " plays alongside Depletion");
            }
            var dyson = catalog.Structure("dyson-sphere");
            Expect(dyson != null && dyson.info.often.Contains(depletion), "Dyson systems often have Depletion");
            Debug.Log($"ECOSPHERE_DEPLETION_DATA_PASSED: Oil + Oil unlocks Depletion at {depletion.proceduralChance:0%} per new world; {plain} shots on a plain cluster, {rows} on Starfall, {hive} with an Alien Hive");
        }

        // Run with -depletionSmoke (DEV mode).
        public static void Smoke() { WorldCatalogTools.Configure(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SystemSceneTools.ScenePath); EditorApplication.isPlaying = true; }
    }
}
