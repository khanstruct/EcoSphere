using UnityEngine;
using UnityEngine.EventSystems;

namespace EcoSphere
{
    // Mouse wheel, mouse drag and touch swipe on the map scroll along the trail. Drags that start on a sun still scroll (the
    // event bubbles up here) and then do not click it.
    public sealed class GalaxyScrollInput : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
    {
        GalaxyView view;
        public void Initialize(GalaxyView owner) { view = owner; }
        public void OnBeginDrag(PointerEventData eventData) { }
        public void OnEndDrag(PointerEventData eventData) { }
        // Dragging the map up brings earlier systems (behind "here") into view.
        public void OnDrag(PointerEventData eventData)
        {
            var canvas = GetComponentInParent<Canvas>();
            float scale = canvas ? canvas.scaleFactor : 1;
            view.ScrollBy(-eventData.delta.y / Mathf.Max(.01f, scale) * view.SystemsPerLayoutUnit);
        }
        // Wheel down goes back along the trail; one notch moves wheelStep systems.
        public void OnScroll(PointerEventData eventData)
        {
            if (Mathf.Abs(eventData.scrollDelta.y) > 0) view.ScrollBy(Mathf.Sign(eventData.scrollDelta.y) * view.Settings.wheelStep);
        }
    }
}
