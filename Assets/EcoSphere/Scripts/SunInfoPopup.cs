using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // How a sun type affects its system, built entirely from its SunTypeDefinition (SunInfo plus the sun's own modifier rules).
    // Shared by the Galaxy map and the System screen. Only unlocked modifiers are listed; sections with nothing to say are
    // left out.
    [RequireComponent(typeof(Canvas), typeof(GraphicRaycaster))]
    public sealed class SunInfoPopup : MonoBehaviour
    {
        public static SunInfoPopup Current { get; private set; }
        public SunTypeDefinition Sun { get; private set; }
        public bool IsOpen => this && gameObject.activeSelf;
        public Button CloseButton { get; private set; }
        public Button OutsideButton { get; private set; }
        // The section headings shown, in order (for checks).
        public IReadOnlyList<string> Sections => sections;
        public string Flavor { get; private set; }
        // The modifier ids listed, in order (for checks).
        public IReadOnlyList<string> ListedModifiers => modifierIds;
        readonly List<string> modifierIds = new List<string>();
        readonly List<string> sections = new List<string>();
        Canvas canvas;
        RectTransform root, box, content;
        GalaxySettings settings;

        public SunStructureDefinition Structure { get; private set; }
        // A structure around the star (a Dyson Sphere) takes over the popup: its name over the star's, its own flavor, trait and
        // modifier rules, plus whatever the star itself never allows.
        public static SunInfoPopup Open(SunTypeDefinition sun, SunStructureDefinition structure = null)
        {
            if (!Current)
            {
                Current = new GameObject("Sun info popup", typeof(Canvas), typeof(GraphicRaycaster)).AddComponent<SunInfoPopup>();
                Current.Build();
            }
            Current.Show(sun, structure);
            return Current;
        }

        public static void CloseCurrent() { if (Current) Current.Close(); }

        void Build()
        {
            settings = GalaxySettings.Current; settings.Validate();
            canvas = GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 1100;
            root = Rect("Sun info layout", transform);
            // Tapping the shield (outside the box, which is its sibling) closes the popup.
            var shield = Rect("Sun info input shield", root).gameObject.AddComponent<Image>(); shield.color = new Color(0, .008f, .02f, .6f);
            var outside = shield.gameObject.AddComponent<Button>(); outside.transition = Selectable.Transition.None; outside.onClick.AddListener(Close);
            OutsideButton = outside;
            box = Rect("Sun info frame", root);
            var fill = Rect("Rounded interior", box).gameObject.AddComponent<Image>();
            fill.sprite = UIShapes.RoundedPanel; fill.type = Image.Type.Sliced; fill.color = new Color(.015f, .025f, .045f, .98f);
            fill.raycastTarget = true;   // taps on the box land here, not on the shield behind it
            var border = Rect("Frame artwork", box).gameObject.AddComponent<Image>();
            border.sprite = settings.popupFrame; border.type = Image.Type.Sliced; border.pixelsPerUnitMultiplier = 2; border.raycastTarget = false;
            content = Rect("Sun info content", box);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperLeft; layout.spacing = 10;
            layout.childControlWidth = layout.childControlHeight = true; layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            var button = Instantiate(settings.popupButtonPrefab, box); button.name = "Sun info close";
            button.GetComponent<CelestialButton>().label.text = settings.closeLabel;
            CloseButton = button.GetComponent<Button>(); CloseButton.onClick.AddListener(Close);
        }

        void Show(SunTypeDefinition sun, SunStructureDefinition structure)
        {
            Sun = sun; Structure = structure; sections.Clear(); modifierIds.Clear();
            foreach (Transform child in content) Destroy(child.gameObject);
            content.DetachChildren();
            var info = structure != null ? structure.info : sun.info;
            Text(structure != null ? structure.displayName : sun.displayName, 40, FontStyles.Normal, TextAlignmentOptions.Center, new Color(1, .9f, .62f));
            if (structure != null) Text("around a " + sun.displayName, 24, FontStyles.Normal, TextAlignmentOptions.Center, new Color(.86f, .88f, .95f));
            Flavor = info.flavor;
            if (!string.IsNullOrWhiteSpace(info.flavor)) Text(info.flavor, 25, FontStyles.Italic, TextAlignmentOptions.Center, new Color(.86f, .88f, .95f));
            // Certainties first, then tendencies.
            if (!string.IsNullOrWhiteSpace(info.always)) { Heading(settings.alwaysHeading); Text(info.always, 26, FontStyles.Normal, TextAlignmentOptions.Left, Color.white); }
            // A boss level takes only the boss's own rules unless it allows level modifiers, so a Never list would mislead there.
            var boss = WorldCatalog.Current.BossWithSun(sun);
            var never = boss && !boss.levelModifiers ? new List<WorldModifierDefinition>() : sun.NeverModifiers(WorldCatalog.Current);
            if (structure != null) foreach (var modifier in structure.info.never) if (modifier && modifier.HasGameplay && !never.Contains(modifier)) never.Add(modifier);
            Modifiers(settings.neverHeading, never);
            Modifiers(settings.oftenHeading, info.often);
            Modifiers(settings.rarelyHeading, info.rarely);
            gameObject.SetActive(true);
            Layout();
        }

        void Modifiers(string heading, List<WorldModifierDefinition> modifiers)
        {
            // Only modifiers the player has unlocked (the shared ownership rule: gameplay exists and its anomaly is owned).
            var profile = GameServices.Profile.Active;
            var shown = modifiers.FindAll(modifier => modifier && modifier.IsAvailableTo(profile));
            if (shown.Count == 0) return;
            Heading(heading);
            foreach (var modifier in shown)
            {
                modifierIds.Add(modifier.id);
                var row = Rect(modifier.id, content);
                var group = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                group.spacing = 14; group.childAlignment = TextAnchor.MiddleLeft;
                group.childControlWidth = group.childControlHeight = true; group.childForceExpandWidth = group.childForceExpandHeight = false;
                if (modifier.icon)
                {
                    var icon = Rect("Icon", row).gameObject.AddComponent<Image>();
                    icon.sprite = modifier.icon; icon.preserveAspect = true; icon.raycastTarget = false;
                    var size = icon.gameObject.AddComponent<LayoutElement>(); size.preferredWidth = size.preferredHeight = settings.modifierIconSize;
                }
                var name = Label(modifier.displayName, 26, FontStyles.Normal, TextAlignmentOptions.Left, Color.white, row);
                name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }
        }

        void Heading(string heading) { sections.Add(heading); Text(heading.ToUpperInvariant(), 24, FontStyles.Bold, TextAlignmentOptions.Left, new Color(1, .79f, .36f)); }
        void Text(string value, float size, FontStyles style, TextAlignmentOptions alignment, Color color) => Label(value, size, style, alignment, color, content);

        TMP_Text Label(string value, float size, FontStyles style, TextAlignmentOptions alignment, Color color, Transform parent)
        {
            var text = Rect("Text", parent).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = settings.font; text.fontSize = size; text.fontStyle = style; text.alignment = alignment; text.color = color;
            text.text = value; text.raycastTarget = false; text.textWrappingMode = TextWrappingModes.Normal;
            return text;
        }

        void LateUpdate() => Layout();
        public void Layout(Camera capture = null)
        {
            var metrics = ScreenLayout.Apply(canvas, root, capture);
            float width = Mathf.Min(680, metrics.width - 48);
            const float padding = 70, buttonSpace = 150;
            content.anchorMin = content.anchorMax = new Vector2(.5f, 1); content.pivot = new Vector2(.5f, 1);
            content.sizeDelta = new Vector2(width - padding * 2, 0);
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            float height = Mathf.Min(metrics.height - 48, LayoutUtility.GetPreferredHeight(content) + padding * 2 + buttonSpace);
            ScreenLayout.Place(box, new Vector2(width, height), Vector2.zero);
            content.anchoredPosition = new Vector2(0, -padding);
            content.sizeDelta = new Vector2(width - padding * 2, LayoutUtility.GetPreferredHeight(content));
            ((RectTransform)box.Find("Rounded interior")).sizeDelta = -Vector2.one * 60;   // stretched: inset 30 on each side
            var close = (RectTransform)CloseButton.transform;
            ScreenLayout.Place(close, new Vector2(300, 110), new Vector2(0, -height * .5f + 85));
        }

        public void Close() { if (this) gameObject.SetActive(false); }

        static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        void OnDestroy() { if (Current == this) Current = null; }
    }
}
