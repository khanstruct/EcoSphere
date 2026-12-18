using System;
using UnityEditor;
using UnityEngine;

namespace EcoSphere.Editor
{
    // The opening of a level holding a naturally occurring sphere (EcoSphereNaturalIntro), and the one-per-system rule.
    public static class NaturalIntroTools
    {
        const string Voice = "Assets/EcoSphere/Audio/Voice/natural-element.mp3";

        public static void Seed()
        {
            var audio = GameAudioSettings.Current;
            if (!audio.naturalElement) { audio.naturalElement = AssetDatabase.LoadAssetAtPath<AudioClip>(Voice); EditorUtility.SetDirty(audio); }
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Natural element: " + message); }
            var catalog = WorldCatalog.Current; var intro = catalog.naturalElementIntro;
            Expect(GameAudioSettings.Current.naturalElement && GameAudioSettings.Current.naturalElement.name == "natural-element", "levels holding a natural sphere open with the natural-element voice");
            Expect(intro != null && intro.title == "Natural Element" && intro.scale > 1 && intro.holdSeconds >= .5f && intro.settleSeconds > 0 && intro.titleOutline > 0, "the intro shows the sphere large under an outlined \"Natural Element\" for about a second");
            // One natural sphere per system: the system holding Genesis Beta's Stone gets no rolled one, even at chance 1. After a system
            // holding one, the next naturalOccurrenceRestSystems systems roll none (Systems 2 and 3 rest after the tutorial's Stone).
            int rest = catalog.naturalOccurrenceRestSystems;
            Expect(rest * catalog.minimumPlanetsPerSystem >= 8, "at least eight levels lie between natural spheres (" + rest + " rest systems of " + catalog.minimumPlanetsPerSystem + "+ levels)");
            float chance = catalog.naturalOccurrenceChance;
            var settings = Resources.Load<DevelopmentSettings>("DevelopmentSettings"); bool dev = settings.devModeEnabled;
            try
            {
                catalog.naturalOccurrenceChance = 1; settings.devModeEnabled = false;
                for (int seed = 1; seed <= 20; seed++)
                {
                    var profile = new PlayerProfile { universeSeed = seed };
                    int restLeft = 0;
                    for (int number = 1; number <= 12; number++)
                    {
                        int count = 0, authored = 0;
                        var system = WorldGeneration.GetOrCreate(profile, catalog, number);
                        foreach (var world in system.worlds)
                        { count += world.naturalSpheres.Count; if (!world.IsProcedural) authored += world.naturalSpheres.Count; }
                        // Boss levels hold none unless their boss allows it, and boss systems don't count toward the rest.
                        var boss = catalog.Boss(system);
                        if (boss && !boss.naturalSpheres) { Expect(count == 0, $"boss system {number} (seed {seed}) holds no natural sphere"); continue; }
                        bool resting = restLeft > 0; restLeft = Mathf.Max(0, restLeft - 1);
                        Expect(count <= 1 && count == (resting ? authored : 1), $"system {number} (seed {seed}) holds {count} natural spheres at chance 1 ({(resting ? "resting" : "rolling")})");
                        if (count > 0) restLeft = rest;
                    }
                    Expect(NaturalOccurrence.Resting(profile, 2, rest) && NaturalOccurrence.Resting(profile, 1 + rest, rest) && !NaturalOccurrence.Resting(profile, 2, 0), "the systems right after the tutorial rest");
                    var beta = WorldGeneration.GetOrCreate(profile, catalog, 1).worlds.Find(world => world.predefinedId == "genesis-beta");
                    Expect(beta != null && beta.naturalSpheres.Count == 1 && beta.naturalSpheres[0].sphereId == SphereIds.Stone, "Genesis Beta's Stone is System 1's only natural sphere");
                }
            }
            finally { catalog.naturalOccurrenceChance = chance; settings.devModeEnabled = dev; }
            Debug.Log("ECOSPHERE_NATURAL_INTRO_DATA_PASSED: one natural sphere per system (Genesis Beta's Stone is System 1's only one), then " + rest + " system(s) without; levels holding one open with \"" + intro.title + "\" and the natural-element voice");
        }
    }
}
