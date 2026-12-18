using UnityEditor;
using UnityEditor.SceneManagement;
namespace EcoSphere.Editor
{
    // Setup and checks for newly added spheres. Each label names an Art/Spheres/<Label> folder with surface and icon art.
    public static class SphereIntroTools
    {
        // (label, art version). Fish has only an icon in its folder (it borrows Water's surface); Civilization's v2 is its house icon; Bird uses its v1 surface and v2 icon.
        static readonly (string label,string version)[] Spheres = { ("Civilization","v2"), ("Magic","v1"), ("Technology","v1"), ("Spirit","v1"), ("Forest","v1"), ("Fish","v2"), ("Sand","v1"), ("Bird","v1"), ("Bird","v2"), ("Metal","v1"), ("Metal","v2"), ("Wind","v1"), ("Lava","v1"), ("Lava","v2"), ("Mountain","v1"), ("Obsidian","v1"), ("Volcano","v1"), ("Lightning","v1"), ("Tools","v1"), ("Moon","v1"), ("Reptile","v1"), ("Mammal","v1"), ("Human","v1"), ("Gravity","v1"), ("Magnet","v1"), ("Beast","v1"), ("Livestock","v1"), ("Storm","v1"), ("Rainbow","v1"), ("Rainbow","v2"),
            ("Glass","v1"), ("Blizzard","v1"), ("Algae","v1"), ("Oil","v1"), ("Brick","v1"), ("Flower","v1"), ("Ocean","v1"), ("Swamp","v1"), ("Farm","v1"),
            ("Industry","v1"), ("LeyLines","v1"), ("Glacier","v1"), ("Glacier","v2"), ("Firefly","v1"), ("Portal","v1"), ("Robot","v1"), ("Plankton","v1"), ("Insect","v1"), ("Time","v1"), ("Steam","v1"), ("Meteor","v1"), ("Island","v1"), ("Cactus","v1"), ("Fossil","v1"), ("Starlight","v1"), ("Constellation","v1"), ("Coal","v1"), ("Mining","v1"), ("Navigation","v1"), ("UFO","v1"), ("Spark","v1"), ("Spark","v2"), ("Plasma","v1"), ("Diamond","v1"), ("Dust","v1") };

