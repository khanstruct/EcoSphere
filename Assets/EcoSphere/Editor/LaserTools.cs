using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EcoSphere.Editor
{
    public static class LaserTools
    {
        const string Folder = "Assets/EcoSphere/Art/Spheres/Laser/", Badge = Folder + "laser-icon-v3.png", OldIcon = Folder + "laser-icon-v1.png";
        // The v3 art's disc spans 219 of its 256 px, so the badge is drawn that much wider for the disc to fill the sphere.
        const float BadgeScale = 256f / 219, CountdownSize = 3.4f;

        // Run from WorldCatalogTools.Configure: the Laser is drawn as the v3 flat badge with large countdown digits. Applied once, when
        // the Laser still has its first icon; later Inspector edits stay.
        public static void Configure()
        {
            Import(Badge);
            var laser = SphereCatalog.Current.Get(SphereIds.Laser);
            var badge = AssetDatabase.LoadAssetAtPath<Sprite>(Badge);
            if (!badge) throw new Exception("Missing " + Badge);
            if (!laser.icon || AssetDatabase.GetAssetPath(laser.icon) == OldIcon)
            {
                laser.icon = badge; laser.flatBadge = true; laser.badgeScale = BadgeScale; laser.countdownSize = CountdownSize;
                EditorUtility.SetDirty(laser); AssetDatabase.SaveAssets();
            }
        }

        public static void Validate()
        {
            var laser = SphereCatalog.Current.Get(SphereIds.Laser);
            if (laser.role != SphereRole.Laser || !laser.flatBadge || AssetDatabase.GetAssetPath(laser.icon) != Badge || laser.laserTurns < 1)
                throw new Exception("Laser: drawn as the v3 flat badge, with the Laser role and a countdown");
        }

        static void Import(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new Exception("Missing " + path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.maxTextureSize = 256;
            importer.SaveAndReimport();
        }

        public static void Setup()
        {
            SphereCatalogTools.Configure();
            const string folder = Folder;
            foreach (string filename in new[] { "laser-surface-v1.png", "laser-icon-v3.png" })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(folder + filename);
                bool surface = filename.Contains("surface");
                importer.textureType = surface ? TextureImporterType.Default : TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = !surface;
                importer.mipmapEnabled = surface;
                importer.wrapMode = surface ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 256;
                importer.SaveAndReimport();
            }
            EditorSceneManager.OpenScene(TestLevelTools.ScenePath);
            var game = UnityEngine.Object.FindAnyObjectByType<EcoSpherePrototype>();
            var definition = SphereCatalog.Current.Get(SphereIds.Laser);
            if (!definition.surface || !definition.icon) throw new Exception("Laser artwork missing");
            EditorUtility.SetDirty(game);
            EditorSceneManager.SaveScene(game.gameObject.scene);
            TestLevelTools.Validate();
            Debug.Log("ECOSPHERE_LASER_SETUP_PASSED");
        }

        public static void RunSmoke()
        {
            EditorSceneManager.OpenScene(TestLevelTools.ScenePath);
            EditorApplication.isPlaying = true;
        }

        public static void SetupAudio()
        {
            GameAudioTools.Configure();
            Debug.Log("ECOSPHERE_LASER_AUDIO_ASSIGNED: shared audio settings, no scene assignments");
        }
    }
}
