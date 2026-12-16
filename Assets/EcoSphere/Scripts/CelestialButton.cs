using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EcoSphere
{
    [RequireComponent(typeof(Button))]
    public sealed class CelestialButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        public Image glow, highlight;
        public TMP_Text label;
        public ButtonEdgeHighlight movingHighlight;
        public float phase;
        Button button;
        bool hovered, focused;
        Image[] art; float[] artMultipliers;
        void Awake()
        {
            button = GetComponent<Button>(); ButtonClickSound.Attach(button);
            art = new[] { GetComponent<Image>(), glow, highlight };
            artMultipliers = System.Array.ConvertAll(art, image => image ? image.pixelsPerUnitMultiplier : 1);
            FitArt();
        }
        void OnRectTransformDimensionsChange() { if (art != null) FitArt(); }

        // The capsule art is 9-sliced: wider than its art it stretches its straight middle, but shorter than the art (or narrower
        // than its ends) its slices would squeeze and pinch the round ends. There each layer is drawn smaller as a whole, so the
        // ends stay round and the edge highlight, which follows the body's slicing, stays on the drawn edge.
        void FitArt()
        {
            var size = ((RectTransform)transform).rect.size;
            if (size.x <= 0 || size.y <= 0) return;
            for (int i = 0; i < art.Length; i++)
            {
                var image = art[i]; var sprite = image ? image.sprite : null;
                if (!sprite || image.pixelsPerUnit <= 0) continue;
                float needed = Mathf.Max(sprite.rect.height / size.y, (sprite.border.x + sprite.border.z) / size.x) / image.pixelsPerUnit;
                image.pixelsPerUnitMultiplier = Mathf.Max(artMultipliers[i], needed);
            }
        }
        void Update()
        {
            bool active = button.IsInteractable();
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 1.25f + phase);
            float emphasis = hovered || focused ? .2f : 0;
            glow.color = new Color(1, 1, 1, active ? .22f + .16f * pulse + emphasis : 0);
            highlight.color = new Color(1, 1, 1, active ? .3f + .35f * pulse + emphasis : 0);
            if (movingHighlight)
            {
                highlight.enabled = false;
                movingHighlight.enabled = active;
                movingHighlight.phase = phase;
                movingHighlight.intensity = 1 + emphasis;
            }
            label.color = active ? new Color(1, .97f, .88f) : new Color(.48f, .5f, .55f);
        }
        public void OnPointerEnter(PointerEventData data) { hovered = true; }
        public void OnPointerExit(PointerEventData data) { hovered = false; }
        public void OnSelect(BaseEventData data) { focused = true; }
        public void OnDeselect(BaseEventData data) { focused = false; }
    }
}
