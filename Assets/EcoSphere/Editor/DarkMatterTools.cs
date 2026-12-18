using System;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // The Dark Matter anomaly (Void + Void) and the Dark Matter modifier it unlocks: no targeting line on that world.
    // New assets are seeded once; later Inspector edits stay.
    public static class DarkMatterTools
    {
        const string Icon = "Assets/EcoSphere/Art/UI/Modifiers/dark-matter-v1.png";
        const string DiscoveryImage = "Assets/EcoSphere/Art/Anomalies/dark-matter-discovery-v1.png";   // shown on Results
        const string ModifierPath = "Assets/EcoSphere/Data/Worlds/Modifiers/dark-matter.asset";
        public const string AnomalyText = "Something unseen is pulling at the dark between the stars. From now on, some worlds you discover may be shrouded in dark matter.";
        public const string ModifierText = "Dark matter hides your aim.";
        public const float Chance = .15f;

        // Creates or relinks the assets without validating, so it can run before steps that validate the catalog.
        public static void Seed(WorldCatalog catalog)
        {
            AnomalyTools.ImportImage(Icon); AnomalyTools.ImportImage(DiscoveryImage);
            var anomaly = AnomalyTools.Ensure(catalog, "dark-matter", "Dark Matter", AnomalyText, DiscoveryImage, ElementId.Void, ElementId.Void);
            var modifier = AssetDatabase.LoadAssetAtPath<TargetingModifierDefinition>(ModifierPath);
            if (!modifier)
            {
                modifier = ScriptableObject.CreateInstance<TargetingModifierDefinition>();
                modifier.id = "dark-matter"; modifier.displayName = "Dark Matter"; modifier.description = ModifierText;
                modifier.icon = AssetDatabase.LoadAssetAtPath<Sprite>(Icon); modifier.unlockedBy = anomaly;
                modifier.proceduralChance = Chance; modifier.targetingShift = -1;
                AssetDatabase.CreateAsset(modifier, ModifierPath);
            }
            if (!catalog.proceduralModifiers.Contains(modifier)) catalog.proceduralModifiers.Add(modifier);
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Dark Matter: " + message); }
            var catalog = WorldCatalog.Current; catalog.Validate();
            var anomaly = catalog.Anomaly("dark-matter");
            Expect(anomaly && anomaly.first == ElementId.Void && anomaly.second == ElementId.Void && anomaly.image && anomaly.image.texture.name == "dark-matter-discovery-v1" &&
                anomaly.image.texture.width <= 256 && anomaly.image.texture.height <= 256, "the Dark Matter anomaly is Void + Void, shown on Results with its discovery image");
            var modifier = catalog.Modifier("dark-matter") as TargetingModifierDefinition;
            Expect(modifier && modifier.HasGameplay && modifier.unlockedBy == anomaly && modifier.proceduralChance > 0 && modifier.targetingShift < 0 &&
                modifier.icon && modifier.icon.texture.name == "dark-matter-v1" && modifier.icon.texture.width <= 256, "the Dark Matter modifier is unlocked by the anomaly and lowers targeting, with its icon");
            // The targeting scale: default normal, Dark Matter takes it to none.
            var plain = new WorldRecord(); var dark = new WorldRecord(); dark.modifiers.Add(modifier.id);
            Expect(TargetingLevel.For(plain) == TargetingLevel.Normal && TargetingLevel.For(dark) == TargetingLevel.None && TargetingLevel.For(null) == TargetingLevel.Normal,
                "targeting is normal by default and none on a Dark Matter world");
            // Void + Void needs Void over the self-match line (40%), which the Void sphere can give (it leads with Void).
            var standings = new ElementStandings(); var totals = new double[ElementComposition.Capacity];
            totals[(int)ElementId.Void] = 600; totals[(int)ElementId.Fire] = 300; totals[(int)ElementId.Stone] = 100; standings.Update(totals);
            Expect(ElementRecipeBook.Qualifies(ElementId.Void, ElementId.Void, standings), "a world with Void over the self-match line discovers Dark Matter");
            totals[(int)ElementId.Void] = 250; standings.Update(totals);
            Expect(!ElementRecipeBook.Qualifies(ElementId.Void, ElementId.Void, standings), "Void under the self-match line does not");
            Debug.Log("ECOSPHERE_DARK_MATTER_DATA_PASSED: Void + Void unlocks Dark Matter at " + modifier.proceduralChance.ToString("0%") + " per new world; no targeting line there");
        }
        // Run with -darkMatterSmoke (DEV mode).
        public static void Smoke() { WorldCatalogTools.Configure(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SystemSceneTools.ScenePath); EditorApplication.isPlaying = true; }
    }
}
