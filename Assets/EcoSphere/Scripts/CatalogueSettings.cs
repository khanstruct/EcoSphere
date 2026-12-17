using System;
using UnityEngine;

namespace EcoSphere
{
    // The recipe Catalogue screen's text, art, sizes and colours (Resources/CatalogueSettings). The screen's shared look (backdrop,
    // font, button, text colour) is the title's (TitleSettings); the star is the world rating star (WorldCatalog.ratingStar), and
    // the stars per hint are WorldCatalog.starsPerRecipeHint. EcoSphere/Build Catalogue Scene creates and fills it.
    [CreateAssetMenu(menuName = "EcoSphere/Catalogue Settings")]
    public sealed class CatalogueSettings : ScriptableObject
    {
        [Header("Text")]
        [Tooltip("{0} recipes discovered, {1} recipes in the game.")] public string totalLabel = "Total Recipes: {0}/{1}";
        [Tooltip("{0} stars toward the next hint, {1} stars per hint.")] public string starLabel = "{0}/{1}";
        [Tooltip("Small text under the star counter.")] public string starCaption = "Until next hint";
        public string hideCompletedLabel = "Hide Completed", hideUnknownLabel = "Hide Unknown", backLabel = "Back";
        [Tooltip("Shown when Hide Completed leaves no recipes in the list because every one is discovered.")] public string allCompleteMessage = "Every recipe discovered!";
        [Tooltip("Shown when the checkboxes leave no recipes in the list otherwise.")] public string nothingShownMessage = "No recipes to show";
        [Tooltip("Shown beneath the stars when a completed world's stars unlock a catalogue hint.")] public string hintUnlockedNotice = "New Hint Unlocked";
        public string plusSymbol = "+", equalsSymbol = "=", unknownSymbol = "?";
        [Min(8)] public float headerSize = 34, toggleSize = 28, symbolSize = 52, unknownSize = 58, nameSize = 20, messageSize = 30, captionSize = 18;
        [Header("Art")]
        [Tooltip("The Hide Completed and Hide Unknown box, unticked (Art/UI/gold-checkbox-empty-v1.png).")] public Sprite checkboxEmpty;
        [Tooltip("The same box ticked, drawn over it when on (Art/UI/gold-checkbox-v1.png).")] public Sprite checkmark;
        [Tooltip("Discovery Sphere material (EcoSphere/UI/Discovery Sphere): whitened, a hidden flat badge's silhouette; as an orb, a revealed element with no namesake sphere.")]
        public Material silhouetteMaterial;
        [Header("Layout (reference canvas 900 x 1600 portrait, 1600 x 900 wide)")]
        [Min(0)] public float top = 36, side = 36, bottomMargin = 36;
        [Min(100)] public float listWidth = 820;
        [Min(16)] public float starIconSize = 50, checkboxSize = 46;
        [Min(40)] public float rowHeight = 168, circleSize = 104, resultSize = 112;
        [Min(0)] public float rowSpacing = 12, symbolWidth = 64, gapBelowHeader = 18, checkboxGap = 40;
        public Vector2 backButtonSize = new Vector2(300, 110);
        [Header("Colours")]
        [Tooltip("A hidden sphere's circle.")] public Color unknownColor = new Color(.74f, .76f, .8f);
        public Color unknownSymbolColor = Color.white;
        [Tooltip("A hidden flat badge's silhouette (whitened icon); its alpha keeps it light gray against the backdrop.")]
        public Color silhouetteColor = new Color(1, 1, 1, .5f);
        public Color rowColor = new Color(1, 1, 1, .05f), discoveredRowColor = new Color(1, .79f, .36f, .1f);
        public Color symbolColor = new Color(.72f, .76f, .84f), starTextColor = new Color(1, .83f, .43f);

        [HideInInspector, Tooltip("The CatalogueTools build that last made the Catalogue scene; an older one is rebuilt on its own.")]
        public int builtVersion;

        static CatalogueSettings current;
        public static CatalogueSettings Current
        {
            get
            {
                if (!current) current = Resources.Load<CatalogueSettings>("CatalogueSettings");
                if (!current) throw new InvalidOperationException("Missing Resources/CatalogueSettings. Run EcoSphere/Build Catalogue Scene.");
                return current;
            }
        }

        public void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new InvalidOperationException("Catalogue settings: " + message); }
            Expect(checkboxEmpty && checkmark && silhouetteMaterial, "both checkbox images and the silhouette material are set");
            Expect(Mathf.Max(checkmark.texture.width, checkmark.texture.height) <= 256 && Mathf.Max(checkboxEmpty.texture.width, checkboxEmpty.texture.height) <= 256, "a checkbox image exceeds 256 px");
            Expect(totalLabel.Contains("{0}") && totalLabel.Contains("{1}") && starLabel.Contains("{0}") && starLabel.Contains("{1}"), "the counters name both of their numbers");
        }
    }
}
