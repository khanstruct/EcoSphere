using System;
using UnityEngine;
namespace EcoSphere.Editor
{
    // Shared checks for sun types an anomaly unlocks (Black Hole, Neutron Star).
    public static class AnomalySunTools
    {
        // Through the real generation path: none before the discovery, about the type's chance after it (never System 1),
        // and the discovery doesn't change any world. DEV owns every anomaly, so the locked comparison needs a -noDevMode run.
        public static void CheckGeneration(WorldCatalog catalog, SunTypeDefinition sun, string label)
        {
            void Expect(bool value, string message) { if (!value) throw new Exception(label + ": " + message); }
            Expect(sun.unlockedBy && sun.systemChance > 0 && sun.minimumSystem > 1 && catalog.Sun(catalog.defaultSunTypeId).systemChance == 0,
                "unlocked by its anomaly with a chance per new system, never in System 1");
            int Systems(bool unlocked, out SystemRecord[] systems)
            {
                var profile = new PlayerProfile { universeSeed = 777 }; if (unlocked) profile.unlockedAnomalies.Add(sun.unlockedBy.id);
                systems = new SystemRecord[200]; int count = 0;
                for (int number = 1; number <= systems.Length; number++)
                {
                    systems[number - 1] = WorldGeneration.GetOrCreate(profile, catalog, number);
                    if (systems[number - 1].sunTypeId == sun.id) count++;
                }
                return count;
            }
            int lockedCount = Systems(false, out var locked);
            if (!DevelopmentMode.Enabled) Expect(lockedCount == 0, "none before the discovery");
            int count = Systems(true, out var open);
            Expect(open[0].sunTypeId == catalog.defaultSunTypeId, "System 1 keeps its sun");
            float share = count / 199f;
            Expect(Mathf.Abs(share - sun.systemChance) < .07f, $"about {sun.systemChance:0%} of later systems get one (got {share:0%})");
            for (int i = 0; i < locked.Length && !DevelopmentMode.Enabled; i++)
                for (int w = 0; w < locked[i].worlds.Count; w++)
                    Expect(locked[i].worlds[w].displayName == open[i].worlds[w].displayName && locked[i].worlds[w].seed == open[i].worlds[w].seed,
                        "unlocking it doesn't reshuffle generation");
        }
    }
}
