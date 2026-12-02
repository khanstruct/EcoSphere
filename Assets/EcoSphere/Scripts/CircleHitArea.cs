using UnityEngine;

namespace EcoSphere
{
    // Limits a graphic's pointer hits to the circle inscribed in its rect, scaled by fraction (round buttons on round art).
    // Unity applies a raycast filter to every graphic below it too, so put it on a leaf, not on a parent of other buttons.
    public sealed class CircleHitArea : MonoBehaviour, ICanvasRaycastFilter
    {
        [Range(0, 1)] public float fraction = 1;
        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            var rect = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screenPoint, eventCamera, out var local)) return false;
            float radius = Mathf.Min(rect.rect.width, rect.rect.height) * .5f * fraction;
            return (local - rect.rect.center).sqrMagnitude <= radius * radius;
        }
    }
}
