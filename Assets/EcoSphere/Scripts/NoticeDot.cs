using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // A small dot in a UI element's upper-right corner, marking something new (setup's new spheres and power-ups). Its look is the
    // caller's data (PowerupCatalog's new-marker fields); the circle is one shared 64-pixel sprite drawn at runtime.
    public static class NoticeDot
    {
        public const string Name = "New dot";
        const int Pixels = 64;
        static Sprite circle;

        // centreInset: how far in from the corner the dot's centre sits, along each axis.
        public static Image Attach(RectTransform parent, float size, Color color, float centreInset)
        {
            var dot = new GameObject(Name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            dot.transform.SetParent(parent, false); dot.sprite = Circle; dot.color = color; dot.raycastTarget = false;
            var rect = dot.rectTransform; rect.anchorMin = rect.anchorMax = Vector2.one; rect.pivot = Vector2.one * .5f;
            rect.sizeDelta = Vector2.one * size; rect.anchoredPosition = -Vector2.one * centreInset;
            return dot;
        }

        static Sprite Circle
        {
            get
            {
                if (circle) return circle;
                var texture = new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, false) { name = "Notice dot", wrapMode = TextureWrapMode.Clamp };
                float radius = Pixels * .5f;
                var pixels = new Color32[Pixels * Pixels];
                for (int y = 0; y < Pixels; y++)
                    for (int x = 0; x < Pixels; x++)
                    {
                        float distance = Vector2.Distance(new Vector2(x + .5f, y + .5f), Vector2.one * radius);
                        pixels[y * Pixels + x] = new Color(1, 1, 1, Mathf.Clamp01(radius - distance));   // one pixel of soft edge
                    }
                texture.SetPixels32(pixels); texture.Apply(false, true);
                return circle = Sprite.Create(texture, new Rect(0, 0, Pixels, Pixels), Vector2.one * .5f, 100);
            }
        }
    }
}
