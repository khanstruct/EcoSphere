using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace EcoSphere.Editor
{
    // The title screen: its art imports, its settings asset (seeded once; later Inspector edits stay) and the Title scene,
    // the first scene in the build.
    public static class TitleTools
    {
        public const string ScenePath = "Assets/EcoSphere/Scenes/Title.unity";
        const string SettingsPath = "Assets/EcoSphere/Resources/TitleSettings.asset";
        const string UI = "Assets/EcoSphere/Art/UI/";
        const string LogoPath = UI + "ecosphere-logo-1024.png", SurfacePath = UI + "solendri-surface.png", ProfilePath = UI + "profile-frame-v1.png";
        const string PowerPath = UI + "power-button-v1.png", HomeWorldPath = UI + "homeworld-button-v1.png", SettingsIconPath = UI + "settings-icon.png";
        const string PopupFramePath = UI + "Frames/panel-frame-v1.png";
        const string StarfieldPath = "Assets/EcoSphere/Art/Backgrounds/starfield-v2.png", TwinklePath = "Assets/EcoSphere/Art/Backgrounds/twinkle-star-v1.png";

        [MenuItem("EcoSphere/Build Title Scene")]
        public static void Configure()
        {
            PrepareAssets();
            var settings = AssetDatabase.LoadAssetAtPath<TitleSettings>(SettingsPath);
            if (!settings) { settings = ScriptableObject.CreateInstance<TitleSettings>(); AssetDatabase.CreateAsset(settings, SettingsPath); }
            if (!settings.starfield) settings.starfield = AssetDatabase.LoadAssetAtPath<Sprite>(StarfieldPath);
            if (!settings.twinkleStar) settings.twinkleStar = AssetDatabase.LoadAssetAtPath<Sprite>(TwinklePath);
            if (!settings.planetSurface) settings.planetSurface = AssetDatabase.LoadAssetAtPath<Texture2D>(SurfacePath);
            if (!settings.logo) settings.logo = AssetDatabase.LoadAssetAtPath<Sprite>(LogoPath);
            if (!settings.profileFrame) settings.profileFrame = AssetDatabase.LoadAssetAtPath<Sprite>(ProfilePath);
            if (!settings.buttonPrefab) settings.buttonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CelestialButtonTools.PrefabPath);
            if (!settings.popupFrame) settings.popupFrame = AssetDatabase.LoadAssetAtPath<Sprite>(PopupFramePath);
            if (!settings.font) settings.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontTools.FontAssetPath);
            if (settings.bottomButtons.Count == 0)
                settings.bottomButtons = new List<TitleMenuEntry>
                {
                    new TitleMenuEntry { id = TitleMenuEntry.ExitId, label = "Exit", icon = AssetDatabase.LoadAssetAtPath<Sprite>(PowerPath), confirm = "Exit the Game?" },
                    new TitleMenuEntry { id = TitleMenuEntry.HomeWorldId, label = "Home World", icon = AssetDatabase.LoadAssetAtPath<Sprite>(HomeWorldPath), frame = AssetDatabase.LoadAssetAtPath<Sprite>(ProfilePath),
                        notice = "Home World Feature Coming Soon" },
                    new TitleMenuEntry { id = TitleMenuEntry.SettingsId, label = "Settings", icon = AssetDatabase.LoadAssetAtPath<Sprite>(SettingsIconPath), notice = "Settings Not Yet Available" },
                };
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            settings.Validate();
            BuildScene();
            Debug.Log("ECOSPHERE_TITLE_CONFIGURED: art imported, settings seeded, Title scene first in the build");
        }

        static void PrepareAssets()
        {
            foreach (string path in new[] { LogoPath, ProfilePath, PowerPath, HomeWorldPath, SettingsIconPath })
            {
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (importer == null) throw new Exception("Missing title art: " + path);
                importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.maxTextureSize = GameArtImportRules.MaxSize(path);
                importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
            }
            // The globe's surface wraps around it once: repeating across, clamped at the poles. Its size is an authorized exception.
            AssetDatabase.ImportAsset(SurfacePath);
            var surface = (TextureImporter)AssetImporter.GetAtPath(SurfacePath);
            if (surface == null) throw new Exception("Missing title art: " + SurfacePath);
            surface.textureType = TextureImporterType.Default; surface.sRGBTexture = true; surface.mipmapEnabled = true;
            surface.wrapModeU = TextureWrapMode.Repeat; surface.wrapModeV = TextureWrapMode.Clamp; surface.filterMode = FilterMode.Trilinear;
            surface.npotScale = TextureImporterNPOTScale.None; surface.maxTextureSize = GameArtImportRules.MaxSize(SurfacePath);
            surface.textureCompression = TextureImporterCompression.Uncompressed; surface.SaveAndReimport();
        }

        static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camera.tag = "MainCamera"; camera.transform.position = new Vector3(0, 0, -25);
            var view = camera.GetComponent<Camera>();
            view.orthographic = true; view.orthographicSize = 8; view.nearClipPlane = .1f; view.farClipPlane = 60;
            view.clearFlags = CameraClearFlags.SolidColor; view.backgroundColor = new Color(.018f, .028f, .065f);
            MenuMusicTools.Configure(MenuMusicTools.TitleTrack);
            var canvas = new GameObject("Title Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(900, 1600); scaler.matchWidthOrHeight = .5f;
            canvas.AddComponent<TitleView>();
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            EditorSceneManager.SaveScene(scene, ScenePath);
            BuildSceneOrder.Register(ScenePath);
            AssetDatabase.SaveAssets();
        }

        // Run with -titleSmoke (and -noDevMode): plays from the Title scene.
        public static void Smoke() { Configure(); EditorSceneManager.OpenScene(ScenePath); EditorApplication.isPlaying = true; }
    }
}
