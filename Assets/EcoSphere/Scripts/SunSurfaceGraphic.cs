using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // One layer of the shapes on a canvas, scaled to the sun rect's disc and rebuilt every frame as the surface turns.
    public sealed class SunSurfaceGraphic : MaskableGraphic
    {
        SunSurfaceGeometry geometry; bool isFront; float disc;
        readonly List<Vector3> positions = new List<Vector3>(); readonly List<Color> colors = new List<Color>();
        internal bool IsFront => isFront;
        internal int TriangleCount => positions.Count / 3;

        public void Configure(SunSurfaceGeometry shapes, bool frontLayer, float discRadius)
        {
            geometry = shapes; isFront = frontLayer; disc = discRadius; raycastTarget = false; SetAllDirty();
        }

        void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (geometry == null) return;
            geometry.Build(Time.timeSinceLevelLoad, isFront, positions, colors);
            var r = rectTransform.rect; float scale = r.width * .5f * disc; Vector2 centre = r.center;
            for (int i = 0; i < positions.Count; i++)
                vh.AddVert(new Vector3(centre.x + positions[i].x * scale, centre.y + positions[i].y * scale), colors[i], Vector2.zero);
            for (int i = 0; i < positions.Count; i += 3) vh.AddTriangle(i, i + 1, i + 2);
        }
    }
}
