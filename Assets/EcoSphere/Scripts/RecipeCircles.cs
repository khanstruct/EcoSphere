using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // A sphere's recipe circles, beside the sphere itself: one gold circle per recipe running down from level with the sphere's
    // top (filled once found), and the green circle level with its bottom (filled once it has nothing left to give). Built from RecipeProgress; used by setup tiles and Results (and the Collection).
    // A circle that fills while shown flares: white and enlarged for a moment, then easing back to size and to its color.
    public sealed class RecipeCircles : MonoBehaviour
    {
        public static readonly Color Gold = new Color(1, .78f, .3f), Green = new Color(.3f, .86f, .42f);
        const float FlareScale = 1.4f, FlareHold = .5f, FlareSettle = .45f;
        readonly List<RecipeCircleGraphic> gold = new List<RecipeCircleGraphic>();
        RecipeCircleGraphic green;
        float size = 14, gap = 5, side = 6;
        internal IReadOnlyList<RecipeCircleGraphic> GoldCircles => gold;
        internal RecipeCircleGraphic GreenCircle => green;
        internal int FilledGold { get { int n = 0; foreach (var c in gold) if (c.Filled) n++; return n; } }
        internal int Flares { get; private set; }

        // On a sphere preview's rect: it spans the visible sphere (SpherePreview.SphereFraction of the image), and the circles run
        // down its left side, sideGap outside it.
        public static RecipeCircles Create(RectTransform sphere, float circleSize = 14, float spacing = 5, float sideGap = 6)
        {
            var go = new GameObject("Recipe circles", typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>(); rect.SetParent(sphere, false);
            float margin = (1 - SpherePreview.SphereFraction) * .5f;
            rect.anchorMin = Vector2.one * margin; rect.anchorMax = Vector2.one * (1 - margin); rect.offsetMin = rect.offsetMax = Vector2.zero;
            var circles = go.AddComponent<RecipeCircles>(); circles.size = circleSize; circles.gap = spacing; circles.side = sideGap;
            return circles;
        }

        // The player's progress for this sphere; animate flares any circle that fills now.
        public void Show(PlayerProfile profile, SphereDefinition sphere, bool animate = false) =>
            Show(RecipeProgress.GoldCircles(sphere), RecipeProgress.GoldFilled(profile, sphere), RecipeProgress.GreenFilled(profile, sphere), animate);

        public void Show(int goldCount, int goldFilled, bool greenFilled, bool animate = false)
        {
            while (gold.Count < goldCount) gold.Add(Circle("Gold circle " + (gold.Count + 1), Gold));
            while (gold.Count > goldCount) { Destroy(gold[gold.Count - 1].gameObject); gold.RemoveAt(gold.Count - 1); }
            if (!green) green = Circle("Green circle", Green);
            for (int i = 0; i < gold.Count; i++) Set(gold[i], i < goldFilled, Gold, animate);
            Set(green, greenFilled, Green, animate);
            Layout();
        }

        void Set(RecipeCircleGraphic circle, bool filled, Color color, bool animate)
        {
            bool fills = filled && !circle.Filled;
            circle.Filled = filled;
            if (fills && animate && isActiveAndEnabled) StartCoroutine(Flare(circle, color));
        }

        IEnumerator Flare(RecipeCircleGraphic circle, Color color)
        {
            Flares++;
            var t = circle.rectTransform;
            circle.color = Color.white; t.localScale = Vector3.one * FlareScale;
            for (float time = 0; time < FlareHold && circle; time += Time.unscaledDeltaTime) yield return null;
            for (float time = 0; time < FlareSettle && circle; time += Time.unscaledDeltaTime)
            {
                float p = Mathf.SmoothStep(0, 1, time / FlareSettle);
                t.localScale = Vector3.one * Mathf.Lerp(FlareScale, 1, p); circle.color = Color.Lerp(Color.white, color, p);
                yield return null;
            }
            if (circle) { t.localScale = Vector3.one; circle.color = color; }
        }

        RecipeCircleGraphic Circle(string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer)); go.transform.SetParent(transform, false);
            var circle = go.AddComponent<RecipeCircleGraphic>(); circle.color = color; circle.raycastTarget = false;
            circle.Outline = Mathf.Max(1.5f, size * .14f);
            return circle;
        }

        // Left of the sphere: the first gold circle's top level with the sphere's top, the green circle's bottom level with its bottom.
        void Layout()
        {
            float x = -side - size * .5f, half = size * .5f;
            for (int i = 0; i < gold.Count; i++) Place(gold[i], new Vector2(0, 1), new Vector2(x, -half - i * (size + gap)));
            Place(green, Vector2.zero, new Vector2(x, half));
        }
        void Place(RecipeCircleGraphic circle, Vector2 anchor, Vector2 position)
        {
            var rect = circle.rectTransform; rect.anchorMin = rect.anchorMax = anchor;
            rect.sizeDelta = Vector2.one * size; rect.anchoredPosition = position;
        }
    }
}
