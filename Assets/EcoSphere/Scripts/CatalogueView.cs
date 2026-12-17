using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // The recipe Catalogue (the System screen's Collection button), built from CatalogueSettings with the title's shared look.
    // Along the top: "Total Recipes: found/all" on the left and, right-justified, the world rating star with the stars earned
    // toward the next hint (RecipeHints), captioned "Until next hint". Below that, the Hide Completed and Hide Unknown
    // checkboxes side by side (the gold box, empty or ticked; Hide Unknown hides recipes with no part revealed), then a scrolling
    // list with one row per recipe: ingredient + ingredient = result. A revealed part is its sphere,
    // turning as it does in setup (SpherePreview); a hidden sphere is a light gray circle with a white question mark, and a hidden
    // non-sphere (a flat badge, such as an anomaly) is a light gray silhouette of its icon under the question mark. Hints reveal
    // single parts. Anomalies and upgrades (pair unlocks) are listed too: hidden, their image's silhouette; revealed, the image.
    // A discovered recipe shows every part and moves to the top of the list. Back returns to the System screen.
    public sealed class CatalogueView : MonoBehaviour
    {
        public sealed class Row
        {
            public CatalogueRecipe recipe;
            public bool discovered;
            public RectTransform rect;
            // Each part's revealed state as shown, in RecipeHints.Parts order.
            public bool[] revealed = new bool[3];
            // The hidden-part question marks, by part (null while revealed).
            public TMP_Text[] unknown = new TMP_Text[3];
        }

        public CatalogueSettings Settings { get; private set; }
        public TMP_Text TotalText { get; private set; }
        public TMP_Text StarText { get; private set; }
        public TMP_Text StarCaption { get; private set; }
        public Image StarIcon { get; private set; }
        public Toggle HideCompleted { get; private set; }
        public Toggle HideUnknown { get; private set; }
        public Button BackButton { get; private set; }
        public ScrollRect RecipeList { get; private set; }
        public TMP_Text EmptyMessage { get; private set; }
        // Every recipe's row, in list order: discovered first, then the rest in recipe-book order.
        public IReadOnlyList<Row> Rows => rows;
        // Whether Hide Completed is ticked; kept while the game runs, so the screen reopens as it was left.
        public static bool HidesCompleted { get; private set; }
        // Whether Hide Unknown is ticked (hides recipes with no part revealed); kept the same way.
        public static bool HidesUnknown { get; private set; }
        // A recipe is unknown while none of its parts is revealed (no hint has reached it and it is undiscovered).
        public static bool IsUnknown(Row row) => System.Array.IndexOf(row.revealed, true) < 0;

        readonly List<Row> rows = new List<Row>();
        TitleSettings look;
        Canvas canvas;
        RectTransform safeRoot, header, content;
        // The checkbox rows, left to right.
        readonly List<RectTransform> checkboxes = new List<RectTransform>();
        SpaceBackground backdrop;
        Material silhouette, orb;
        // One turning sphere per definition shown, rendered once and shared by every row that shows it (a preview renders its own
        // offscreen stage, so one per part would cost a camera each). Rows' images take the shared render once it exists.
        readonly Dictionary<SphereDefinition, RawImage> sharedSpheres = new Dictionary<SphereDefinition, RawImage>();
        readonly List<(RawImage shown, RawImage source)> sphereImages = new List<(RawImage, RawImage)>();
        RectTransform sphereStage;
        Vector2 previousSize; Rect previousSafe;

        PlayerProfile Profile => GameServices.Profile.Active;

        void Awake()
        {
            GameServices.Session.Phase = GamePhase.Catalogue;
            Settings = CatalogueSettings.Current; Settings.Validate();
            look = TitleSettings.Current;
            canvas = GetComponent<Canvas>();
            backdrop = new GameObject("Space backdrop").AddComponent<SpaceBackground>();
            backdrop.Initialize(Camera.main, look.starfield, look.twinkleStar);
            // The turning spheres are lit like setup's (LevelPrepView): without a light they show only ambient and look washed out.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.48f, .5f, .6f);
            var light = new GameObject("Sphere light").AddComponent<Light>(); light.type = LightType.Directional;
            light.intensity = 1.35f; light.transform.rotation = Quaternion.Euler(35, -30, 0);
            silhouette = new Material(Settings.silhouetteMaterial) { name = "Catalogue silhouette" };
            silhouette.SetFloat("_Whiten", 1); silhouette.SetFloat("_Glow", 0);
            // Elements without a namesake sphere: the Discovery Sphere material's shaded orb in the element's colour (as on Results).
            orb = new Material(Settings.silhouetteMaterial) { name = "Catalogue element orb" };
            orb.SetFloat("_Whiten", 0); orb.SetFloat("_Glow", 0); orb.SetFloat("_OrbFallback", 1);
            UIInput.EnsureEventSystem();
            safeRoot = Stretch("Safe Layout", transform);
            sphereStage = Stretch("Shared sphere renders", transform);
            // Stars earned before hints existed (or on another device) are paid out the first time the catalogue opens.
            int paid = Profile.recipeHintsAwarded;
            RecipeHints.Award(Profile);
            if (Profile.recipeHintsAwarded != paid) GameServices.Profile.Save();
            Build();
            Refresh();
            GameServices.Profile.Changed += Refresh;
            Relayout();
        }

        void OnDestroy()
        {
            GameServices.Profile.Changed -= Refresh;
            if (silhouette) Destroy(silhouette);
            if (orb) Destroy(orb);
        }

        void Update()
        {
            if (previousSize != new Vector2(Screen.width, Screen.height) || previousSafe != Screen.safeArea) Relayout();
            foreach (var (shown, source) in sphereImages) if (shown && source.texture && shown.texture != source.texture) { shown.texture = source.texture; shown.material = source.material; shown.color = Color.white; }
        }

        // ---- Building ----
        void Build()
        {
            header = Stretch("Header", safeRoot); header.anchorMin = new Vector2(0, 1); header.anchorMax = Vector2.one; header.pivot = new Vector2(.5f, 1);
            TotalText = Text("Total Recipes", header, "", Settings.headerSize, TextAlignmentOptions.MidlineLeft);
            TotalText.rectTransform.anchorMax = new Vector2(.62f, 1);
            StarText = Text("Star Count", header, "", Settings.headerSize, TextAlignmentOptions.MidlineRight);
            StarText.color = Settings.starTextColor;
            StarText.rectTransform.anchorMin = new Vector2(1, 0); StarText.rectTransform.pivot = new Vector2(1, .5f);
            StarIcon = new GameObject("Star", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            StarIcon.transform.SetParent(header, false); StarIcon.sprite = WorldCatalog.Current.ratingStar; StarIcon.preserveAspect = true; StarIcon.raycastTarget = false;
            StarIcon.rectTransform.anchorMin = StarIcon.rectTransform.anchorMax = new Vector2(1, .5f); StarIcon.rectTransform.pivot = new Vector2(1, .5f);
            StarIcon.rectTransform.sizeDelta = Vector2.one * Settings.starIconSize;
            StarCaption = Text("Star Caption", header, Settings.starCaption, Settings.captionSize, TextAlignmentOptions.Top);
            StarCaption.color = Settings.symbolColor;
            StarCaption.rectTransform.anchorMin = StarCaption.rectTransform.anchorMax = new Vector2(1, 0); StarCaption.rectTransform.pivot = new Vector2(.5f, 1);
            StarCaption.rectTransform.sizeDelta = new Vector2(StarCaption.preferredWidth + 8, Settings.captionSize * 1.3f);

            // The checkboxes sit side by side under the header: Hide Completed, then Hide Unknown.
            HideCompleted = Checkbox(Settings.hideCompletedLabel, HidesCompleted, on => HidesCompleted = on);
            HideUnknown = Checkbox(Settings.hideUnknownLabel, HidesUnknown, on => HidesUnknown = on);

            // The list scrolls vertically between the checkboxes and the Back button.
            var viewport = Stretch("Recipe List", safeRoot); viewport.anchorMin = viewport.anchorMax = new Vector2(.5f, 0); viewport.pivot = new Vector2(.5f, 0);
            viewport.gameObject.AddComponent<Image>().color = Color.clear;   // drags anywhere in the list scroll it
            viewport.gameObject.AddComponent<RectMask2D>();
            RecipeList = viewport.gameObject.AddComponent<ScrollRect>(); RecipeList.horizontal = false; RecipeList.vertical = true;
            RecipeList.movementType = ScrollRect.MovementType.Elastic; RecipeList.scrollSensitivity = 30;
            content = new GameObject("Recipes", typeof(RectTransform)).GetComponent<RectTransform>(); content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one; content.pivot = new Vector2(.5f, 1); content.offsetMin = content.offsetMax = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>(); layout.spacing = Settings.rowSpacing;
            layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            RecipeList.content = content; RecipeList.viewport = viewport;
            EmptyMessage = Text("All Complete", viewport, Settings.allCompleteMessage, Settings.messageSize, TextAlignmentOptions.Top);
            EmptyMessage.rectTransform.offsetMax = new Vector2(0, -Settings.rowHeight * .4f); EmptyMessage.color = Settings.symbolColor;

            var made = Instantiate(look.buttonPrefab, safeRoot); made.name = Settings.backLabel + " Button";
            made.GetComponent<CelestialButton>().label.text = Settings.backLabel;
            var back = (RectTransform)made.transform; back.sizeDelta = Settings.backButtonSize;
            back.anchorMin = back.anchorMax = back.pivot = new Vector2(.5f, 0);
            BackButton = made.GetComponent<Button>(); BackButton.onClick.AddListener(GameServices.UI.ShowSystem);
        }

        // A gold checkbox and its label; the whole row (box and label) takes the click. Ticking it plays the click, stores the
        // choice and refilters the list.
        Toggle Checkbox(string text, bool on, System.Action<bool> store)
        {
            var row = Stretch(text, safeRoot); row.anchorMin = row.anchorMax = row.pivot = new Vector2(0, 1);
            var hit = row.gameObject.AddComponent<Image>(); hit.color = Color.clear;
            // The empty gold box; ticked, the same box with its tick (checkmark) is drawn over it.
            var box = new GameObject("Box", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            box.transform.SetParent(row, false); box.sprite = Settings.checkboxEmpty; box.preserveAspect = true; box.raycastTarget = false;
            box.rectTransform.anchorMin = box.rectTransform.anchorMax = box.rectTransform.pivot = new Vector2(0, .5f);
            box.rectTransform.sizeDelta = Vector2.one * Settings.checkboxSize;
            var tick = new GameObject("Tick", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            tick.transform.SetParent(box.transform, false); tick.sprite = Settings.checkmark; tick.preserveAspect = true; tick.raycastTarget = false; Fill(tick.rectTransform);
            var label = Text("Label", row, text, Settings.toggleSize, TextAlignmentOptions.MidlineLeft);
            label.rectTransform.offsetMin = new Vector2(Settings.checkboxSize + 14, 0);
            row.sizeDelta = new Vector2(Settings.checkboxSize + 14 + label.preferredWidth + 8, Settings.checkboxSize + 8);
            var toggle = row.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = box; toggle.graphic = tick; toggle.isOn = on;
            toggle.toggleTransition = Toggle.ToggleTransition.None;
            toggle.onValueChanged.AddListener(value => { UIClickAudio.Play(); store(value); ApplyFilter(); });
            checkboxes.Add(row);
            return toggle;
        }

        // ---- Content ----
        // Rebuilds the counters and the rows from the profile (on opening, and whenever the profile changes).
        public void Refresh()
        {
            var book = CatalogueRecipe.All;
            int found = 0;
            foreach (var recipe in book) if (recipe.Found(Profile)) found++;
            TotalText.text = string.Format(Settings.totalLabel, found, book.Count);
            StarText.text = string.Format(Settings.starLabel, RecipeHints.StarsTowardNext(Profile), RecipeHints.StarsPerHint);
            PlaceStar();

            foreach (var row in rows) { row.rect.gameObject.SetActive(false); Destroy(row.rect.gameObject); }
            rows.Clear(); sphereImages.Clear();
            foreach (var recipe in Ordered(Profile)) rows.Add(BuildRow(recipe));
            ApplyFilter();
        }

        // Discovered recipes first (spheres by result, then anomalies and upgrades by name; then by ingredients, as players read
        // them), then the rest in catalogue order (CatalogueRecipe.All), so a hidden recipe's place gives nothing away.
        public static List<CatalogueRecipe> Ordered(PlayerProfile profile)
        {
            var discovered = new List<CatalogueRecipe>(); var hidden = new List<CatalogueRecipe>();
            foreach (var recipe in CatalogueRecipe.All) (recipe.Found(profile) ? discovered : hidden).Add(recipe);
            discovered.Sort((a, b) =>
            {
                if (a.IsUnlock != b.IsUnlock) return a.IsUnlock ? 1 : -1;
                int byResult = a.IsUnlock ? string.CompareOrdinal(a.ResultName, b.ResultName) : SphereCatalog.Current.CompareForDisplay(a.Sphere.id, b.Sphere.id);
                if (byResult != 0) return byResult;
                int byFirst = string.CompareOrdinal(Name(a.first), Name(b.first));
                return byFirst != 0 ? byFirst : string.CompareOrdinal(Name(a.second), Name(b.second));
            });
            discovered.AddRange(hidden);
            return discovered;
        }

        void ApplyFilter()
        {
            int shown = 0;
            bool allDiscovered = true;
            foreach (var row in rows)
            {
                bool show = !(HidesCompleted && row.discovered) && !(HidesUnknown && IsUnknown(row));
                row.rect.gameObject.SetActive(show); if (show) shown++;
                allDiscovered &= row.discovered;
            }
            EmptyMessage.text = allDiscovered ? Settings.allCompleteMessage : Settings.nothingShownMessage;
            EmptyMessage.gameObject.SetActive(shown == 0);
        }

        Row BuildRow(CatalogueRecipe recipe)
        {
            var row = new Row { recipe = recipe, discovered = recipe.Found(Profile) };
            row.rect = new GameObject("Recipe " + recipe.Key, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            row.rect.SetParent(content, false);
            var back = row.rect.GetComponent<Image>(); back.sprite = UIShapes.RoundedPanel; back.type = Image.Type.Sliced;
            back.color = row.discovered ? Settings.discoveredRowColor : Settings.rowColor;
            row.rect.gameObject.AddComponent<LayoutElement>().preferredHeight = Settings.rowHeight;

            // Ingredient + ingredient = result, centered across the row.
            float c = Settings.circleSize, s = Settings.symbolWidth, r = Settings.resultSize;
            float width = c * 2 + s * 2 + r, x = -width * .5f, nameRoom = Settings.nameSize * 1.5f;
            float y = nameRoom * .5f;   // parts sit above center, leaving room for names beneath
            for (int i = 0; i < RecipeHints.Parts.Length; i++)
            {
                var part = RecipeHints.Parts[i];
                float size = part == RecipeHints.Part.Result ? r : c;
                row.revealed[i] = RecipeHints.IsRevealed(Profile, recipe, part);
                var slot = Box("Part " + part, row.rect, size, new Vector2(x + size * .5f, y));
                if (part == RecipeHints.Part.Result)
                    row.unknown[i] = recipe.IsUnlock ? UnlockImage(slot, recipe.unlock, row.revealed[i]) : Part(slot, recipe.Sphere, default, row.revealed[i]);
                else
                {
                    var element = RecipeHints.Ingredient(recipe, part);
                    row.unknown[i] = Part(slot, SphereCatalog.Current.ElementAppearance(element), element, row.revealed[i]);
                }
                if (row.revealed[i])
                {
                    string name = part == RecipeHints.Part.Result ? recipe.ResultName : Name(RecipeHints.Ingredient(recipe, part));
                    var label = Text("Name", row.rect, name, Settings.nameSize, TextAlignmentOptions.Center);
                    Place(label.rectTransform, new Vector2(size + s, nameRoom), new Vector2(x + size * .5f, y - size * .5f - nameRoom * .5f));
                    label.enableAutoSizing = true; label.fontSizeMin = Settings.nameSize * .6f; label.fontSizeMax = Settings.nameSize;
                }
                x += size;
                if (i < 2)
                {
                    var symbol = Text("Symbol", row.rect, i == 0 ? Settings.plusSymbol : Settings.equalsSymbol, Settings.symbolSize, TextAlignmentOptions.Center);
                    symbol.color = Settings.symbolColor; Place(symbol.rectTransform, new Vector2(s, Settings.symbolSize * 1.4f), new Vector2(x + s * .5f, y));
                    x += s;
                }
            }
            return row;
        }

        // A revealed part is its sphere, turning (an element without a namesake sphere: a shaded orb of the element's colour).
        // Hidden: a sphere is a light gray circle under a question mark; a flat badge (an anomaly) is its icon's light gray silhouette.
        TMP_Text Part(RectTransform slot, SphereDefinition sphere, ElementId element, bool revealed)
        {
            if (revealed)
            {
                if (sphere) Sphere(slot, sphere);
                else
                {
                    var shaded = slot.gameObject.AddComponent<Image>(); shaded.raycastTarget = false;
                    shaded.material = orb; shaded.color = SphereCatalog.Current.ElementColor(element);
                }
                return null;
            }
            if (sphere && sphere.flatBadge && sphere.icon) Icon(slot, sphere.icon, 1, Settings.silhouetteColor, silhouette);
            else { var disc = slot.gameObject.AddComponent<Image>(); disc.sprite = UIShapes.Circle; disc.color = Settings.unknownColor; disc.raycastTarget = false; }
            return Unknown(slot);
        }

        // An anomaly or upgrade: its image, or hidden, the image's light gray silhouette under a question mark.
        TMP_Text UnlockImage(RectTransform slot, PairUnlockDefinition unlock, bool revealed)
        {
            if (revealed) { Icon(slot, unlock.image, 1, Color.white, null); return null; }
            Icon(slot, unlock.image, 1, Settings.silhouetteColor, silhouette);
            return Unknown(slot);
        }

        // The sphere's shared render, sized so its globe fills the slot.
        void Sphere(RectTransform slot, SphereDefinition sphere)
        {
            if (!sharedSpheres.TryGetValue(sphere, out var source))
            {
                var holder = Box(sphere.displayName + " render", sphereStage, 8, Vector2.zero);
                source = holder.gameObject.AddComponent<RawImage>(); source.enabled = false; source.raycastTarget = false;   // renders, never drawn
                holder.gameObject.AddComponent<SpherePreview>().definition = sphere;
                sharedSpheres.Add(sphere, source);
            }
            var image = new GameObject("Sphere", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(slot, false); image.raycastTarget = false; image.color = Color.white;
            Place(image.rectTransform, slot.sizeDelta / SpherePreview.SphereFraction, Vector2.zero);
            image.texture = source.texture; image.material = source.material;
            if (!image.texture) image.color = Color.clear;   // until its first render
            sphereImages.Add((image, source));
        }

        void Icon(RectTransform slot, Sprite sprite, float scale, Color color, Material material)
        {
            var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            icon.transform.SetParent(slot, false); icon.sprite = sprite; icon.preserveAspect = true; icon.raycastTarget = false;
            icon.color = color; if (material) icon.material = material;
            icon.rectTransform.anchorMin = Vector2.one * (.5f - scale * .5f); icon.rectTransform.anchorMax = Vector2.one * (.5f + scale * .5f);
            icon.rectTransform.offsetMin = icon.rectTransform.offsetMax = Vector2.zero;
        }

        TMP_Text Unknown(RectTransform slot)
        {
            var mark = Text("Unknown", slot, Settings.unknownSymbol, Settings.unknownSize, TextAlignmentOptions.Center);
            mark.color = Settings.unknownSymbolColor; mark.fontStyle = FontStyles.Bold;
            mark.outlineWidth = .18f; mark.outlineColor = new Color32(30, 34, 48, 200);
            return mark;
        }

        static string Name(ElementId element)
        {
            var sphere = SphereCatalog.Current.ElementAppearance(element);
            return sphere ? sphere.displayName : SphereCatalog.Current.ElementName(element);
        }

        // ---- Layout ----
        public void Relayout(Camera capture = null)
        {
            previousSize = new Vector2(Screen.width, Screen.height); previousSafe = Screen.safeArea;
            var metrics = ScreenLayout.Apply(canvas, safeRoot, capture);
            float width = Mathf.Min(Settings.listWidth, metrics.width - Settings.side * 2), left = (metrics.width - width) * .5f;
            float headerHeight = Mathf.Max(Settings.headerSize * 1.5f, Settings.starIconSize);
            header.offsetMin = new Vector2(left, -Settings.top - headerHeight); header.offsetMax = new Vector2(-left, -Settings.top);
            float toggleTop = Settings.top + headerHeight + Settings.gapBelowHeader;
            float x = left;
            foreach (var row in checkboxes) { row.anchoredPosition = new Vector2(x, -toggleTop); x += row.sizeDelta.x + Settings.checkboxGap; }
            var back = (RectTransform)BackButton.transform; back.anchoredPosition = new Vector2(0, Settings.bottomMargin);
            float listTop = toggleTop + checkboxes[0].sizeDelta.y + Settings.gapBelowHeader, listBottom = Settings.bottomMargin + Settings.backButtonSize.y + Settings.gapBelowHeader;
            var viewport = (RectTransform)RecipeList.transform;
            viewport.sizeDelta = new Vector2(width, Mathf.Max(Settings.rowHeight, metrics.height - listTop - listBottom));
            viewport.anchoredPosition = new Vector2(0, listBottom);
            PlaceStar();
            backdrop.RefreshLayout();
        }

        // The star sits just left of its right-justified count.
        void PlaceStar()
        {
            float textWidth = StarText.preferredWidth + 4;
            StarText.rectTransform.sizeDelta = new Vector2(textWidth, 0); StarText.rectTransform.anchoredPosition = Vector2.zero;
            StarIcon.rectTransform.anchoredPosition = new Vector2(-textWidth - 8, 0);
            StarCaption.rectTransform.anchoredPosition = new Vector2(-(textWidth + 8 + Settings.starIconSize) * .5f, Settings.captionSize * .35f);
        }

        // ---- Pieces ----
        TMP_Text Text(string name, Transform parent, string value, float size, TextAlignmentOptions alignment)
        {
            var rect = Stretch(name, parent);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = look.font; text.fontSize = size; text.text = value; text.color = look.textColor;
            text.alignment = alignment; text.textWrappingMode = TextWrappingModes.NoWrap; text.raycastTarget = false;
            return text;
        }

        static RectTransform Box(string name, Transform parent, float size, Vector2 position)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
            Place(rect, Vector2.one * size, position);
            return rect;
        }
        static void Place(RectTransform rect, Vector2 size, Vector2 position)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f); rect.sizeDelta = size; rect.anchoredPosition = position;
        }
        static void Fill(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        static RectTransform Stretch(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); Fill(rect);
            return rect;
        }
    }
}
