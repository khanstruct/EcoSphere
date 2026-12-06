using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // One recipe circle: an outline ring, filled solid when its recipe is found (see RecipeCircles).
    public sealed class RecipeCircleGraphic : MaskableGraphic
    {
        [SerializeField] bool filled;
        [SerializeField, Min(.5f)] float outline = 2;
        public bool Filled { get => filled; set { if (filled == value) return; filled = value; SetVerticesDirty(); } }
        public float Outline { get => outline; set { outline = value; SetVerticesDirty(); } }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect; Vector2 c = r.center;
            float outer = Mathf.Min(r.width, r.height) * .5f, inner = filled ? 0 : Mathf.Max(0, outer - outline);
            const int Segments = 28;
            for (int i = 0; i <= Segments; i++)
            {
                float a = i * Mathf.PI * 2 / Segments; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                vh.AddVert(c + d * outer, color, Vector2.zero); vh.AddVert(c + d * inner, color, Vector2.zero);
                if (i == Segments) continue;
                int k = i * 2; vh.AddTriangle(k, k + 2, k + 1); vh.AddTriangle(k + 1, k + 2, k + 3);
            }
        }
    }
}
