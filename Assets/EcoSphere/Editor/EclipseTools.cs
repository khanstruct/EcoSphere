using System;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // The Eclipse anomaly (Sunlight + Moon) and the Eclipse modifier it unlocks. New assets are seeded once; edits stay.
    public static class EclipseTools
    {
        const string Icon = "Assets/EcoSphere/Art/UI/Modifiers/eclipse-v4.png";
        const string DiscoveryImage = "Assets/EcoSphere/Art/Anomalies/solar-eclipse-v1.png";   // shown on Results
        const string ModifierPath = "Assets/EcoSphere/Data/Worlds/Modifiers/eclipse.asset";
        const string Sound = "Assets/EcoSphere/Audio/eclipse.mp3";
        const string ShadePath = "Assets/EcoSphere/Art/Effects/eclipse-shade.mat";
        public const string AnomalyText = "The moon has slipped in front of the sun. From now on, some worlds you discover may fall into darkness during an eclipse.";
        public const string ModifierText = "An eclipse darkens this world every other shot. You'll have to fire blind and remember where everything was.";
        public const float Chance = .15f;

        // Creates or relinks the assets without validating, so it can run before steps that validate the catalog.
        public static void Seed(WorldCatalog catalog)
        {
            AnomalyTools.ImportImage(Icon); AnomalyTools.ImportImage(DiscoveryImage);
            var anomaly = AnomalyTools.Ensure(catalog, "eclipse", "Eclipse", AnomalyText, DiscoveryImage, ElementId.Sunlight, ElementId.Moon);
            // Earlier seeds showed the modifier icon on Results; move them to the discovery image.
            var icon = AssetDatabase.LoadAssetAtPath<Sprite>(Icon);
            if (!anomaly.image || anomaly.image == icon) { anomaly.image = AssetDatabase.LoadAssetAtPath<Sprite>(DiscoveryImage); EditorUtility.SetDirty(anomaly); }
            System.IO.Directory.CreateDirectory("Assets/EcoSphere/Art/Effects");
            var shader = Shader.Find("EcoSphere/Eclipse Shade");
            if (!shader || ShaderUtil.ShaderHasError(shader)) throw new Exception("Eclipse shade shader failed");
            var shade = AssetDatabase.LoadAssetAtPath<Material>(ShadePath);
            if (!shade) { shade = new Material(shader) { name = "Eclipse shade" }; AssetDatabase.CreateAsset(shade, ShadePath); }
            var modifier = AssetDatabase.LoadAssetAtPath<EclipseModifierDefinition>(ModifierPath);
            if (!modifier)
            {
                modifier = ScriptableObject.CreateInstance<EclipseModifierDefinition>();
                modifier.id = "eclipse"; modifier.displayName = "Eclipse"; modifier.description = ModifierText;
                modifier.icon = AssetDatabase.LoadAssetAtPath<Sprite>(Icon); modifier.shadeMaterial = shade;
                modifier.unlockedBy = anomaly; modifier.proceduralChance = Chance; modifier.requiresStar = true;
                AssetDatabase.CreateAsset(modifier, ModifierPath);
            }
            if (!modifier.shadeMaterial) { modifier.shadeMaterial = shade; EditorUtility.SetDirty(modifier); }
            if (!modifier.darkenSound) { modifier.darkenSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Sound); EditorUtility.SetDirty(modifier); }
            if (!catalog.proceduralModifiers.Contains(modifier)) catalog.proceduralModifiers.Add(modifier);
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Eclipse: " + message); }
            var catalog = WorldCatalog.Current; catalog.Validate();
            var anomaly = catalog.Anomaly("eclipse");
            Expect(anomaly && anomaly.first == ElementId.Sunlight && anomaly.second == ElementId.Moon && anomaly.image && anomaly.image.texture.name == "solar-eclipse-v1" &&
                anomaly.image.texture.width <= 256 && anomaly.image.texture.height <= 256, "the Eclipse anomaly is Sunlight + Moon, shown on Results with solar-eclipse-v1");
            var modifier = catalog.Modifier("eclipse") as EclipseModifierDefinition;
            Expect(modifier && modifier.HasGameplay && modifier.unlockedBy == anomaly && modifier.proceduralChance > 0 && modifier.shadeMaterial &&
                modifier.shadeMaterial.shader.name == "EcoSphere/Eclipse Shade" && modifier.darkenSound && modifier.darkenSound.name == "eclipse" && modifier.icon && modifier.icon.texture.width <= 256,
                "the Eclipse modifier is unlocked by the anomaly, with its shade material and icon");
            StarRequirementTools.Validate(catalog, modifier);
            Expect(!modifier.IsBlind(0) && modifier.IsBlind(1) && !modifier.IsBlind(2) && modifier.IsBlind(3), "the first shot is normal, then every other shot is blind");
            Debug.Log("ECOSPHERE_ECLIPSE_DATA_PASSED: Sunlight + Moon unlocks Eclipse at " + modifier.proceduralChance.ToString("0%") + " per new world; blind on shots 2, 4, 6…");
        }
        // Run with -eclipseSmoke (DEV mode).
        public static void Smoke() { WorldCatalogTools.Configure(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SystemSceneTools.ScenePath); EditorApplication.isPlaying = true; }
    }
}
