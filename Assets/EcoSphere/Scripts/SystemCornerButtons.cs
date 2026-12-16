using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // Builds the System screen's corner icon buttons from SystemMenuSettings.
    // Destinations aren't built yet: Selected reports the entry id so a screen can be attached later.
    public sealed class SystemCornerButtons : MonoBehaviour
    {
        readonly Dictionary<string, Button> buttons = new Dictionary<string, Button>();
        readonly Dictionary<string, TMPro.TMP_Text> captions = new Dictionary<string, TMPro.TMP_Text>();
        // Entry captions (text above a button), by entry id; entries without one have none.
        public IReadOnlyDictionary<string, TMPro.TMP_Text> Captions => captions;
        public event Action<string> Selected;
        public IReadOnlyDictionary<string, Button> Buttons => buttons;

        public static SystemCornerButtons Create(Transform canvasRoot)
        {
            var settings = SystemMenuSettings.Current; settings.Validate();
            var root = new GameObject("Corner Buttons", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(canvasRoot, false);
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            var menu = root.gameObject.AddComponent<SystemCornerButtons>();
            var perCorner = new Dictionary<ScreenCorner, int>();
            foreach (var entry in settings.entries)
            {
                perCorner.TryGetValue(entry.corner, out int slot); perCorner[entry.corner] = slot + 1;
                menu.buttons[entry.id] = menu.Build(entry, slot, settings);
            }
            return menu;
        }

        Button Build(SystemMenuEntry entry, int slot, SystemMenuSettings settings)
        {
            var rect = new GameObject(entry.label + " Button", typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(transform, false);
            bool right = entry.corner == ScreenCorner.TopRight || entry.corner == ScreenCorner.BottomRight;
            bool top = entry.corner == ScreenCorner.TopLeft || entry.corner == ScreenCorner.TopRight;
            var anchor = new Vector2(right ? 1 : 0, top ? 1 : 0);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.sizeDelta = Vector2.one * settings.buttonSize;
            float inward = settings.margin.x + slot * (settings.buttonSize + settings.spacing);
            rect.anchoredPosition = new Vector2(right ? -inward : inward, top ? -settings.margin.y : settings.margin.y);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = entry.icon; image.preserveAspect = true;
            var button = rect.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = settings.normalColor; colors.highlightedColor = colors.selectedColor = settings.highlightedColor;
            colors.pressedColor = settings.pressedColor; button.colors = colors;
            ButtonClickSound.Attach(button);
            string id = entry.id;
            button.onClick.AddListener(() => Selected?.Invoke(id));
            if (!string.IsNullOrWhiteSpace(entry.caption)) captions[id] = Caption(entry, rect, right, top, settings);
            return button;
        }

        // Text just above the button (below it for a top corner), starting at its outer edge so it stays on screen.
        TMPro.TMP_Text Caption(SystemMenuEntry entry, RectTransform button, bool right, bool top, SystemMenuSettings settings)
        {
            var rect = new GameObject(entry.label + " Caption", typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(transform, false);
            rect.anchorMin = rect.anchorMax = button.anchorMin; rect.pivot = new Vector2(right ? 1 : 0, top ? 1 : 0);
            float height = settings.captionSize * 1.4f, offset = settings.buttonSize + settings.captionGap;
            rect.sizeDelta = new Vector2(settings.buttonSize * 4, height);
            rect.anchoredPosition = button.anchoredPosition + new Vector2(0, top ? -offset : offset);
            var text = rect.gameObject.AddComponent<TMPro.TextMeshProUGUI>();
            text.font = settings.captionFont; text.fontSize = settings.captionSize; text.color = settings.captionColor; text.text = entry.caption;
            text.alignment = top ? (right ? TMPro.TextAlignmentOptions.TopRight : TMPro.TextAlignmentOptions.TopLeft)
                : right ? TMPro.TextAlignmentOptions.BottomRight : TMPro.TextAlignmentOptions.BottomLeft;
            text.textWrappingMode = TMPro.TextWrappingModes.NoWrap; text.raycastTarget = false;
            return text;
        }
    }
}
