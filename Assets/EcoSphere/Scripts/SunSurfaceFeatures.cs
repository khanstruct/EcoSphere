using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // Raised shapes on a sun-slot sphere (the Brood World's hooked spires and the lip of its entrance): a mesh on the unit sphere
    // that turns with the surface the sun's shader draws (SunAppearance.surfaceSpeed, the same clock), lit by the same light
    // (the material's _LightDirection). Vertex colors hold each shape's albedo and uv0.x how strongly it glows in the
    // appearance's coreColor. Each frame the turned triangles split into a back layer, drawn behind the opaque disc so only
    // what sticks out past the silhouette shows, and a front layer drawn over it, each sorted far to near.
    [Serializable] public sealed class SunSurfaceFeatures
    {
        [Tooltip("Shapes on the unit sphere (the disc's radius is 1), with albedo in vertex colors and glow in uv0.x. Empty: none.")]
        public Mesh mesh;
        [Range(0, 1), Tooltip("Light on the side facing away from the light.")] public float ambient = .28f;
        public bool HasShapes => mesh;
    }

    // The shared rule for turning, lighting and layering the shapes (UI on the Galaxy and System screens, a mesh in the level).
    public sealed class SunSurfaceGeometry
    {
        readonly Vector3[] positions, normals; readonly Color[] albedo; readonly float[] glow; readonly int[] triangles;
        readonly List<(float depth, int triangle)> order = new List<(float, int)>();
        readonly Vector3[] turnedPositions, turnedNormals;
        readonly SunTypeDefinition sun; readonly Vector3 light;

        public SunSurfaceGeometry(SunTypeDefinition sun, Material sunMaterial)
        {
            this.sun = sun;
            var mesh = sun.surfaceFeatures.mesh;
            positions = mesh.vertices; normals = mesh.normals; albedo = mesh.colors; triangles = mesh.triangles;
            var uvs = new List<Vector2>(); mesh.GetUVs(0, uvs);
            glow = new float[positions.Length];
            for (int i = 0; i < glow.Length; i++) glow[i] = i < uvs.Count ? uvs[i].x : 0;
            if (albedo.Length != positions.Length) { albedo = new Color[positions.Length]; for (int i = 0; i < albedo.Length; i++) albedo[i] = Color.white; }
            turnedPositions = new Vector3[positions.Length]; turnedNormals = new Vector3[positions.Length];
            light = (sunMaterial && sunMaterial.HasProperty("_LightDirection") ? (Vector3)sunMaterial.GetVector("_LightDirection") : new Vector3(-.45f, .55f, .7f)).normalized;
        }

        // The surface's turn at a time: the shader turns its texture by surfaceSpeed turns a second on _Time.y (time since the scene
        // loaded), which moves surface features toward -x; the shapes turn the same way about the vertical axis.
        public static float Turn(SunTypeDefinition sun, float time) => -time * sun.appearance.surfaceSpeed * Mathf.PI * 2;

        // Fills one layer (front or back) for this time, in the unit sphere's space (x right, y up), far triangles first.
        public void Build(float time, bool front, List<Vector3> outPositions, List<Color> outColors)
        {
            outPositions.Clear(); outColors.Clear();
            float turn = Turn(sun, time), cos = Mathf.Cos(turn), sin = Mathf.Sin(turn);
            for (int i = 0; i < positions.Length; i++)
            {
                var p = positions[i]; var n = normals.Length == positions.Length ? normals[i] : p.normalized;
                turnedPositions[i] = new Vector3(p.x * cos + p.z * sin, p.y, p.z * cos - p.x * sin);
                turnedNormals[i] = new Vector3(n.x * cos + n.z * sin, n.y, n.z * cos - n.x * sin);
            }
            order.Clear();
            for (int t = 0; t < triangles.Length; t += 3)
            {
                float depth = (turnedPositions[triangles[t]].z + turnedPositions[triangles[t + 1]].z + turnedPositions[triangles[t + 2]].z) / 3;
                // A triangle in front of the disc's plane is in front; one behind it shows only where it sticks out past the
                // silhouette, which the disc (drawn between the layers) leaves visible.
                if (depth > 0 == front) order.Add((depth, t));
            }
            order.Sort((a, b) => a.depth.CompareTo(b.depth));
            float ambient = sun.surfaceFeatures.ambient; var glowColor = sun.appearance.coreColor;
            foreach (var (_, t) in order)
                for (int corner = 0; corner < 3; corner++)
                {
                    int i = triangles[t + corner];
                    float lit = ambient + (1 - ambient) * Mathf.Max(0, Vector3.Dot(turnedNormals[i], light));
                    var color = albedo[i] * lit + glowColor * glow[i]; color.a = 1;
                    outPositions.Add(turnedPositions[i]); outColors.Add(color);
                }
        }
    }
}
