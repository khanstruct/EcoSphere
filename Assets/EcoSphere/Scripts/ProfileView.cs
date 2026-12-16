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
    // and Create, which Enter in the field also presses); Create adds the profile, makes it current and puts a fresh New sphere to its right, until the device holds
    // ProfileSettings.maxProfiles. Below the row: the current profile's stats (ProfileStatsPanel). Back sits lower left and
    // Delete Profile lower right; deleting asks for the profile's exact name, then for a final confirmation.
    public sealed class ProfileView : MonoBehaviour
    {
        public enum Mode { Browsing, Picking, Naming, DeletingName, ConfirmingDelete }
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
        // The row along the top, oldest profile first; the New sphere is last, while another profile fits.
        public IReadOnlyList<Entry> Entries => entries;
        public Entry New => entries.Count > 0 && entries[entries.Count - 1].profile == null ? entries[entries.Count - 1] : null;
        // The current profile's stats (hidden without one, and while a window is open).
        public ProfileStatsPanel Stats { get; private set; }
        public Button DeleteButton { get; private set; }
        public RectTransform DeletePrompt { get; private set; }
        public RectTransform DeleteConfirm { get; private set; }
        public TMP_Text DeletePromptHeading { get; private set; }
        public TMP_Text DeleteConfirmHeading { get; private set; }
        public TMP_InputField DeleteNameField { get; private set; }
        public Button DeleteCancelButton { get; private set; }
        public Button DeleteContinueButton { get; private set; }
        public Button ConfirmCancelButton { get; private set; }
        public Button ConfirmDeleteButton { get; private set; }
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
        // Each prompt page's height, so its window fits it (the picker takes the full window).
        readonly Dictionary<RectTransform, float> pageHeights = new Dictionary<RectTransform, float>();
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
            GameServices.Profile.Changed += ShowStats;
            Show(Mode.Browsing);   // lays the screen out
        }

        void OnDestroy() { GameServices.DeviceProfiles.Changed -= BuildRow; GameServices.Profile.Changed -= ShowStats; }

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

            Stats = ProfileStatsPanel.Create(safeRoot, Settings, look.font, look.textColor);

            // Back lower left, Delete Profile lower right.
            LeaveButton = CelestialButton(safeRoot, Settings.leaveLabel, Settings.footerButtonSize, GameServices.UI.ShowTitle);
            var leave = (RectTransform)LeaveButton.transform; leave.anchorMin = leave.anchorMax = leave.pivot = Vector2.zero;
            DeleteButton = CelestialButton(safeRoot, Settings.deleteLabel, Settings.footerButtonSize, StartDelete);
            var delete = (RectTransform)DeleteButton.transform; delete.anchorMin = delete.anchorMax = delete.pivot = Vector2.right;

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
            Naming = Prompt("Naming", Settings.nameHeading, true, Settings.backLabel, Back, Settings.createLabel, Create, out _, out var nameField, out var back, out var create);
            NameField = nameField; BackButton = back; CreateButton = create;
            // Deleting: the profile's exact name first (Cancel, Continue), then a last confirmation (Cancel, Delete).
            DeletePrompt = Prompt("Delete Prompt", "", true, Settings.cancelLabel, CancelDelete, Settings.continueLabel, ContinueDelete,
                out var deleteHeading, out var deleteField, out var deleteCancel, out var deleteContinue);
            DeletePromptHeading = deleteHeading; DeleteNameField = deleteField; DeleteCancelButton = deleteCancel; DeleteContinueButton = deleteContinue;
            DeleteNameField.placeholder.GetComponent<TMP_Text>().text = "";
            DeleteConfirm = Prompt("Delete Confirmation", "", false, Settings.cancelLabel, CancelDelete, Settings.deleteConfirmLabel, Delete,
                out var confirmHeading, out _, out var confirmCancel, out var confirmDelete);
            DeleteConfirmHeading = confirmHeading; ConfirmCancelButton = confirmCancel; ConfirmDeleteButton = confirmDelete;
        }

        // A window page: its heading (wrapping onto two lines), an optional text field, then two buttons side by side.
        RectTransform Prompt(string name, string headingText, bool withField, string left, Action leftClicked, string right, Action rightClicked,
            out TMP_Text pageHeading, out TMP_InputField field, out Button leftButton, out Button rightButton)
        {
            var page = Stretch(name, window);
            float bar = Settings.headingButtonSize.y, pad = 24, headingHeight = bar * 1.4f;
            pageHeading = Text(name + " Heading", page, headingText, Settings.tabSize);
            var headingRect = pageHeading.rectTransform; headingRect.anchorMin = new Vector2(0, 1); headingRect.anchorMax = Vector2.one; headingRect.pivot = new Vector2(.5f, 1);
            headingRect.offsetMin = new Vector2(pad, -pad - headingHeight); headingRect.offsetMax = new Vector2(-pad, -pad);
            pageHeading.textWrappingMode = TextWrappingModes.Normal; pageHeading.enableAutoSizing = true; pageHeading.fontSizeMin = Settings.tabSize * .6f; pageHeading.fontSizeMax = Settings.tabSize;
            float top = pad * 2 + headingHeight;
            field = null;
            if (withField) { field = InputField(page, new Vector2(0, -top), pad); field.onValueChanged.AddListener(_ => RefreshButtons()); top += Settings.fieldSize * 2.2f + pad; }
            leftButton = CelestialButton(page, left, Settings.headingButtonSize, leftClicked);
            rightButton = CelestialButton(page, right, Settings.headingButtonSize, rightClicked);
            Pin(leftButton, new Vector2(.5f, 1), new Vector2(-(Settings.headingButtonSize.x * .5f + pad), -top));
            Pin(rightButton, new Vector2(.5f, 1), new Vector2(Settings.headingButtonSize.x * .5f + pad, -top));
            // Enter in the field presses the page's forward button (Create, Continue).
            if (field) UIInput.SubmitPresses(field, rightButton);
            pageHeights[page] = top + Settings.headingButtonSize.y + pad * 1.5f;
            return page;
        }

        // One profile per entry, oldest first, then New.
        void BuildRow()
        {
            // Hidden at once so the layout skips them this frame; destroyed at its end.
            foreach (Transform child in rowContent) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            entries.Clear();
            foreach (var profile in GameServices.DeviceProfiles.Profiles) entries.Add(MakeEntry(profile));
            if (GameServices.DeviceProfiles.CanAdd) entries.Add(MakeEntry(null));
            if ((Current == Mode.Picking || Current == Mode.Naming) && New != null) New.sphere.Show(draft);
            ShowStats(); RefreshButtons();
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
            if (Current != Mode.Browsing || !GameServices.DeviceProfiles.CanAdd) return;
            draft = new ProfileLook();
            Show(Mode.Picking); ShowTab(Tab.Icons);
        }

        void Pick(Tab tab, string id)
        {
            if (tab == Tab.Icons) draft.iconId = id; else draft.textureId = id;
            New?.sphere.Show(draft); RefreshOptions(); RefreshButtons();
        }

        void Cancel() { draft = new ProfileLook(); Show(Mode.Browsing); }
        void Apply() { if (!Settings.Resolves(draft)) return; NameField.text = ""; Show(Mode.Naming); }
        void Back() { Show(Mode.Picking); ShowTab(ShownTab); }
        void Create()
        {
            if (!DeviceProfileService.CanCreate(NameField.text, draft, Settings)) return;
            var made = draft; draft = new ProfileLook();
            Show(Mode.Browsing);
            GameServices.DeviceProfiles.Create(NameField.text, made);   // Changed rebuilds the row with a fresh New sphere
        }

        // Deleting the current profile: its exact name, then a last confirmation.
        void StartDelete()
        {
            var profile = GameServices.DeviceProfiles.Current;
            if (Current != Mode.Browsing || profile == null) return;
            DeletePromptHeading.text = string.Format(Settings.deleteNameHeading, profile.name);
            DeleteNameField.text = "";
            Show(Mode.DeletingName);
        }
        void ContinueDelete()
        {
            var profile = GameServices.DeviceProfiles.Current;
            if (!DeviceProfileService.NameMatches(profile, DeleteNameField.text)) return;
            DeleteConfirmHeading.text = string.Format(Settings.deleteConfirmHeading, profile.name);
            Show(Mode.ConfirmingDelete);
        }
        void CancelDelete() => Show(Mode.Browsing);
        void Delete()
        {
            var profile = GameServices.DeviceProfiles.Current;
            if (Current != Mode.ConfirmingDelete || profile == null) return;
            Show(Mode.Browsing);
            GameServices.DeviceProfiles.Delete(profile.id);   // Changed rebuilds the row and the stats
        }

        void Show(Mode mode)
        {
            Current = mode;
            window.gameObject.SetActive(mode != Mode.Browsing);
            Picker.gameObject.SetActive(mode == Mode.Picking);
            Naming.gameObject.SetActive(mode == Mode.Naming);
            DeletePrompt.gameObject.SetActive(mode == Mode.DeletingName);
            DeleteConfirm.gameObject.SetActive(mode == Mode.ConfirmingDelete);
            foreach (var entry in entries) entry.button.interactable = mode == Mode.Browsing;
            if (mode == Mode.Browsing && New != null) New.sphere.Show(null);
            // Focusing a text field brings up the device keyboard on touchscreens.
            var field = mode == Mode.Naming ? NameField : mode == Mode.DeletingName ? DeleteNameField : null;
            if (field) { EventSystem.current.SetSelectedGameObject(field.gameObject); field.ActivateInputField(); }
            RefreshVisibility(); RefreshButtons();
            if (backdrop) Relayout();
        }

        // The current profile's stats, whenever the profiles or the played progress change.
        void ShowStats()
        {
            var current = GameServices.DeviceProfiles.Current;
            if (current != null) Stats.Show(GameServices.DeviceProfiles.Progress(current));
            RefreshVisibility();
        }

        // The stats and the footer show only while browsing; the stats and Delete Profile need a current profile.
        void RefreshVisibility()
        {
            bool browsing = Current == Mode.Browsing, chosen = GameServices.DeviceProfiles.Current != null;
            Stats.gameObject.SetActive(browsing && chosen);
            LeaveButton.gameObject.SetActive(browsing);
            DeleteButton.gameObject.SetActive(browsing); DeleteButton.interactable = chosen;
        }

        void RefreshButtons()
        {
            if (ApplyButton) ApplyButton.interactable = Settings.Resolves(draft);
            if (CreateButton) CreateButton.interactable = DeviceProfileService.CanCreate(NameField.text, draft, Settings);
            if (DeleteContinueButton) DeleteContinueButton.interactable = DeviceProfileService.NameMatches(GameServices.DeviceProfiles.Current, DeleteNameField.text);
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
            float side = Mathf.Max(Settings.bottomMargin, 24);
            ((RectTransform)LeaveButton.transform).anchoredPosition = new Vector2(side, Settings.bottomMargin);
            ((RectTransform)DeleteButton.transform).anchoredPosition = new Vector2(-side, Settings.bottomMargin);
            float windowTop = rowTop + rowHeight + 20, room = metrics.height - windowTop - Settings.bottomMargin;
            Stats.Fit(Mathf.Min(Settings.statsWidth, metrics.width - 48));
            ((RectTransform)Stats.transform).anchoredPosition = new Vector2(0, -windowTop);
            float height = Settings.windowSize.y;
            foreach (var page in pageHeights) if (page.Key.gameObject.activeSelf) height = page.Value;
            window.sizeDelta = new Vector2(Mathf.Min(Settings.windowSize.x, metrics.width - 48), Mathf.Min(height, room));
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
