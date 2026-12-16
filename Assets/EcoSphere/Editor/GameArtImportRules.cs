using UnityEditor;

namespace EcoSphere.Editor
{
    // Keep future imports within the same runtime budget as the resized artwork.
    public sealed class GameArtImportRules : AssetPostprocessor
    {
        // Planet textures the shader repeats in both directions (by material tiling) rather than wrapping once around the globe.
        static readonly string[] TiledBothAxes = { "/city-lights-" };
        static bool IsTiledBothAxes(string path) { foreach (var marker in TiledBothAxes) if (path.Contains(marker)) return true; return false; }
        // Images the user authorized above 256 px, with their largest import size. (Full-screen starfields keep their own size.)
        static readonly (string marker, int size)[] Exceptions = { ("/UI/solendri-surface", TitleSettings.PlanetSurfaceMaxSize), ("/UI/ecosphere-logo-", TitleSettings.LogoMaxSize),
            (PlanetRingTools.ArtMarker, PlanetRingTools.RingMaxSize), (CityLightTools.MaskMarker, CityLightTools.MaskMaxSize),
            (AppIconTools.Marker, AppIconTools.MaxSize) };   // the app icon, baked into builds rather than loaded by the game
        // Flat planet art drawn once on a quad (the planetary ring), not wrapped around the globe: clamped on both axes and kept at
        // its own odd size rather than rounded to a power of two, which would blur its thin bands.
        static readonly string[] FlatPlanetArt = { PlanetRingTools.ArtMarker };
        static bool IsFlat(string path) { foreach (var marker in FlatPlanetArt) if (path.Contains(marker)) return true; return false; }
        // Planet art kept at its own size rather than rounded to a power of two (the full-resolution city light masks).
        static readonly string[] NativeSize = { PlanetRingTools.ArtMarker, CityLightTools.MaskMarker };
        static bool KeepsNativeSize(string path) { foreach (var marker in NativeSize) if (path.Contains(marker)) return true; return false; }
        public static int MaxSize(string path)
        {
            foreach (var (marker, size) in Exceptions) if (path.Contains(marker)) return size;
            return 256;
        }
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/EcoSphere/Art/") && !assetPath.StartsWith("Assets/suns/")) return;
            if (assetPath.Contains("/Backgrounds/starfield-")) return;
            var importer = (TextureImporter)assetImporter;
            int limit = MaxSize(assetPath);
            importer.maxTextureSize = limit;
            if (assetPath.StartsWith("Assets/EcoSphere/Art/Planets/") && assetPath.EndsWith(".png"))
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = !assetPath.Contains("heightmap") && !assetPath.Contains("mask");
                importer.mipmapEnabled = true;
                importer.wrapModeU = UnityEngine.TextureWrapMode.Repeat;
                // Surface maps span pole to pole once, so they clamp vertically; tiled detail masks repeat on both axes.
                importer.wrapModeV = IsTiledBothAxes(assetPath) ? UnityEngine.TextureWrapMode.Repeat : UnityEngine.TextureWrapMode.Clamp;
                if (IsFlat(assetPath)) { importer.wrapModeU = UnityEngine.TextureWrapMode.Clamp; importer.npotScale = TextureImporterNPOTScale.None; importer.alphaIsTransparency = true; }
                if (KeepsNativeSize(assetPath)) importer.npotScale = TextureImporterNPOTScale.None;
                importer.filterMode = UnityEngine.FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
            }
            foreach (string platform in new[] { "Standalone", "Android", "iPhone", "WebGL" })
            {
                var settings = importer.GetPlatformTextureSettings(platform);
                if (!settings.overridden || settings.maxTextureSize <= limit) continue;
                settings.maxTextureSize = limit;
                importer.SetPlatformTextureSettings(settings);
            }
        }
    }
}
