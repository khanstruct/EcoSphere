using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace EcoSphere.Editor
{
    // The game's app icons, from two 1024 px images: the transparent logo is the Default Icon (Windows and anything else without
    // its own), and the logo on its dark background fills the mobile platforms' own slots, which must be opaque (the App Store
    // rejects a transparent icon, and launchers draw it on a tile). Both import uncompressed at full size; Unity scales them to
    // each slot's size. Android's adaptive icons take two layers instead: a solid background in the dark logo's colour and the
    // logo shrunk into the safe zone launchers never crop (StoreAssets holds the Play Store's 512 px icon, uploaded separately). The icon is baked into builds, never loaded by the game, so it is exempt from the 256 px art budget
    // (GameArtImportRules).
    [InitializeOnLoad]
    public static class AppIconTools
    {
        public const string IconPath = "Assets/EcoSphere/Art/Logos/ecosphere-logo-1024.png",
            OpaqueIconPath = "Assets/EcoSphere/Art/Logos/ecosphere-logo-dark-1024.png",
            AdaptiveBackgroundPath = "Assets/EcoSphere/Art/Logos/ecosphere-logo-adaptive-background-1024.png",
            AdaptiveForegroundPath = "Assets/EcoSphere/Art/Logos/ecosphere-logo-adaptive-foreground-1024.png", Marker = "/Logos/ecosphere-logo-";
        static readonly string[] AllImages = { IconPath, OpaqueIconPath, AdaptiveBackgroundPath, AdaptiveForegroundPath };
        public const int MaxSize = 1024;
        // Each platform's own slots and the image they take (installed platform modules only).
        static readonly (NamedBuildTarget platform, string image)[] Platforms =
        {
            (NamedBuildTarget.Standalone, IconPath), (NamedBuildTarget.iOS, OpaqueIconPath), (NamedBuildTarget.Android, OpaqueIconPath), (NamedBuildTarget.tvOS, OpaqueIconPath),
        };

        // Applies once, the first time the project opens without a Default Icon; the menu item applies it again on demand.
        static AppIconTools() => EditorApplication.delayCall += () => { if (!Application.isBatchMode && !HasDefaultIcon()) Apply(); };

        static bool HasDefaultIcon() { var icons = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any); return icons.Length > 0 && icons[0]; }

        [MenuItem("EcoSphere/Apply App Icon")]
        public static void Apply()
        {
            foreach (var path in AllImages) Import(path);
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            var adaptive = new[] { AssetDatabase.LoadAssetAtPath<Texture2D>(AdaptiveBackgroundPath), AssetDatabase.LoadAssetAtPath<Texture2D>(AdaptiveForegroundPath) };
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            var filled = new List<string>();
            foreach (var (platform, image) in Platforms)
            {
                PlatformIconKind[] kinds;
                try { kinds = PlayerSettings.GetSupportedIconKinds(platform); } catch (Exception) { continue; }   // platform module not installed
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(image);
                foreach (var kind in kinds)
                {
                    bool layered = kind.ToString().Contains("Adaptive");   // Android: layer 0 background, layer 1 foreground
                    var slots = PlayerSettings.GetPlatformIcons(platform, kind);
                    foreach (var slot in slots) for (int layer = 0; layer < slot.maxLayerCount; layer++) slot.SetTexture(layered ? adaptive[Mathf.Min(layer, 1)] : texture, layer);
                    PlayerSettings.SetPlatformIcons(platform, kind, slots);
                    filled.Add(platform.TargetName + " " + kind);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("ECOSPHERE_APP_ICON_APPLIED: Default Icon set" + (filled.Count > 0 ? "; filled " + string.Join(", ", filled) : ""));
        }

        static Texture2D Import(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter ?? throw new InvalidOperationException("No app icon at " + path);
            importer.textureType = TextureImporterType.Default;
            importer.spriteImportMode = SpriteImportMode.None;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = MaxSize;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // Batch check: apply, then confirm the icon imported at full size and is the Default Icon.
        public static void Check()
        {
            Apply();
            foreach (var path in AllImages)
            {
                var image = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (!image || image.width != MaxSize || image.height != MaxSize) throw new Exception(path + " did not import at " + MaxSize + " px");
            }
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any)[0] != icon) throw new Exception("App icon is not the Default Icon");
            Debug.Log("ECOSPHERE_APP_ICON_PASSED");
        }
    }
}
