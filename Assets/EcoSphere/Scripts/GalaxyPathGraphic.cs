using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // A soft-edged line through sampled spline points, drawn on the canvas so it moves, rotates and fades with the Galaxy
    // root. Reveal draws only the first part of the line (the path growing forward from its sun).
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GalaxyPathGraphic : MaskableGraphic
    {
        public readonly List<Vector2> points = new List<Vector2>();
        public float thickness = 4;
        [Range(0, 1)] public float reveal = 1;
        [Tooltip("Length left undrawn at the start and at the end of the line, so it stops short of the suns and their names.")]
        public float startGap = 60, endGap = 120;
        float drawnReveal = -1, drawnScale;

        public void SetPoints(List<Vector2> source) { points.Clear(); points.AddRange(source); SetVerticesDirty(); }

        void Update()
        {
            float scale = canvas ? canvas.scaleFactor : 1;
            if (!Mathf.Approximately(reveal, drawnReveal) || !Mathf.Approximately(scale, drawnScale)) SetVerticesDirty();
        }

        public override bool Raycast(Vector2 screenPoint, Camera eventCamera) => false;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            drawnReveal = reveal; drawnScale = canvas ? canvas.scaleFactor : 1;
            if (points.Count < 2 || reveal <= 0) return;
            // Cumulative length, so the gaps and reveal are measured along the line.
            var lengths = new float[points.Count];
            for (int i = 1; i < points.Count; i++) lengths[i] = lengths[i - 1] + Vector2.Distance(points[i - 1], points[i]);
            float total = lengths[points.Count - 1];
            float start = Mathf.Min(startGap, total * .45f), end = Mathf.Lerp(start, Mathf.Max(start, total - endGap), reveal);
            if (end <= start) return;
            var line = new List<Vector2> { PointAt(start, lengths) };
            for (int i = 1; i < points.Count - 1; i++) if (lengths[i] > start && lengths[i] < end) line.Add(points[i]);
            line.Add(PointAt(end, lengths));
            float aa = 1 / Mathf.Max(.1f, drawnScale), half = thickness * .5f;
            float[] offsets = { -half - 2 * aa, -half, half, half + 2 * aa };
            float[] alphas = { 0, 1, 1, 0 };
            for (int i = 0; i < line.Count; i++)
            {
                Vector2 tangent = (line[Mathf.Min(i + 1, line.Count - 1)] - line[Mathf.Max(i - 1, 0)]).normalized;
                var normal = new Vector2(-tangent.y, tangent.x);
                // The line fades in over its first and out over its last few points.
                float fade = Mathf.Clamp01(Mathf.Min(i, line.Count - 1 - i) / 2f + .35f);
                for (int band = 0; band < 4; band++)
                {
                    var tint = color; tint.a *= alphas[band] * fade;
                    vh.AddVert(line[i] + normal * offsets[band], tint, Vector2.zero);
                }
                if (i == 0) continue;
                int previous = (i - 1) * 4, current = i * 4;
                for (int band = 0; band < 3; band++)
                {
                    vh.AddTriangle(previous + band, previous + band + 1, current + band + 1);
                    vh.AddTriangle(previous + band, current + band + 1, current + band);
                }
            }
        }

        Vector2 PointAt(float distance, float[] lengths)
        {
            for (int i = 1; i < points.Count; i++)
                if (lengths[i] >= distance)
                {
                    float span = lengths[i] - lengths[i - 1];
                    return Vector2.Lerp(points[i - 1], points[i], span <= 0 ? 0 : (distance - lengths[i - 1]) / span);
                }
            return points[points.Count - 1];
        }
    }
}
