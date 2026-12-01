using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // The power-up catalog (3 slots) and the first power-up, the Laser, awarded by the alien breakaway (Xenosphere).
    // New assets are seeded once; later Inspector edits stay.
    public static class PowerupTools
    {
        const string CatalogPath = "Assets/EcoSphere/Resources/PowerupCatalog.asset";
        const string Folder = "Assets/EcoSphere/Data/Powerups/";
        const string EmptySlot = "Assets/EcoSphere/Art/Cannon/powerup-slot-v1.png", FullSlot = "Assets/EcoSphere/Art/Cannon/powerup-slot-green-v1.png";

        public static void Seed(InfestationModifierDefinition aliens)
        {
            System.IO.Directory.CreateDirectory(Folder);
            var catalog = AssetDatabase.LoadAssetAtPath<PowerupCatalog>(CatalogPath);
            if (!catalog) { catalog = ScriptableObject.CreateInstance<PowerupCatalog>(); AssetDatabase.CreateAsset(catalog, CatalogPath); }
            var laser = AssetDatabase.LoadAssetAtPath<PowerupDefinition>(Folder + "laser.asset");
            if (!laser)
            {
                laser = ScriptableObject.CreateInstance<PowerupDefinition>();
                laser.id = "laser"; laser.displayName = "Laser"; laser.ammo = SphereCatalog.Current.Get(SphereIds.Laser);
                AssetDatabase.CreateAsset(laser, Folder + "laser.asset");
            }
            if (!catalog.powerups.Contains(laser)) { catalog.powerups.Add(laser); EditorUtility.SetDirty(catalog); }
            AnomalyTools.ImportImage(EmptySlot); AnomalyTools.ImportImage(FullSlot);   // 256px transparent sprites
            if (!catalog.emptySlot || !catalog.fullSlot)
            {
                catalog.emptySlot = AssetDatabase.LoadAssetAtPath<Sprite>(EmptySlot); catalog.fullSlot = AssetDatabase.LoadAssetAtPath<Sprite>(FullSlot);
                EditorUtility.SetDirty(catalog);
            }
            if (aliens && !aliens.breakawayPowerup) { aliens.breakawayPowerup = laser; EditorUtility.SetDirty(aliens); }
            AssetDatabase.SaveAssets();
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Power-ups: " + message); }
            var catalog = PowerupCatalog.Current; catalog.Validate();
            Expect(catalog.maximumHeld == 3, "a player holds up to three power-ups");
            Expect(catalog.emptySlot.texture.name == "powerup-slot-v1" && catalog.fullSlot.texture.name == "powerup-slot-green-v1" &&
                catalog.emptySlot.texture.width <= 256 && catalog.fullSlot.texture.width <= 256, "slots use the red (empty) and green (held) frames");
            var laser = catalog.Get("laser");
            Expect(laser && laser.ammo && laser.ammo.id == SphereIds.Laser, "the Laser power-up loads the Laser sphere");
            var aliens = WorldCatalog.Current.Modifier("alien-infestation") as InfestationModifierDefinition;
            Expect(aliens && aliens.breakawayPowerup == laser && aliens.breakawayVoice && aliens.breakawayVoice.name == "xenosphere", "the alien breakaway (Xenosphere) awards the Laser");
            foreach (var sphere in SphereCatalog.Current.spheres)
                Expect(!sphere.powerup || catalog.powerups.Contains(sphere.powerup), sphere.displayName + "'s power-up must be in the catalog");
            // The award follows the voiced sphere that scored most; nothing below the voice minimum.
            int minimum = LevelAudio.SphereVoiceMinimumPoints;
            Expect(LevelAudio.TopVoicedSphere(new Dictionary<int, int> { { SphereIds.Fire, minimum * 2 }, { SphereIds.Water, minimum } }) == SphereIds.Fire, "the top voiced sphere decides the power-up");
            Expect(LevelAudio.TopVoicedSphere(new Dictionary<int, int> { { SphereIds.Fire, minimum - 1 } }) == -1, "below the voice minimum, no power-up");
            Debug.Log("ECOSPHERE_POWERUP_DATA_PASSED: 3 slots; Laser from the alien breakaway; top voiced sphere decides");
        }
        // Run with -powerupSmoke (DEV mode).
        public static void Smoke() { WorldCatalogTools.Configure(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SystemSceneTools.ScenePath); EditorApplication.isPlaying = true; }
    }
}
