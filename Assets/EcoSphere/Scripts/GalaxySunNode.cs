using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // One sun on the Galaxy map: the sun type drawn by SunView (as on the System screen), a round click target, a small info
    // button that opens the sun's info popup, and the system's name. It stays upright while the map turns.
    public sealed class GalaxySunNode : MonoBehaviour
    {
        public SystemRecord System { get; private set; }
        public SunTypeDefinition Sun { get; private set; }
        public Button Button { get; private set; }
        public Button InfoButton { get; private set; }
        public CanvasGroup Group { get; private set; }
        public TMP_Text Label { get; private set; }
        public RectTransform Rect => (RectTransform)transform;

        public static GalaxySunNode Create(Transform parent, SystemRecord system, GalaxySettings settings, Action onClick)
        {
            var catalog = WorldCatalog.Current;
            var sun = catalog.Sun(system.sunTypeId) ?? catalog.Sun(catalog.defaultSunTypeId);
            var rect = NewRect(system.displayName, parent, Vector2.one * settings.sunSize);
            var node = rect.gameObject.AddComponent<GalaxySunNode>();
            node.System = system; node.Sun = sun;
            node.Group = rect.gameObject.AddComponent<CanvasGroup>();

            var sunRect = NewRect("Sun", rect, Vector2.one * settings.sunSize);
            var image = sunRect.gameObject.AddComponent<Image>(); image.preserveAspect = true;
            sunRect.gameObject.AddComponent<SunView>().Show(sun, catalog.SunMaterial(sun), catalog.Structure(system));

            // The round hit area is its own child: a raycast filter also filters every child below it, which would hide
            // the info button beside the sun.
            var hit = NewRect("Hit", rect, Vector2.one * settings.sunSize);
            var target = hit.gameObject.AddComponent<Image>(); target.color = Color.clear;
            hit.gameObject.AddComponent<CircleHitArea>().fraction = settings.sunHitFraction;
            node.Button = hit.gameObject.AddComponent<Button>(); node.Button.transition = Selectable.Transition.None; node.Button.targetGraphic = target;
            ButtonClickSound.Attach(node.Button);
            node.Button.onClick.AddListener(() => onClick());

            var info = NewRect("Info", rect, Vector2.one * settings.infoButtonSize);
            info.anchoredPosition = new Vector2(.42f, .32f) * settings.sunSize;
            var icon = info.gameObject.AddComponent<Image>(); icon.sprite = settings.infoIcon; icon.preserveAspect = true;
            node.InfoButton = info.gameObject.AddComponent<Button>();
            ButtonClickSound.Attach(node.InfoButton);
            node.InfoButton.onClick.AddListener(() => SunInfoPopup.Open(node.Sun, catalog.Structure(system)));

            node.Label = NewRect("Name", rect, new Vector2(320, 40)).gameObject.AddComponent<TextMeshProUGUI>();
            node.Label.rectTransform.anchoredPosition = new Vector2(0, -settings.sunSize * .62f);
            node.Label.font = settings.font; node.Label.fontSize = settings.labelSize; node.Label.color = settings.labelColor;
            node.Label.alignment = TextAlignmentOptions.Center; node.Label.raycastTarget = false;
            node.Label.outlineWidth = .22f; node.Label.outlineColor = new Color32(2, 4, 14, 255);
            node.Label.text = system.displayName;
            return node;
        }

        public void SetCandidateLabel(string text) => Label.text = text;

        static RectTransform NewRect(string name, Transform parent, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = size; return rect;
        }
    }
}
