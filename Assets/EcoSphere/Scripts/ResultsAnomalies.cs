using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // Pair unlock discoveries (anomalies and upgrades; see PairUnlockDefinition) on Results: shown one at a time after any sphere
    // discoveries have settled, each with its kind's heading and voice, its image, name and text. Continue stays locked until the
    // last one is dismissed.
    public sealed partial class ResultsView
    {
        readonly List<PairUnlockDefinition> pendingAnomalies = new List<PairUnlockDefinition>();
        RectTransform anomalyOverlay, anomalyPanel;
        Image anomalyImage;
        TMP_Text anomalyTitle, anomalyName, anomalyText;
        CanvasGroup anomalyGroup;
        public Button AnomalyButton { get; private set; }
        public PairUnlockDefinition ShownAnomaly { get; private set; }
        public int AnomalyPlayCount { get; private set; }
        public int AnomaliesShown { get; private set; }
        bool HasPendingAnomalies => pendingAnomalies.Count > 0;

        void CollectAnomalies()
        {
            if (result.revisiting) return;
            foreach (string id in result.anomalies) { var unlock = PairUnlocks.Find(id); if (unlock) pendingAnomalies.Add(unlock); }
        }

        // The one end of every discovery flow (simple modal, recipe reveal, or none): anomalies first, then Continue.
        void FinishDiscoveries()
        {
            if (HasPendingAnomalies) { ShowNextAnomaly(); return; }
            Settled = true; ContinueButton.interactable = true;
            ShowDiscoveryTutorial();
            StartPowerupBin();
        }

        void ShowNextAnomaly()
        {
            ShownAnomaly = pendingAnomalies[0]; pendingAnomalies.RemoveAt(0); AnomaliesShown++;
            if (!anomalyOverlay) BuildAnomalyPanel();
            anomalyOverlay.gameObject.SetActive(true);
            anomalyImage.sprite = ShownAnomaly.image; anomalyImage.preserveAspect = true;
            anomalyTitle.text = ShownAnomaly.DiscoveryTitle;
            string name = ShownAnomaly.DiscoveryName;
            anomalyName.text = name ?? ""; anomalyName.gameObject.SetActive(!string.IsNullOrEmpty(name)); anomalyText.text = ShownAnomaly.discoveryText;
            AnomalyButton.interactable = true;
            var voice = ShownAnomaly.DiscoveryVoice;
            if (voice)
            {
                var audio = GameServices.Audio.CreateSource(gameObject, "Anomaly announcement", AudioChannel.Voice, 1, true);
                audio.spatialBlend = 0; audio.ignoreListenerPause = true; audio.PlayOneShot(voice); AnomalyPlayCount++;
            }
            StartCoroutine(FadeAnomaly(0, 1));
            Reflow();
        }

        void BuildAnomalyPanel()
        {
            anomalyOverlay = Rect("Anomaly overlay", LayoutCanvas.transform, Vector2.zero, Vector2.zero);
            anomalyOverlay.anchorMin = Vector2.zero; anomalyOverlay.anchorMax = Vector2.one; anomalyOverlay.offsetMin = anomalyOverlay.offsetMax = Vector2.zero;
            var shield = anomalyOverlay.gameObject.AddComponent<Image>(); shield.sprite = fillSprite;
            shield.color = new Color(0, .005f, .015f, .85f); shield.raycastTarget = true;
            anomalyPanel = Frame("Anomaly panel", anomalyOverlay);
            anomalyGroup = anomalyPanel.gameObject.AddComponent<CanvasGroup>();
            anomalyTitle = Text("Anomaly title", anomalyPanel, "Anomaly Detected", 40, new Vector2(700, 70), Vector2.zero);
            anomalyTitle.color = new Color(.72f, 1, .82f);
            anomalyImage = Image("Anomaly image", anomalyPanel, null, Vector2.one * 230, Vector2.zero, Color.white);
            anomalyName = Text("Anomaly name", anomalyPanel, "", 36, new Vector2(600, 55), Vector2.zero);
            anomalyText = DescriptionText("Anomaly description", anomalyPanel, "");
            AnomalyButton = Button("Continue", anomalyPanel, DismissAnomaly);
        }

        void DismissAnomaly()
        {
            if (!AnomalyButton.interactable) return;
            AnomalyButton.interactable = false;
            StartCoroutine(CloseAnomaly());
        }
        IEnumerator CloseAnomaly()
        {
            yield return FadeAnomaly(1, 0);
            anomalyOverlay.gameObject.SetActive(false);
            FinishDiscoveries();
        }
        IEnumerator FadeAnomaly(float from, float to)
        {
            for (float t = 0; t < .25f; t += Time.unscaledDeltaTime) { anomalyGroup.alpha = Mathf.Lerp(from, to, t / .25f); yield return null; }
            anomalyGroup.alpha = to;
        }

        // Centred panel: title, image, name, text, Continue, sized to the screen.
        void LayoutAnomalyPanel(ScreenLayout.Metrics m)
        {
            if (!anomalyPanel) return;
            var size = new Vector2(Mathf.Min(780, m.width - 60), Mathf.Min(680, m.height - 60));
            ScreenLayout.Place(anomalyPanel, size, Vector2.zero);
            ((RectTransform)anomalyPanel.Find("Backing")).sizeDelta = size - Vector2.one * 42;
            float top = size.y * .5f;
            float image = Mathf.Min(230, size.y - 420);
            ScreenLayout.Place(anomalyTitle.rectTransform, new Vector2(size.x - 90, 70), new Vector2(0, top - 70));
            ScreenLayout.Place(anomalyImage.rectTransform, Vector2.one * image, new Vector2(0, top - 130 - image * .5f));
            ScreenLayout.Place(anomalyName.rectTransform, new Vector2(size.x - 120, 55), new Vector2(0, top - 160 - image));
            bool named = anomalyName.gameObject.activeSelf;   // without a name line, the text moves up beneath the image
            ScreenLayout.Place(anomalyText.rectTransform, new Vector2(size.x - 140, 110), new Vector2(0, top - (named ? 245 : 175) - image));
            ScreenLayout.Place(AnomalyButton.GetComponent<RectTransform>(), new Vector2(360, 120), new Vector2(0, -top + 70));
        }
    }
}
