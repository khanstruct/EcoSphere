using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace EcoSphere.Editor
{
    // The Dyson Sphere: a structure around a random-colored star in 20% of new systems once the Dyson Sphere anomaly (UFO +
    // Sunlight) is found. Civilization and Technology yield more and Sunlight less there; Close to the Sun, Far From the Sun and
    // Eclipse never appear. Its Often modifiers (Defense Grid, Depletion, Smog) are added to info.often as each is built, and
    // still only appear once unlocked. Seeded once; later Inspector edits stay.
    public static class DysonTools
    {
        public const string Id = "dyson-sphere";
        const string Albedo = "Assets/EcoSphere/Art/Suns/dyson-band-albedo-v1.png", Mask = "Assets/EcoSphere/Art/Suns/dyson-band-emission-mask-v1.png";

        // Fills band fields added after the structure was first seeded; runs before anything validates the catalog.
        public static void Backfill(WorldCatalog catalog)
        {
            var existing = catalog.Structure(Id);
            if (existing == null) return;
            if (!existing.bands.uiShader || existing.bands.levelRadiusScale <= 0)
            {
                existing.bands.uiShader = Shader.Find("EcoSphere/UI/Sun Band"); if (existing.bands.levelRadiusScale <= 0) existing.bands.levelRadiusScale = .82f;
                EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
            }
        }

        // The modifiers a Dyson system often has, by id; each joins info.often once it exists with gameplay.
        static readonly string[] OftenIds = { "defense-grid", "depletion", "smog" };

        public static void Configure(WorldCatalog catalog)
        {
            Import(Albedo, true); Import(Mask, false);
            if (catalog.Structure(Id) is SunStructureDefinition built) { AddOften(catalog, built); return; }
            var structure = new SunStructureDefinition
            {
                id = Id, displayName = "Dyson Sphere", unlockedBy = catalog.Anomaly(Id), systemChance = .2f, minimumSystem = 2,
                yields = new List<ElementYieldScale> { new ElementYieldScale { element = ElementId.Civilization, scale = 1.25f },
                    new ElementYieldScale { element = ElementId.Technology, scale = 1.25f }, new ElementYieldScale { element = ElementId.Sunlight, scale = .75f } },
            };
            structure.info.flavor = "An advanced species seems to have built a megastructure around this star.";
            structure.info.always = "Civilization and Technology yield more; Sunlight yields less.";
            foreach (string id in new[] { "close-to-sun", "far-from-sun", "eclipse" })
                if (catalog.Modifier(id) is WorldModifierDefinition never) structure.info.never.Add(never);
            var bands = structure.bands;
            bands.albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(Albedo); bands.emissionMask = AssetDatabase.LoadAssetAtPath<Texture2D>(Mask);
            bands.glowStrength = 2.4f; bands.shader = Shader.Find("EcoSphere/Sun Band"); bands.uiShader = Shader.Find("EcoSphere/UI/Sun Band");
            // Three belts at different tilts and speeds, one turning the other way; each also tumbles slowly about its own diameter
            // (its own axis, pace and starting point) so the rings sweep around the star without moving in lockstep.
            bands.orbits.Add(new SunBandOrbit { radius = 1.3f, elevation = 30, tilt = 18, width = .18f, speed = .018f, tumbleSpeed = 6, tumbleAxis = 90, tumblePhase = 0 });
            bands.orbits.Add(new SunBandOrbit { radius = 1.45f, elevation = 40, tilt = -34, width = .16f, speed = -.024f, tumbleSpeed = -4.5f, tumbleAxis = 35, tumblePhase = 120 });
            bands.orbits.Add(new SunBandOrbit { radius = 1.6f, elevation = 22, tilt = 68, width = .15f, speed = .012f, tumbleSpeed = 7.5f, tumbleAxis = 140, tumblePhase = 240 });
            catalog.sunStructures.Add(structure);
            AddOften(catalog, structure);
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        }

        static void AddOften(WorldCatalog catalog, SunStructureDefinition structure)
        {
            // A modifier asset that was deleted and seeded again leaves a missing entry behind; drop those first.
            bool changed = structure.info.often.RemoveAll(modifier => !modifier) > 0;
            foreach (var modifier in catalog.proceduralModifiers)
                if (modifier && modifier.HasGameplay && Array.IndexOf(OftenIds, modifier.id) >= 0 && !structure.info.often.Contains(modifier)) { structure.info.often.Add(modifier); changed = true; }
            if (changed) { EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets(); }
        }

        static void Import(string path, bool color)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path) ?? throw new Exception("Missing Dyson band texture " + path);
            importer.textureType = TextureImporterType.Default; importer.sRGBTexture = color; importer.alphaIsTransparency = color;
            importer.wrapModeU = TextureWrapMode.Repeat; importer.wrapModeV = TextureWrapMode.Clamp; importer.mipmapEnabled = true;
            importer.maxTextureSize = 256; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Dyson Sphere: " + message); }
            var catalog = WorldCatalog.Current; catalog.Validate();
            var dyson = catalog.Structure(Id);
            Expect(dyson != null && dyson.unlockedBy == catalog.Anomaly(Id) && dyson.unlockedBy.first == ElementId.UFO && dyson.unlockedBy.second == ElementId.Sunlight,
                "the Dyson Sphere anomaly (UFO + Sunlight) unlocks it");
            Expect(Mathf.Approximately(dyson.systemChance, .2f) && dyson.bands.orbits.Count == 3, "20% of new systems, with three bands");
            Expect(dyson.YieldScale(ElementId.Civilization) > 1 && dyson.YieldScale(ElementId.Technology) > 1 && dyson.YieldScale(ElementId.Sunlight) < 1 && dyson.YieldScale(ElementId.Fire) == 1,
                "Civilization and Technology yield more, Sunlight less, others unchanged");
            foreach (string id in new[] { "close-to-sun", "far-from-sun", "eclipse" }) Expect(!dyson.Allows(catalog.Modifier(id) as WorldModifierDefinition), id + " never appears around a Dyson Sphere");

            // Through real generation, with the anomaly owned (outside DEV): about 20% of later systems, all around real stars of
            // random colors, never all three paths, and never a Never modifier there.
            var settings = Resources.Load<DevelopmentSettings>("DevelopmentSettings"); bool dev = settings.devModeEnabled;
            try
            {
                settings.devModeEnabled = false;
                var profile = new PlayerProfile { universeSeed = 314 };
                foreach (var anomaly in catalog.anomalies) profile.unlockedAnomalies.Add(anomaly.id);
                int built = 0, total = 0; var colors = new HashSet<string>();
                for (int number = 2; number <= 301; number++)
                {
                    var paths = WorldGeneration.Candidates(profile, catalog, number);
                    Expect(!paths.TrueForAll(system => system.structureId == Id), "system " + number + " offers three Dyson paths");
                    foreach (var system in paths)
                    {
                        total++;
                        if (system.structureId != Id) continue;
                        built++; colors.Add(system.sunTypeId);
                        Expect(catalog.Sun(system.sunTypeId).isStar, "a Dyson Sphere around a " + system.sunTypeId);
                        foreach (var world in system.worlds)
                            foreach (string id in world.modifiers) Expect(dyson.Allows(catalog.Modifier(id) as WorldModifierDefinition), id + " appeared around a Dyson Sphere");
                    }
                }
                float share = built / (float)total;
                Expect(share > .12f && share < .24f, "about 20% of systems (" + share.ToString("0%") + ")");
                Expect(colors.Count >= 4, "Dyson Spheres surround stars of many colors (" + colors.Count + ")");
                var locked = new PlayerProfile { universeSeed = 314 };
                for (int number = 2; number <= 40; number++) foreach (var system in WorldGeneration.Candidates(locked, catalog, number)) Expect(string.IsNullOrEmpty(system.structureId), "no Dyson Sphere before its anomaly");
                Debug.Log("ECOSPHERE_DYSON_DATA_PASSED: " + share.ToString("0%") + " of systems around " + colors.Count + " star colors; never without the anomaly or all three paths");
            }
            finally { settings.devModeEnabled = dev; }
            // The ledger applies the yield scale.
            var totals = new double[ElementComposition.Capacity]; var ledger = new ElementLedger(totals); ledger.SetYieldScale(dyson.YieldScale);
            var civilization = SphereCatalog.Current.Get(SphereIds.Civilization); ledger.Add(civilization, 100);
            var expected = new double[totals.Length]; civilization.AddContributions(expected, 100);
            Expect(Math.Abs(totals[(int)ElementId.Civilization] - expected[(int)ElementId.Civilization] * 1.25) < 1e-9 && Math.Abs(totals[(int)ElementId.Human] - expected[(int)ElementId.Human]) < 1e-9,
                "a Dyson system's ledger scales Civilization's yield and leaves Human alone");
        }
    }
}
