using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // White disc sprites made at runtime (64px, tinted by their renderer): solid out to solidFraction of the radius, then
    // fading to clear at the edge. Cached per profile. Used by Smog's dense cover and Starfall's countdown dots.
    public static class SoftDisc
    {
        const int Size = 64;
        static readonly Dictionary<int, Sprite> cache = new Dictionary<int, Sprite>();

        public static Sprite Get(float solidFraction)
        {
            int key = Mathf.RoundToInt(Mathf.Clamp01(solidFraction) * 1000);
            if (cache.TryGetValue(key, out var sprite) && sprite) return sprite;
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Soft disc " + key };
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++)
            {
                float d = new Vector2(x + .5f - Size * .5f, y + .5f - Size * .5f).magnitude / (Size * .5f);
                pixels[y * Size + x] = new Color32(255, 255, 255, (byte)(255 * (1 - Mathf.SmoothStep(key / 1000f, 1, d))));
            }
            texture.SetPixels32(pixels); texture.Apply();
            sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), Vector2.one * .5f, Size);
            cache[key] = sprite;
            return sprite;
        }
    }
}