        // Imports the art, seeds the spheres and their planet profiles, then validates the catalog and city light data.
        public static void Configure()
        {
            foreach (var (label,version) in Spheres) SphereCatalogTools.ImportSphereArt(label,version);
            SphereCatalogTools.Configure();
            // Forest became an element after its sphere was first created: re-apply its namesake and contributions.
            SphereCatalogTools.ReseedSphere(SphereIds.Forest,ElementId.Forest);
            // Civilization moved to its house icon so it no longer looks like Sand; Stone moved to its v3 icon.
            SphereCatalogTools.ImportSphereArt("Stone","v3");
            SphereCatalogTools.ReapplyArt(SphereIds.Civilization);
            SphereCatalogTools.ReapplyArt(SphereIds.Stone);
            // Civilization's Civilization is now capped by Human: re-apply its contributions.
            SphereCatalogTools.ReseedSphere(SphereIds.Civilization,ElementId.Civilization);
            // Crystal now cracks on its first hit and shatters on the next.
            SphereCatalogTools.ConfigureCrystalDamage();
            // Spirit lost its recipe and now occurs naturally.
            SphereCatalogTools.SeedNaturalWeight(SphereIds.Spirit);
            SphereCatalogTools.SeedNaturalWeight(SphereIds.Oil);   // Oil's recipes need spheres not made yet; it occurs naturally like Spirit
            // Mountain, Wind and Fish now lead their own spheres (2 of their namesake), so their recipes can be reached.
            SphereCatalogTools.ReseedSphere(SphereIds.Mountain,ElementId.Mountain);
            SphereCatalogTools.ReseedSphere(SphereIds.Wind,ElementId.Wind);
            SphereCatalogTools.ReseedSphere(SphereIds.Fish,ElementId.Fish);
            // Fish, Bird and Civilization: 2 of their namesake plus their partner elements, uncapped.
            SphereCatalogTools.ReseedSphere(SphereIds.Bird,ElementId.Bird);
            SphereCatalogTools.ReseedSphere(SphereIds.Civilization,ElementId.Civilization);
            // Storm leads with Storm now (2 Storm, 1 Wind, 1 Water), so Ice + Storm (Blizzard) and Sunlight + Storm (Rainbow) can be reached.
            SphereCatalogTools.ReseedSphere(SphereIds.Storm,ElementId.Storm);
            // Meteor burns red as it falls.
            SphereCatalogTools.ReapplyExtras(SphereIds.Meteor);
            // Lava's v2 icon and Metal's v2 surface replace their v1 art.
            SphereCatalogTools.ReapplyArt(SphereIds.Lava);
            SphereCatalogTools.ReapplyArt(SphereIds.Metal);
            // Lightning moved from the atmosphere voice to electrosphere (which Spark shares).
            SphereCatalogTools.ReapplyVoice(SphereIds.Lightning);
            // Spark moved from Lightning's surface to its own lightened copy of it.
            SphereCatalogTools.ReapplyArt(SphereIds.Spark);
            // Profiles first: the color and city light checks below sample them.
            var planetStats=PlanetStatCatalog.Current;planetStats.EnsureProfiles();planetStats.SeedForest();
            // Mountain lifts the land well above the sea (Stone only roughens it): negative SurfaceWater lowers the sea level, plus rugged peaks.
            planetStats.SeedEffects(ElementId.Mountain,(PlanetStat.SurfaceWater,-.7f),(PlanetStat.TerrainRuggedness,1),(PlanetStat.Mineralization,.15f));
            // Lava and Volcano draw the glowing fissures through Magma (Fire is heat only) and warm the world only slightly.
            planetStats.SeedEffects(ElementId.Lava,(PlanetStat.Magma,1),(PlanetStat.Temperature,.3f));
            // Moon puts moons in orbit: one at a low share, more as it grows (thresholds on PlanetVisualStyle).
            planetStats.SeedEffects(ElementId.Moon,(PlanetStat.Moons,1));
            // Storm thickens and darkens the clouds, stirs the weather (more lightning) and raises humidity.
            planetStats.SeedEffects(ElementId.Storm,(PlanetStat.CloudCover,.4f),(PlanetStat.CloudThickness,.6f),(PlanetStat.CloudDarkness,.6f),(PlanetStat.WeatherActivity,.6f),(PlanetStat.ElectricalActivity,.4f),(PlanetStat.Moisture,.5f));
            // Rainbow rings the skies with rainbows (moderately, through the Rainbow stat).
            planetStats.SeedEffects(ElementId.Rainbow,(PlanetStat.Rainbow,.6f));
            // Magnet lights the poles with auroras.
            planetStats.SeedEffects(ElementId.Magnet,(PlanetStat.Aurora,1));
            // Diamond scatters brief sparkles over exposed land.
            planetStats.SeedEffects(ElementId.Diamond,(PlanetStat.Sparkle,1));
            // Island raises islands out of the sea; Glacier sets islands of ice floating on it.
            planetStats.SeedEffects(ElementId.Island,(PlanetStat.Islands,1));
            planetStats.SeedEffects(ElementId.Glacier,(PlanetStat.IceIslands,1));
            // Dust draws the planetary ring (PlanetRing), slightly thickens the clouds and greys them.
            planetStats.SeedEffects(ElementId.Dust,(PlanetStat.Ring,1),(PlanetStat.CloudCover,.15f),(PlanetStat.CloudDarkness,.3f));
            // Gravity makes a Dust ring more visible (it draws none by itself).
            planetStats.SeedEffects(ElementId.Gravity,(PlanetStat.RingVisibility,1));
            // Volcano also shakes the world, adds a few clouds darkened with ash, and builds new land.
            // Spark echoes Lightning's profile, scaled down (PlanetStatCatalog.ScaledProfiles).
            planetStats.SeedScaledProfiles();
            planetStats.SeedEffects(ElementId.Volcano,(PlanetStat.Magma,1),(PlanetStat.GeologicalActivity,1),(PlanetStat.Temperature,.25f),(PlanetStat.CloudCover,.25f),(PlanetStat.CloudDarkness,.5f),(PlanetStat.Pollution,.2f),(PlanetStat.SurfaceWater,-.4f),(PlanetStat.TerrainRuggedness,.8f));
            EditorUtility.SetDirty(planetStats);AssetDatabase.SaveAssets();
            CityLightTools.Configure();
            PlanetMoonTools.Configure();
            PlanetAuroraTools.Configure();
            PlanetRainbowTools.Configure();
            PlanetRingTools.Configure();
            ConfigureCrumble();
            SphereCatalogTools.Validate();
            PlanetStatChecks.Validate();
            ProgressionTools.Validate();   // every sphere reachable in normal play
        }

        const string CrumbleMaterialPath = "Assets/EcoSphere/Art/Effects/sphere-crumble.mat";
        // Saved particle material for eroding spheres' falling grains, referenced by SphereShapeStyle so builds include its shader.
        static void ConfigureCrumble()
        {
            System.IO.Directory.CreateDirectory("Assets/EcoSphere/Art/Effects");
            var material = AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(CrumbleMaterialPath);
            if (!material)
            {
                material = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = "Sphere crumble" };
                AssetDatabase.CreateAsset(material, CrumbleMaterialPath);
            }
            // Untextured, alpha-blended grains tinted by each particle's color.
            material.SetFloat("_Surface", 1); material.SetFloat("_Blend", 0);
            material.SetOverrideTag("RenderType", "Transparent"); material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0); material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetColor("_BaseColor", UnityEngine.Color.white);
            EditorUtility.SetDirty(material);
            var style = SphereShapeStyle.Current; style.burstMaterial = material; EditorUtility.SetDirty(style);
            AssetDatabase.SaveAssets();
            if (!style.burstMaterial || UnityEngine.Shader.Find("Universal Render Pipeline/Particles/Unlit") == null)
                throw new System.Exception("Crumble particle material missing");
        }
        // Run with -sphereIntroSmoke <sphere id> (DEV mode).
        public static void Smoke(){Configure();EditorSceneManager.OpenScene(SystemSceneTools.ScenePath);EditorApplication.isPlaying=true;}
    }
}
