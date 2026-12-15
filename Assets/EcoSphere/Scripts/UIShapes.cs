using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // Small shared UI shapes made at runtime (64 px, well under the sprite size limit).
    public static class UIShapes
    {
        static Sprite roundedPanel, circle;
        // A white disc with a soft edge; tint it with Image.color (a sphere's backing, a round mask).
        public static Sprite Circle
        {
            get
            {
                if (circle) return circle;
                var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
                for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
                    texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(32 - Vector2.Distance(new Vector2(x + .5f, y + .5f), Vector2.one * 32))));
                texture.Apply();
                circle = Sprite.Create(texture, new Rect(0, 0, 64, 64), Vector2.one * .5f, 64);
                circle.hideFlags = HideFlags.DontSave;
                return circle;
            }
        }
        // A sliced white rounded rectangle for dialog interiors; tint it with Image.color.
        public static Sprite RoundedPanel
        {
            get
            {
                if (roundedPanel) return roundedPanel;
                var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
                for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
                {
                    var nearest = new Vector2(Mathf.Clamp(x, 10, 53), Mathf.Clamp(y, 10, 53));
                    texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(10 - Vector2.Distance(new Vector2(x, y), nearest))));
                }
                texture.Apply();
                roundedPanel = Sprite.Create(texture, new Rect(0, 0, 64, 64), Vector2.one * .5f, 25, 0, SpriteMeshType.FullRect, Vector4.one * 12);
                roundedPanel.hideFlags = HideFlags.DontSave;
                return roundedPanel;
            }
        }
    }
}
