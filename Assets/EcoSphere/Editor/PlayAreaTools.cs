using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace EcoSphere.Editor
{
    // The play area border: generates the seamless smoke noise, sets the art's import settings and seeds PlayAreaStyle.
    public static class PlayAreaTools
    {
        const string Folder = "Assets/EcoSphere/Art/UI/PlayArea/";
        const string StripPath = Folder + "smoke-strip-v1.png", CornerPath = Folder + "smoke-corner-v1.png", NoisePath = Folder + "smoke-noise-v1.png";
        const string StylePath = "Assets/EcoSphere/Resources/PlayAreaStyle.asset";
        const int NoiseSize = 128;

        public static void Configure()
        {
            if (!File.Exists(NoisePath)) { File.WriteAllBytes(NoisePath, NoisePng(NoiseSize, 4, 4, 1234)); AssetDatabase.ImportAsset(NoisePath); }
            // Strip: clamped across (inner edge to reach), repeating along the wall. Corner: clamped. Noise: linear, repeating.
            Import(StripPath, TextureWrapMode.Clamp, TextureWrapMode.Repeat, true);
            Import(CornerPath, TextureWrapMode.Clamp, TextureWrapMode.Clamp, true);
            Import(NoisePath, TextureWrapMode.Repeat, TextureWrapMode.Repeat, false);
            var style = AssetDatabase.LoadAssetAtPath<PlayAreaStyle>(StylePath);
            if (!style) { style = ScriptableObject.CreateInstance<PlayAreaStyle>(); AssetDatabase.CreateAsset(style, StylePath); }
            if (!style.strip) style.strip = AssetDatabase.LoadAssetAtPath<Texture2D>(StripPath);
            if (!style.corner) style.corner = AssetDatabase.LoadAssetAtPath<Texture2D>(CornerPath);
            if (!style.noise) style.noise = AssetDatabase.LoadAssetAtPath<Texture2D>(NoisePath);
            if (!style.smokeShader) style.smokeShader = Shader.Find("EcoSphere/Play Area Smoke");
            EditorUtility.SetDirty(style); AssetDatabase.SaveAssets();
        }

        static void Import(string path, TextureWrapMode u, TextureWrapMode v, bool color)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (!importer) throw new Exception("Play area: missing " + path);
            importer.textureType = TextureImporterType.Default; importer.sRGBTexture = color; importer.alphaIsTransparency = color;
            importer.wrapModeU = u; importer.wrapModeV = v; importer.mipmapEnabled = true; importer.maxTextureSize = 256;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        // Seamless fractal value noise: lattice values wrap at the tile edge, so the texture repeats without seams.
        static byte[] NoisePng(int size, int cells, int octaves, int seed)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var random = new System.Random(seed);
            var lattices = new float[octaves][,];
            for (int o = 0; o < octaves; o++)
            {
                int n = cells << o; lattices[o] = new float[n, n];
                for (int x = 0; x < n; x++) for (int y = 0; y < n; y++) lattices[o][x, y] = (float)random.NextDouble();
            }
            float min = float.MaxValue, max = float.MinValue; var values = new float[size, size];
            for (int px = 0; px < size; px++) for (int py = 0; py < size; py++)
            {
                float sum = 0, amplitude = 1;
                for (int o = 0; o < octaves; o++)
                {
                    int n = cells << o; float fx = px * n / (float)size, fy = py * n / (float)size;
                    int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy); float tx = fx - x0, ty = fy - y0;
                    tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty);
                    float L(int x, int y) => lattices[o][((x % n) + n) % n, ((y % n) + n) % n];
                    sum += amplitude * Mathf.Lerp(Mathf.Lerp(L(x0, y0), L(x0 + 1, y0), tx), Mathf.Lerp(L(x0, y0 + 1), L(x0 + 1, y0 + 1), tx), ty);
                    amplitude *= .5f;
                }
                values[px, py] = sum; min = Mathf.Min(min, sum); max = Mathf.Max(max, sum);
            }
            for (int px = 0; px < size; px++) for (int py = 0; py < size; py++)
            {
                float v = (values[px, py] - min) / (max - min);
                texture.SetPixel(px, py, new Color(v, v, v, 1));
            }
            texture.Apply(); var png = texture.EncodeToPNG(); UnityEngine.Object.DestroyImmediate(texture);
            return png;
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Play area: " + message); }
            var style = PlayAreaStyle.Current; style.Validate();
            Expect(style.strip.name == "smoke-strip-v1" && style.corner.name == "smoke-corner-v1" && style.noise.name == "smoke-noise-v1", "the border uses the PlayArea smoke art and generated noise");
            Expect(style.strip.wrapModeU == TextureWrapMode.Clamp && style.strip.wrapModeV == TextureWrapMode.Repeat && style.noise.wrapMode == TextureWrapMode.Repeat, "the strip tiles along the wall and the noise repeats");
            var noise = AssetDatabase.LoadAssetAtPath<Texture2D>(NoisePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(NoisePath);
            Expect(noise.width == NoiseSize && !importer.sRGBTexture, "the noise is a 128 px linear texture");
            Expect(style.color.b > style.color.g && style.color.r > style.color.g, "the border is violet for now");
            Debug.Log("ECOSPHERE_PLAY_AREA_DATA_PASSED: crisp violet wall line, smoke strip and corner art, seamless 128 px noise");
        }
    }
}
