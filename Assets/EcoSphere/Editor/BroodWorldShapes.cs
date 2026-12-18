using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // Builds the Brood World's raised shapes on the unit sphere (SunSurfaceFeatures): hooked, tapering chitin spires and the
    // raised lip of its entrance, ringed with small inward teeth, around the big glowing cavity of the emission mask. Placed in
    // the same equirectangular (u, v) as the hive's maps, so they turn with the surface. Rebuilt into one mesh asset each time
    // the worlds are configured (the shapes live here, in code).
    public static class BroodWorldShapes
    {
        public const string MeshPath = "Assets/EcoSphere/Art/Suns/BroodWorld/brood-world-shapes.asset";
        // The emission mask's big cavity (weighted centre of its glow) and its angular radius.
        public static readonly Vector2 Entrance = new Vector2(.683f, .74f);
        const float EntranceRadius = .21f, LipThickness = .045f;
        static readonly Color Rock = new Color(.13f, .08f, .13f), Chitin = new Color(.36f, .16f, .42f), ChitinTip = new Color(.58f, .36f, .64f);

        // Spires: (u, v) of the base, length and base radius (fractions of the sphere's radius), the hook's direction on the surface
        // (degrees, 0 east and 90 north) and how far it bends that way.
        static readonly (float u, float v, float length, float radius, float heading, float hook)[] Spires =
        {
            (.08f, .66f, .46f, .13f, 60, .7f), (.30f, .80f, .40f, .12f, 120, .75f), (.50f, .62f, .48f, .14f, 30, .65f),
            (.86f, .70f, .44f, .13f, 150, .7f), (.95f, .35f, .36f, .11f, -40, .65f), (.20f, .30f, .38f, .11f, 200, .65f),
            (.62f, .22f, .34f, .10f, -120, .6f), (.40f, .45f, .26f, .09f, 80, .55f), (.75f, .48f, .30f, .10f, 10, .6f),
        };
        const int Rings = 12, Sides = 8, LipSegments = 40, LipSides = 8, Teeth = 7;

        public static Mesh Build()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            bool created = !mesh;
            if (created) mesh = new Mesh { name = "brood-world-shapes" };
            var positions = new List<Vector3>(); var normals = new List<Vector3>(); var colors = new List<Color>(); var glow = new List<Vector2>(); var triangles = new List<int>();
            foreach (var spire in Spires)
                AddSpire(Point(spire.u, spire.v), spire.heading, spire.length, spire.radius, spire.hook, 0, positions, normals, colors, glow, triangles);
            AddEntrance(positions, normals, colors, glow, triangles);
            mesh.Clear();
            mesh.SetVertices(positions); mesh.SetNormals(normals); mesh.SetColors(colors); mesh.SetUVs(0, glow); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            if (created) AssetDatabase.CreateAsset(mesh, MeshPath); else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        // The same mapping the hive shader uses: u turns about the vertical axis (0.5 faces the viewer at rest), v runs pole to pole.
        public static Vector3 Point(float u, float v)
        {
            float lon = (u - .5f) * Mathf.PI * 2, lat = (v - .5f) * Mathf.PI;
            return new Vector3(Mathf.Cos(lat) * Mathf.Sin(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Cos(lon));
        }
        static void Frame(Vector3 normal, out Vector3 east, out Vector3 north)
        {
            east = Vector3.Cross(Vector3.up, normal); if (east.sqrMagnitude < 1e-6f) east = Vector3.right; east.Normalize();
            north = Vector3.Cross(normal, east).normalized;
        }

        // A tapering tube rising from the surface along its normal and bending toward `heading`, its tip curling over (a hook).
        static void AddSpire(Vector3 basePoint, float heading, float length, float radius, float hook, float glowAmount,
            List<Vector3> positions, List<Vector3> normals, List<Color> colors, List<Vector2> glow, List<int> triangles)
        {
            var up = basePoint.normalized; Frame(up, out var east, out var north);
            float angle = heading * Mathf.Deg2Rad; var bend = (east * Mathf.Cos(angle) + north * Mathf.Sin(angle)).normalized;
            Vector3 At(float s) => up * (.985f + length * (s - .35f * s * s * s)) + bend * (length * hook * s * s);
            int start = positions.Count;
            for (int ring = 0; ring <= Rings; ring++)
            {
                float s = ring / (float)Rings;
                var centre = At(s); var tangent = (At(Mathf.Min(1, s + .02f)) - At(Mathf.Max(0, s - .02f))).normalized;
                var side = Vector3.Cross(tangent, bend); if (side.sqrMagnitude < 1e-6f) side = Vector3.Cross(tangent, up); side.Normalize();
                var other = Vector3.Cross(side, tangent).normalized;
                float r = radius * Mathf.Pow(1 - s, 1.15f) + .002f;
                var color = s < .5f ? Color.Lerp(Rock, Chitin, s * 2) : Color.Lerp(Chitin, ChitinTip, (s - .5f) * 2);
                for (int k = 0; k < Sides; k++)
                {
                    float a = k * Mathf.PI * 2 / Sides; var radial = side * Mathf.Cos(a) + other * Mathf.Sin(a);
                    positions.Add(centre + radial * r); normals.Add((radial + tangent * .35f).normalized); colors.Add(color); glow.Add(new Vector2(glowAmount, 0));
                }
            }
            for (int ring = 0; ring < Rings; ring++)
                for (int k = 0; k < Sides; k++)
                {
                    int a = start + ring * Sides + k, b = start + ring * Sides + (k + 1) % Sides, c = a + Sides, d = b + Sides;
                    triangles.AddRange(new[] { a, c, b, b, c, d });
                }
        }

        // The entrance: a raised lip of chitin around the big glowing cavity, its inner face lit green from below, with small
        // teeth hooking inward over the opening.
        static void AddEntrance(List<Vector3> positions, List<Vector3> normals, List<Color> colors, List<Vector2> glow, List<int> triangles)
        {
            var centre = Point(Entrance.x, Entrance.y); Frame(centre, out var east, out var north);
            Vector3 RingPoint(float theta) => (centre * Mathf.Cos(EntranceRadius) + (east * Mathf.Cos(theta) + north * Mathf.Sin(theta)) * Mathf.Sin(EntranceRadius)).normalized;
            int start = positions.Count;
            for (int segment = 0; segment <= LipSegments; segment++)
            {
                float theta = segment * Mathf.PI * 2 / LipSegments;
                var q = RingPoint(theta); var inward = (centre - q * Vector3.Dot(centre, q)).normalized;   // toward the opening, along the surface
                // A lip that swells and dips around the rim so it reads as grown, not turned.
                float thickness = LipThickness * (1 + .35f * Mathf.Sin(theta * 3 + .7f));
                var core = q * (1 + thickness * .55f);
                for (int k = 0; k < LipSides; k++)
                {
                    float a = k * Mathf.PI * 2 / LipSides; var radial = q * Mathf.Cos(a) + inward * Mathf.Sin(a);
                    positions.Add(core + radial * thickness); normals.Add(radial);
                    float inner = Mathf.Max(0, Mathf.Sin(a));   // the face toward the opening catches its glow
                    colors.Add(Color.Lerp(Color.Lerp(Rock, Chitin, .7f), Rock, inner * .6f)); glow.Add(new Vector2(inner * .55f, 0));
                }
            }
            for (int segment = 0; segment < LipSegments; segment++)
                for (int k = 0; k < LipSides; k++)
                {
                    int a = start + segment * LipSides + k, b = start + segment * LipSides + (k + 1) % LipSides, c = a + LipSides, d = b + LipSides;
                    triangles.AddRange(new[] { a, b, c, b, d, c });
                }
            for (int tooth = 0; tooth < Teeth; tooth++)
            {
                float theta = (tooth + .3f) * Mathf.PI * 2 / Teeth;
                var q = RingPoint(theta); Frame(q, out var e, out var n);
                var inward = (centre - q * Vector3.Dot(centre, q)).normalized;
                float heading = Mathf.Atan2(Vector3.Dot(inward, n), Vector3.Dot(inward, e)) * Mathf.Rad2Deg;
                AddSpire(q * (1 + LipThickness), heading, .1f + .03f * (tooth % 3), .026f, .9f, .25f, positions, normals, colors, glow, triangles);
            }
        }
    }
}
