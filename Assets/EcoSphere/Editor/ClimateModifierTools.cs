using System;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // Close to the Sun and Far From the Sun: climate modifiers placed by distance from the sun. Natural for now (no anomaly).
    // New assets are seeded once; later Inspector edits stay.
    public static class ClimateModifierTools
    {
        const string Folder = "Assets/EcoSphere/Data/Worlds/Modifiers/";
        const string Icons = "Assets/EcoSphere/Art/UI/Modifiers/";
        public const float Chance = .35f;

        public static void Configure(WorldCatalog catalog)
        {
            Ensure(catalog, "close-to-sun", "Close to the Sun", "This world orbits close to its sun. It heats up quickly and cools down slowly.",
                "close-to-sun-v1.png", 1.5f, .6f, WorldModifierDefinition.SunDistance.NearestSlots);
            Ensure(catalog, "far-from-sun", "Far From the Sun", "This world orbits far from its sun. It cools down quickly and heats up slowly.",
                "far-from-sun-v2.png", .6f, 1.5f, WorldModifierDefinition.SunDistance.FarthestSlots);
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
            Validate();
        }

        static void Ensure(WorldCatalog catalog, string id, string label, string description, string icon, float heating, float cooling, WorldModifierDefinition.SunDistance placement)
        {
            string path = Folder + id + ".asset";
            ImportIcon(Icons + icon);
            var existing = AssetDatabase.LoadAssetAtPath<WorldModifierDefinition>(path);
            if (existing && !(existing is ClimateModifierDefinition))
            {
                // A placeholder from before this modifier had gameplay: replace it (saves refer to modifiers by id).
                catalog.proceduralModifiers.Remove(existing); AssetDatabase.DeleteAsset(path); existing = null;
            }
            var modifier = existing as ClimateModifierDefinition;
            if (!modifier)
            {
                modifier = ScriptableObject.CreateInstance<ClimateModifierDefinition>();
                modifier.id = id; modifier.displayName = label; modifier.description = description;
                modifier.icon = AssetDatabase.LoadAssetAtPath<Sprite>(Icons + icon);
                modifier.heating = heating; modifier.cooling = cooling;
                modifier.placement = placement; modifier.placementSlots = 2; modifier.proceduralChance = Chance; modifier.requiresStar = true;
                AssetDatabase.CreateAsset(modifier, path);
            }
            catalog.proceduralModifiers.RemoveAll(entry => !entry);
            if (!catalog.proceduralModifiers.Contains(modifier)) catalog.proceduralModifiers.Add(modifier);
        }

        static void ImportIcon(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path) ?? throw new Exception("Missing modifier icon " + path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single; importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false; importer.wrapMode = TextureWrapMode.Clamp; importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 256; importer.SaveAndReimport();
        }

        // Run with -climateSmoke (DEV mode).
        public static void Smoke(){WorldCatalogTools.Configure();UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SystemSceneTools.ScenePath);EditorApplication.isPlaying=true;}
        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Climate modifiers: " + message); }
            var catalog = WorldCatalog.Current; catalog.Validate();
            var close = catalog.Modifier("close-to-sun") as ClimateModifierDefinition;
            var far = catalog.Modifier("far-from-sun") as ClimateModifierDefinition;
            Expect(close && far && close.HasGameplay && far.HasGameplay && !close.unlockedBy && !far.unlockedBy, "both are natural climate modifiers with gameplay");
            Expect(close.heating > 1 && close.cooling < 1 && far.heating < 1 && far.cooling > 1, "Close heats easily and cools slowly; Far the reverse");
            Expect(close.placement == WorldModifierDefinition.SunDistance.NearestSlots && far.placement == WorldModifierDefinition.SunDistance.FarthestSlots &&
                close.placementSlots + far.placementSlots <= catalog.minimumPlanetsPerSystem, "Close sits on the nearest slots and Far on the farthest, never overlapping");
            foreach (var icon in new[] { close.icon, far.icon }) Expect(icon && icon.texture.width <= 256 && icon.texture.height <= 256, "icons stay within 256px");
            Expect(far.icon.texture.name == "far-from-sun-v2", "Far From the Sun uses its v2 icon");
            StarRequirementTools.Validate(catalog, close); StarRequirementTools.Validate(catalog, far);

            // The same composition under each climate: Close is warmer for heat and milder for cold, Far the reverse.
            // A partial share (with Void), so neither extreme is already pinned at the temperature limit.
            double[] World(ElementId element) { var totals = new double[ElementComposition.Capacity]; totals[(int)element] = 200; totals[(int)ElementId.Void] = 700; return totals; }
            float Temperature(ElementId element, PlanetClimate climate) => PlanetStatCalculator.Evaluate(World(element), climate).Temperature;
            var closeClimate = PlanetClimate.For(new WorldModifierDefinition[] { close }); var farClimate = PlanetClimate.For(new WorldModifierDefinition[] { far });
            float fireNeutral = Temperature(ElementId.Fire, PlanetClimate.Neutral), iceNeutral = Temperature(ElementId.Ice, PlanetClimate.Neutral);
            Expect(Temperature(ElementId.Fire, closeClimate) > fireNeutral && Temperature(ElementId.Fire, farClimate) < fireNeutral, "heat builds faster close to the sun and slower far from it");
            Expect(Temperature(ElementId.Ice, farClimate) < iceNeutral && Temperature(ElementId.Ice, closeClimate) > iceNeutral, "cold builds faster far from the sun and slower close to it");

            // Generation: only on their slots, never both on one world, at about their chance.
            int closeCount = 0, farCount = 0, eligible = 0, edgeClose = 0;
            var profile = new PlayerProfile { universeSeed = 911 };
            // Enough systems that the star-only share stays steady while rarer suns (black hole, neutron star) take some.
            for (int number = 2; number <= 300; number++)
            {
                var system = WorldGeneration.GetOrCreate(profile, catalog, number);
                for (int slot = 0; slot < system.worlds.Count; slot++)
                {
                    var world = system.worlds[slot];
                    bool hasClose = world.modifiers.Contains(close.id), hasFar = world.modifiers.Contains(far.id);
                    Expect(!hasClose || slot < close.placementSlots, "Close to the Sun landed on slot " + slot);
                    Expect(!hasFar || slot >= system.worlds.Count - far.placementSlots, "Far From the Sun landed on slot " + slot);
                    Expect(!(hasClose && hasFar), "a world got both Close and Far");
                    Expect(close.AllowsSun(catalog.Sun(system.sunTypeId)) || (!hasClose && !hasFar), "a black hole system got Close or Far From the Sun");
                    // Filled inward from the edge: the inner slot keeps it only when the edge slot has it.
                    Expect(!hasClose || slot == 0 || system.worlds[slot - 1].modifiers.Contains(close.id), "Close to the Sun on slot " + slot + " without the nearer slot");
                    Expect(!hasFar || slot == system.worlds.Count - 1 || system.worlds[slot + 1].modifiers.Contains(far.id), "Far From the Sun on slot " + slot + " without the farther slot");
                    // Only systems around a star can have them (requiresStar), and a structure may exclude them (a Dyson Sphere's Never
                    // list): black hole, neutron star and Dyson systems are left out of the share.
                    var structure = catalog.Structure(system);
                    if (world.IsProcedural && slot == 0 && close.AllowsSun(catalog.Sun(system.sunTypeId)) && (structure == null || structure.Allows(close))) { eligible++; if (hasClose) edgeClose++; }
                    if (hasClose) closeCount++; if (hasFar) farCount++;
                }
            }
            float closeShare = edgeClose / (float)Mathf.Max(1, eligible);   // the edge slot rolls at the full chance
            Expect(Mathf.Abs(closeShare - close.proceduralChance) < .08f, $"about {close.proceduralChance:0%} of the nearest (edge) worlds should be Close to the Sun (got {closeShare:0%})");
            Debug.Log($"ECOSPHERE_CLIMATE_MODIFIERS_PASSED: Fire {fireNeutral:0.00} -> close {Temperature(ElementId.Fire, closeClimate):0.00} / far {Temperature(ElementId.Fire, farClimate):0.00}; Ice {iceNeutral:0.00} -> close {Temperature(ElementId.Ice, closeClimate):0.00} / far {Temperature(ElementId.Ice, farClimate):0.00}; Close on {closeCount}, Far on {farCount} worlds over 79 systems ({closeShare:0%} of the nearest edge worlds)");
        }
    }
}
