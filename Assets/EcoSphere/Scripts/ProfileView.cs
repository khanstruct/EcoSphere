using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EcoSphere
{
    // The Profiles screen, built from ProfileSettings with the title's shared look (TitleSettings). Along the top: each of the
    // device's profiles (its sphere and name), then a black New sphere. New opens the picker (Icons and Textures tabs, Cancel and
    // Apply in its heading); the New sphere shows the look as it is picked. Apply opens the naming window (a text field, Back
    // and Create); Create adds the profile, makes it current and puts a fresh New sphere to its right.
    public sealed class ProfileView : MonoBehaviour
    {
        public enum Mode { Browsing, Picking, Naming }
        public enum Tab { Icons, Textures }
        public sealed class Entry
        {
            public DeviceProfile profile;   // null for the New sphere
            public ProfileSphere sphere;
            public TMP_Text name;
            public Button button;
        }

        public Mode Current { get; private set; }
        public Tab ShownTab { get; private set; }
        public ProfileSettings Settings { get; private set; }
        public Camera View { get; private set; }
        // The row along the top, oldest profile first; the New sphere is last.
        public IReadOnlyList<Entry> Entries => entries;
        public Entry New => entries[entries.Count - 1];
        // The look being picked (a copy); empty while browsing.
        public ProfileLook Draft => draft.Copy();
        public RectTransform Picker { get; private set; }
        public RectTransform Naming { get; private set; }
        public Button CancelButton { get; private set; }
        public Button ApplyButton { get; private set; }
        public Button IconsTab { get; private set; }
        public Button TexturesTab { get; private set; }
        public Button BackButton { get; private set; }
        public Button CreateButton { get; private set; }
        public Button LeaveButton { get; private set; }
        public TMP_InputField NameField { get; private set; }
        // The shown tab's choices, by icon or texture id.
        public IReadOnlyDictionary<string, Button> Options => options;

        readonly List<Entry> entries = new List<Entry>();
        readonly Dictionary<string, Button> options = new Dictionary<string, Button>();
        readonly Dictionary<string, Image> optionBacks = new Dictionary<string, Image>();
        TitleSettings look;
        Canvas canvas;
        RectTransform safeRoot, heading, row, rowContent, window, grid;
        SpaceBackground backdrop;
        ProfileLook draft = new ProfileLook();
        Vector2 previousSize; Rect previousSafe;

        void Awake()
        {
            GameServices.Session.Phase = GamePhase.Profiles;
            Settings = ProfileSettings.Current; Settings.Validate();
            look = TitleSettings.Current;
            canvas = GetComponent<Canvas>();
            View = Camera.main;
            backdrop = new GameObject("Space backdrop").AddComponent<SpaceBackground>();
            backdrop.Initialize(View, look.starfield, look.twinkleStar);
            // The profile spheres are lit like the title's globe.
            var light = new GameObject("Profile light").AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = look.lightIntensity; light.transform.rotation = Quaternion.Euler(look.lightRotation);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = look.ambientLight;
            UIInput.EnsureEventSystem();
            safeRoot = Stretch("Safe Layout", transform);
            Build();
            BuildRow();
            GameServices.DeviceProfiles.Changed += BuildRow;
            Show(Mode.Browsing);
            Relayout();
        }

        void OnDestroy() => GameServices.DeviceProfiles.Changed -= BuildRow;

        void Update() { if (previousSize != new Vector2(Screen.width, Screen.height) || previousSafe != Screen.safeArea) Relayout(); }

        // ---- Building ----
        void Build()
        {
            heading = Text("Heading", safeRoot, Settings.heading, Settings.headingSize).rectTransform;
            heading.anchorMin = heading.anchorMax = heading.pivot = new Vector2(.5f, 1);

            // The row scrolls sideways once it outgrows the screen.
            row = Stretch("Profile Row", safeRoot); row.anchorMin = new Vector2(0, 1); row.anchorMax = Vector2.one; row.pivot = new Vector2(.5f, 1);
            row.gameObject.AddComponent<RectMask2D>();
            var scroll = row.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = true; scroll.vertical = false; scroll.movementType = ScrollRect.MovementType.Clamped;
            rowContent = new GameObject("Profiles", typeof(RectTransform)).GetComponent<RectTransform>(); rowContent.SetParent(row, false);
            rowContent.anchorMin = rowContent.anchorMax = rowContent.pivot = new Vector2(.5f, 1);
            var layout = rowContent.gameObject.AddComponent<HorizontalLayoutGroup>(); layout.spacing = Settings.entrySpacing;
            layout.childControlWidth = layout.childControlHeight = false; layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.UpperCenter;
            rowContent.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = rowContent; scroll.viewport = row;

            LeaveButton = CelestialButton(safeRoot, Settings.leaveLabel, Settings.footerButtonSize, GameServices.UI.ShowTitle);
            var leave = (RectTransform)LeaveButton.transform; leave.anchorMin = leave.anchorMax = leave.pivot = new Vector2(.5f, 0);

            window = Stretch("Profile Window", safeRoot); window.anchorMin = window.anchorMax = new Vector2(.5f, 1); window.pivot = new Vector2(.5f, 1);
            var fill = window.gameObject.AddComponent<Image>(); fill.sprite = UIShapes.RoundedPanel; fill.type = Image.Type.Sliced; fill.color = Settings.windowColor;
            var edge = window.gameObject.AddComponent<Outline>(); edge.effectColor = Settings.windowEdgeColor; edge.effectDistance = Vector2.one * 2;

            // The picker: Cancel, the heading and Apply across the top, then the tabs, then the tab's choices.
            Picker = Stretch("Picker", window);
            float bar = Settings.headingButtonSize.y, pad = 24;
            CancelButton = CelestialButton(Picker, Settings.cancelLabel, Settings.headingButtonSize, Cancel); Pin(CancelButton, new Vector2(0, 1), new Vector2(pad, -pad));
            ApplyButton = CelestialButton(Picker, Settings.applyLabel, Settings.headingButtonSize, Apply); Pin(ApplyButton, Vector2.one, new Vector2(-pad, -pad));
            var title = Text("Picker Heading", Picker, Settings.pickHeading, Settings.tabSize).rectTransform;
            title.anchorMin = new Vector2(0, 1); title.anchorMax = Vector2.one; title.pivot = new Vector2(.5f, 1);
            title.offsetMin = new Vector2(pad * 2 + Settings.headingButtonSize.x, -pad - bar); title.offsetMax = new Vector2(-pad * 2 - Settings.headingButtonSize.x, -pad);
            title.GetComponent<TMP_Text>().enableAutoSizing = true; title.GetComponent<TMP_Text>().fontSizeMin = Settings.tabSize * .5f;
            float tabTop = pad * 2 + bar, tabHeight = Settings.tabSize * 2.2f;
            IconsTab = TabButton(Settings.iconsTab, 0, tabTop, tabHeight, pad, () => ShowTab(Tab.Icons));
            TexturesTab = TabButton(Settings.texturesTab, 1, tabTop, tabHeight, pad, () => ShowTab(Tab.Textures));
            var choices = Stretch("Choices", Picker); choices.offsetMin = new Vector2(pad, pad); choices.offsetMax = new Vector2(-pad, -(tabTop + tabHeight + pad));
            choices.gameObject.AddComponent<RectMask2D>();
            var choiceScroll = choices.gameObject.AddComponent<ScrollRect>(); choiceScroll.horizontal = false; choiceScroll.movementType = ScrollRect.MovementType.Clamped;
            grid = new GameObject("Grid", typeof(RectTransform)).GetComponent<RectTransform>(); grid.SetParent(choices, false);
            grid.anchorMin = new Vector2(0, 1); grid.anchorMax = Vector2.one; grid.pivot = new Vector2(.5f, 1); grid.sizeDelta = Vector2.zero;
            var cells = grid.gameObject.AddComponent<GridLayoutGroup>(); cells.cellSize = Vector2.one * Settings.optionSize; cells.spacing = Vector2.one * Settings.optionSpacing;
            cells.childAlignment = TextAnchor.UpperCenter;
            grid.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            choiceScroll.content = grid; choiceScroll.viewport = choices;

            // The naming window: its heading, the name field, then Back and Create.
            Naming = Stretch("Naming", window);
            var nameHeading = Text("Naming Heading", Naming, Settings.nameHeading, Settings.tabSize).rectTransform;
            nameHeading.anchorMin = new Vector2(0, 1); nameHeading.anchorMax = Vector2.one; nameHeading.pivot = new Vector2(.5f, 1);
            nameHeading.offsetMin = new Vector2(pad, -pad - bar); nameHeading.offsetMax = new Vector2(-pad, -pad);
            NameField = InputField(Naming, new Vector2(0, -(pad * 2 + bar)), pad);
            BackButton = CelestialButton(Naming, Settings.backLabel, Settings.headingButtonSize, Back);
            CreateButton = CelestialButton(Naming, Settings.createLabel, Settings.headingButtonSize, Create);
            float buttonsTop = -(pad * 3 + bar + Settings.fieldSize * 2.2f);
            Pin(BackButton, new Vector2(.5f, 1), new Vector2(-(Settings.headingButtonSize.x * .5f + pad), buttonsTop));
            Pin(CreateButton, new Vector2(.5f, 1), new Vector2(Settings.headingButtonSize.x * .5f + pad, buttonsTop));
            NameField.onValueChanged.AddListener(_ => RefreshButtons());
        }

        // One profile per entry, oldest first, then New.
        void BuildRow()
        {
            // Hidden at once so the layout skips them this frame; destroyed at its end.
            foreach (Transform child in rowContent) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            entries.Clear();
            foreach (var profile in GameServices.DeviceProfiles.Profiles) entries.Add(MakeEntry(profile));
            entries.Add(MakeEntry(null));
            if (Current == Mode.Picking || Current == Mode.Naming) New.sphere.Show(draft);
            RefreshButtons();
        }

        Entry MakeEntry(DeviceProfile profile)
        {
            float nameHeight = Settings.nameSize * 1.6f;
            var rect = new GameObject(profile != null ? "Profile " + profile.name : "New Profile", typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(rowContent, false); rect.sizeDelta = new Vector2(Settings.sphereSize, Settings.sphereSize + nameHeight);
            var entry = new Entry { profile = profile };
            entry.sphere = ProfileSphere.Create(rect, Settings.sphereSize, Settings.emptySphereColor, profile != null ? "" : Settings.newLabel, look.font, Settings.newSize, look.textColor);
            var sphereRect = (RectTransform)entry.sphere.transform; sphereRect.anchorMin = sphereRect.anchorMax = sphereRect.pivot = new Vector2(.5f, 1);
            sphereRect.anchoredPosition = Vector2.zero;
            if (profile != null) entry.sphere.Show(profile.look);
            // The New sphere's black disc gets a faint rim so it reads against the starfield.
            else { var rim = entry.sphere.Disc.gameObject.AddComponent<Outline>(); rim.effectColor = new Color(1, 1, 1, .35f); rim.effectDistance = Vector2.one * 2; }
            entry.name = Text("Name", rect, profile != null ? profile.name : "", Settings.nameSize);
            var nameRect = entry.name.rectTransform; nameRect.anchorMin = new Vector2(0, 0); nameRect.anchorMax = new Vector2(1, 0); nameRect.pivot = new Vector2(.5f, 0);
            nameRect.sizeDelta = new Vector2(Settings.entrySpacing, nameHeight); nameRect.anchoredPosition = Vector2.zero;
            entry.name.enableAutoSizing = true; entry.name.fontSizeMin = Settings.nameSize * .5f; entry.name.fontSizeMax = Settings.nameSize;
            if (profile != null && profile == GameServices.DeviceProfiles.Current) entry.name.color = Settings.selectedColor;
            entry.button = entry.sphere.gameObject.AddComponent<Button>(); entry.button.targetGraphic = entry.sphere.GetComponent<Image>();
            ButtonClickSound.Attach(entry.button); entry.button.interactable = Current == Mode.Browsing;
            if (profile != null) { string id = profile.id; entry.button.onClick.AddListener(() => GameServices.DeviceProfiles.Select(id)); }
            else entry.button.onClick.AddListener(StartNew);
            return entry;
        }

        // The shown tab's choices: icons as they are, textures as round swatches.
        void ShowTab(Tab tab)
        {
            ShownTab = tab;
            foreach (Transform child in grid) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            options.Clear(); optionBacks.Clear();
            if (tab == Tab.Icons) foreach (var icon in Settings.icons) AddOption(icon.id, icon.sprite, null);
            else foreach (var texture in Settings.textures) AddOption(texture.id, null, texture.texture);
            SetTabLook(IconsTab, tab == Tab.Icons); SetTabLook(TexturesTab, tab == Tab.Textures);
            RefreshOptions();
        }

        void AddOption(string id, Sprite sprite, Texture2D texture)
        {
            var rect = new GameObject("Option " + id, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(grid, false);
            var back = rect.gameObject.AddComponent<Image>(); back.sprite = UIShapes.Circle;
            float inner = Settings.optionSize * .8f;
            if (sprite)
            {
                var image = Centered("Icon", rect, inner).gameObject.AddComponent<Image>(); image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
            }
            else
            {
                // A round window onto the texture's middle, as much of it as a sphere shows at once.
                var mask = Centered("Swatch", rect, inner).gameObject.AddComponent<Image>(); mask.sprite = UIShapes.Circle; mask.raycastTarget = false;
                mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                var swatch = Stretch("Texture", mask.transform).gameObject.AddComponent<RawImage>(); swatch.texture = texture; swatch.raycastTarget = false;
                swatch.uvRect = new Rect(.25f, 0, .5f, 1);
            }
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = back;
            ButtonClickSound.Attach(button);
            var shown = ShownTab;
            button.onClick.AddListener(() => Pick(shown, id));
            options[id] = button; optionBacks[id] = back;
        }

        // ---- Flow ----
        void StartNew()
        {
            if (Current != Mode.Browsing) return;
            draft = new ProfileLook();
            Show(Mode.Picking); ShowTab(Tab.Icons);
        }

        void Pick(Tab tab, string id)
        {
            if (tab == Tab.Icons) draft.iconId = id; else draft.textureId = id;
            New.sphere.Show(draft); RefreshOptions(); RefreshButtons();
        }

        void Cancel() { draft = new ProfileLook(); New.sphere.Show(null); Show(Mode.Browsing); }
        void Apply() { if (!Settings.Resolves(draft)) return; NameField.text = ""; Show(Mode.Naming); }
        void Back() { Show(Mode.Picking); ShowTab(ShownTab); }
        void Create()
        {
            if (!DeviceProfileService.CanCreate(NameField.text, draft, Settings)) return;
            var made = draft; draft = new ProfileLook();
            Show(Mode.Browsing);
            GameServices.DeviceProfiles.Create(NameField.text, made);   // Changed rebuilds the row with a fresh New sphere
        }

        void Show(Mode mode)
        {
            Current = mode;
            window.gameObject.SetActive(mode != Mode.Browsing);
            Picker.gameObject.SetActive(mode == Mode.Picking);
            Naming.gameObject.SetActive(mode == Mode.Naming);
            LeaveButton.gameObject.SetActive(mode == Mode.Browsing);
            foreach (var entry in entries) entry.button.interactable = mode == Mode.Browsing;
            if (mode == Mode.Browsing) New.sphere.Show(null);
            if (mode == Mode.Naming)
            {
                // Focusing the field brings up the device keyboard on touchscreens.
                EventSystem.current.SetSelectedGameObject(NameField.gameObject);
                NameField.ActivateInputField();
            }
            RefreshButtons();
        }

        void RefreshButtons()
        {
            if (ApplyButton) ApplyButton.interactable = Settings.Resolves(draft);
            if (CreateButton) CreateButton.interactable = DeviceProfileService.CanCreate(NameField.text, draft, Settings);
        }

        void RefreshOptions()
        {
            string chosen = ShownTab == Tab.Icons ? draft.iconId : draft.textureId;
            foreach (var pair in optionBacks) pair.Value.color = pair.Key == chosen ? Settings.selectedColor : Settings.tabColor;
        }

        // ---- Layout ----
        public void Relayout(Camera capture = null)
        {
            previousSize = new Vector2(Screen.width, Screen.height); previousSafe = Screen.safeArea;
            var metrics = ScreenLayout.Apply(canvas, safeRoot, capture);
            float headingHeight = Settings.headingSize * 1.4f, rowHeight = Settings.sphereSize + Settings.nameSize * 1.6f;
            heading.sizeDelta = new Vector2(metrics.width, headingHeight); heading.anchoredPosition = new Vector2(0, -Settings.top);
            float rowTop = Settings.top + headingHeight + 8;
            row.sizeDelta = new Vector2(0, rowHeight); row.anchoredPosition = new Vector2(0, -rowTop);
            ((RectTransform)LeaveButton.transform).anchoredPosition = new Vector2(0, Settings.bottomMargin);
            float windowTop = rowTop + rowHeight + 20, room = metrics.height - windowTop - Settings.bottomMargin;
            window.sizeDelta = new Vector2(Mathf.Min(Settings.windowSize.x, metrics.width - 48), Mathf.Min(Settings.windowSize.y, room));
            window.anchoredPosition = new Vector2(0, -windowTop);
            backdrop.RefreshLayout();
        }

        // ---- Pieces ----
        Button TabButton(string label, int index, float top, float height, float pad, Action chosen)
        {
            var rect = Stretch(label + " Tab", Picker);
            rect.anchorMin = new Vector2(index * .5f, 1); rect.anchorMax = new Vector2(index * .5f + .5f, 1); rect.pivot = new Vector2(.5f, 1);
            rect.offsetMin = new Vector2(index == 0 ? pad : pad * .5f, -top - height); rect.offsetMax = new Vector2(index == 0 ? -pad * .5f : -pad, -top);
            var back = rect.gameObject.AddComponent<Image>(); back.sprite = UIShapes.RoundedPanel; back.type = Image.Type.Sliced;
            var text = Text("Label", rect, label, Settings.tabSize); Fill(text.rectTransform);
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = back; ButtonClickSound.Attach(button);
            button.onClick.AddListener(() => chosen());
            return button;
        }

        void SetTabLook(Button tab, bool selected) => ((Image)tab.targetGraphic).color = selected ? Settings.selectedColor : Settings.tabColor;

        Button CelestialButton(Transform parent, string label, Vector2 size, Action clicked)
        {
            var made = Instantiate(look.buttonPrefab, parent); made.name = label + " Button";
            made.GetComponent<CelestialButton>().label.text = label;
            ((RectTransform)made.transform).sizeDelta = size;
            var button = made.GetComponent<Button>(); button.onClick.AddListener(() => clicked());
            return button;
        }

        static void Pin(Button button, Vector2 corner, Vector2 position)
        {
            var rect = (RectTransform)button.transform; rect.anchorMin = rect.anchorMax = rect.pivot = corner; rect.anchoredPosition = position;
            if (corner.x == .5f) rect.pivot = new Vector2(.5f, 1);
        }

        // A single-line name field. TMP_InputField opens the touchscreen keyboard when it is focused.
        TMP_InputField InputField(Transform parent, Vector2 position, float pad)
        {
            var holder = new GameObject("Name Field", typeof(RectTransform)); holder.SetActive(false);
            var rect = holder.GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0, 1); rect.anchorMax = Vector2.one; rect.pivot = new Vector2(.5f, 1);
            rect.offsetMin = new Vector2(pad * 2, position.y - Settings.fieldSize * 2.2f); rect.offsetMax = new Vector2(-pad * 2, position.y);
            var back = holder.AddComponent<Image>(); back.sprite = UIShapes.RoundedPanel; back.type = Image.Type.Sliced; back.color = new Color(1, 1, 1, .12f);
            var area = Stretch("Text Area", rect); area.offsetMin = new Vector2(20, 6); area.offsetMax = new Vector2(-20, -6);
            area.gameObject.AddComponent<RectMask2D>();
            var placeholder = Text("Placeholder", area, Settings.namePlaceholder, Settings.fieldSize); Fill(placeholder.rectTransform);
            placeholder.color = new Color(look.textColor.r, look.textColor.g, look.textColor.b, .4f);
            var text = Text("Text", area, "", Settings.fieldSize); Fill(text.rectTransform);
            var field = holder.AddComponent<TMP_InputField>();
            field.textViewport = area; field.textComponent = text; field.placeholder = placeholder; field.targetGraphic = back;
            field.fontAsset = look.font; field.pointSize = Settings.fieldSize; field.characterLimit = Settings.maxNameLength;
            field.lineType = TMP_InputField.LineType.SingleLine; field.contentType = TMP_InputField.ContentType.Standard;
            field.keyboardType = TouchScreenKeyboardType.Default; field.shouldHideSoftKeyboard = false; field.shouldHideMobileInput = false;
            field.caretColor = look.textColor; field.customCaretColor = true;
            holder.SetActive(true);
            return field;
        }

        TMP_Text Text(string name, Transform parent, string value, float size)
        {
            var rect = Stretch(name, parent);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = look.font; text.fontSize = size; text.text = value; text.color = look.textColor;
            text.alignment = TextAlignmentOptions.Center; text.textWrappingMode = TextWrappingModes.NoWrap; text.raycastTarget = false;
            return text;
        }

        static void Fill(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }

        static RectTransform Centered(string name, Transform parent, float size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f; rect.sizeDelta = Vector2.one * size;
            return rect;
        }

        static RectTransform Stretch(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); Fill(rect);
            return rect;
        }
    }
}
