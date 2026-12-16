using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace EcoSphere.Editor
{
    // Player profiles: imports the profile art, syncs ProfileSettings' icon and texture lists with the Art/Profiles folders
    // (ids are file names; entries keep their order, new files are added at the end, removed files drop out; the rest of the
    // settings are seeded once, so Inspector edits stay) and builds the Profiles scene.
    public static class ProfileTools
    {
        public const string ScenePath = "Assets/EcoSphere/Scenes/" + SceneNavigation.ProfilesScene + ".unity";
        const string SettingsPath = "Assets/EcoSphere/Resources/ProfileSettings.asset";
        const string ArtRoot = "Assets/EcoSphere/Art/Profiles/";

        [MenuItem("EcoSphere/Build Profiles Scene")]
        public static void Configure()
        {
            var settings = SyncCatalog();
            BuildScene();
            Debug.Log("ECOSPHERE_PROFILES_CONFIGURED: " + settings.icons.Count + " icons and " + settings.textures.Count + " textures; Profiles scene in the build");
        }

        public static ProfileSettings SyncCatalog()
        {
            var settings = AssetDatabase.LoadAssetAtPath<ProfileSettings>(SettingsPath);
            if (!settings) { settings = ScriptableObject.CreateInstance<ProfileSettings>(); AssetDatabase.CreateAsset(settings, SettingsPath); }
            var icons = new Dictionary<string, Sprite>();
            foreach (string path in Images(ProfileSettings.IconFolder)) { ImportIcon(path); icons[Path.GetFileNameWithoutExtension(path)] = AssetDatabase.LoadAssetAtPath<Sprite>(path); }
            var textures = new Dictionary<string, Texture2D>();
            foreach (string path in Images(ProfileSettings.TextureFolder)) { ImportTexture(path); textures[Path.GetFileNameWithoutExtension(path)] = AssetDatabase.LoadAssetAtPath<Texture2D>(path); }
            settings.icons = Sync(settings.icons, icons, entry => entry.id, (id, art) => new ProfileIconEntry { id = id, sprite = art });
            settings.textures = Sync(settings.textures, textures, entry => entry.id, (id, art) => new ProfileTextureEntry { id = id, texture = art });
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            settings.Validate();
            return settings;
        }

        // The catalog's entries in their existing order (with fresh art references), then any new files by name.
        static List<T> Sync<T, TArt>(List<T> existing, Dictionary<string, TArt> found, Func<T, string> id, Func<string, TArt, T> make)
        {
            var result = new List<T>(); var kept = new HashSet<string>();
            foreach (var entry in existing) if (entry != null && found.TryGetValue(id(entry), out var art) && kept.Add(id(entry))) result.Add(make(id(entry), art));
            var added = new List<string>(found.Keys); added.Sort(StringComparer.Ordinal);
            foreach (string name in added) if (kept.Add(name)) result.Add(make(name, found[name]));
            return result;
        }

        static IEnumerable<string> Images(string folder)
        {
            string path = ArtRoot + folder;
            if (!AssetDatabase.IsValidFolder(path)) throw new Exception("Missing profile art folder " + path);
            var paths = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { path })) paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            paths.Sort(StringComparer.Ordinal);
            return paths;
        }

        // Icons are sprites; every profile image stays within the 256 px runtime limit (GameArtImportRules).
        static void ImportIcon(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            int size = GameArtImportRules.MaxSize(path);
            if (importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single && importer.alphaIsTransparency
                && !importer.mipmapEnabled && importer.maxTextureSize == size && importer.textureCompression == TextureImporterCompression.Uncompressed) return;
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.maxTextureSize = size;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
        }

        // Textures wrap around a sphere once: repeating across, clamped at the poles (like the spheres' own surfaces).
        static void ImportTexture(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            int size = GameArtImportRules.MaxSize(path);
            if (importer.textureType == TextureImporterType.Default && importer.sRGBTexture && importer.mipmapEnabled && importer.wrapModeU == TextureWrapMode.Repeat
                && importer.wrapModeV == TextureWrapMode.Clamp && importer.maxTextureSize == size && importer.textureCompression == TextureImporterCompression.Uncompressed) return;
            importer.textureType = TextureImporterType.Default; importer.sRGBTexture = true; importer.mipmapEnabled = true;
            importer.wrapModeU = TextureWrapMode.Repeat; importer.wrapModeV = TextureWrapMode.Clamp; importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = size; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
        }

        static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camera.tag = "MainCamera"; camera.transform.position = new Vector3(0, 0, -25);
            var view = camera.GetComponent<Camera>();
            view.orthographic = true; view.orthographicSize = 8; view.nearClipPlane = .1f; view.farClipPlane = 60;
            view.clearFlags = CameraClearFlags.SolidColor; view.backgroundColor = new Color(.018f, .028f, .065f);
            MenuMusicTools.Configure(MenuMusicTools.TrackFor(ScenePath));
            var canvas = new GameObject("Profiles Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(900, 1600); scaler.matchWidthOrHeight = .5f;
            canvas.AddComponent<ProfileView>();
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            EditorSceneManager.SaveScene(scene, ScenePath);
            BuildSceneOrder.Register(ScenePath);
            AssetDatabase.SaveAssets();
        }

        // Run with -profileSmoke (and -noDevMode): plays from the Title scene.
        // Run twice with the same -saveFolder and -noDevMode: first -profileSaveWrite, then -profileSaveRead (ProfileSaveCheck).
        public static void SaveCheck() { EditorSceneManager.OpenScene(TitleTools.ScenePath); EditorApplication.isPlaying = true; }
        public static void Smoke() { TitleTools.Configure(); Configure(); EditorSceneManager.OpenScene(TitleTools.ScenePath); EditorApplication.isPlaying = true; }
    }
}
