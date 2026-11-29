using System;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // Authored anomalies and the modifiers they unlock. New assets are seeded once; later Inspector edits stay.
    public static class AnomalyTools
    {
        const string Folder = "Assets/EcoSphere/Data/Worlds/Anomalies/";
        const string AlienImage = "Assets/EcoSphere/Art/Creatures/alien-standalone-v1.png";
        const string AnomalyVoice = "Assets/EcoSphere/Audio/Voice/anomaly-detected.mp3";
        public const string AlienId = "alien";
        public const string AlienText = "Something has crawled out of the void. Alien life now lurks among the stars, and some worlds you discover may be infested.";
        public const string InfestationText = "Aliens have infested some spheres. An infested sphere can't be matched until you knock its alien off by attaching a sphere beside it.";
        public const float InfestationChance = .15f;

        public static void Configure(WorldCatalog catalog)
        {
            System.IO.Directory.CreateDirectory(Folder);
            ImportImage(AlienImage);
            var alien = Ensure(catalog, AlienId, "Alien Life", AlienText, AlienImage, ElementId.Life, ElementId.Void);
            // Alien Infestation moves from its fixed System 1 slot to a chance on new worlds once Alien Life is discovered.
            var infestation = (WorldModifierDefinition)catalog.Modifier("alien-infestation");
            if (!infestation.unlockedBy)
            {
                infestation.unlockedBy = alien; infestation.proceduralChance = InfestationChance; infestation.guaranteedSystem = 0;
                infestation.description = InfestationText; EditorUtility.SetDirty(infestation);
            }
            var audio = GameAudioSettings.Current;
            if (!audio.anomalyDetected) { audio.anomalyDetected = AssetDatabase.LoadAssetAtPath<AudioClip>(AnomalyVoice); EditorUtility.SetDirty(audio); }
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
            Validate();
        }

        public static AnomalyDefinition Ensure(WorldCatalog catalog, string id, string label, string text, string imagePath, ElementId first, ElementId second)
        {
            string path = Folder + id + ".asset";
            var anomaly = AssetDatabase.LoadAssetAtPath<AnomalyDefinition>(path);
            if (!anomaly)
            {
                anomaly = ScriptableObject.CreateInstance<AnomalyDefinition>();
                anomaly.id = id; anomaly.displayName = label; anomaly.discoveryText = text;
                anomaly.image = AssetDatabase.LoadAssetAtPath<Sprite>(imagePath); anomaly.first = first; anomaly.second = second;
                AssetDatabase.CreateAsset(anomaly, path);
            }
            if (!catalog.anomalies.Contains(anomaly)) catalog.anomalies.Add(anomaly);
            return anomaly;
        }

        // Discovery images are 256px transparent sprites.
        public static void ImportImage(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path) ?? throw new Exception("Missing anomaly image " + path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single; importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false; importer.maxTextureSize = 256; importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        // Run with -anomalySmoke (DEV mode).
        public static void Smoke(){WorldCatalogTools.Configure();UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SystemSceneTools.ScenePath);EditorApplication.isPlaying=true;}
        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Anomalies: " + message); }
            var catalog = WorldCatalog.Current; catalog.Validate();
            var alien = catalog.Anomaly(AlienId);
            Expect(alien && alien.first == ElementId.Life && alien.second == ElementId.Void && alien.image && alien.image.texture.name == "alien-standalone-v1" &&
                alien.image.texture.width <= 256 && alien.image.texture.height <= 256, "Alien Life: Life + Void, shown with the alien-standalone image (256px max)");
            var infestation = catalog.Modifier("alien-infestation");
            Expect(infestation.unlockedBy == alien && infestation.proceduralChance > 0 && infestation.guaranteedSystem == 0 && !string.IsNullOrWhiteSpace(infestation.description),
                "Alien Infestation must be unlocked by Alien Life, with a chance on new worlds and no fixed slot");
            Expect(GameAudioSettings.Current.anomalyDetected && GameAudioSettings.Current.anomalyDetected.name == "anomaly-detected", "anomaly discoveries use the anomaly-detected voice");
            Debug.Log("ECOSPHERE_ANOMALY_DATA_PASSED: Alien Life (Life + Void) unlocks Alien Infestation at " + infestation.proceduralChance.ToString("0%") + " per new world");
        }
    }
}
