using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // The title screen, built from TitleSettings. Behind the UI: the level's starfield, the catalog's animated sun rising from
    // behind a slowly turning globe that fills the bottom of the screen. In front: the logo, Play with the profile circle beside
    // it, and a row of icon buttons. Play opens the Galaxy, the profile circle the Profiles screen and Exit leaves the game.
    // A bottom button with a notice (screens not built yet) shows it in a popup; one with a confirmation asks No / Yes first
    // (Exit). Every click reports its id through Selected.
    public sealed class TitleView : MonoBehaviour
    {
        public const string PlayId = "play", ProfileId = "profile";
        public event Action<string> Selected;
        public TitleSettings Settings { get; private set; }
        public Button PlayButton { get; private set; }
        public RectTransform Logo { get; private set; }
        public RectTransform ProfileCircle { get; private set; }
        public Button ProfileButton { get; private set; }
        // The current profile's sphere inside the circle (empty, showing only the ring, when there is no profile).
        public ProfileSphere ProfileSphere { get; private set; }
        // "Create a Profile", or the current profile's name.
        public TMP_Text ProfileLabel { get; private set; }
        public IReadOnlyDictionary<string, Button> Buttons => buttons;
        public Transform Planet => planet;
        public float PlanetRadius { get; private set; }
        public SpriteRenderer Sun => sun;
        public float SunRadius { get; private set; }
        public Camera View => view;
        // The centred popup for the bottom row's notices and confirmations.
        public TutorialPopup Popup { get; private set; }

        readonly Dictionary<string, Button> buttons = new Dictionary<string, Button>();
        readonly List<RectTransform> bottomRow = new List<RectTransform>();
        Canvas canvas;
        RectTransform safeRoot;
        Camera view;
        SpaceBackground backdrop;
        Transform planet, globe;
        SpriteRenderer sun;
        SunTypeDefinition sunType;
        Material planetMaterial, sunMaterial;
        float spin;
        Vector2 previousSize; Rect previousSafe;

        void Awake()
        {
            GameServices.Session.Phase = GamePhase.Title;
            Settings = TitleSettings.Current; Settings.Validate();
            canvas = GetComponent<Canvas>();
            view = Camera.main;
            BuildBackdrop();
            safeRoot = Stretch("Safe Layout", transform);
            BuildInterface();
            Popup = new GameObject("Title popup").AddComponent<TutorialPopup>();
            Popup.Initialize(Settings.popupFrame, Settings.buttonPrefab, Settings.font); Popup.Centered = true;
            Relayout();
            GameServices.DeviceProfiles.Changed += ShowProfile;
        }

        void Update()
        {
            if (previousSize != new Vector2(Screen.width, Screen.height) || previousSafe != Screen.safeArea) Relayout();
            spin = Mathf.Repeat(spin + Settings.planetRotationSpeed * Time.deltaTime, 360);
            globe.localRotation = Quaternion.Euler(0, spin, 0);
        }

        void OnDestroy() { GameServices.DeviceProfiles.Changed -= ShowProfile; if (planetMaterial) Destroy(planetMaterial); if (sunMaterial) Destroy(sunMaterial); }

        // ---- Backdrop: world space, drawn by the scene camera under the canvas. ----
        void BuildBackdrop()
        {
            backdrop = new GameObject("Space backdrop").AddComponent<SpaceBackground>();
            backdrop.Initialize(view, Settings.starfield, Settings.twinkleStar);

            var catalog = WorldCatalog.Current;
            var type = catalog.Sun(string.IsNullOrEmpty(Settings.sunTypeId) ? catalog.defaultSunTypeId : Settings.sunTypeId) ?? catalog.Sun(catalog.defaultSunTypeId);
            if (type != null && type.sprite)
            {
                sunType = type;
                sun = new GameObject("Rising sun (" + type.id + ")").AddComponent<SpriteRenderer>();
                sun.sprite = type.sprite; sun.sortingOrder = -50;
                var template = catalog.SunMaterial(type);
                if (template) { sunMaterial = new Material(template) { name = template.name + " (title)" }; type.appearance.Apply(sunMaterial); sun.sharedMaterial = sunMaterial; }
            }

            var light = new GameObject("Title light").AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = Settings.lightIntensity;
            light.transform.rotation = Quaternion.Euler(Settings.lightRotation);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Settings.ambientLight;

            // The tilt sits on a parent so the globe turns about its own leaning axis.
            planet = new GameObject("Title planet").transform;
            planet.localRotation = Quaternion.Euler(Settings.planetTilt, 0, 0);
            // A smooth globe: at this size the built-in sphere's facets would show along the horizon.
            var body = new GameObject("Planet surface", typeof(MeshFilter), typeof(MeshRenderer));
            body.GetComponent<MeshFilter>().sharedMesh = GlobeMesh.Get();
            globe = body.transform; globe.SetParent(planet, false);
            planetMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Title planet surface" };
            planetMaterial.SetTexture("_BaseMap", Settings.planetSurface); planetMaterial.SetFloat("_Smoothness", Settings.planetSmoothness);
            var renderer = body.GetComponent<Renderer>(); renderer.sharedMaterial = planetMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var atmosphere = PlanetAtmosphere.Create(planet);
            if (atmosphere) atmosphere.GetComponent<MeshFilter>().sharedMesh = GlobeMesh.Get();
            if (atmosphere) atmosphere.SetAppearance(Settings.atmosphereColor, Settings.atmosphereStrength, Settings.atmosphereWidth);
        }

        // Fits the globe and sun to the camera's view: the globe's centre on the bottom edge, so its upper half fills the bottom.
        void PlaceBackdrop()
        {
            float height = view.orthographicSize * 2, width = height * view.aspect;
            Vector2 center = view.transform.position;
            PlanetRadius = Mathf.Min(width * Settings.planetWidthShare, height * Settings.planetHeightShare);
            var middle = new Vector3(center.x, center.y - height * .5f + Settings.planetCenterOffset * PlanetRadius, 0);
            planet.position = middle; planet.localScale = Vector3.one * PlanetRadius * 2;
            if (sun)
            {
                // The disc is _DiscRadius of the sprite's half-width; the sun sits behind the globe, in front of the stars.
                SunRadius = PlanetRadius * Settings.sunRadiusShare;
                sun.transform.localScale = Vector3.one * (SunRadius * 2 / SunBandStyle.DiscFraction * sunType.displayScale / sun.sprite.bounds.size.x);
                sun.transform.position = new Vector3(middle.x + Settings.sunOffset.x * PlanetRadius, middle.y + Settings.sunOffset.y * PlanetRadius, PlanetRadius + 3);
            }
            backdrop.RefreshLayout();
        }

        // ---- Interface: the overlay canvas, laid out in the safe area. ----
        void BuildInterface()
        {
            Logo = Stretch("Logo", safeRoot);
            var logo = Logo.gameObject.AddComponent<Image>(); logo.sprite = Settings.logo; logo.preserveAspect = true; logo.raycastTarget = false;
            Logo.anchorMin = Logo.anchorMax = Logo.pivot = new Vector2(.5f, 1);
            Logo.sizeDelta = Settings.logoSize; Logo.anchoredPosition = new Vector2(0, -Settings.logoTop);

            var play = Instantiate(Settings.buttonPrefab, safeRoot); play.name = "Play Button";
            play.GetComponent<CelestialButton>().label.text = Settings.playLabel;
            PlayButton = play.GetComponent<Button>();
            var playRect = (RectTransform)play.transform;
            playRect.anchorMin = playRect.anchorMax = new Vector2(.5f, .5f); playRect.anchoredPosition = Settings.playOffset;
            buttons[PlayId] = PlayButton;
            PlayButton.onClick.AddListener(() => Choose(PlayId));

            // The profile circle sits left of Play with the profile's name (or "Create a Profile") above it. Its sphere sits
            // inside the ring the way the bottom row's framed icons do; clicking either opens the Profiles screen.
            ProfileCircle = Stretch("Profile Circle", safeRoot);
            ProfileCircle.anchorMin = ProfileCircle.anchorMax = new Vector2(.5f, .5f);
            ProfileCircle.sizeDelta = Vector2.one * Settings.profileSize;
            ProfileCircle.anchoredPosition = Settings.playOffset + Vector2.left * (playRect.sizeDelta.x * .5f + Settings.profileGap + Settings.profileSize * .5f);
            var frame = ProfileCircle.gameObject.AddComponent<Image>(); frame.sprite = Settings.profileFrame; frame.preserveAspect = true;
            ProfileSphere = ProfileSphere.Create(ProfileCircle, Settings.profileSize * Settings.framedIconScale / SpherePreview.SphereFraction, Color.clear);
            ProfileButton = ProfileCircle.gameObject.AddComponent<Button>(); ProfileButton.targetGraphic = frame;
            ButtonClickSound.Attach(ProfileButton);
            ProfileButton.onClick.AddListener(() => Choose(ProfileId));
            buttons[ProfileId] = ProfileButton;
            ProfileLabel = Label("Profile Name", "", Settings.profileLabelSize, ProfileCircle, true);
            ShowProfile();

            var colors = SystemMenuSettings.Current;   // the shared look of icon buttons
            foreach (var entry in Settings.bottomButtons)
            {
                var rect = Stretch(entry.label + " Button", safeRoot);
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0); rect.pivot = new Vector2(.5f, 0);
                rect.sizeDelta = Vector2.one * Settings.bottomButtonSize;
                // A framed icon sits inside its ring; the ring takes clicks too.
                Image image;
                if (entry.frame)
                {
                    var ring = rect.gameObject.AddComponent<Image>(); ring.sprite = entry.frame; ring.preserveAspect = true;
                    var inner = Stretch("Icon", rect); inner.anchorMin = inner.anchorMax = new Vector2(.5f, .5f);
                    inner.sizeDelta = Vector2.one * Settings.bottomButtonSize * Settings.framedIconScale;
                    image = inner.gameObject.AddComponent<Image>(); image.raycastTarget = false;
                }
                else image = rect.gameObject.AddComponent<Image>();
                image.sprite = entry.icon; image.preserveAspect = true;
                var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
                var tint = button.colors;
                tint.normalColor = colors.normalColor; tint.highlightedColor = tint.selectedColor = colors.highlightedColor; tint.pressedColor = colors.pressedColor;
                button.colors = tint;
                ButtonClickSound.Attach(button);
                string id = entry.id;
                button.onClick.AddListener(() => Choose(id));
                buttons[id] = button; bottomRow.Add(rect);
            }
        }

        TMP_Text Label(string name, string value, float size, RectTransform circle, bool above)
        {
            var rect = Stretch(name, safeRoot);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.pivot = new Vector2(.5f, above ? 0 : 1);
            rect.sizeDelta = new Vector2(Settings.profileSize + 160, size * 1.4f);
            rect.anchoredPosition = circle.anchoredPosition + Vector2.up * (above ? 1 : -1) * (Settings.profileSize * .5f + 8);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = Settings.font; text.fontSize = size; text.text = value; text.color = Settings.textColor;
            text.alignment = TextAlignmentOptions.Center; text.textWrappingMode = TextWrappingModes.NoWrap; text.raycastTarget = false;
            text.enableAutoSizing = true; text.fontSizeMin = size * .5f; text.fontSizeMax = size;   // long names shrink to fit
            return text;
        }

        // The current profile's name and sphere, or the invitation to make one.
        void ShowProfile()
        {
            var profile = GameServices.DeviceProfiles.Current;
            ProfileLabel.text = profile != null ? profile.name : Settings.createProfileText;
            ProfileSphere.Show(profile?.look);
        }

        void Choose(string id)
        {
            Selected?.Invoke(id);
            var entry = Settings.Entry(id);
            // The title has nothing to pause, so its popups leave the globe turning.
            if (entry != null && entry.HasNotice) Popup.Show(entry.notice, null, null, pause: false, buttonLabel: Settings.noticeCloseLabel);
            else if (entry != null && entry.AsksFirst) Popup.Confirm(entry.confirm, () => Act(id), null, Settings.confirmYesLabel, Settings.confirmNoLabel, false);
            else Act(id);
        }

        void Act(string id)
        {
            if (id == PlayId) GameServices.UI.ShowGalaxy();   // saved progress will load here once profiles do
            else if (id == ProfileId) GameServices.UI.ShowProfiles();
            else if (id == TitleMenuEntry.ExitId) GameServices.UI.Quit();
        }

        public void Relayout(Camera capture = null)
        {
            previousSize = new Vector2(Screen.width, Screen.height); previousSafe = Screen.safeArea;
            var metrics = ScreenLayout.Apply(canvas, safeRoot, capture);
            // The bottom row is spread evenly across the safe width.
            for (int i = 0; i < bottomRow.Count; i++)
                bottomRow[i].anchoredPosition = new Vector2(metrics.width * ((i + .5f) / bottomRow.Count - .5f), Settings.bottomMargin);
            PlaceBackdrop();
        }

        static RectTransform Stretch(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }
    }
}
