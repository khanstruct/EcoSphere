using System;
using TMPro;
using UnityEngine;

namespace EcoSphere
{
    // Everything the Galaxy map and the sun info popup look and move like. One asset (Resources/GalaxySettings) shared by the
    // Galaxy scene, the System screen's sun popup and the smoke checks.
    [CreateAssetMenu(menuName = "EcoSphere/Galaxy Settings")]
    public sealed class GalaxySettings : ScriptableObject
    {
        [Header("Trail layout (layout units: the reference canvas is 900 x 1600 portrait, 1600 x 900 wide)")]
        [Min(50), Tooltip("Distance between one system's sun and the next along the trail.")] public float spacing = 330;
        [Range(5, 80), Tooltip("How far a left or right path turns from the direction the trail was heading, in degrees.")] public float turnAngle = 34;
        [Range(.2f, 1.5f), Tooltip("How strongly a path keeps its heading before bending toward the next sun (spline tangent length, in spacings).")] public float pathTension = .8f;
        [Min(20), Tooltip("Sun slot size on the map. Each sun type keeps its own displayScale, as on the System screen.")] public float sunSize = 150;
        [Range(0, 1), Tooltip("Where the current system's sun sits: a fraction of the safe area's height from its bottom.")] public float hereHeightPortrait = .4f, hereHeightWide = .3f;
        [Range(.3f, 1.5f), Tooltip("Map scale on wide screens, so the three paths and their suns fit under the title.")] public float wideMapScale = .78f;
        [Header("Paths")]
        [Min(.5f)] public float pathThickness = 5;
        [Min(0), Tooltip("Where a path starts: this far from the sun it leaves (layout units).")] public float pathStartGap = 62;
        [Min(0), Tooltip("Where a path stops: this far from the sun it reaches, short of that sun's name below it (layout units).")] public float pathEndGap = 128;
        public Color trailColor = new Color(1, .82f, .45f, .55f), candidateColor = new Color(.65f, .85f, 1, .85f);
        [Range(0, 1), Tooltip("Hit circle on each sun, as a fraction of its slot (clicks outside it pass to the map, so it can be dragged).")] public float sunHitFraction = .6f;
        [Header("Labels")]
        public Color labelColor = new Color(.9f, .91f, .96f);
        [Min(8)] public float labelSize = 24;
        public string title = "Galaxy", chooseHint = "Choose your next system";
        [Tooltip("Smaller line just under the title, always shown.")] public string subtitle = "Select a System to Play";
        [Min(8)] public float subtitleSize = 28;
        [Tooltip("The lower-left button back to the title (built from the title's button, TitleSettings.buttonPrefab).")]
        public string returnToTitleLabel = "Return to Title";
        public Vector2 returnButtonSize = new Vector2(320, 110);
        [Tooltip("Distance from the safe-area edges to the Return to Title button, in layout units.")] public Vector2 returnButtonMargin = new Vector2(30, 40);
        [Header("Timing (seconds)")]
        [Min(0), Tooltip("Pause after the Galaxy opens before the system-complete voice plays and the new paths start drawing.")] public float revealDelay = .3f;
        [Min(.1f), Tooltip("How long the three new paths take to draw forward from the current sun.")] public float pathDrawDuration = 1.2f;
        [Min(.05f), Tooltip("How long each candidate sun takes to appear once its path is drawn.")] public float sunRevealDuration = .6f;
        [Min(.1f), Tooltip("How long the chosen path takes to bend straight ahead and bring its sun to the current point.")] public float chooseDuration = 1.6f;
        [Range(0, 3), Tooltip("How much further the paths not chosen bend away while they fade, as a multiple of turnAngle.")] public float rejectedBend = 1.2f;
        [Min(0), Tooltip("Pause once the chosen sun reaches the current point before its System scene opens.")] public float enterChosenDelay = .35f;
        [Header("Scrolling back along the trail")]
        [Min(.01f), Tooltip("Systems moved per mouse-wheel notch.")] public float wheelStep = .5f;
        [Min(.1f), Tooltip("How quickly the view catches up with scrolling (higher is snappier).")] public float scrollFollow = 10;
        [Header("Sun info")]
        [Tooltip("The small button beside each sun that opens its info popup.")] public Sprite infoIcon;
        [Min(16)] public float infoButtonSize = 56;
        public Sprite popupFrame;
        public GameObject popupButtonPrefab;
        public TMP_FontAsset font;
        public string alwaysHeading = "Always", oftenHeading = "Often", rarelyHeading = "Rarely", neverHeading = "Never", closeLabel = "Close";
        [Min(16)] public float modifierIconSize = 48;
        [Range(.05f, 1), Tooltip("System screen: the tappable disc on its sun, as a fraction of the sun slot (before the type's displayScale).")]
        public float systemSunHitFraction = .38f;
        [Range(0, 1), Tooltip("System screen: opacity of a world the collection can't enter yet (too few spheres; PlanetProgressService.CanEnter). Clicking it still explains why.")]
        public float unavailableWorldAlpha = .35f;
        [Tooltip("System screen: the info button's offset from the sun's centre, as fractions of the drawn sun (the slot times the type's displayScale). (.3, -.3) sits on the lower right edge of the corona.")]
        public Vector2 systemInfoOffset = new Vector2(.3f, -.3f);
        [Range(.3f, 1), Tooltip("System screen: a boss drawn at the centre (BossDefinition.centredOnSystemScreen): its slot's size as a share of the screen's " +
            "width, or of 80% of its height when that is smaller (wide screens).")]
        public float centredSystemSunShare = .95f;

        static GalaxySettings current;
        public static GalaxySettings Current
        {
            get
            {
                if (!current) current = Resources.Load<GalaxySettings>("GalaxySettings");
                if (!current) throw new InvalidOperationException("Missing Resources/GalaxySettings. Run EcoSphere/Configure Galaxy.");
                return current;
            }
        }

        public void Validate()
        {
            if (!infoIcon || !popupFrame || !popupButtonPrefab || !font) throw new InvalidOperationException("Galaxy settings need the info icon, popup frame, button and font");
            foreach (var sprite in new[] { infoIcon, popupFrame })
                if (Mathf.Max(sprite.texture.width, sprite.texture.height) > 256) throw new InvalidOperationException("Galaxy sprite exceeds 256px: " + sprite.name);
        }
    }
}
