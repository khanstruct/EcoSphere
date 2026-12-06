using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // A sun structure's bands on a UI sun (SunView): each orbit's back half draws just behind the sun image (a sibling placed
    // before it, kept on the sun's rect) and its front half in front (a child). The lights glow in the star's corona color.
    public sealed class SunBands : MonoBehaviour
    {
        readonly List<SunBandGraphic> back = new List<SunBandGraphic>(), front = new List<SunBandGraphic>();
        readonly List<Material> materials = new List<Material>();
        RectTransform behind;
        internal IReadOnlyList<SunBandGraphic> Back => back;
        internal IReadOnlyList<SunBandGraphic> Front => front;

        public void Show(SunStructureDefinition structure, SunTypeDefinition sun)
        {
            Clear();
            if (structure == null || structure.bands.orbits.Count == 0) return;
            var rect = (RectTransform)transform;
            behind = new GameObject("Sun bands (behind)", typeof(RectTransform)).GetComponent<RectTransform>();
            behind.SetParent(rect.parent, false); behind.SetSiblingIndex(rect.GetSiblingIndex());
            Follow();
            var style = structure.bands;
            foreach (var orbit in style.orbits)
            {
                var material = style.CreateMaterial(orbit, sun, structure.id + " band", true); materials.Add(material);
                back.Add(Make("Band back", behind, style, orbit, false, material));
                front.Add(Make("Band front", rect, style, orbit, true, material));
            }
        }

        static SunBandGraphic Make(string name, RectTransform parent, SunBandStyle style, SunBandOrbit orbit, bool isFront, Material material)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer)); var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var graphic = go.AddComponent<SunBandGraphic>();
            graphic.Configure(style, orbit, isFront, material);
            return graphic;
        }

        // The behind layer is a sibling, so it copies the sun's rect each frame (layouts move and scale the sun).
        void LateUpdate() => Follow();
        void Follow()
        {
            if (!behind) return;
            var rect = (RectTransform)transform;
            behind.anchorMin = rect.anchorMin; behind.anchorMax = rect.anchorMax; behind.pivot = rect.pivot;
            behind.anchoredPosition = rect.anchoredPosition; behind.sizeDelta = rect.sizeDelta;
            behind.localScale = rect.localScale; behind.localRotation = rect.localRotation;
            int index = behind.GetSiblingIndex(), sunIndex = rect.GetSiblingIndex();
            if (index != sunIndex - 1) behind.SetSiblingIndex(index < sunIndex ? sunIndex - 1 : sunIndex);
        }

        void Clear()
        {
            foreach (var graphic in front) if (graphic) Destroy(graphic.gameObject);
            if (behind) Destroy(behind.gameObject);
            foreach (var material in materials) if (material) Destroy(material);
            back.Clear(); front.Clear(); materials.Clear(); behind = null;
        }
        void OnDestroy() => Clear();
    }
}
