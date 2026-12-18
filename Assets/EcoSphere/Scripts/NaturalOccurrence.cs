using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // At most one naturally occurring sphere per system, authored or rolled. When a system is created, unless an authored world
    // in it already holds one, each procedural world in slot order has
    // WorldCatalog.naturalOccurrenceChance to hold one; the first that rolls it gets a sphere the player doesn't own yet
    // (weighted by SphereDefinition.naturalWeight) and the rest of the system gets none. The sphere joins that world's
    // natural placements, so the board, the release check and the Natural discovery are the same ones authored natural
    // spheres (Genesis Beta's Stone) use. After a system holding one, the next WorldCatalog.naturalOccurrenceRestSystems systems
    // roll none (Resting), so a natural sphere is followed by at least that many systems without one.
    public static class NaturalOccurrence
    {
        // Its own stream from the system seed, so adding or tuning this never reshuffles names, rules or boards.
        const int StreamSalt = 0x4e415455;
        // Ring 1 touches the core: a natural sphere there could never break away, and it can't be matched (it is never ammo).
        public const int InnermostRing = 2;

        public static int Ring(Vector2Int cell) => BoardRules.Ring(cell);
        // Where any natural sphere, rolled or authored, may sit: inside the cluster and never attached to the core.
        public static bool IsAllowedCell(Vector2Int cell, int rings) => Ring(cell) >= InnermostRing && Ring(cell) <= rings;
        // A cell touching the core, where no natural sphere may sit or be moved (e.g. by Chaos).
        public static bool TouchesCore(Vector2Int cell) => Ring(cell) < InnermostRing;

        // Returns the world that received a natural sphere, or null.
        public static WorldRecord Roll(SystemRecord system, IReadOnlyList<WorldRecord> worlds, PlayerProfile profile, SphereCatalog catalog, float chance, int restSystems = 0)
        {
            // One per system, authored placements included: a system already holding one (Genesis Beta's Stone) gets no other.
            foreach (var world in worlds) if (world != null && world.naturalSpheres.Count > 0) return null;
            if (Resting(profile, system.number, restSystems)) return null;
            var random = new System.Random(system.seed ^ StreamSalt);
            foreach (var world in worlds)
            {
                if (!world.IsProcedural || random.NextDouble() >= chance) continue;
                // This world rolled it; whatever happens next, no other world in the system gets one.
                var sphere = PickUnowned(random, profile, catalog);
                if (sphere == null || !TryPickCell(world, random, out var cell)) return null;
                world.naturalSpheres.Add(new NaturalSpherePlacement { sphereId = sphere.id, cell = cell });
                return world;
            }
            return null;
        }

        // Whether any of the `restSystems` systems before `number` on the player's path holds a natural sphere.
        // Boss systems (one level each) don't count toward the rest, so the levels between natural spheres stay as many.
        public static bool Resting(PlayerProfile profile, int number, int restSystems)
        {
            int counted = 0;
            for (int earlier = number - 1; earlier >= 1 && counted < restSystems; earlier--)
            {
                var system = profile.systems.Find(candidate => candidate != null && candidate.number == earlier);
                if (system != null && Holds(system)) return true;
                if (system == null || !system.IsBoss) counted++;
            }
            return false;
        }
        public static bool Holds(SystemRecord system)
        {
            foreach (var world in system.worlds) if (world != null && world.naturalSpheres.Count > 0) return true;
            return false;
        }

        static SphereDefinition PickUnowned(System.Random random, PlayerProfile profile, SphereCatalog catalog)
        {
            var candidates = new List<SphereDefinition>();
            double total = 0;
            foreach (var sphere in catalog.spheres)
                if (sphere.OccursNaturally && !ProfileService.Owns(profile, sphere.id)) { candidates.Add(sphere); total += sphere.naturalWeight; }
            if (candidates.Count == 0) return null;
            candidates.Sort((a, b) => a.id.CompareTo(b.id));   // stable regardless of catalog list order
            double pick = random.NextDouble() * total;
            foreach (var sphere in candidates) { pick -= sphere.naturalWeight; if (pick < 0) return sphere; }
            return candidates[candidates.Count - 1];
        }

        // Any allowed cell, the outer ring included: it can't be matched, so it always has to be broken away.
        static bool TryPickCell(WorldRecord world, System.Random random, out Vector2Int cell)
        {
            int rings = world.rules.clusterRings;
            var pool = new List<Vector2Int>();
            for (int q = -rings; q <= rings; q++) for (int r = -rings; r <= rings; r++)
            {
                var candidate = new Vector2Int(q, r);
                if (IsAllowedCell(candidate, rings) && !world.naturalSpheres.Exists(natural => natural.cell == candidate)) pool.Add(candidate);
            }
            cell = pool.Count > 0 ? pool[random.Next(pool.Count)] : default;
            return pool.Count > 0;
        }
    }
}
