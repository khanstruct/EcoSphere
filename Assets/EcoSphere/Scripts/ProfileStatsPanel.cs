using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // The selected profile's stats on the Profiles screen, all read through the game's shared rules from that profile's
    // progress: spheres owned (starting spheres included), the newest system reached, worlds completed, power-up storage
    // (filled / slots) with the hint on how to gain more beside a filled and an empty gold recipe circle, and the level
    // modifiers new worlds can roll for it.
    public sealed class ProfileStatsPanel : MonoBehaviour
    {
        ProfileSettings settings;
        TMP_FontAsset font;
        Color textColor;
        RectTransform statsRow, hintRow, modifierRow, modifierContent;
        readonly List<RecipeCircleGraphic> hintCircles = new List<RecipeCircleGraphic>();
        readonly List<RectTransform> modifierItems = new List<RectTransform>();
        readonly List<WorldModifierDefinition> modifiers = new List<WorldModifierDefinition>();
        public TMP_Text Spheres { get; private set; }
        public TMP_Text SystemNumber { get; private set; }
        public TMP_Text Worlds { get; private set; }
        public TMP_Text Storage { get; private set; }
        public TMP_Text Hint { get; private set; }
        public TMP_Text ModifiersHeading { get; private set; }
        public TMP_Text NoModifiers { get; private set; }
        public IReadOnlyList<RecipeCircleGraphic> HintCircles => hintCircles;
        public IReadOnlyList<WorldModifierDefinition> Modifiers => modifiers;
        public IReadOnlyList<RectTransform> ModifierItems => modifierItems;
        // The panel's height in layout units, from its top.
        public float Height { get; private set; }

        public static ProfileStatsPanel Create(Transform parent, ProfileSettings settings, TMP_FontAsset font, Color textColor)
        {
            var rect = new GameObject("Profile Stats", typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 1);
            var panel = rect.gameObject.AddComponent<ProfileStatsPanel>();
            panel.settings = settings; panel.font = font; panel.textColor = textColor;
            panel.Build();
            return panel;
        }

        void Build()
        {
            var s = settings; float y = 0;
            float valueHeight = s.statValueSize * 1.25f, labelHeight = s.statLabelSize * 1.5f;
            statsRow = Box("Stats", transform, y, valueHeight + labelHeight);
            Spheres = Stat(0, s.spheresStat); SystemNumber = Stat(1, s.systemStat); Worlds = Stat(2, s.worldsStat);
            y += valueHeight + labelHeight + 16;
            Storage = Label("Storage", Box("Storage Line", transform, y, s.storageSize * 1.4f), "", s.storageSize, textColor);
            y += s.storageSize * 1.4f + 4;
            hintRow = Box("Storage Hint", transform, y, s.hintSize * 1.4f);
            Hint = Label("Hint", hintRow, s.storageHint, s.hintSize, s.statLabelColor);
            Hint.rectTransform.anchorMin = Hint.rectTransform.anchorMax = Hint.rectTransform.pivot = new Vector2(.5f, .5f);
            Hint.textWrappingMode = TextWrappingModes.Normal;
            // The same gold circles as a sphere's recipes: one found (filled), one still to find.
            foreach (bool filled in new[] { true, false })
            {
                var circle = new GameObject(filled ? "Found recipe circle" : "Missing recipe circle", typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<RecipeCircleGraphic>();
                circle.rectTransform.SetParent(hintRow, false); circle.rectTransform.anchorMin = circle.rectTransform.anchorMax = Vector2.one * .5f;
                circle.rectTransform.sizeDelta = Vector2.one * s.hintCircleSize; circle.color = RecipeCircles.Gold; circle.Filled = filled; circle.raycastTarget = false;
                circle.Outline = Mathf.Max(1.5f, s.hintCircleSize * .14f);
                hintCircles.Add(circle);
            }
            y += s.hintSize * 1.4f + 22;
            ModifiersHeading = Label("Modifiers Heading", Box("Modifiers Heading Line", transform, y, s.statLabelSize * 1.5f), s.modifiersHeading, s.statLabelSize, s.statLabelColor);
            y += s.statLabelSize * 1.5f + 6;
            float itemHeight = s.modifierIconSize + s.modifierNameSize * 2.6f;
            modifierRow = Box("Level Modifiers", transform, y, itemHeight);
            modifierRow.gameObject.AddComponent<RectMask2D>();
            var scroll = modifierRow.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = true; scroll.vertical = false; scroll.movementType = ScrollRect.MovementType.Clamped;
            modifierContent = new GameObject("Modifiers", typeof(RectTransform)).GetComponent<RectTransform>(); modifierContent.SetParent(modifierRow, false);
            modifierContent.anchorMin = modifierContent.anchorMax = modifierContent.pivot = new Vector2(.5f, 1);
            var layout = modifierContent.gameObject.AddComponent<HorizontalLayoutGroup>(); layout.spacing = 6;
            layout.childControlWidth = layout.childControlHeight = false; layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            modifierContent.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = modifierContent; scroll.viewport = modifierRow;
            NoModifiers = Label("No Modifiers", modifierRow, s.noModifiers, s.hintSize, s.statLabelColor);
            Height = y + itemHeight;
        }

        // The stats of this progress (a profile's own; see DeviceProfileService.Progress).
        public void Show(PlayerProfile progress)
        {
            Spheres.text = ProfileService.OwnedSphereCount(progress).ToString();
            SystemNumber.text = ProfileService.CurrentSystem(progress).ToString();
            Worlds.text = ProfileService.CompletedWorlds(progress).ToString();
            Storage.text = settings.storageLabel + " " + progress.powerups.Count + "/" + RecipeProgress.StorageSlots(progress);
            modifiers.Clear();
            foreach (var modifier in WorldCatalog.Current.proceduralModifiers) if (modifier && modifier.IsAvailableTo(progress)) modifiers.Add(modifier);
            foreach (var item in modifierItems) { item.gameObject.SetActive(false); Destroy(item.gameObject); }
            modifierItems.Clear();
            foreach (var modifier in modifiers) modifierItems.Add(ModifierItem(modifier));
            NoModifiers.gameObject.SetActive(modifiers.Count == 0);
        }

        // Fits the panel to this width: the stats share it in thirds, and the hint wraps so it and its circles fit.
        public void Fit(float width)
        {
            ((RectTransform)transform).sizeDelta = new Vector2(width, Height);
            float circles = settings.hintCircleSize * 2 + 8, room = width - circles - 12;
            float textWidth = Mathf.Min(room, Hint.GetPreferredValues(Hint.text, Mathf.Infinity, 0).x + 2);
            float textHeight = Mathf.Max(settings.hintSize * 1.4f, Hint.GetPreferredValues(Hint.text, textWidth, 0).y);
            hintRow.sizeDelta = new Vector2(0, textHeight);
            Hint.rectTransform.sizeDelta = new Vector2(textWidth, textHeight);
            float start = -(textWidth + 12 + circles) * .5f;
            Hint.rectTransform.anchoredPosition = new Vector2(start + textWidth * .5f, 0);
            for (int i = 0; i < hintCircles.Count; i++)
                hintCircles[i].rectTransform.anchoredPosition = new Vector2(start + textWidth + 12 + settings.hintCircleSize * (i + .5f) + 8 * i, 0);
            // Rows below the hint follow its height.
            float extra = textHeight - settings.hintSize * 1.4f;
            foreach (var below in new[] { ModifiersHeading.rectTransform.parent as RectTransform, modifierRow })
                below.anchoredPosition = new Vector2(0, -(Top(below) + extra));
            Height = Top(modifierRow) + extra + modifierRow.sizeDelta.y;
            ((RectTransform)transform).sizeDelta = new Vector2(width, Height);
        }

        readonly Dictionary<RectTransform, float> tops = new Dictionary<RectTransform, float>();
        float Top(RectTransform box) => tops[box];

        TMP_Text Stat(int column, string label)
        {
            var rect = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(statsRow, false);
            rect.anchorMin = new Vector2(column / 3f, 0); rect.anchorMax = new Vector2((column + 1) / 3f, 1); rect.offsetMin = rect.offsetMax = Vector2.zero;
            float labelHeight = settings.statLabelSize * 1.5f;
            var value = Label("Value", rect, "", settings.statValueSize, textColor);
            value.rectTransform.offsetMin = new Vector2(0, labelHeight);
            var name = Label("Label", rect, label, settings.statLabelSize, settings.statLabelColor);
            name.rectTransform.anchorMax = new Vector2(1, 0); name.rectTransform.offsetMax = new Vector2(0, labelHeight);
            return value;
        }

        RectTransform ModifierItem(WorldModifierDefinition modifier)
        {
            var s = settings;
            var rect = new GameObject(modifier.displayName, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(modifierContent, false);
            rect.sizeDelta = new Vector2(s.modifierItemWidth, s.modifierIconSize + s.modifierNameSize * 2.6f);
            var icon = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>(); icon.rectTransform.SetParent(rect, false);
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = icon.rectTransform.pivot = new Vector2(.5f, 1);
            icon.rectTransform.sizeDelta = Vector2.one * s.modifierIconSize; icon.sprite = modifier.icon; icon.preserveAspect = true; icon.raycastTarget = false;
            var name = Label("Name", rect, modifier.displayName, s.modifierNameSize, textColor);
            name.rectTransform.anchorMax = new Vector2(1, 0); name.rectTransform.offsetMax = new Vector2(0, s.modifierNameSize * 2.6f);
            name.textWrappingMode = TextWrappingModes.Normal; name.alignment = TextAlignmentOptions.Top;
            return rect;
        }

        RectTransform Box(string name, Transform parent, float top, float height)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0, 1); rect.anchorMax = Vector2.one; rect.pivot = new Vector2(.5f, 1);
            rect.sizeDelta = new Vector2(0, height); rect.anchoredPosition = new Vector2(0, -top);
            tops[rect] = top;
            return rect;
        }

        TMP_Text Label(string name, Transform parent, string value, float size, Color color)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font; text.fontSize = size; text.text = value; text.color = color;
            text.alignment = TextAlignmentOptions.Center; text.textWrappingMode = TextWrappingModes.NoWrap; text.raycastTarget = false;
            return text;
        }
    }
}
