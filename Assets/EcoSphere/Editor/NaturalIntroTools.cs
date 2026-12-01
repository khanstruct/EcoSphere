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
            // One natural sphere per system: the system holding Genesis Beta's Stone gets no rolled one, even at chance 1.
            float chance = catalog.naturalOccurrenceChance;
            var settings = Resources.Load<DevelopmentSettings>("DevelopmentSettings"); bool dev = settings.devModeEnabled;
            try
            {
                catalog.naturalOccurrenceChance = 1; settings.devModeEnabled = false;
                for (int seed = 1; seed <= 20; seed++)
                {
                    var profile = new PlayerProfile { universeSeed = seed };
                    for (int number = 1; number <= 6; number++)
                    {
                        int count = 0;
                        foreach (var world in WorldGeneration.GetOrCreate(profile, catalog, number).worlds) count += world.naturalSpheres.Count;
                        Expect(count == 1, $"system {number} (seed {seed}) holds {count} natural spheres at chance 1");
                    }
                    var beta = WorldGeneration.GetOrCreate(profile, catalog, 1).worlds.Find(world => world.predefinedId == "genesis-beta");
                    Expect(beta != null && beta.naturalSpheres.Count == 1 && beta.naturalSpheres[0].sphereId == SphereIds.Stone, "Genesis Beta's Stone is System 1's only natural sphere");
                }
            }
            finally { catalog.naturalOccurrenceChance = chance; settings.devModeEnabled = dev; }
            Debug.Log("ECOSPHERE_NATURAL_INTRO_DATA_PASSED: one natural sphere per system (Genesis Beta's Stone is System 1's only one); levels holding one open with \"" + intro.title + "\" and the natural-element voice");
        }
    }
}
