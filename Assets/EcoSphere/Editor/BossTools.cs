using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // Boss systems (Docs/Boss-levels.md): every WorldCatalog.bossSystemInterval systems the Galaxy offers one path, to a boss.
    // The first tier is the Brood World. It stands where a sun would (Galaxy map, System screen, the level's low arch) as a lit
    // sphere of rock and violet ribs that turns slowly, with green cavities pulsing on their own and the sun corona tinted green
    // (EcoSphere/UI/Hive Sun, drawn from the equirectangular maps in Art/Suns/BroodWorld). Its one level plays the Alien Hive
    // with six spheres (fewer when the player owns fewer), no level modifiers and no natural spheres; a win plays the hive-defeated voice.
    // New values are seeded once; later Inspector edits stay.
    public static class BossTools
    {
        // The original Brood World painting: the sun type's sprite (a full quad the shader draws over), kept within 256 px.
        const string Art = "Assets/EcoSphere/Art/Suns/brood-world-v1.png", MaterialPath = "Assets/EcoSphere/Art/Suns/brood-world.mat";
        const string Maps = "Assets/EcoSphere/Art/Suns/BroodWorld/broodworld-";
        static readonly (string property, string file, bool color)[] Textures =
            { ("_AlbedoTex", "albedo-v1", true), ("_HeightTex", "heightmap-v1", false), ("_RoughnessTex", "roughness-mask-v1", false), ("_EmissionTex", "emission-mask-v1", false) };
        const string AnimatedSun = "Assets/EcoSphere/Art/Suns/animated-sun.mat", Folder = "Assets/EcoSphere/Data/Bosses/";
        const string Voice = "Assets/EcoSphere/Audio/Voice/hive-defeated.mp3", HivePath = "Assets/EcoSphere/Data/Worlds/Modifiers/alien-hive.asset";
        public const string BroodId = "brood-world", ShaderName = "EcoSphere/UI/Hive Sun";
        public const int BroodRecipeLimit = 20, BroodSpheres = 6, Interval = 5;
        // The green of the hive's glowing maw in the painting: the corona and the cavities' glow.
        public static readonly Color BroodGreen = new Color(.5f, .92f, .16f), CavityGreen = new Color(.55f, 1, .2f);
        // The info popup's only text: no Always section (the level's rules show in its own modifiers).
        public const string Flavor = "A dark species has begun spreading across the universe, corrupting worlds in its wake. They must be stopped.";

        public static void Seed(WorldCatalog catalog)
        {
            System.IO.Directory.CreateDirectory(Folder); AssetDatabase.Refresh();
            ImportSprite();
            foreach (var texture in Textures) ImportMap(Maps + texture.file + ".png", texture.color);
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            var shader = Shader.Find(ShaderName) ?? throw new Exception("Missing shader " + ShaderName);
            if (!material) { material = new Material(shader) { name = "brood-world" }; AssetDatabase.CreateAsset(material, MaterialPath); }
            if (material.shader != shader) material.shader = shader;
            // The existing sun corona and plasma masks (tinted green by the boss's appearance), and the hive's own maps.
            var animated = AssetDatabase.LoadAssetAtPath<Material>(AnimatedSun) ?? throw new Exception("Missing " + AnimatedSun);
            material.SetTexture("_CoronaTex", animated.GetTexture("_CoronaTex"));
            material.SetTexture("_PlasmaTex", animated.GetTexture("_PlasmaTex"));
            material.SetFloat("_DiscRadius", animated.GetFloat("_DiscRadius"));
            foreach (var texture in Textures) material.SetTexture(texture.property, AssetDatabase.LoadAssetAtPath<Texture2D>(Maps + texture.file + ".png"));
            EditorUtility.SetDirty(material);
            string path = Folder + BroodId + ".asset";
            var boss = AssetDatabase.LoadAssetAtPath<BossDefinition>(path);
            if (!boss)
            {
                boss = ScriptableObject.CreateInstance<BossDefinition>();
                boss.id = BroodId; boss.displayName = "Brood World"; boss.maximumRecipesFound = BroodRecipeLimit; boss.maximumSpheres = BroodSpheres;
                boss.sun = new SunTypeDefinition
                {
                    id = BroodId, displayName = "Brood World", isStar = false, systemChance = 0, colorWeight = 0, displayScale = 1,
                    // Hive Sun: coreColor is the cavities' glow, surfaceSpeed the turns per second, surfaceContrast the relief.
                    appearance = new SunAppearance { coronaColor = BroodGreen, coreColor = CavityGreen, surfaceSpeed = .008f, surfaceContrast = 1,
                        coronaSpeed = .03f, coronaStrength = 1.4f, glowStrength = .9f },
                    info = new SunInfo { flavor = Flavor },
                };
                AssetDatabase.CreateAsset(boss, path);
            }
            bool dirty = false;
            if (boss.sun.info.flavor != Flavor || !string.IsNullOrEmpty(boss.sun.info.always)) { boss.sun.info.flavor = Flavor; boss.sun.info.always = ""; dirty = true; }
            if (!boss.sun.sprite) { boss.sun.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art); dirty = true; }
            if (!boss.sun.material) { boss.sun.material = material; dirty = true; }
            // The hooked spires and the entrance's lip, rebuilt from code (BroodWorldShapes) and turning with the surface.
            var shapes = BroodWorldShapes.Build();
            if (!boss.sun.surfaceFeatures.mesh) { boss.sun.surfaceFeatures.mesh = shapes; dirty = true; }
            if (!boss.victoryVoice) { boss.victoryVoice = AssetDatabase.LoadAssetAtPath<AudioClip>(Voice); dirty = true; }
            var hive = AssetDatabase.LoadAssetAtPath<WorldModifierDefinition>(HivePath);
            if (boss.modifiers.Count == 0 && hive) { boss.modifiers.Add(hive); dirty = true; }
            if (dirty) EditorUtility.SetDirty(boss);
            catalog.bosses.RemoveAll(entry => !entry);   // e.g. a boss asset deleted by hand
            if (!catalog.bosses.Contains(boss)) catalog.bosses.Add(boss);
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        }

        static void ImportSprite()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Art) ?? throw new Exception("Missing Brood World art " + Art);
            var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
            if (importer.textureType == TextureImporterType.Sprite && settings.spriteMeshType == SpriteMeshType.FullRect && importer.maxTextureSize == 256 && importer.alphaIsTransparency) return;
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            // A full quad like every sun sprite: the shader draws the sphere and corona across the whole image.
            importer.ReadTextureSettings(settings); settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings);
            importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.maxTextureSize = 256;
            importer.wrapMode = TextureWrapMode.Clamp; importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        // Equirectangular maps: wrapped around the sphere (repeat), clamped at the poles, mipmapped for the small Galaxy sun.
        static void ImportMap(string path, bool color)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path) ?? throw new Exception("Missing Brood World map " + path);
            if (importer.textureType == TextureImporterType.Default && importer.sRGBTexture == color && importer.mipmapEnabled && importer.wrapModeU == TextureWrapMode.Repeat &&
                importer.wrapModeV == TextureWrapMode.Clamp && importer.maxTextureSize == 256 && importer.npotScale == TextureImporterNPOTScale.None) return;
            importer.textureType = TextureImporterType.Default; importer.sRGBTexture = color; importer.mipmapEnabled = true;
            importer.wrapModeU = TextureWrapMode.Repeat; importer.wrapModeV = TextureWrapMode.Clamp; importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = 256; importer.npotScale = TextureImporterNPOTScale.None; importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Bosses: " + message); }
            var catalog = WorldCatalog.Current; catalog.Validate();
            var boss = catalog.Boss(BroodId);
            Expect(boss && catalog.bosses.Count > 0 && catalog.bosses[0] == boss && boss.maximumRecipesFound == BroodRecipeLimit, "the Brood World is the first tier, met under 20 recipes");
            Expect(catalog.bossSystemInterval == Interval && catalog.IsBossSystem(5) && catalog.IsBossSystem(10) && !catalog.IsBossSystem(4) && !catalog.IsBossSystem(6) && !catalog.IsBossSystem(1),
                "every 5th system is a boss system");
            var sun = catalog.Sun(BroodId);
            Expect(sun == boss.sun && catalog.BossWithSun(sun) == boss && !catalog.sunTypes.Contains(sun) && !sun.isStar && sun.systemChance == 0, "the boss's art is drawn as a sun but never rolled as one");
            var material = sun.material;
            Expect(material && material.shader.name == ShaderName && material.GetTexture("_CoronaTex") == AssetDatabase.LoadAssetAtPath<Material>(AnimatedSun).GetTexture("_CoronaTex"),
                "drawn by the hive sun shader with the sun corona texture");
            foreach (var entry in Textures)
            {
                var map = material.GetTexture(entry.property);
                Expect(map && map.name == "broodworld-" + entry.file && Mathf.Max(map.width, map.height) <= 256 && map.wrapModeU == TextureWrapMode.Repeat, entry.property + " wraps the sphere within 256 px");
            }
            Expect(sun.appearance.surfaceSpeed > 0 && sun.appearance.surfaceSpeed < .05f && sun.appearance.coreColor.g > sun.appearance.coreColor.r, "the sphere turns slowly and its cavities glow green");
            Expect(sun.appearance.coronaColor.g > sun.appearance.coronaColor.r * 1.5f && sun.appearance.coronaColor.g > sun.appearance.coronaColor.b * 3, "the corona is tinted green");
            Expect(catalog.DiscShare(sun) == 1, "the body fills a sun's disc");
            var shapes = sun.surfaceFeatures.mesh;
            Expect(shapes && AssetDatabase.GetAssetPath(shapes) == BroodWorldShapes.MeshPath && shapes.isReadable && shapes.vertexCount > 0 && shapes.colors.Length == shapes.vertexCount,
                "the spires and entrance are a readable mesh asset with colors");
            float reach = 0; foreach (var vertex in shapes.vertices) reach = Mathf.Max(reach, vertex.magnitude);
            Expect(reach > 1.25f && reach < 1.6f, $"the spires reach past the silhouette but stay inside the corona ({reach:0.00} of the radius)");
            var geometry = new SunSurfaceGeometry(sun, material);
            var front = new System.Collections.Generic.List<Vector3>(); var back = new System.Collections.Generic.List<Vector3>(); var colors = new System.Collections.Generic.List<Color>();
            geometry.Build(0, true, front, colors); geometry.Build(0, false, back, colors);
            Expect(front.Count > 0 && back.Count > 0 && front.Count + back.Count == shapes.triangles.Length, "the shapes split into front and back layers");
            var later = new System.Collections.Generic.List<Vector3>(); geometry.Build(30, true, later, colors);
            Expect(later.Count != front.Count || later[0] != front[0], "the shapes turn with the surface");
            var entrance = BroodWorldShapes.Point(BroodWorldShapes.Entrance.x, BroodWorldShapes.Entrance.y);
            Expect(entrance.y > .5f, "the entrance sits on the big glowing cavity in the northern hemisphere");
            var texture = sun.sprite.texture;
            Expect(texture.name == "brood-world-v1" && Mathf.Max(texture.width, texture.height) <= 256 && sun.sprite.vertices.Length == 4, "the painting imports within 256 px as a full quad");
            Expect(sun.info.flavor == Flavor && string.IsNullOrEmpty(sun.info.always) && sun.info.often.Count == 0 && sun.info.rarely.Count == 0, "the info shows only the dark species text");
            Expect(boss.centredOnSystemScreen && boss.replacesLevelPlanet, "the System screen centres the Brood World and the level shows it in the planet's place");
            Expect(boss.victoryVoice && boss.victoryVoice.name == "hive-defeated" && boss.ResultVoice(true) == boss.victoryVoice && !boss.ResultVoice(false), "winning plays hive-defeated; losing keeps Creation Failed");
            Expect(boss.modifiers.Count == 1 && boss.modifiers[0] is HiveModifierDefinition && catalog.reservedModifiers.Contains(boss.modifiers[0]) && !boss.levelModifiers && !boss.naturalSpheres,
                "the boss level plays the reserved Alien Hive, with no level modifiers or natural spheres");

            // Generation: one straight path to the boss, one world with only the hive, six spheres or every owned sphere if fewer.
            int bossSystems = 0;
            foreach (bool unlocked in new[] { false, true })
                for (int seed = 1; seed <= 40; seed++)
                {
                    var profile = new PlayerProfile { universeSeed = seed * 104729 };
                    if (unlocked) foreach (var anomaly in catalog.anomalies) profile.unlockedAnomalies.Add(anomaly.id);
                    for (int number = 2; number <= 30; number++)
                    {
                        var candidates = WorldGeneration.Candidates(profile, catalog, number);
                        Expect(candidates.Count == catalog.CandidateCount(number), "system " + number + " offers " + catalog.CandidateCount(number) + " paths");
                        if (!catalog.IsBossSystem(number)) { Expect(candidates.All(system => !system.IsBoss), "ordinary systems hold no boss"); continue; }
                        var system = candidates[0]; bossSystems++;
                        Expect(system.turn == 0 && system.bossId == BroodId && system.sunTypeId == BroodId && string.IsNullOrEmpty(system.structureId), "the boss path is straight ahead to the Brood World");
                        Expect(system.worlds.Count == 1 && system.worlds[0].IsProcedural, "a boss system has one world");
                        var world = system.worlds[0];
                        Expect(world.modifiers.SequenceEqual(new[] { boss.modifiers[0].id }), "the boss level has only the Alien Hive: " + string.Join(", ", world.modifiers));
                        Expect(world.naturalSpheres.Count == 0, "no natural spheres on the boss level");
                        Expect(world.RequiredSpheres == Mathf.Max(catalog.minimumProceduralSpheres, Mathf.Min(BroodSpheres, ProfileService.OwnedSphereCount(profile))), "the boss level asks for six spheres, or every owned sphere if fewer");
                    }
                }
            Expect(bossSystems > 0, "boss systems were generated");
            var collector = new PlayerProfile { universeSeed = 5 };
            foreach (var sphere in SphereCatalog.Current.spheres) if (sphere.AmmoEligible) collector.unlockedSpheres.Add(sphere.id);
            int owned = ProfileService.OwnedSphereCount(collector);
            Expect(owned > BroodSpheres && WorldGeneration.Candidates(collector, catalog, 5)[0].worlds[0].RequiredSpheres == BroodSpheres, "a large collection is capped at six spheres");
            // Past the recipe limit the last boss repeats (only the Brood World for now).
            foreach (var recipe in SphereCatalog.Current.recipeBook.recipes) collector.foundRecipes.Add(RecipeProgress.Key(recipe));
            Expect(CatalogueRecipe.FoundCount(collector) >= BroodRecipeLimit && catalog.BossFor(collector) == catalog.bosses[catalog.bosses.Count - 1], "past every limit the last boss repeats");

            // The Galaxy's one path survives a reload, and choosing it saves the boss system; GetSystem reaches it straight ahead.
            var service = new ProfileService();
            service.ReplaceForReload(new PlayerProfile { universeSeed = 9311 });
            for (int number = 1; number < Interval; number++) service.GetSystem(number);
            Expect(service.Frontier == Interval - 1 && service.NextCandidates().Count == 1, "after system 4 one path is offered");
            var reloaded = WorldSaveStore.Deserialize(JsonUtility.ToJson(service.Active));
            Expect(reloaded.candidates.Count == 1 && reloaded.candidates[0].bossId == BroodId, "the boss candidate reloads");
            service.ReplaceForReload(reloaded);
            var chosen = service.ChooseNextSystem(0);
            Expect(chosen.IsBoss && service.Active.systems.Count == Interval && service.Active.candidates.Count == 0, "choosing it saves the boss system");
            Expect(WorldSaveStore.Deserialize(JsonUtility.ToJson(service.Active)).systems[Interval - 1].bossId == BroodId, "the boss system reloads");
            var straight = new ProfileService(); straight.ReplaceForReload(new PlayerProfile { universeSeed = 9311 });
            Expect(straight.GetSystem(2 * Interval).number == 2 * Interval && straight.GetSystem(Interval).IsBoss && straight.GetSystem(2 * Interval).IsBoss, "systems reached straight ahead keep their bosses");
            Debug.Log("ECOSPHERE_BOSS_DATA_PASSED: every " + Interval + "th system is one path to the Brood World (" + bossSystems + " generated): one Alien Hive level " +
                "with six spheres (fewer if fewer are owned), no level modifiers or natural spheres; a turning lit hive with pulsing green cavities and a green corona; the hive-defeated voice on a win");
        }
    }
}
