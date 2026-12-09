using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // One band half as a world mesh (the level sun): the shared SunBandGeometry strip at a scale, rebuilt every frame while its
    // orbit tumbles. Back halves are shaded by the style's backShade through vertex color.
    public sealed class SunBandMesh : MonoBehaviour
    {
        SunBandStyle style; SunBandOrbit orbit; bool isFront; Mesh mesh; float scale;
        readonly List<Vector3> positions = new List<Vector3>(); readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> triangles = new List<int>(); readonly List<Color> colors = new List<Color>();
        internal SunBandOrbit Orbit => orbit;
        internal Mesh Mesh => mesh;

        public void Configure(SunBandStyle bandStyle, SunBandOrbit bandOrbit, bool frontHalf, Mesh target, float meshScale)
        {
            style = bandStyle; orbit = bandOrbit; isFront = frontHalf; mesh = target; scale = meshScale;
            Rebuild();
        }

        void LateUpdate() { if (orbit != null && orbit.tumbleSpeed != 0) Rebuild(); }

        void Rebuild()
        {
            if (!mesh || style == null || orbit == null) return;
            positions.Clear(); uvs.Clear(); triangles.Clear(); colors.Clear();
            SunBandGeometry.Build(orbit, isFront, style.segments, style.TextureAspect, Time.time, positions, uvs, triangles);
            float shade = isFront ? 1 : style.backShade; var color = new Color(shade, shade, shade, 1);
            for (int i = 0; i < positions.Count; i++) { positions[i] *= scale; colors.Add(color); }
            mesh.Clear(); mesh.SetVertices(positions); mesh.SetUVs(0, uvs); mesh.SetColors(colors); mesh.SetTriangles(triangles, 0); mesh.RecalculateBounds();
        }
    }
}
