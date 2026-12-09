using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // One band half on a canvas: the shared SunBandGeometry strip, scaled to the sun rect's disc radius. A tumbling orbit
    // rebuilds its strip every frame.
    public sealed class SunBandGraphic : MaskableGraphic
    {
        SunBandStyle style; SunBandOrbit orbit; bool isFront;
        readonly List<Vector3> positions = new List<Vector3>(); readonly List<Vector2> uvs = new List<Vector2>(); readonly List<int> triangles = new List<int>();
        internal bool IsFront => isFront;
        internal SunBandOrbit Orbit => orbit;
        public override Texture mainTexture => style != null && style.albedo ? style.albedo : s_WhiteTexture;

        public void Configure(SunBandStyle bandStyle, SunBandOrbit bandOrbit, bool frontHalf, Material bandMaterial)
        {
            style = bandStyle; orbit = bandOrbit; isFront = frontHalf; material = bandMaterial; raycastTarget = false;
            color = isFront ? Color.white : new Color(bandStyle.backShade, bandStyle.backShade, bandStyle.backShade, 1);
            SetAllDirty();
        }

        void Update() { if (orbit != null && orbit.tumbleSpeed != 0) SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (style == null || orbit == null) return;
            positions.Clear(); uvs.Clear(); triangles.Clear();
            SunBandGeometry.Build(orbit, isFront, style.segments, style.TextureAspect, Time.time, positions, uvs, triangles);
            var r = rectTransform.rect; float scale = r.width * .5f * SunBandStyle.DiscFraction; Vector2 centre = r.center;
            for (int i = 0; i < positions.Count; i++)
                vh.AddVert(new Vector3(centre.x + positions[i].x * scale, centre.y + positions[i].y * scale), color, uvs[i]);
            for (int i = 0; i < triangles.Count; i += 3) vh.AddTriangle(triangles[i], triangles[i + 1], triangles[i + 2]);
        }
    }
}
