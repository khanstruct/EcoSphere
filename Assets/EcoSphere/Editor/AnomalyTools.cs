using System;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // Authored anomalies and the modifiers they unlock. New assets are seeded once; later Inspector edits stay.
    public static class AnomalyTools
    {
        const string Folder = "Assets/EcoSphere/Data/Worlds/Anomalies/";
        const string AlienImage = "Assets/EcoSphere/Art/Anomalies/alien-standalone-v1.png";
        const string AnomalyVoice = "Assets/EcoSphere/Audio/Voice/anomaly-detected.mp3";
        public const string AlienId = "alien";
        public const string AlienText = "Something has crawled out of the void. Alien life now lurks among the stars, and some worlds you discover may be infested.";
        public const string InfestationText = "Aliens have infested the elements and must be cleared.";
        public const float InfestationChance = .15f;

        // From the sphere catalog blueprint (Docs/EcoSphere Sphere Catalog.xlsx): discovered and announced on Results now; the
        // modifiers and system types they will unlock (Smog, Starfall, Chaos, ...) are still to be designed and built.
        static readonly (string id, string name, string text, (ElementId, ElementId)[] pairs)[] Blueprint =
        {
            ("smog", "Smog", "Industry has outgrown its skies. From now on, some worlds you discover may be choked with smog.", new[] { (ElementId.Industry, ElementId.Industry), (ElementId.Mining, ElementId.Coal) }),
            ("starfall", "Starfall", "The stars themselves have begun to fall. From now on, some worlds you discover may face a starfall.", new[] { (ElementId.Meteor, ElementId.Constellation) }),
            ("chaos", "Chaos", "Magic has touched the void, and order has come undone. From now on, some worlds you discover may be gripped by chaos.", new[] { (ElementId.Magic, ElementId.Void) }),
            ("frozen-cluster", "Frozen Cluster", "The ice has locked the world in place. From now on, some worlds you discover may have frozen clusters that refuse to turn.", new[] { (ElementId.Glacier, ElementId.Ice) }),
            ("ice-age", "Ice Age", "The ages have turned cold. From now on, some worlds you discover may slowly freeze over.", new[] { (ElementId.Glacier, ElementId.Time) }),
            ("defense-grid", "Defense Grid", "The machines have learned to guard what they build. From now on, some worlds you discover may be watched by a defense grid.", new[] { (ElementId.Robot, ElementId.Robot) }),
            ("dyson-sphere", "Dyson Sphere", "Someone has built a shell around a star. From now on, some systems you discover may orbit a Dyson sphere instead of a sun.", new[] { (ElementId.UFO, ElementId.Sunlight) }),
            ("bloom", "Bloom", "Life has taken root at the heart of the world. From now on, some worlds you discover may bloom without end.", new[] { (ElementId.Forest, ElementId.Plant) }),
            ("depletion", "Depletion", "The wells are running dry. From now on, some worlds you discover may leave you only so many shots to spare.", new[] { (ElementId.Oil, ElementId.Oil) }),
        };
        static string BlueprintImage(string id) => "Assets/EcoSphere/Art/Anomalies/" + id + "-discovery-v1.png";

        public static void Configure(WorldCatalog catalog)
        {
            System.IO.Directory.CreateDirectory(Folder);
            ImportImage(AlienImage);
            var alien = Ensure(catalog, AlienId, "Alien Life", AlienText, AlienImage, ElementId.Life, ElementId.Void);
            foreach (var (id, name, text, pairs) in Blueprint)
            {
                ImportImage(BlueprintImage(id));
                var anomaly = Ensure(catalog, id, name, text, BlueprintImage(id), pairs[0].Item1, pairs[0].Item2);
                if (anomaly.alsoUnlockedBy.Count == 0 && pairs.Length > 1)
                {
                    for (int i = 1; i < pairs.Length; i++) anomaly.alsoUnlockedBy.Add(new ElementPairEntry { first = pairs[i].Item1, second = pairs[i].Item2 });
                    EditorUtility.SetDirty(anomaly);
                }
            }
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

        // listed: whether the catalog lists it (so it can be discovered). An unlisted anomaly keeps its asset for later use (the Alien Egg).
        public static AnomalyDefinition Ensure(WorldCatalog catalog, string id, string label, string text, string imagePath, ElementId first, ElementId second, bool listed = true)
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
            if (!listed) catalog.anomalies.Remove(anomaly);
            else if (!catalog.anomalies.Contains(anomaly)) catalog.anomalies.Add(anomaly);
            return anomaly;
        }

        // Adds a modifier to a sun's or structure's Often, Rarely or Never list once, dropping dead entries (a modifier asset
        // that was rebuilt leaves one behind).
        public static void JoinList(System.Collections.Generic.List<WorldModifierDefinition> list, WorldModifierDefinition modifier)
        {
            if (list == null) return;
            list.RemoveAll(entry => !entry);
            if (!list.Contains(modifier)) list.Add(modifier);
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
            foreach (var (id, name, _, pairs) in Blueprint)
            {
                var anomaly = catalog.Anomaly(id);
                Expect(anomaly && anomaly.displayName == name && anomaly.image && anomaly.image.texture.name == id + "-discovery-v1" && anomaly.image.texture.width <= 256 && anomaly.image.texture.height <= 256,
                    name + " is discovered on Results with its " + id + "-discovery-v1 image (256px max)");
                Expect(new System.Collections.Generic.List<(ElementId, ElementId)>(anomaly.Pairs).Count == pairs.Length && System.Array.TrueForAll(pairs, p => new System.Collections.Generic.List<(ElementId, ElementId)>(anomaly.Pairs).Contains(p)),
                    name + " must be unlocked by exactly its blueprint pairs");
            }
            PairUnlocks.Validate();
            Debug.Log("ECOSPHERE_ANOMALY_DATA_PASSED: blueprint anomalies (Smog, Starfall, Chaos, Frozen Cluster, Ice Age, Defense Grid, Dyson Sphere, Bloom, Depletion) with their images and pairs;  Alien Life (Life + Void) unlocks Alien Infestation at " + infestation.proceduralChance.ToString("0%") + " per new world");
        }
    }
}
