using System;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // The Neutron Star anomaly (Gravity + Starlight, or Plasma + Gravity): once discovered, new systems may circle a neutron
    // star, a small spinning star with a halo and sweeping beams that pulses at random (EcoSphere/UI/Neutron Star).
    // New values are seeded once; later Inspector edits stay.
    public static class NeutronStarTools
    {
        const string Image = "Assets/EcoSphere/Art/Anomalies/neutron-star-discovery-v1.png";
        const string Surface = "Assets/EcoSphere/Art/Suns/neutron-star-surface-v1.png", Halo = "Assets/EcoSphere/Art/Suns/neutron-star-halo-v1.png",
            Beams = "Assets/EcoSphere/Art/Suns/neutron-star-beams-v1.png", MaterialPath = "Assets/EcoSphere/Art/Suns/neutron-star.mat";
        public const string Id = "neutron-star", ShaderName = "EcoSphere/UI/Neutron Star";
        public const string AnomalyText = "Gravity has crushed a star down to a tiny, spinning core. From now on, some systems you discover may circle a neutron star.";
        public const string Flavor = "A collapsed star no bigger than a city, spinning fast and sweeping its beams across the dark.";
        public const float Chance = .15f;

        public static void Seed(WorldCatalog catalog)
        {
            AnomalyTools.ImportImage(Image);
            var anomaly = AnomalyTools.Ensure(catalog, Id, "Neutron Star", AnomalyText, Image, ElementId.Gravity, ElementId.Starlight);
            if (anomaly.alsoUnlockedBy.Count == 0) { anomaly.alsoUnlockedBy.Add(new ElementPairEntry { first = ElementId.Plasma, second = ElementId.Gravity }); EditorUtility.SetDirty(anomaly); }
            Import(Surface, false, TextureWrapMode.Repeat); Import(Beams, false, TextureWrapMode.Clamp); Import(Halo, true, TextureWrapMode.Clamp);
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (!material)
            {
                material = new Material(Shader.Find(ShaderName)) { name = "neutron-star" };
                material.SetTexture("_SurfaceTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Surface));
                material.SetTexture("_HaloTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Halo));
                material.SetTexture("_BeamTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Beams));
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            if (catalog.Sun(Id) == null)
                catalog.sunTypes.Add(new SunTypeDefinition
                {
                    id = Id, displayName = "Neutron Star", sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Halo), material = material, isStar = false,
                    unlockedBy = anomaly, systemChance = Chance, minimumSystem = 2, colorWeight = 0,
                    // Surface tint, rim glow, halo and beam tint; speeds are turns per second (see the shader).
                    appearance = new SunAppearance { coreColor = Color.white, surfaceColor = new Color(.55f, .88f, 1), spotColor = Color.black, coronaColor = Color.white,
                        surfaceSpeed = .12f, coronaSpeed = .08f, surfaceContrast = 1, coronaStrength = 1.2f, glowStrength = 1 },
                    info = new SunInfo { flavor = Flavor },
                });
            var existing = catalog.Sun(Id); if (!existing.material) existing.material = material;   // e.g. after the material was rebuilt
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        }

        // Run with -neutronSmoke (DEV mode): configures the catalog, then opens the System screen.
        public static void Smoke() { WorldCatalogTools.Configure(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SystemSceneTools.ScenePath); EditorApplication.isPlaying = true; }

        static void Import(string path, bool sprite, TextureWrapMode wrapU)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path) ?? throw new Exception("Missing neutron star art " + path);
            var type = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
            var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
            // A sun sprite is a full quad like every sun's (SystemSceneTools): the shader draws the beams across the whole image,
            // and a tight mesh would cut them off at the halo's outline.
            bool fullRect = !sprite || settings.spriteMeshType == SpriteMeshType.FullRect;
            if (importer.textureType == type && importer.wrapModeU == wrapU && !importer.mipmapEnabled && importer.alphaIsTransparency && fullRect) return;
            importer.textureType = type;
            if (sprite)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.ReadTextureSettings(settings); settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings);
            }
            importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.maxTextureSize = 256;
            importer.wrapModeU = wrapU; importer.wrapModeV = TextureWrapMode.Clamp; importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Neutron Star: " + message); }
            var catalog = WorldCatalog.Current; catalog.Validate();
            var anomaly = catalog.Anomaly(Id);
            var pairs = anomaly ? System.Linq.Enumerable.ToList(anomaly.Pairs) : null;
            Expect(pairs != null && pairs.Count == 2 && pairs.Contains((ElementId.Gravity, ElementId.Starlight)) && pairs.Contains((ElementId.Plasma, ElementId.Gravity)),
                "the anomaly is Gravity + Starlight or Plasma + Gravity");
            Expect(anomaly.image && anomaly.image.texture.name == "neutron-star-discovery-v1" && anomaly.image.texture.width <= 256 && anomaly.image.texture.height <= 256,
                "the discovery shows the neutron star image (256px max)");
            var sun = catalog.Sun(Id); var star = catalog.Sun(catalog.defaultSunTypeId);
            Expect(sun != null && !sun.isStar && sun.unlockedBy == anomaly && sun.colorWeight == 0 && !string.IsNullOrWhiteSpace(sun.info.flavor),
                "the neutron star sun is unlocked by the anomaly, isn't a colored star and has flavor text");
            var material = sun.material;
            Expect(material && material.shader.name == ShaderName && material.GetTexture("_SurfaceTex") && material.GetTexture("_HaloTex") && material.GetTexture("_BeamTex"),
                "it is drawn by the neutron star shader with its surface, halo and beams");
            foreach (string texture in new[] { "_SurfaceTex", "_HaloTex", "_BeamTex" })
                Expect(Mathf.Max(material.GetTexture(texture).width, material.GetTexture(texture).height) <= 256, texture + " stays within 256px");
            float share = catalog.DiscShare(sun);
            Expect(catalog.DiscShare(star) == 1 && share < .6f, $"the neutron star is drawn smaller than other stars ({share:0%} of a star's disc)");
            Expect(material.GetFloat("_PulseScale") > 1.1f && material.GetFloat("_PulseChance") > 0 && material.GetFloat("_PulseSeconds") < 1 && sun.appearance.coronaSpeed != 0,
                "it pulses briefly at random and its beams turn");
            AnomalySunTools.CheckGeneration(catalog, sun, "neutron star");
            Debug.Log("ECOSPHERE_NEUTRON_STAR_DATA_PASSED: Gravity + Starlight or Plasma + Gravity unlocks neutron star systems at " + sun.systemChance.ToString("0%") +
                " per new system; drawn at " + share.ToString("0%") + " of a star's size with a halo, beams and random pulses");
        }

    }
}
