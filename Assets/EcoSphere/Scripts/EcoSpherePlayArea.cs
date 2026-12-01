using System;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // The play area's border (PlayAreaStyle): one crisp line along the ricochet walls (left, top, right) and wavy smoke on
    // their outer side, the corner art at the two top corners and the tiling strip along each wall between them.
    public sealed partial class EcoSpherePrototype
    {
        LineRenderer playAreaLine;
        readonly List<MeshRenderer> playAreaSmoke = new List<MeshRenderer>();
        internal LineRenderer PlayAreaLine => playAreaLine;
        internal IReadOnlyList<MeshRenderer> PlayAreaSmoke => playAreaSmoke;

        void BuildPlayAreaBorder()
        {
            var style = PlayAreaStyle.Current;
            var root = new GameObject("Play area border").transform; root.SetParent(transform, false);
            playAreaLine = Line("Ricochet walls", root, new Color(style.color.r, style.color.g, style.color.b, style.lineAlpha), style.lineWidth, 2);
            playAreaLine.numCapVertices = 0; playAreaLine.numCornerVertices = 0;
            var corners = new[] { new Vector3(Left, Bottom, 1), new Vector3(Left, Top, 1), new Vector3(Right, Top, 1), new Vector3(Right, Bottom, 1) };
            playAreaLine.positionCount = corners.Length; playAreaLine.SetPositions(corners);

            Material Smoke(Texture2D art)
            {
                var material = new Material(style.smokeShader) { name = "Play area smoke (" + art.name + ")" }; materials.Add(material);
                material.SetTexture("_MainTex", art); material.SetTexture("_NoiseTex", style.noise);
                material.SetColor("_Color", new Color(style.color.r, style.color.g, style.color.b, style.smokeAlpha));
                material.SetFloat("_Waver", style.waver); material.SetFloat("_NoiseScale", style.noiseScale);
                material.SetVector("_Drift", style.drift);
                return material;
            }
            var stripMaterial = Smoke(style.strip); var cornerMaterial = Smoke(style.corner);
            float reach = style.reach, tile = reach * style.strip.height / style.strip.width;
            Vector2 inner = style.innerCorner;
            // The corner art shares the strip's texel scale (the strip's width is the reach), so their smoke matches where they meet.
            float texel = reach / style.strip.width, cornerWidth = style.corner.width * texel, cornerHeight = style.corner.height * texel;
            // Where the corner art's arms end along the walls; the strips take over from there.
            float sideTop = Top - inner.y * cornerHeight, topStart = Left + (1 - inner.x) * cornerWidth, topEnd = Right - (1 - inner.x) * cornerWidth;
            float Fade(float y) => style.bottomFade > 0 ? Mathf.Clamp01((y - Bottom) / style.bottomFade) : 1;

            // Corners: the art is the top-left one; the top-right mirrors it. Outwardness is how far a point lies beyond either wall.
            foreach (int side in new[] { -1, 1 })
            {
                float wallX = side < 0 ? Left : Right;
                AddSmoke("Corner smoke " + (side < 0 ? "left" : "right"), cornerMaterial, 16, 16, (s, t) =>
                {
                    // Left of the inner corner in the art is outward: past the left wall, or past the right wall when mirrored.
                    var position = new Vector3(wallX + side * (inner.x - s) * cornerWidth, Top + (t - inner.y) * cornerHeight, 1.1f);
                    float outward = Mathf.Clamp01(Mathf.Max((inner.x - s) * cornerWidth, (t - inner.y) * cornerHeight) / reach);
                    return (position, new Vector2(s, t), outward, 1);
                });
            }
            // Side walls: the strip's left (inner) edge on the wall, its length tiling upward from the bottom of the wall.
            foreach (int side in new[] { -1, 1 })
            {
                float wallX = side < 0 ? Left : Right;
                AddSmoke("Wall smoke " + (side < 0 ? "left" : "right"), stripMaterial, 2, Mathf.CeilToInt((sideTop - Bottom) / .25f), (s, t) =>
                {
                    float y = Mathf.Lerp(Bottom, sideTop, t);
                    return (new Vector3(wallX + side * s * reach, y, 1.1f), new Vector2(s, (y - Bottom) / tile), s, Fade(y));
                });
            }
            AddSmoke("Top wall smoke", stripMaterial, 2, 2, (s, t) =>
            {
                float x = Mathf.Lerp(topStart, topEnd, t);
                return (new Vector3(x, Top + s * reach, 1.1f), new Vector2(s, (x - topStart) / tile), s, 1);
            });

            void AddSmoke(string name, Material material, int columns, int rows, Func<float, float, (Vector3 position, Vector2 uv, float outward, float alpha)> point)
            {
                var vertices = new List<Vector3>(); var uvs = new List<Vector2>(); var outwardness = new List<Vector2>(); var colors = new List<Color>(); var triangles = new List<int>();
                for (int r = 0; r <= rows; r++) for (int c = 0; c <= columns; c++)
                {
                    var p = point(c / (float)columns, r / (float)rows);
                    vertices.Add(root.InverseTransformPoint(p.position)); uvs.Add(p.uv); outwardness.Add(new Vector2(p.outward, 0)); colors.Add(new Color(1, 1, 1, p.alpha));
                }
                for (int r = 0; r < rows; r++) for (int c = 0; c < columns; c++)
                {
                    int a = r * (columns + 1) + c, b = a + columns + 1;
                    triangles.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices); mesh.SetUVs(0, uvs); mesh.SetUVs(1, outwardness); mesh.SetColors(colors); mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds(); generatedMeshes.Add(mesh);
                var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(root, false);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material; renderer.sortingOrder = 1;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; renderer.receiveShadows = false;
                playAreaSmoke.Add(renderer);
            }
        }
    }
}
