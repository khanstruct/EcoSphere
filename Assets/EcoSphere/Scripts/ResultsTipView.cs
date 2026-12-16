using TMPro;
using UnityEngine;

namespace EcoSphere
{
    // A gameplay tip under the temperature in the description frame, after each freshly completed world. The tip is dealt from
    // the profile's deck (ProfileService.NextTip over ResultsTipCatalog), so every tip shows once before any repeats. It is kept
    // on the WorldResult, so reopening the same pending result shows the same tip; revisited worlds show none.
    public sealed partial class ResultsView
    {
        // Gold, matching the frames and ornaments.
        const string TipHeadingColor = "#F2C76B";
        // The share of the description frame's inside the temperature keeps when a tip is shown below it.
        const float TemperatureShareWithTip = .38f, TipGap = 10;
        public TMP_Text TipLabel { get; private set; }
        public ResultsTip ShownTip { get; private set; }

        void BuildTip()
        {
            if (result.revisiting) return;
            var catalog = ResultsTipCatalog.Current;
            if (!catalog) throw new System.InvalidOperationException("Missing Resources/ResultsTips");
            catalog.Validate();
            if (string.IsNullOrEmpty(result.tip)) result.tip = GameServices.Profile.NextTip(catalog);
            ShownTip = catalog.Find(result.tip);
            if (ShownTip == null) return;
            string heading = string.IsNullOrWhiteSpace(catalog.heading) ? "" : $"<color={TipHeadingColor}>{catalog.heading}:</color> ";
            TipLabel = DescriptionText("Results tip", descriptionFrame, heading + ShownTip.text);
        }

        // The temperature fills the frame alone, or takes its top part with the tip beneath.
        void LayoutTip()
        {
            var inside = descriptionFrame.sizeDelta - new Vector2(80, 60);
            if (!TipLabel) { ScreenLayout.Place(TemperatureLabel.rectTransform, inside, Vector2.zero); return; }
            float temperatureHeight = inside.y * TemperatureShareWithTip, tipHeight = inside.y - temperatureHeight - TipGap;
            ScreenLayout.Place(TemperatureLabel.rectTransform, new Vector2(inside.x, temperatureHeight), new Vector2(0, (inside.y - temperatureHeight) * .5f));
            ScreenLayout.Place(TipLabel.rectTransform, new Vector2(inside.x, tipHeight), new Vector2(0, (tipHeight - inside.y) * .5f));
        }
    }
}
