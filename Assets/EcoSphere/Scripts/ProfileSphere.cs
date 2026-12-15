using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // A profile's sphere in the UI: its icon over its turning surface, drawn by the game's own SpherePreview (the same
    // render and spin as setup's spheres). With no look it shows its empty state instead: a disc with a caption (the
    // Profiles screen's black "New" sphere), or nothing at all (the title's empty profile circle).
    public sealed class ProfileSphere : MonoBehaviour
    {
        Image disc;
        TMP_Text caption;
        SpherePreview preview;
        public ProfileLook Look { get; private set; }
        public bool ShowsSphere => preview && preview.gameObject.activeSelf;
        public SpherePreview Preview => preview;
        public Image Disc => disc;
        // The caption as shown ("" when hidden).
        public string Caption => caption && caption.gameObject.activeSelf ? caption.text : "";

        // A square sphere box of this size. The empty disc matches the globe's size inside the box.
        public static ProfileSphere Create(Transform parent, float size, Color emptyColor, string emptyCaption = "", TMP_FontAsset font = null, float captionSize = 30, Color? textColor = null)
        {
            var rect = new GameObject("Profile Sphere", typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.sizeDelta = Vector2.one * size;
            var sphere = rect.gameObject.AddComponent<ProfileSphere>();
            // An invisible disc over the whole sphere takes the pointer for whatever button holds it.
            var hit = rect.gameObject.AddComponent<Image>(); hit.sprite = UIShapes.Circle; hit.color = Color.clear;
            sphere.disc = Child("Empty Disc", rect, size * SpherePreview.SphereFraction).gameObject.AddComponent<Image>();
            sphere.disc.sprite = UIShapes.Circle; sphere.disc.color = emptyColor; sphere.disc.raycastTarget = false;
            var label = Child("Caption", rect, size).gameObject.AddComponent<TextMeshProUGUI>();
            if (font) label.font = font;
            label.fontSize = captionSize; label.text = emptyCaption ?? ""; label.color = textColor ?? Color.white;
            label.alignment = TextAlignmentOptions.Center; label.textWrappingMode = TextWrappingModes.NoWrap; label.raycastTarget = false;
            sphere.caption = label;
            sphere.Show(null);
            return sphere;
        }

        // Shows a look as it is so far: an icon alone sits on the empty colour; a texture alone turns without an icon.
        public void Show(ProfileLook look)
        {
            Look = look?.Copy();
            bool any = look != null && !look.IsEmpty;
            disc.gameObject.SetActive(!any);
            caption.gameObject.SetActive(!any && caption.text.Length > 0);
            if (!any) { if (preview) preview.gameObject.SetActive(false); return; }
            var settings = ProfileSettings.Current;
            var texture = look.HasTexture ? settings.Texture(look.textureId) : null;
            var icon = look.HasIcon ? settings.Icon(look.iconId) : null;
            if (!preview)
            {
                var image = Child("Sphere", transform, ((RectTransform)transform).sizeDelta.x).gameObject.AddComponent<RawImage>();
                image.raycastTarget = false;
                preview = image.gameObject.AddComponent<SpherePreview>();
            }
            preview.SetLook(texture, icon, texture ? Color.white : settings.emptySphereColor);
            preview.gameObject.SetActive(true);
        }

        static RectTransform Child(string name, Transform parent, float size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            rect.sizeDelta = Vector2.one * size; return rect;
        }
    }
}
