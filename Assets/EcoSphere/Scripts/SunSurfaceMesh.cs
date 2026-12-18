using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // One layer of the shapes as a world mesh (the level sun), rebuilt every frame as the surface turns.
    public sealed class SunSurfaceMesh : MonoBehaviour
    {
        SunSurfaceGeometry geometry; bool isFront; Mesh mesh; float scale;
        readonly List<Vector3> positions = new List<Vector3>(); readonly List<Color> colors = new List<Color>(); readonly List<int> triangles = new List<int>();
        internal Mesh Mesh => mesh;

        public void Configure(SunSurfaceGeometry shapes, bool frontLayer, Mesh target, float meshScale)
        {
            geometry = shapes; isFront = frontLayer; mesh = target; scale = meshScale; Rebuild();
        }

        void LateUpdate() => Rebuild();

        void Rebuild()
        {
            if (!mesh || geometry == null) return;
            geometry.Build(Time.timeSinceLevelLoad, isFront, positions, colors);
            triangles.Clear();
            for (int i = 0; i < positions.Count; i++) { positions[i] = new Vector3(positions[i].x * scale, positions[i].y * scale, 0); triangles.Add(i); }
            mesh.Clear(); mesh.SetVertices(positions); mesh.SetColors(colors); mesh.SetTriangles(triangles, 0); mesh.RecalculateBounds();
        }
    }
}
