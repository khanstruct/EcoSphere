using System;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // The Black Hole anomaly (Gravity + Gravity): once discovered, new systems may circle a black hole instead of a sun.
    // New values are seeded once; later Inspector edits stay.
    public static class BlackHoleTools
    {
        const string Image = "Assets/EcoSphere/Art/Anomalies/black-hole-sprite-v1.png";
        public const string SunId = "black-hole";
        public const string AnomalyText = "Gravity has collapsed in on itself. From now on, some systems you discover may circle a black hole instead of a sun.";
        public const float Chance = .2f;

        public static void Seed(WorldCatalog catalog)
        {
            AnomalyTools.ImportImage(Image);
            var anomaly = AnomalyTools.Ensure(catalog, "black-hole", "Black Hole", AnomalyText, Image, ElementId.Gravity, ElementId.Gravity);
            var sun = catalog.Sun(SunId) ?? throw new Exception("The catalog needs its black-hole sun type");
            if (!sun.unlockedBy) { sun.unlockedBy = anomaly; sun.systemChance = Chance; }
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Black Hole: " + message); }
            var catalog = WorldCatalog.Current; catalog.Validate();
            var anomaly = catalog.Anomaly("black-hole");
            Expect(anomaly && anomaly.first == ElementId.Gravity && anomaly.second == ElementId.Gravity && anomaly.image &&
                anomaly.image.texture.name == "black-hole-sprite-v1" && anomaly.image.texture.width <= 256 && anomaly.image.texture.height <= 256,
                "the Black Hole anomaly is Gravity + Gravity, shown with the black hole sprite (256px max)");
            var sun = catalog.Sun(SunId); var star = catalog.Sun(catalog.defaultSunTypeId);
            Expect(sun != null && !sun.isStar && sun.unlockedBy == anomaly && sun.systemChance > 0 && sun.minimumSystem > 1 && star.systemChance == 0,
                "the black hole sun is unlocked by the anomaly with a chance per new system, never in System 1");

            // Through the real generation path: no black holes before the discovery, about the chance after it (never System 1),
            // and the discovery doesn't change any world.
            int Systems(bool unlocked, out SystemRecord[] systems)
            {
                var profile = new PlayerProfile { universeSeed = 777 }; if (unlocked) profile.unlockedAnomalies.Add(anomaly.id);
                systems = new SystemRecord[200]; int count = 0;
                for (int number = 1; number <= systems.Length; number++)
                {
                    systems[number - 1] = WorldGeneration.GetOrCreate(profile, catalog, number);
                    if (systems[number - 1].sunTypeId == SunId) count++;
                }
                return count;
            }
            // DEV owns every anomaly, so the locked comparison needs a -noDevMode run (BlackHoleTools.Smoke).
            {
                int lockedCount = Systems(false, out var locked);
                if (!DevelopmentMode.Enabled) Expect(lockedCount == 0, "no black holes before the discovery");
                int count = Systems(true, out var unlocked);
                Expect(unlocked[0].sunTypeId == catalog.defaultSunTypeId, "System 1 keeps its sun");
                float share = count / 199f;
                Expect(Mathf.Abs(share - sun.systemChance) < .07f, $"about {sun.systemChance:0%} of later systems get a black hole (got {share:0%})");
                for (int i = 0; i < locked.Length && !DevelopmentMode.Enabled; i++)
                    for (int w = 0; w < locked[i].worlds.Count; w++)
                        Expect(locked[i].worlds[w].displayName == unlocked[i].worlds[w].displayName && locked[i].worlds[w].seed == unlocked[i].worlds[w].seed,
                            "unlocking black holes doesn't reshuffle generation");
            }
            Debug.Log("ECOSPHERE_BLACK_HOLE_DATA_PASSED: Gravity + Gravity unlocks black hole systems at " + sun.systemChance.ToString("0%") + " per new system" +
                (DevelopmentMode.Enabled ? " (DEV: locked check skipped)" : ""));
        }
        // Run with -noDevMode so the before-discovery check runs too.
        public static void Smoke() { WorldCatalogTools.Configure(); EditorApplication.Exit(0); }
    }
}
