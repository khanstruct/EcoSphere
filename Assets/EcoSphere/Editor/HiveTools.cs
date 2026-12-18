using System;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // The Alien Egg anomaly (Reptile + Void) and the Alien Hive modifier it unlocks. New assets are seeded once; edits stay.
    // Unhooked for now (the revised catalog): the Alien Hive becomes the first tier of the planned boss levels. Its assets and
    // gameplay stay, but procedural worlds never roll it (it sits in WorldCatalog.reservedModifiers) and the Alien Egg is not
    // listed as an anomaly, so Reptile + Void unlocks nothing.
    public static class HiveTools
    {
        const string Creatures = "Assets/EcoSphere/Art/Creatures/";
        const string EggImage = "Assets/EcoSphere/Art/Anomalies/alien-egg-v1.png";
        const string Icon = "Assets/EcoSphere/Art/UI/Modifiers/alien-hive-v1.png";
        const string ModifierPath = "Assets/EcoSphere/Data/Worlds/Modifiers/alien-hive.asset";
        static readonly string[] EggStages = { Creatures + "alien-egg-top-v1.png", Creatures + "alien-egg-top-open-v1.png", Creatures + "alien-egg-top-wide-open-v1.png" };
        public const string AnomalyText = "You've discovered an alien egg. These creatures are breeding, and some worlds you discover may contain a hive.";
        public const string ModifierText = "An alien hive has replaced this world's core. Its egg opens a little with each shot, then hatches an alien onto the cluster. Land a sphere beside the egg to close it and knock off any alien waiting on it.";
        public const float Chance = .15f;

        // Creates or relinks the assets without validating; runs once the infestation species exists.
        public static void Seed(WorldCatalog catalog, InfestationModifierDefinition species)
        {
            foreach (var path in EggStages) AnomalyTools.ImportImage(path);
            AnomalyTools.ImportImage(EggImage); AnomalyTools.ImportImage(Icon);
            var anomaly = AnomalyTools.Ensure(catalog, "alien-egg", "Alien Egg", AnomalyText, EggImage, ElementId.Reptile, ElementId.Void, listed: false);
            var hive = AssetDatabase.LoadAssetAtPath<HiveModifierDefinition>(ModifierPath);
            if (!hive)
            {
                hive = ScriptableObject.CreateInstance<HiveModifierDefinition>();
                hive.id = "alien-hive"; hive.displayName = "Alien Hive"; hive.description = ModifierText;
                hive.icon = AssetDatabase.LoadAssetAtPath<Sprite>(Icon); hive.unlockedBy = anomaly; hive.proceduralChance = Chance;
                hive.closedEgg = AssetDatabase.LoadAssetAtPath<Sprite>(EggStages[0]);
                hive.openEgg = AssetDatabase.LoadAssetAtPath<Sprite>(EggStages[1]);
                hive.wideOpenEgg = AssetDatabase.LoadAssetAtPath<Sprite>(EggStages[2]);
                AssetDatabase.CreateAsset(hive, ModifierPath);
            }
            if (!hive.aliens) { hive.aliens = species; EditorUtility.SetDirty(hive); }
            if (!hive.requiresCluster) { hive.requiresCluster = true; EditorUtility.SetDirty(hive); }   // its egg replaces the core
            AudioClip Sound(string file) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EcoSphere/Audio/" + file + ".mp3");
            if (!hive.stageSound || !hive.crawlSound || !hive.leapSound)
            {
                if (!hive.stageSound) hive.stageSound = Sound("egg-hatch");
                if (!hive.crawlSound) hive.crawlSound = Sound("alien-crawl");
                if (!hive.leapSound) hive.leapSound = Sound("alien-leap");
                EditorUtility.SetDirty(hive);
            }
            catalog.proceduralModifiers.Remove(hive);
            if (!catalog.reservedModifiers.Contains(hive)) catalog.reservedModifiers.Add(hive);
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Alien Hive: " + message); }
            var catalog = WorldCatalog.Current; catalog.Validate();
            var anomaly = AssetDatabase.LoadAssetAtPath<AnomalyDefinition>("Assets/EcoSphere/Data/Worlds/Anomalies/alien-egg.asset");
            Expect(!catalog.Anomaly("alien-egg") && !catalog.proceduralModifiers.Exists(modifier => modifier is HiveModifierDefinition),
                "unhooked: the Alien Egg is not a listed anomaly and no procedural world rolls the Alien Hive");
            Expect(anomaly && anomaly.displayName == "Alien Egg" && anomaly.first == ElementId.Reptile && anomaly.second == ElementId.Void &&
                anomaly.image && anomaly.image.texture.name == "alien-egg-v1", "the Alien Egg anomaly is Reptile + Void, shown with the alien egg image");
            var hive = catalog.Modifier("alien-hive") as HiveModifierDefinition;
            Expect(hive && hive.HasGameplay && hive.unlockedBy == anomaly && hive.proceduralChance > 0 && hive.aliens == catalog.Modifier("alien-infestation") &&
                hive.icon && hive.icon.texture.name == "alien-hive-v1", "Alien Hive is unlocked by the egg, uses the infestation's aliens and its own icon");
            Expect(hive.stageSound && hive.stageSound.name == "egg-hatch" && hive.crawlSound && hive.crawlSound.name == "alien-crawl" && hive.leapSound && hive.leapSound.name == "alien-leap",
                "the egg plays egg-hatch on each change; hatched aliens crawl (alien-crawl) or leap (alien-leap)");
            Expect(hive.maximumInfested < hive.aliens.minimumInfested, "a hive starts with fewer aliens than an infestation");
            foreach (var sprite in new[] { hive.closedEgg, hive.openEgg, hive.wideOpenEgg, hive.icon, anomaly.image })
                Expect(sprite && sprite.texture.width <= 256 && sprite.texture.height <= 256, "art stays within 256px");
            // The cycle: closed, open, wide open (alien waits), hatch and close; a strike closes it and skips that turn's step.
            var cycle = new HiveCycle();
            Expect(!cycle.Advance() && cycle.Current == HiveCycle.Stage.Open && !cycle.Advance() && cycle.AlienWaiting && cycle.Advance() &&
                cycle.Current == HiveCycle.Stage.Closed, "closed, open, wide open, then it hatches and closes");
            cycle.Advance(); cycle.Advance();
            Expect(cycle.Strike() && cycle.Current == HiveCycle.Stage.Closed && !cycle.Advance() && cycle.Current == HiveCycle.Stage.Closed &&
                !cycle.Advance() && cycle.Current == HiveCycle.Stage.Open, "a strike knocks off the waiting alien and restarts the cycle");
            Debug.Log("ECOSPHERE_HIVE_DATA_PASSED: the Alien Hive is kept (reserved for boss levels), unhooked from procedural worlds and anomalies");
        }

        // Run with -hiveSmoke (DEV mode).
        public static void Smoke() { WorldCatalogTools.Configure(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SystemSceneTools.ScenePath); EditorApplication.isPlaying = true; }
    }
}
