using System;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public static class WorldGeneration
    {
        // Each world's terrain (heightmap) is picked from the planet style's terrains by its own seed; see PlanetVisualStyle.TerrainFor.
        static string TerrainFor(int worldSeed, WorldCatalog catalog)
        {
            var style = PlanetVisualStyle.Current;
            return style ? style.TerrainFor(worldSeed, catalog.defaultTerrainStyleId) : catalog.defaultTerrainStyleId;
        }
        // Stable integer mixing; independent of platform-specific string hashing and Unity's global RNG.
        static int Seed(int universe, int system)
        {
            unchecked { uint value = (uint)universe ^ (uint)system * 0x9e3779b9u; value ^= value >> 16; value *= 0x85ebca6bu; value ^= value >> 13; return (int)(value & 0x7fffffff); }
        }

        // Branch-aware seed. The straight branch keeps the original per-system seed, so a system reached straight ahead (and
        // every system made by GetOrCreate) generates exactly as before branching existed.
        public static int SystemSeed(int universe, int system, int branch)
        {
            int salt = branch == StraightBranch ? 0 : unchecked((int)(0x2545f491u * (uint)(branch + 1)));
            return Seed(universe ^ salt, system);
        }

        // The three paths that open from a completed system's sun: left, straight and right. A system's turn (SystemRecord.turn)
        // is its branch index minus StraightBranch.
        public const int BranchCount = 3, StraightBranch = 1;

        // The system's sun: an unlocked sun type that wins its roll (first in catalog order, e.g. a black hole), otherwise a
        // star color picked by weight (System 1 keeps the default). Its own random stream, and every roll is always taken,
        // so unlocking a sun never reshuffles the rest of generation. Rare reports a roll win (not a color pick).
        static string ChooseSun(PlayerProfile save, WorldCatalog catalog, int number, int seed, out bool rare)
        {
            var random = new System.Random(seed ^ 0x50a1);
            string chosen = null;
            foreach (var sun in catalog.sunTypes)
            {
                if (sun.systemChance <= 0) continue;
                bool rolled = random.NextDouble() < sun.systemChance;
                if (rolled && chosen == null && sun.IsAvailableTo(save, number)) chosen = sun.id;
            }
            string color = ChooseColor(catalog, number, random.NextDouble(), null);
            rare = chosen != null;
            return chosen ?? color;
        }

        // A structure around the star: the first unlocked one that wins its roll, only around real stars. Its own random stream,
        // and every roll is always taken, so unlocking one never reshuffles the rest of generation.
        static string ChooseStructure(PlayerProfile save, WorldCatalog catalog, int number, int seed, SunTypeDefinition sun)
        {
            var random = new System.Random(seed ^ 0xd750);
            string chosen = null;
            foreach (var structure in catalog.sunStructures)
            {
                bool rolled = random.NextDouble() < structure.systemChance;
                if (rolled && chosen == null && sun != null && sun.isStar && structure.IsAvailableTo(save, number)) chosen = structure.id;
            }
            return chosen;
        }

        static bool ColorCandidate(SunTypeDefinition sun, int number, string excluded) =>
            sun.isStar && sun.colorWeight > 0 && number >= sun.minimumSystem && sun.id != excluded;

        // A star color picked by colorWeight from a uniform roll in [0,1), optionally leaving one type out.
        static string ChooseColor(WorldCatalog catalog, int number, double roll, string excluded)
        {
            float total = 0;
            foreach (var sun in catalog.sunTypes) if (ColorCandidate(sun, number, excluded)) total += sun.colorWeight;
            double pick = roll * total;
            foreach (var sun in catalog.sunTypes)
                if (ColorCandidate(sun, number, excluded) && (pick -= sun.colorWeight) < 0) return sun.id;
            return excluded == null ? catalog.defaultSunTypeId : ChooseColor(catalog, number, roll, null);
        }

        // Creates (and saves into the profile) a system: System 1 directly, any later one as the straight-ahead branch of
        // Candidates, so a system made here is exactly the one the Galaxy would offer straight ahead.
        public static SystemRecord GetOrCreate(PlayerProfile save, WorldCatalog catalog, int number)
        {
            if (number < 1) throw new ArgumentOutOfRangeException(nameof(number));
            var existing = save.systems.Find(system => system.number == number);
            if (existing != null) return existing;
            var created = number == 1 ? Build(save, catalog, number, StraightBranch, null, null, null) : Straight(Candidates(save, catalog, number));
            Commit(save, created);
            return created;
        }

        // The candidate on the straight path (the only one toward a boss).
        public static SystemRecord Straight(IReadOnlyList<SystemRecord> candidates)
        {
            foreach (var candidate in candidates) if (candidate.turn == 0) return candidate;
            throw new InvalidOperationException("No straight-ahead candidate");
        }
        public static int StraightIndex(IReadOnlyList<SystemRecord> candidates)
        {
            for (int index = 0; index < candidates.Count; index++) if (candidates[index].turn == 0) return index;
            throw new InvalidOperationException("No straight-ahead candidate");
        }

        // A boss system (WorldCatalog.IsBossSystem) has one path, straight ahead to the boss the player's recipe count calls for
        // (WorldCatalog.BossFor), with the boss's art in place of its sun.
        // Otherwise, the three systems a completed system's paths lead to, made from the universe seed, the system number and the branch
        // index without touching the profile. Their suns follow the shared sun rules (unlockedBy, systemChance, colorWeight,
        // minimumSystem), and the three never all share one sun type and are never all rare suns: when they would be, the right
        // branch takes a different star color (the straight branch is never changed, so GetOrCreate stays as before).
        public static List<SystemRecord> Candidates(PlayerProfile save, WorldCatalog catalog, int number)
        {
            if (number < 2) throw new ArgumentOutOfRangeException(nameof(number), "System 1 has no previous system to branch from");
            if (catalog.IsBossSystem(number))
            {
                var boss = catalog.BossFor(save);
                return new List<SystemRecord> { Build(save, catalog, number, StraightBranch, boss.sun.id, null, boss) };
            }
            var suns = new string[BranchCount]; var rare = new bool[BranchCount];
            for (int branch = 0; branch < BranchCount; branch++)
                suns[branch] = ChooseSun(save, catalog, number, SystemSeed(save.universeSeed, number, branch), out rare[branch]);
            bool same = true, allRare = true;
            for (int branch = 0; branch < BranchCount; branch++) { same &= suns[branch] == suns[0]; allRare &= rare[branch]; }
            const int Repicked = BranchCount - 1;
            if (same || allRare)
            {
                double roll = new System.Random(SystemSeed(save.universeSeed, number, Repicked) ^ 0x7e57).NextDouble();
                suns[Repicked] = ChooseColor(catalog, number, roll, same ? suns[0] : null);
            }
            // Structures (a Dyson Sphere) are rare too: one may appear among the three paths, never all three.
            var structures = new string[BranchCount]; bool allBuilt = true;
            for (int branch = 0; branch < BranchCount; branch++)
            {
                structures[branch] = ChooseStructure(save, catalog, number, SystemSeed(save.universeSeed, number, branch), catalog.Sun(suns[branch]));
                allBuilt &= structures[branch] != null;
            }
            if (allBuilt) structures[Repicked] = null;
            var result = new List<SystemRecord>();
            for (int branch = 0; branch < BranchCount; branch++) result.Add(Build(save, catalog, number, branch, suns[branch], structures[branch], null));
            return result;
        }

        // Adds a built system to the profile with its predefined-world placements; the only place generation writes a profile.
        public static void Commit(PlayerProfile save, SystemRecord system)
        {
            if (save.systems.Exists(existing => existing.number == system.number)) throw new InvalidOperationException("System " + system.number + " already exists");
            save.systems.Add(system);
            foreach (var world in system.worlds) if (!world.IsProcedural && !save.placedPredefinedWorlds.Contains(world.predefinedId)) save.placedPredefinedWorlds.Add(world.predefinedId);
        }

        // Generates one system without changing the profile. sunTypeId null rolls the sun from the system's own seed. A boss
        // system holds one world, the boss level: no predefined worlds, the boss's sphere count and modifiers, and level modifiers
        // and natural spheres only where the boss allows them.
        static SystemRecord Build(PlayerProfile save, WorldCatalog catalog, int number, int branch, string sunTypeId, string structureId, BossDefinition boss)
        {
            catalog.Validate();
            var system = new SystemRecord { number = number, seed = SystemSeed(save.universeSeed, number, branch), turn = branch - StraightBranch,
                id="system:"+number, displayName="System "+number.ToString("D2"), bossId = boss ? boss.id : null };
            system.sunTypeId = sunTypeId ?? ChooseSun(save, catalog, number, system.seed, out _);
            var sun=catalog.Sun(system.sunTypeId);
            system.structureId = structureId;
            var structure = catalog.Structure(structureId);
            var random = new System.Random(system.seed);
            // The planet count has its own stream, so the rest of generation keeps its rolls.
            var slots = new WorldRecord[boss ? 1 : new System.Random(system.seed ^ 0x9c0).Next(catalog.minimumPlanetsPerSystem, catalog.maximumPlanetsPerSystem + 1)];
            var placed = new HashSet<string>(save.placedPredefinedWorlds);
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            // Guaranteed worlds reserve their slots before conditional worlds are considered.
            foreach (var definition in catalog.predefinedWorlds)
                if (!boss && definition.guaranteedSystem == number && !placed.Contains(definition.id))
                    Place(definition, definition.guaranteedSlot);
            foreach (var definition in catalog.predefinedWorlds)
            {
                if (boss || definition.guaranteedSystem > 0 || placed.Contains(definition.id) || number < definition.minimumSystem ||
                    (definition.maximumSystem > 0 && number > definition.maximumSystem) || !Eligible(save, definition)) continue;
                var available = new List<int>();
                for (int slot = 0; slot < slots.Length; slot++) if (slots[slot] == null) available.Add(slot);
                if (available.Count == 0) break;
                if (random.NextDouble() < definition.appearanceChance) Place(definition, available[random.Next(available.Count)]);
            }
            for (int slot = 0; slot < slots.Length; slot++)
            {
                if (slots[slot] != null) continue;
                var rules = catalog.proceduralRules.Copy();
                int minimum = Mathf.Max(4, catalog.minimumProceduralSpheres), maximum = Mathf.Max(minimum, catalog.maximumProceduralSpheres);
                // Never more spheres than the player owns when the world is made (owned spheres only grow), and never below the minimum.
                rules.requiredSpheres = random.Next(minimum, Mathf.Clamp(ProfileService.OwnedSphereCount(save), minimum, maximum) + 1);
                if (boss) rules.requiredSpheres = boss.RequiredSpheres(save, minimum);
                rules.clustering=Mathf.Lerp(catalog.minimumClustering,catalog.maximumClustering,(float)random.NextDouble());
                var world = new WorldRecord { id = number + ":" + slot, seed = random.Next(), rules = rules,
                    displayName = GenerateName(random, catalog, names), gameplayScene = catalog.proceduralGameplayScene };
                world.terrainStyleId = TerrainFor(world.seed, catalog);
                foreach (var modifier in catalog.proceduralModifiers)
                    // The roll is always taken so locked or placeholder modifiers never shift the rest of generation; only modifiers
                    // with gameplay whose anomaly is unlocked (IsAvailableTo) apply.
                    // A structure scales its Often and Rarely modifiers' chances and excludes its Never ones (still only once unlocked).
                    if (RollsModifiers(boss) && !modifier.RollsAfterOthers && modifier.proceduralChance>0 && random.NextDouble() < modifier.proceduralChance*SystemChanceScale(sun, structure, modifier) && modifier.IsAvailableTo(save) &&
                        modifier.AllowsSlot(slot, slots.Length) && SystemAllows(sun, structure, modifier)) world.modifiers.Add(modifier.id);
                slots[slot] = world;
            }
            // Sun-distance modifiers fill inward from their edge: once a slot in the chain lacks one, no slot past it keeps it.
            foreach(var modifier in catalog.proceduralModifiers)
            {
                bool chained=true;
                foreach(int slot in modifier.SlotsFromEdge(slots.Length))
                {
                    if(!chained)slots[slot].modifiers.Remove(modifier.id);
                    else if(!slots[slot].modifiers.Contains(modifier.id))chained=false;
                }
            }
            foreach(var modifier in catalog.proceduralModifiers)
                if(RollsModifiers(boss) && modifier.IsAvailableTo(save) && SystemAllows(sun, structure, modifier) && modifier.guaranteedSystem==number && !slots[modifier.guaranteedSlot].modifiers.Contains(modifier.id))
                    slots[modifier.guaranteedSlot].modifiers.Insert(0, modifier.id);   // first, so the per-world cap never drops a guaranteed one
            // Modifiers whose chance depends on others (chanceWith, e.g. Ice Age with Close/Far From the Sun) roll once the rest
            // are settled, each on its own stream, so adding one never shifts any other roll.
            foreach (var world in slots)
            {
                if (!world.IsProcedural || !RollsModifiers(boss)) continue;
                int slot = System.Array.IndexOf(slots, world);
                foreach (var modifier in catalog.proceduralModifiers)
                {
                    if (!modifier.RollsAfterOthers || modifier.proceduralChance <= 0 || world.modifiers.Contains(modifier.id)) continue;
                    double chance = modifier.proceduralChance * modifier.ChanceScaleWith(world.modifiers) * SystemChanceScale(sun, structure, modifier);
                    if (modifier.RollStream(world.seed).NextDouble() < chance && modifier.IsAvailableTo(save) && modifier.AllowsSlot(slot, slots.Length) &&
                        SystemAllows(sun, structure, modifier)) world.modifiers.Add(modifier.id);
                }
            }
            // The boss's own modifiers come first, so the per-world cap never drops them.
            if (boss) for (int index = boss.modifiers.Count - 1; index >= 0; index--)
                    { slots[0].modifiers.Remove(boss.modifiers[index].id); slots[0].modifiers.Insert(0, boss.modifiers[index].id); }
            foreach (var world in slots) if (world.IsProcedural) WorldModifierRules.Apply(world, catalog);   // e.g. Starfall drops Alien Hive
            // At most one naturally occurring sphere in the whole system, after modifiers so it never shifts them.
            if (!boss || boss.naturalSpheres)
                NaturalOccurrence.Roll(system, slots, save, SphereCatalog.Current, catalog.naturalOccurrenceChance, catalog.naturalOccurrenceRestSystems);
            system.worlds.AddRange(slots);
            return system;

            void Place(PredefinedWorld definition, int slot)
            {
                var world = new WorldRecord { id = number + ":" + slot, predefinedId = definition.id, displayName = definition.displayName,
                    gameplayScene = definition.gameplayScene, seed = random.Next(), rules = definition.rules.Copy() };
                world.terrainStyleId = TerrainFor(world.seed, catalog);
                foreach (var modifier in definition.modifiers) world.modifiers.Add(modifier.id);
                foreach(var natural in definition.naturalSpheres)world.naturalSpheres.Add(natural.Copy());
                slots[slot] = world; placed.Add(definition.id); names.Add(world.displayName);
            }
        }

        static bool RollsModifiers(BossDefinition boss) => !boss || boss.levelModifiers;

        // What the system's sun and any structure around it say about a level modifier on its worlds: whether it may appear
        // (star-only modifiers need a star; Never lists exclude), and how its chance is scaled (Often and Rarely lists).
        public static bool SystemAllows(SunTypeDefinition sun, SunStructureDefinition structure, WorldModifierDefinition modifier) =>
            (sun != null ? sun.Allows(modifier) : modifier.AllowsSun(null)) && (structure == null || structure.Allows(modifier));
        public static float SystemChanceScale(SunTypeDefinition sun, SunStructureDefinition structure, WorldModifierDefinition modifier) =>
            (sun != null ? sun.ChanceScale(modifier) : 1) * (structure != null ? structure.ChanceScale(modifier) : 1);

        static bool Eligible(PlayerProfile save, PredefinedWorld definition)
        {
            foreach (int sphere in definition.requiredUnlockedSpheres)
                if (!ProfileService.Owns(save, sphere)) return false;
            foreach (string required in definition.requiredCompletedWorlds)
            {
                bool found = false;
                foreach (var system in save.systems)
                    for (int slot = 0; slot < system.worlds.Count; slot++)
                        if (system.worlds[slot].predefinedId == required && system.worlds[slot].IsComplete) found = true;
                if (!found) return false;
            }
            return true;
        }

        static string GenerateName(System.Random random, WorldCatalog catalog, HashSet<string> used)
        {
            string candidate = "";
            for (int attempt = 0; attempt < 256; attempt++)
            {
                candidate = catalog.nameOpenings[random.Next(catalog.nameOpenings.Length)];
                if (random.Next(3) == 0) candidate += catalog.nameMiddles[random.Next(catalog.nameMiddles.Length)];
                candidate += catalog.nameEndings[random.Next(catalog.nameEndings.Length)];
                candidate = char.ToUpperInvariant(candidate[0]) + candidate.Substring(1).ToLowerInvariant();
                bool awkward = candidate.Length < 4 || candidate.Length > 12;
                for (int i = 2; i < candidate.Length; i++) if (candidate[i] == candidate[i - 1] && candidate[i] == candidate[i - 2]) awkward = true;
                if (!awkward && used.Add(candidate)) return candidate;
            }
            // A tiny custom fragment pool still cannot trap system creation in an endless retry loop.
            string root = candidate; int suffix = 2;
            while (!used.Add(candidate)) candidate = root + " " + suffix++;
            return candidate;
        }
    }
}
