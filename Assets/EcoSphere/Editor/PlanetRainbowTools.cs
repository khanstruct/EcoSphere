using System;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // The rainbow material, the Sunlight stat that (with water) drives rainbows, and checks on their layout and rules.
    public static class PlanetRainbowTools
    {
        const string MaterialPath = "Assets/EcoSphere/Art/Planets/planet-rainbow.mat";
        public static void Configure()
        {
            var shader = Shader.Find("EcoSphere/Planet Rainbow");
            if (!shader || ShaderUtil.ShaderHasError(shader)) throw new Exception("Planet rainbow shader failed");
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (!material) { material = new Material(shader) { name = "Planet rainbow" }; AssetDatabase.CreateAsset(material, MaterialPath); }
            material.shader = shader; EditorUtility.SetDirty(material);
            var style = PlanetVisualStyle.Current; style.rainbowMaterial = material; EditorUtility.SetDirty(style);
            // Sunlight lights the planet (with water it makes rainbows), alongside its warmth.
            var stats = PlanetStatCatalog.Current; stats.SeedEffects(ElementId.Sunlight, (PlanetStat.Sunlight, 1)); EditorUtility.SetDirty(stats);
            AssetDatabase.SaveAssets();
            Validate();
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Planet rainbows: " + message); }
            var style = PlanetVisualStyle.Current;
            Expect(style.rainbowMaterial && style.rainbowMaterial.shader.name == "EcoSphere/Planet Rainbow", "the rainbow material must use the rainbow shader");
            Expect(style.rainbowShellScale > style.cloudShellScale, "rainbows sit just above the clouds");
            var starts = style.rainbowStarts;
            Expect(starts != null && starts.Length >= 1 && starts.Length <= PlanetRainbows.Capacity && starts[0] == 0, "one to three rainbows, the first from the start");
            for (int i = 1; i < starts.Length; i++)
            {
                float previousAtStart = RainbowLayout.Intensity(i - 1, starts[i], style);
                Expect(starts[i] > starts[i - 1] && previousAtStart >= .8f && previousAtStart < 1, $"rainbow {i + 1} begins as rainbow {i} nears full ({previousAtStart:0.00})");
            }
            Expect(style.rainbowRadiusDegrees.x > 0 && style.rainbowRadiusDegrees.y >= style.rainbowRadiusDegrees.x && style.rainbowRadiusDegrees.y <= 20, "rainbows vary in size and are never large");

            // Layouts: for many worlds, the full number of rainbows, within the latitude band, sized in range, never overlapping.
            float limit = style.rainbowMaxLatitude * Mathf.Deg2Rad, gap = style.rainbowGapDegrees * Mathf.Deg2Rad;
            for (int seed = 0; seed < 500; seed++)
            {
                var bows = RainbowLayout.For(seed, style);
                Expect(bows.Count == starts.Length, $"world {seed} placed {bows.Count} of {starts.Length} rainbows");
                for (int a = 0; a < bows.Count; a++)
                {
                    float r = bows[a].radius * Mathf.Rad2Deg;
                    Expect(r >= style.rainbowRadiusDegrees.x - .001f && r <= style.rainbowRadiusDegrees.y + .001f, "a rainbow's size is out of range");
                    Expect(Mathf.Abs(bows[a].latitude) + bows[a].radius <= limit + .0001f, "a rainbow reaches toward a pole");
                    for (int b = a + 1; b < bows.Count; b++) Expect(RainbowLayout.Separation(bows[a], bows[b]) >= bows[a].radius + bows[b].radius + gap - .0001f, "two rainbows overlap");
                }
                Expect(RainbowLayout.For(seed, style)[0].longitude == bows[0].longitude, "the same world always gets the same rainbows");
            }

            // Light and water together: neither alone makes a rainbow; the stronger of liquid water and moisture counts.
            var profile = PlanetStatCatalog.Current.elements.Find(x => x.element == ElementId.Sunlight);
            Expect(profile != null && profile.effects.Exists(e => e.stat == PlanetStat.Sunlight && e.amount > 0), "the Sunlight element raises the Sunlight stat");
            double[] World(params (ElementId element, double amount)[] parts) { var w = new double[ElementComposition.Capacity]; foreach (var p in parts) w[(int)p.element] = p.amount; return w; }
            float sunOnly = PlanetStatCalculator.Evaluate(World((ElementId.Sunlight, 600), (ElementId.Stone, 600))).RainbowPotential;
            float waterOnly = PlanetStatCalculator.Evaluate(World((ElementId.Water, 600), (ElementId.Stone, 600))).RainbowPotential;
            float both = PlanetStatCalculator.Evaluate(World((ElementId.Sunlight, 600), (ElementId.Water, 600))).RainbowPotential;
            float share = PlanetStatCatalog.Current.rainbowFromLightAndWater;
            Expect(sunOnly == 0 && waterOnly == 0 && both > 0, $"rainbows need Sunlight with water (sun {sunOnly:0.00}, water {waterOnly:0.00}, both {both:0.00})");
            Expect(share > 0 && share < starts[Mathf.Min(1, starts.Length - 1)] && both <= share + .0001f,
                $"light and water are a subtle source: at most {share:0.00}, never a second rainbow (got {both:0.00})");
            var humid = new PlanetStats(); humid[PlanetStat.Sunlight] = 1; humid[PlanetStat.Moisture] = .5f; humid[PlanetStat.SurfaceWater] = .2f;
            Expect(Mathf.Approximately(humid.RainbowPotential, .5f * share), "the stronger of water and moisture counts");
            // The Rainbow sphere (1 Magic, 1 Sunlight, 2 Rainbow) raises rainbows moderately, well past light and water alone.
            float rainbowWorld = PlanetStatCalculator.Evaluate(World((ElementId.Rainbow, 600), (ElementId.Sunlight, 300), (ElementId.Magic, 300), (ElementId.Stone, 600))).RainbowPotential;
            Expect(rainbowWorld > both + .1f && rainbowWorld < 1, $"a Rainbow world builds more rainbows than light and water ({rainbowWorld:0.00} vs {both:0.00})");
            var direct = new PlanetStats(); direct[PlanetStat.Rainbow] = .7f;
            Expect(Mathf.Approximately(direct.RainbowPotential, .7f), "the Rainbow stat counts in full");
            Debug.Log("ECOSPHERE_PLANET_RAINBOW_DATA_PASSED: rainbow material, Sunlight with water, seeded non-overlapping layouts within ±" + style.rainbowMaxLatitude + "°; Sunlight + Water gives " + both.ToString("0.00") + " (subtle)");
        }
        // Run with -planetRainbowSmoke (DEV mode).
        public static void Smoke() { SphereIntroTools.Configure(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene(FirstTutorialTools.ScenePath); EditorApplication.isPlaying = true; }
    }
}
