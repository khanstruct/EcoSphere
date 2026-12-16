using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // A bright streak that travels around a capsule button's edge. Its path is the art's outline, traced in the shape's sprite
    // pixels and carried through the shape image's own slicing, so it stays on the drawn edge at any button size.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ButtonEdgeHighlight : MaskableGraphic
    {
        public float phase;
        public float cycleSeconds = 9;
        public float intensity = 1;
        [Tooltip("The image whose drawn edge the streak follows (the button's capsule body); the parent's Image when empty.")]
        public Image shape;
        [Tooltip("Sprite pixels from the shape sprite's edge to the capsule outline the streak runs along.")]
        public float edgeInset = 20.5f;
        [Tooltip("Points traced around each end of the capsule.")]
        public int arcSteps = 32;

        readonly List<Vector2> outline = new List<Vector2>();
        readonly List<float> distances = new List<float>();

        void Update() { SetVerticesDirty(); }

        Image Shape => shape ? shape : transform.parent ? transform.parent.GetComponent<Image>() : null;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = rectTransform.rect;
            TraceOutline(rect);
            float perimeter = distances[distances.Count - 1];
            if (perimeter <= 0) return;
            float head = (Time.unscaledTime / Mathf.Max(1, cycleSeconds) + phase) * perimeter;
            float trail = perimeter * .22f;
            const int segments = 72;
            for (int layer = 0; layer < 4; layer++)
            {
                float width = layer == 0 ? 12 : layer == 1 ? 7 : layer == 2 ? 3 : 1.4f;
                float opacity = layer == 0 ? .035f : layer == 1 ? .09f : layer == 2 ? .35f : .95f;
                Color tint = layer == 3 ? new Color(1, .98f, .8f) : new Color(1, .72f, .17f);
                for (int i = 0; i < segments; i++)
                {
                    float t = (float)i / segments, next = (float)(i + 1) / segments;
                    Vector2 a = At(head - trail * (1 - t), perimeter), b = At(head - trail * (1 - next), perimeter);
                    Vector2 normal = new Vector2(-(b - a).y, (b - a).x).normalized * width * .5f;
                    Color ca = tint, cb = tint;
                    ca.a = Mathf.Pow(Mathf.Sin(t * Mathf.PI), 2) * opacity * intensity;
                    cb.a = Mathf.Pow(Mathf.Sin(next * Mathf.PI), 2) * opacity * intensity;
                    int start = vh.currentVertCount;
                    vh.AddVert(a - normal, ca, Vector2.zero); vh.AddVert(a + normal, ca, Vector2.zero);
                    vh.AddVert(b + normal, cb, Vector2.zero); vh.AddVert(b - normal, cb, Vector2.zero);
                    vh.AddTriangle(start, start + 1, start + 2); vh.AddTriangle(start, start + 2, start + 3);
                }
            }
        }

        // The capsule outline, clockwise from the top straight's left end and closed (the left arc ends where it began), with
        // the distance along it to each point.
        void TraceOutline(Rect rect)
        {
            var image = Shape; var sprite = image ? image.sprite : null;
            Vector2 size = sprite ? sprite.rect.size : rect.size;
            float inset = sprite ? edgeInset : 0;
            // Where the shape draws each sprite pixel: its borders at the image's scale, squeezed as Image squeezes them when the
            // rect is smaller than both together; the middle stretches.
            Vector4 pixels = sprite && image.type == Image.Type.Sliced && image.hasBorder ? sprite.border : Vector4.zero;
            Vector4 drawn = pixels / Mathf.Max(.0001f, image ? image.pixelsPerUnit * image.pixelsPerUnitMultiplier : 1);
            for (int axis = 0; axis <= 1; axis++)
            {
                float both = drawn[axis] + drawn[axis + 2];
                if (both > 0 && rect.size[axis] < both) { float squeeze = rect.size[axis] / both; drawn[axis] *= squeeze; drawn[axis + 2] *= squeeze; }
            }

            float left = inset, right = size.x - inset, bottom = inset, top = size.y - inset;
            float radius = Mathf.Max(0, (top - bottom) * .5f), middle = (top + bottom) * .5f;
            float startX = Mathf.Min(left + radius, size.x * .5f), endX = Mathf.Max(right - radius, size.x * .5f);
            outline.Clear();
            outline.Add(new Vector2(startX, top)); outline.Add(new Vector2(endX, top));
            int steps = Mathf.Max(4, arcSteps);
            for (int i = 1; i <= steps; i++) { float angle = Mathf.PI * (.5f - (float)i / steps); outline.Add(new Vector2(endX + Mathf.Cos(angle) * radius, middle + Mathf.Sin(angle) * radius)); }
            outline.Add(new Vector2(startX, bottom));
            for (int i = 1; i <= steps; i++) { float angle = Mathf.PI * (1.5f - (float)i / steps); outline.Add(new Vector2(startX + Mathf.Cos(angle) * radius, middle + Mathf.Sin(angle) * radius)); }

            distances.Clear();
            for (int i = 0; i < outline.Count; i++)
            {
                var point = outline[i];
                outline[i] = new Vector2(rect.xMin + Place(point.x, size.x, pixels.x, pixels.z, drawn.x, drawn.z, rect.width),
                    rect.yMin + Place(point.y, size.y, pixels.y, pixels.w, drawn.y, drawn.w, rect.height));
                distances.Add(i == 0 ? 0 : distances[i - 1] + Vector2.Distance(outline[i - 1], outline[i]));
            }
        }

        // One axis of a 9-slice: a sprite pixel in the low border, the stretched middle or the high border, to the drawn position.
        static float Place(float pixel, float size, float lowPixels, float highPixels, float low, float high, float span)
        {
            if (lowPixels > 0 && pixel <= lowPixels) return pixel / lowPixels * low;
            if (highPixels > 0 && pixel >= size - highPixels) return span - (size - pixel) / highPixels * high;
            float middlePixels = size - lowPixels - highPixels;
            return middlePixels > 0 ? low + (pixel - lowPixels) / middlePixels * (span - low - high) : low;
        }

        // The point this far along the outline, wrapping around.
        Vector2 At(float distance, float perimeter)
        {
            distance = Mathf.Repeat(distance, perimeter);
            int lowIndex = 0, highIndex = distances.Count - 1;
            while (highIndex - lowIndex > 1) { int mid = (lowIndex + highIndex) / 2; if (distances[mid] <= distance) lowIndex = mid; else highIndex = mid; }
            float span = distances[highIndex] - distances[lowIndex];
            return Vector2.Lerp(outline[lowIndex], outline[highIndex], span > 0 ? (distance - distances[lowIndex]) / span : 0);
        }
    }
}
