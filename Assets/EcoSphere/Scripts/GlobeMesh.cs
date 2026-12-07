using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // A smooth unit-diameter UV sphere for globes shown large enough that the built-in sphere's facets would show on their
    // outline. UVs wrap once around (u) and run pole to pole (v), like the built-in sphere, so equirectangular surface maps fit.
    public static class GlobeMesh
    {
        static readonly Dictionary<int, Mesh> cache = new Dictionary<int, Mesh>();

        public static Mesh Get(int segments = 160, int rings = 80)
        {
            int key = segments * 10000 + rings;
            if (cache.TryGetValue(key, out var cached) && cached) return cached;
            var vertices = new List<Vector3>(); var normals = new List<Vector3>(); var uvs = new List<Vector2>(); var triangles = new List<int>();
            for (int j = 0; j <= rings; j++)
            {
                float v = (float)j / rings, latitude = (v - .5f) * Mathf.PI;
                for (int i = 0; i <= segments; i++)
                {
                    float u = (float)i / segments, longitude = u * Mathf.PI * 2;
                    // Seen from the front (-z), u increases to the right, so the surface map isn't mirrored.
                    var direction = new Vector3(-Mathf.Cos(latitude) * Mathf.Sin(longitude), Mathf.Sin(latitude), Mathf.Cos(latitude) * Mathf.Cos(longitude));
                    vertices.Add(direction * .5f); normals.Add(direction); uvs.Add(new Vector2(u, v));
                }
            }
            int row = segments + 1;
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < segments; i++)
                {
                    int a = j * row + i, b = a + 1, c = a + row, d = c + 1;   // a bottom-left, b bottom-right, c top-left, d top-right
                    triangles.Add(a); triangles.Add(c); triangles.Add(d);
                    triangles.Add(a); triangles.Add(d); triangles.Add(b);
                }
            var mesh = new Mesh { name = "Globe " + segments + "x" + rings, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uvs); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            cache[key] = mesh;
            return mesh;
        }
    }
}
