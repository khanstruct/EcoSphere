using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // New systems: a star of a random color (yellow, red, green, blue, white or purple, equally weighted for now) unless an
    // unlocked black hole wins its roll, and 4-6 planets. New sun types are seeded once; later Inspector edits stay.
    public static class SystemGenerationTools
    {
        const string Suns = "Assets/EcoSphere/Art/Suns/";
        // id, name, core, surface, spot, corona (the animated sun shader's colors)
        static readonly (string id, string name, Color core, Color surface, Color spot, Color corona)[] Colors =
        {
            ("red-star", "Red Star", new Color(1, .86f, .72f), new Color(.95f, .36f, .12f), new Color(.42f, .05f, .02f), new Color(1, .46f, .26f)),
            ("green-star", "Green Star", new Color(.9f, 1, .86f), new Color(.38f, .86f, .32f), new Color(.05f, .3f, .08f), new Color(.56f, 1, .5f)),
            ("blue-star", "Blue Star", new Color(.9f, .95f, 1), new Color(.36f, .6f, 1), new Color(.08f, .16f, .5f), new Color(.56f, .76f, 1)),
            ("white-star", "White Star", new Color(1, 1, 1), new Color(.93f, .95f, 1), new Color(.6f, .64f, .74f), new Color(.95f, .97f, 1)),
            ("purple-star", "Purple Star", new Color(.97f, .88f, 1), new Color(.7f, .36f, .95f), new Color(.24f, .05f, .4f), new Color(.86f, .56f, 1)),
        };

        public static void Seed(WorldCatalog catalog)
        {
            var yellow = catalog.Sun(catalog.defaultSunTypeId);
            if (yellow.colorWeight <= 0) yellow.colorWeight = 1;
            foreach (var color in Colors)
            {
                if (catalog.Sun(color.id) != null) continue;
                var sun = new SunTypeDefinition { id = color.id, displayName = color.name, colorWeight = 1,
                    sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Suns + color.id.Replace("-star", "-sun") + ".png") };
                sun.appearance.coreColor = color.core; sun.appearance.surfaceColor = color.surface;
                sun.appearance.spotColor = color.spot; sun.appearance.coronaColor = color.corona;
                catalog.sunTypes.Add(sun);
            }
            var audio = GameAudioSettings.Current;
            if (!audio.newSystemAvailable) { audio.newSystemAvailable = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EcoSphere/Audio/Voice/new-system-available.mp3"); EditorUtility.SetDirty(audio); }
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("System generation: " + message); }
            var catalog = WorldCatalog.Current; catalog.Validate();
            var colors = new List<string> { catalog.defaultSunTypeId };
            foreach (var color in Colors) colors.Add(color.id);
            foreach (var id in colors)
            {
                var sun = catalog.Sun(id);
                Expect(sun != null && sun.isStar && sun.colorWeight > 0 && sun.sprite && sun.minimumSystem == 2, id + " is a star color new systems can pick");
            }
            Expect(GameAudioSettings.Current.newSystemAvailable && GameAudioSettings.Current.newSystemAvailable.name == "new-system-available", "a new system is announced with new-system-available");
            Expect(catalog.minimumPlanetsPerSystem == 4 && catalog.maximumPlanetsPerSystem == 6, "systems have 4-6 planets");
            // No world asks for more spheres than the player owns when it is made (never below the minimum of 4).
            int[] extra = { SphereIds.Sunlight, SphereIds.Stone, SphereIds.Lava };
            for (int owned = 0; owned <= extra.Length; owned++)
            {
                var player = new PlayerProfile { universeSeed = 99 + owned };
                for (int i = 0; i < owned; i++) player.unlockedSpheres.Add(extra[i]);
                int cap = Mathf.Max(catalog.minimumProceduralSpheres, ProfileService.OwnedSphereCount(player));
                for (int number = 1; number <= 40; number++)
                    foreach (var world in WorldGeneration.GetOrCreate(player, catalog, number).worlds)
                        if (world.IsProcedural) Expect(world.RequiredSpheres >= 4 && world.RequiredSpheres <= cap,
                            $"a world needs {world.RequiredSpheres} spheres while the player owns {ProfileService.OwnedSphereCount(player)}");
            }

            // Through the real generation path, with black holes unlocked.
            var profile = new PlayerProfile { universeSeed = 2024 };
            foreach (var sun in catalog.sunTypes) if (sun.unlockedBy) profile.unlockedAnomalies.Add(sun.unlockedBy.id);
            var suns = new Dictionary<string, int>(); var planets = new Dictionary<int, int>(); int stars = 0;
            const int Count = 300;
            for (int number = 1; number <= Count; number++)
            {
                var system = WorldGeneration.GetOrCreate(profile, catalog, number);
                Expect(system.worlds.Count >= 4 && system.worlds.Count <= 6, $"System {number} has {system.worlds.Count} planets");
                planets[system.worlds.Count] = planets.TryGetValue(system.worlds.Count, out int p) ? p + 1 : 1;
                if (number == 1) { Expect(system.sunTypeId == catalog.defaultSunTypeId, "System 1 keeps the yellow star"); continue; }
                suns[system.sunTypeId] = suns.TryGetValue(system.sunTypeId, out int s) ? s + 1 : 1;
                if (catalog.Sun(system.sunTypeId).isStar) stars++;
            }
            for (int count = 4; count <= 6; count++) Expect(planets.ContainsKey(count) && planets[count] > Count / 5, $"{count}-planet systems appear ({(planets.TryGetValue(count, out int n) ? n : 0)})");
            foreach (var id in colors)
            {
                float share = (suns.TryGetValue(id, out int c) ? c : 0) / (float)stars;
                Expect(Mathf.Abs(share - 1f / colors.Count) < .06f, $"{id} is picked about equally ({share:0%} of star systems)");
            }
            Expect(suns.ContainsKey(BlackHoleTools.SunId), "unlocked black holes still replace some suns");
            Debug.Log("ECOSPHERE_SYSTEM_GENERATION_PASSED: 4-6 planets (" + planets[4] + "/" + planets[5] + "/" + planets[6] + "); six equally weighted star colors; black holes when unlocked");
        }
        // Run with -noDevMode -systemNavigationSmoke.
        public static void Smoke() { WorldCatalogTools.Configure(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SystemSceneTools.ScenePath); EditorApplication.isPlaying = true; }
    }
}
