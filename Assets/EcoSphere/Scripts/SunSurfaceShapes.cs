using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // The shapes on a UI sun (SunView): the back layer is a sibling placed just before the sun image, the front a child.
    public sealed class SunSurfaceShapes : MonoBehaviour
    {
        SunSurfaceGraphic back, front;
        RectTransform behind;
        internal SunSurfaceGraphic Back => back;
        internal SunSurfaceGraphic Front => front;

        public void Show(SunTypeDefinition sun, Material sunMaterial)
        {
            Clear();
            if (sun == null || !sun.surfaceFeatures.HasShapes) return;
            var geometry = new SunSurfaceGeometry(sun, sunMaterial);
            float disc = sunMaterial && sunMaterial.HasProperty("_DiscRadius") ? sunMaterial.GetFloat("_DiscRadius") : SunBandStyle.DiscFraction;
            var rect = (RectTransform)transform;
            behind = new GameObject("Sun shapes (behind)", typeof(RectTransform)).GetComponent<RectTransform>();
            behind.SetParent(rect.parent, false); behind.SetSiblingIndex(rect.GetSiblingIndex());
            Follow();
            back = Make("Shapes back", behind, geometry, false, disc);
            front = Make("Shapes front", rect, geometry, true, disc);
        }

        static SunSurfaceGraphic Make(string name, RectTransform parent, SunSurfaceGeometry geometry, bool isFront, float disc)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer)); var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var graphic = go.AddComponent<SunSurfaceGraphic>(); graphic.Configure(geometry, isFront, disc);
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
            if (front) Destroy(front.gameObject);
            if (behind) Destroy(behind.gameObject);
            back = front = null; behind = null;
        }
        void OnDestroy() => Clear();
    }
}
