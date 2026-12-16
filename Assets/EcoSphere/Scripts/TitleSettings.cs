using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace EcoSphere
{
    // One icon button along the bottom of the title screen. The id names what it opens. A notice (for screens not built yet)
    // shows in a popup instead; a confirmation question asks No / Yes before the button acts.
    [Serializable] public sealed class TitleMenuEntry
    {
        public string id, label;
        public Sprite icon;
        [Tooltip("Optional ring drawn around the icon so it stands out against the backdrop (empty for none).")] public Sprite frame;
        [Tooltip("Shown in a popup instead of acting (empty for none).")] public string notice;
        [Tooltip("Asked in a popup with No and Yes before acting; Yes acts (empty to act at once).")] public string confirm;
        public bool HasNotice => !string.IsNullOrWhiteSpace(notice);
        public bool AsksFirst => !string.IsNullOrWhiteSpace(confirm);
        public const string ExitId = "exit", HomeWorldId = "home-world", SettingsId = "settings";
    }

    // Everything the title screen shows and how it is laid out (Resources/TitleSettings). The Title scene and its checks read it.
    [CreateAssetMenu(menuName = "EcoSphere/Title Settings")]
    public sealed class TitleSettings : ScriptableObject
    {
        [Header("Backdrop (the level's starfield and twinkling stars)")]
        public Sprite starfield;
        public Sprite twinkleStar;
        [Header("Planet (a rotating globe across the bottom; only its upper half shows)")]
        public Texture2D planetSurface;
        [Range(.2f, 1.5f), Tooltip("Globe radius as a share of the view's width...")] public float planetWidthShare = .72f;
        [Range(.1f, 1), Tooltip("...but never more than this share of the view's height (wide screens).")] public float planetHeightShare = .42f;
        [Range(-1, 1), Tooltip("Where the globe's centre sits, in radii below (negative) or above the bottom edge.")] public float planetCenterOffset = 0;
        [Tooltip("Degrees per second the globe turns.")] public float planetRotationSpeed = 3;
        [Range(-45, 45), Tooltip("How far the globe's axis leans away from the viewer, in degrees, so its pole stays behind the horizon.")] public float planetTilt = 14;
        [Range(0, 1)] public float planetSmoothness = .12f;
        public Vector3 lightRotation = new Vector3(35, -30, 0);
        [Min(0)] public float lightIntensity = 1.35f;
        public Color ambientLight = new Color(.42f, .45f, .56f);
        public Color atmosphereColor = new Color(.45f, .72f, 1, 1);
        [Range(0, 1)] public float atmosphereStrength = .6f;
        [Min(0)] public float atmosphereWidth = .05f;
        [Header("Sun (rising from behind the planet)")]
        [Tooltip("The sun type shown; empty uses the catalog's default sun.")] public string sunTypeId = "";
        [Range(.05f, 1), Tooltip("Disc radius as a share of the globe's radius.")] public float sunRadiusShare = .3f;
        [Tooltip("Disc centre from the globe's centre, in globe radii (x across, y up).")] public Vector2 sunOffset = new Vector2(.42f, .95f);
        [Header("Logo")]
        public Sprite logo;
        [Tooltip("Layout units: the reference canvas is 900 x 1600 portrait, 1600 x 900 wide.")] public Vector2 logoSize = new Vector2(620, 310);
        [Min(0), Tooltip("Gap between the safe area's top and the logo.")] public float logoTop = 60;
        [Header("Play and the profile circle")]
        public GameObject buttonPrefab;
        public string playLabel = "Play";
        [Tooltip("The Play button's centre from the screen centre (just below it).")] public Vector2 playOffset = new Vector2(0, -110);
        [Tooltip("The ring around the current profile's sphere, left of Play; clicking it opens the Profiles screen.")] public Sprite profileFrame;
        [Min(20)] public float profileSize = 150;
        [Min(0), Tooltip("Gap between the profile circle and the Play button.")] public float profileGap = 36;
        [Tooltip("Above the circle when there is no current profile; otherwise the profile's name shows there.")] public string createProfileText = "Create a Profile";
        [Min(8)] public float profileLabelSize = 34;
        public TMP_FontAsset font;
        public Color textColor = new Color(.92f, .93f, .97f);
        [Header("Bottom row (evenly spaced, left to right)")]
        public List<TitleMenuEntry> bottomButtons = new List<TitleMenuEntry>();
        [Min(40)] public float bottomButtonSize = 130;
        [Range(.3f, 1), Tooltip("A framed icon's size as a share of its frame (the frame fills the button).")] public float framedIconScale = .8f;
        [Min(0), Tooltip("Gap between the safe area's bottom and the buttons.")] public float bottomMargin = 50;

        [Header("Popups (bottom-row notices and confirmations)")]
        public Sprite popupFrame;
        public string noticeCloseLabel = "OK", confirmNoLabel = "No", confirmYesLabel = "Yes";

        public TitleMenuEntry Entry(string id) => bottomButtons.Find(entry => entry != null && entry.id == id);

        // The user authorized the title globe's surface map above the 256 px rule: it fills most of the screen.
        // GameArtImportRules imports it at this size; every other title image stays within 256 px, except the logo.
        public const int PlanetSurfaceMaxSize = 1024;
        // The user authorized the logo above the 256 px rule: it is drawn about 620 layout units wide, so 256 px looks blurry.
        public const int LogoMaxSize = 1024;

        static TitleSettings current;
        public static TitleSettings Current
        {
            get
            {
                if (!current) current = Resources.Load<TitleSettings>("TitleSettings");
                if (!current) throw new InvalidOperationException("Missing Resources/TitleSettings. Run EcoSphere/Build Title Scene.");
                return current;
            }
        }

        public void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new InvalidOperationException("Title settings: " + message); }
            Expect(starfield && logo && planetSurface && buttonPrefab && profileFrame && popupFrame && font, "the starfield, logo, planet surface, button prefab, profile frame, popup frame and font are set");
            Expect(!string.IsNullOrWhiteSpace(noticeCloseLabel) && !string.IsNullOrWhiteSpace(confirmNoLabel) && !string.IsNullOrWhiteSpace(confirmYesLabel), "the popup buttons have labels");
            Expect(bottomButtons.Count > 0, "the bottom row has buttons");
            var ids = new HashSet<string>();
            foreach (var entry in bottomButtons)
                Expect(entry != null && !string.IsNullOrWhiteSpace(entry.id) && ids.Add(entry.id) && !string.IsNullOrWhiteSpace(entry.label) && entry.icon,
                    "bottom buttons need unique ids, labels and icons");
            // Runtime art stays within 256 px (the starfield, the globe's surface and the logo keep their authorized exceptions).
            Expect(Mathf.Max(planetSurface.width, planetSurface.height) <= PlanetSurfaceMaxSize, planetSurface.name + " exceeds " + PlanetSurfaceMaxSize + " px");
            Expect(Mathf.Max(logo.texture.width, logo.texture.height) <= LogoMaxSize, logo.texture.name + " exceeds " + LogoMaxSize + " px");
            var art = new List<Texture>(); art.Add(profileFrame.texture); art.Add(popupFrame.texture);
            if (twinkleStar) art.Add(twinkleStar.texture);
            foreach (var entry in bottomButtons) { art.Add(entry.icon.texture); if (entry.frame) art.Add(entry.frame.texture); }
            foreach (var texture in art) Expect(Mathf.Max(texture.width, texture.height) <= 256, texture.name + " exceeds 256 px");
        }
    }
}
