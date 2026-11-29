using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // Where a world's rainbows sit: up to PlanetVisualStyle.rainbowStarts.Length circles from the world's seed, each a
    // random size (never large), away from the poles and never overlapping. The same seed gives the same layout in
    // Gameplay, Results and the System screen.
    public static class RainbowLayout
    {
        public struct Bow { public float longitude, latitude, radius; }   // radians
        public static float Separation(Bow a, Bow b)
        {
            Vector3 Dir(Bow bow) => new Vector3(Mathf.Cos(bow.latitude) * Mathf.Cos(bow.longitude), Mathf.Sin(bow.latitude), Mathf.Cos(bow.latitude) * Mathf.Sin(bow.longitude));
            return Mathf.Acos(Mathf.Clamp(Vector3.Dot(Dir(a), Dir(b)), -1, 1));
        }
        public static List<Bow> For(int seed, PlanetVisualStyle style)
        {
            var random = new System.Random(seed ^ 0x7a1b0);
            var bows = new List<Bow>();
            float gap = style.rainbowGapDegrees * Mathf.Deg2Rad, maxLatitude = style.rainbowMaxLatitude * Mathf.Deg2Rad;
            for (int attempt = 0; attempt < 400 && bows.Count < style.rainbowStarts.Length; attempt++)
            {
                float radius = Mathf.Lerp(style.rainbowRadiusDegrees.x, style.rainbowRadiusDegrees.y, (float)random.NextDouble()) * Mathf.Deg2Rad;
                // Uniform over the band's area, kept clear of the poles by the whole circle.
                float limit = Mathf.Max(0, maxLatitude - radius);
                var bow = new Bow { longitude = (float)(random.NextDouble() * Mathf.PI * 2),
                    latitude = Mathf.Asin(Mathf.Lerp(-Mathf.Sin(limit), Mathf.Sin(limit), (float)random.NextDouble())), radius = radius };
                bool clear = true;
                foreach (var other in bows) if (Separation(bow, other) < bow.radius + other.radius + gap) { clear = false; break; }
                if (clear) bows.Add(bow);
            }
            return bows;
        }
        // Each rainbow's intensity for the RainbowPotential stat: the first builds from its start, and each later one starts
        // once the one before it is nearly full (rainbowStarts), building over rainbowRamp.
        public static float Intensity(int index, float potential, PlanetVisualStyle style) =>
            index < style.rainbowStarts.Length ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(style.rainbowStarts[index], style.rainbowStarts[index] + style.rainbowRamp, potential)) : 0;
    }

    // Circular rainbows in the atmosphere (EcoSphere/Planet Rainbow on a thin shell), driven by RainbowPotential (Sunlight with
    // water). They drift with the clouds (the clouds' drift phase), fade on the night side and in the Results night view,
    // and sit where RainbowLayout puts them. Shared by the gameplay planet (PlanetSurface) and previews (SpherePreview).
    public sealed class PlanetRainbows : MonoBehaviour
    {
        public const int Capacity = 3;   // the shader draws up to three
        static readonly int[] BowIds = { Shader.PropertyToID("_Bow0"), Shader.PropertyToID("_Bow1"), Shader.PropertyToID("_Bow2") };
        static readonly int DriftId = Shader.PropertyToID("_Drift");
        Renderer shell;
        PlanetClouds clouds;
        MaterialPropertyBlock properties;
        List<RainbowLayout.Bow> layout;
        int layoutSeed = int.MinValue;
        readonly float[] intensities = new float[Capacity];
        internal IReadOnlyList<RainbowLayout.Bow> Layout => layout;
        internal float IntensityOf(int index) => intensities[index];
        internal int VisibleCount { get { int count = 0; foreach (var value in intensities) if (value > .001f) count++; return count; } }
        internal bool ShellEnabled => shell && shell.enabled;

        public static PlanetRainbows Create(Transform globe, PlanetClouds clouds)
        {
            var style = PlanetVisualStyle.Current;
            if (!style || !style.rainbowMaterial) return null;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name = "Planet rainbows"; go.layer = globe.gameObject.layer;
            go.transform.SetParent(globe, false); go.transform.localScale = Vector3.one * style.rainbowShellScale;
            Destroy(go.GetComponent<Collider>());
            var rainbows = go.AddComponent<PlanetRainbows>(); rainbows.shell = go.GetComponent<Renderer>(); rainbows.clouds = clouds;
            rainbows.shell.sharedMaterial = style.rainbowMaterial; rainbows.shell.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rainbows.shell.receiveShadows = false; rainbows.properties = new MaterialPropertyBlock(); rainbows.shell.enabled = false;
            return rainbows;
        }

        public void SetAppearance(PlanetStats stats, int seed)
        {
            var style = PlanetVisualStyle.Current;
            if (layout == null || seed != layoutSeed) { layout = RainbowLayout.For(seed, style); layoutSeed = seed; }
            float potential = stats.RainbowPotential;
            for (int i = 0; i < Capacity; i++) intensities[i] = i < layout.Count ? RainbowLayout.Intensity(i, potential, style) : 0;
            Apply();
        }

        void Update() => Apply();

        void Apply()
        {
            if (!shell || layout == null) return;
            shell.enabled = VisibleCount > 0;
            float brightness = PlanetVisualStyle.Current.rainbowBrightness;
            for (int i = 0; i < Capacity; i++)
            {
                var bow = i < layout.Count ? layout[i] : default;
                properties.SetVector(BowIds[i], new Vector4(bow.longitude, bow.latitude, bow.radius, intensities[i] * brightness));
            }
            properties.SetFloat(DriftId, clouds ? clouds.Phase : 0);   // in pace with the clouds
            shell.SetPropertyBlock(properties);
        }
    }
}
