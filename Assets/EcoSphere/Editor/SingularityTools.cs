using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // The Singularity level modifier, unlocked by the Singularity anomaly (Gravity + Sunlight). Often around a Black Hole or a
    // Neutron Star, rarely around a red or yellow star, never around a Dyson Sphere. Seeded once; Inspector edits stay (including
    // the sun and structure lists it joins when first seeded).
    public static class SingularityTools
    {
        public const string Id = "singularity";
        const string Icon = "Assets/EcoSphere/Art/UI/Modifiers/singularity-v1.png", Image = "Assets/EcoSphere/Art/Anomalies/singularity-discovery-v1.png";
        const string Sound = "Assets/EcoSphere/Audio/singularity.mp3", ModifierPath = "Assets/EcoSphere/Data/Worlds/Modifiers/singularity.asset";
        public const string AnomalyText = "Gravity has overwhelmed a star, and it is collapsing in on itself. From now on, some worlds you discover may have a core that pulls everything inward.";
        public const string ModifierText = "A singularity sits at this world's core. After every shot, spheres slide inward, one at a time, into any gap closer to the core.";
        public const float Chance = .1f;
        static readonly string[] OftenSuns = { BlackHoleTools.SunId, NeutronStarTools.Id }, RarelySuns = { "red-star", "yellow-star" };

        // The icon and discovery image as 256px sprites; runs before anything validates the catalog.
        public static void PrepareAssets() { AnomalyTools.ImportImage(Icon); AnomalyTools.ImportImage(Image); }

        // Runs after the Dyson Sphere and the sun types, whose lists it joins.
        public static void Seed(WorldCatalog catalog)
        {
            var anomaly = AnomalyTools.Ensure(catalog, Id, "Singularity", AnomalyText, Image, ElementId.Gravity, ElementId.Sunlight);
            var singularity = AssetDatabase.LoadAssetAtPath<SingularityModifierDefinition>(ModifierPath);
            if (!singularity)
            {
                singularity = ScriptableObject.CreateInstance<SingularityModifierDefinition>();
                singularity.id = Id; singularity.displayName = "Singularity"; singularity.description = ModifierText; singularity.proceduralChance = Chance;
                singularity.icon = AssetDatabase.LoadAssetAtPath<Sprite>(Icon); singularity.requiresCluster = true; singularity.ownRollStream = true;
                singularity.pullSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Sound); singularity.unlockedBy = anomaly;
                AssetDatabase.CreateAsset(singularity, ModifierPath);
                foreach (var id in OftenSuns) AnomalyTools.JoinList(catalog.Sun(id)?.info.often, singularity);
                foreach (var id in RarelySuns) AnomalyTools.JoinList(catalog.Sun(id)?.info.rarely, singularity);
                AnomalyTools.JoinList(catalog.Structure(DysonTools.Id)?.info.never, singularity);
            }
            if (!catalog.proceduralModifiers.Contains(singularity)) catalog.proceduralModifiers.Add(singularity);
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Singularity: " + message); }
            var catalog = WorldCatalog.Current;
            var singularity = catalog.Modifier(Id) as SingularityModifierDefinition;
            var anomaly = catalog.Anomaly(Id);
            Expect(singularity && singularity.HasGameplay && singularity.unlockedBy == anomaly && singularity.proceduralChance > 0 && singularity.requiresCluster && !singularity.requiresStar,
                "Singularity is a playable level modifier, unlocked by the Singularity anomaly, that needs the cluster's core");
            singularity.Validate();
            var pairs = anomaly.Pairs.ToList();
            Expect(pairs.Count == 1 && pairs[0] == (ElementId.Gravity, ElementId.Sunlight), "the anomaly is Gravity + Sunlight");
            Expect(anomaly.image && anomaly.image.texture.name == "singularity-discovery-v1" && anomaly.image.texture.width <= 256 && anomaly.image.texture.height <= 256,
                "the discovery shows the singularity-discovery image (256px max)");
            Expect(singularity.icon.texture.name == "singularity-v1" && singularity.icon.texture.width <= 256 && singularity.icon.texture.height <= 256, "Singularity uses its 256px icon");
            Expect(singularity.pullSound.name == "singularity", "each move plays the singularity sound");
            Expect(singularity.RollsAfterOthers, "it rolls on its own stream, so adding it never reshuffles other worlds' modifiers");
            var dyson = catalog.Structure(DysonTools.Id);
            foreach (var id in OftenSuns) Expect(catalog.Sun(id).info.often.Contains(singularity) && catalog.Sun(id).Allows(singularity), id + " lists it as Often");
            foreach (var id in RarelySuns) Expect(catalog.Sun(id).info.rarely.Contains(singularity) && catalog.Sun(id).Allows(singularity), id + " lists it as Rarely");
            Expect(dyson.info.never.Contains(singularity) && !dyson.Allows(singularity), "the Dyson Sphere lists it as Never");

            CheckRules();

            // Through the real generation path, outside DEV mode, with every sun type and the Dyson Sphere unlocked: none before the
            // anomaly, then the usual chance around other stars, more around black holes and neutron stars, less around red and
            // yellow stars, none in Dyson systems.
            var settings = Resources.Load<DevelopmentSettings>("DevelopmentSettings"); bool previousDev = settings.devModeEnabled;
            var gates = new List<string>();
            foreach (var sun in catalog.sunTypes) if (sun.unlockedBy) gates.Add(sun.unlockedBy.id);
            if (dyson.unlockedBy) gates.Add(dyson.unlockedBy.id);
            var worlds = new Dictionary<string, int>(); var with = new Dictionary<string, int>();
            int locked = 0, lockedWorlds = 0;
            try
            {
                settings.devModeEnabled = false;
                var before = new PlayerProfile { universeSeed = 5151 }; before.unlockedAnomalies.AddRange(gates);
                Expect(!singularity.IsAvailableTo(before), "Singularity is locked until its anomaly is discovered");
                for (int number = 2; number <= 200; number++)
                    foreach (var world in WorldGeneration.GetOrCreate(before, catalog, number).worlds)
                        if (world.IsProcedural) { lockedWorlds++; if (world.modifiers.Contains(Id)) locked++; }
                Expect(lockedWorlds > 0 && locked == 0, $"no Singularity before its anomaly ({locked} of {lockedWorlds} worlds)");
                var profile = new PlayerProfile { universeSeed = 5151 }; profile.unlockedAnomalies.AddRange(gates); profile.unlockedAnomalies.Add(anomaly.id);
                Expect(singularity.IsAvailableTo(profile), "discovering the anomaly unlocks Singularity");
                for (int number = 2; number <= 800; number++)
                {
                    var system = WorldGeneration.GetOrCreate(profile, catalog, number);
                    string kind = system.structureId == dyson.id ? "dyson" : OftenSuns.Contains(system.sunTypeId) ? "often" : RarelySuns.Contains(system.sunTypeId) ? "rarely" : "other";
                    foreach (var world in system.worlds)
                    {
                        if (!world.IsProcedural || world.modifiers.Contains("starfall")) continue;
                        worlds[kind] = worlds.GetValueOrDefault(kind) + 1; if (world.modifiers.Contains(Id)) with[kind] = with.GetValueOrDefault(kind) + 1;
                    }
                }
            }
            finally { settings.devModeEnabled = previousDev; }
            float Share(string kind) => with.GetValueOrDefault(kind) / (float)Mathf.Max(1, worlds.GetValueOrDefault(kind));
            float other = Share("other"), often = Share("often"), rarely = Share("rarely");
            Expect(worlds.GetValueOrDefault("dyson") > 0 && with.GetValueOrDefault("dyson") == 0, $"no Singularity in Dyson systems ({with.GetValueOrDefault("dyson")} of {worlds.GetValueOrDefault("dyson")} worlds)");
            Expect(Mathf.Abs(other - singularity.proceduralChance) < .04f, $"about {singularity.proceduralChance:0%} of other stars' worlds (got {other:0.0%} of {worlds.GetValueOrDefault("other")})");
            Expect(often > other * 1.4f, $"likelier around black holes and neutron stars ({often:0.0%} of {worlds.GetValueOrDefault("often")} against {other:0.0%})");
            Expect(rarely < other * .8f && rarely > 0, $"rarer around red and yellow stars ({rarely:0.0%} of {worlds.GetValueOrDefault("rarely")} against {other:0.0%})");
            Debug.Log($"ECOSPHERE_SINGULARITY_DATA_PASSED: locked until Gravity + Sunlight (none of {lockedWorlds} worlds), then on {other:0.0%} of other stars' worlds, " +
                $"{often:0.0%} around black holes and neutron stars, {rarely:0.0%} around red and yellow stars, none in Dyson systems; the pull rules hold");
        }

        // The pull on small boards.
        static void CheckRules()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Singularity rules: " + message); }
            var d = BoardRules.Directions;
            BoardRules Core() { var b = new BoardRules(); b.Cells[Vector2Int.zero] = SphereIds.Core; return b; }

            // A sphere two rings out beside an empty ring-1 cell moves in, carrying its alien and smog.
            var board = Core(); var outer = d[0] * 2; board.Cells[d[1]] = SphereIds.Fire; board.Cells[d[0] + d[1]] = SphereIds.Water; board.Cells[outer] = SphereIds.Ice;
            board.Infested.Add(outer); board.Smogged.Add(outer);
            var moves = SingularityRules.Pull(board);
            Expect(moves.Count == 1 && moves[0].from == outer && moves[0].to == d[0] && board.Cells[d[0]] == SphereIds.Ice && !board.Cells.ContainsKey(outer), "a sphere moves one cell inward into the gap");
            Expect(board.Infested.Contains(d[0]) && board.Smogged.Contains(d[0]) && board.Infested.Count == 1, "its alien and smog ride along");
            Expect(SingularityRules.Pull(board).Count == 0, "a packed board stays put");

            // A line out from the core with gaps: nearest first, each moves at most one cell, and the outer one follows into the cell just emptied.
            board = Core(); board.Cells[d[0]] = SphereIds.Fire; board.Cells[d[0] * 2] = SphereIds.Water; board.Cells[d[0] * 2 + d[1]] = SphereIds.Stone; board.Cells[d[0] * 3 + d[1]] = SphereIds.Void;
            moves = SingularityRules.Pull(board);
            Expect(moves.All(m => BoardRules.Ring(m.to) == BoardRules.Ring(m.from) - 1 && (m.to - m.from).sqrMagnitude <= 2), "every move is to a neighbouring cell one ring closer");
            Expect(moves.Select(m => m.from).Distinct().Count() == moves.Count && moves.Select(m => m.to).Distinct().Count() == moves.Count, "each sphere moves once, into its own cell");
            for (int i = 1; i < moves.Count; i++) Expect(BoardRules.Ring(moves[i].from) >= BoardRules.Ring(moves[i - 1].from), "nearer spheres move first");
            Expect(board.Disconnected().Count == 0 && board.Cells.Count == 5, "nothing is cut loose or lost");

            // A sphere that is another's only hold stays put: the Water (ring 2) beside the empty ring-1 cell d[5] holds the Stone (ring 3).
            board = Core(); var water = d[0] + d[5]; var stone = new Vector2Int(3, -2);
            board.Cells[d[0]] = SphereIds.Fire; board.Cells[water] = SphereIds.Water; board.Cells[stone] = SphereIds.Stone;
            Expect(BoardRules.Ring(water) == 2 && BoardRules.Ring(stone) == 3 && board.Disconnected().Count == 0, "the test board starts connected");
            moves = SingularityRules.Pull(board);
            Expect(board.Cells.TryGetValue(water, out int held) && held == SphereIds.Water && !moves.Any(m => m.from == water), "a sphere holding another doesn't move away from it");
            Expect(board.Disconnected().Count == 0, "the pull never cuts a sphere loose");

            // A freed sphere floating alone stays where it is; the core never moves.
            board = Core(); board.Cells[d[0]] = SphereIds.Fire; var moon = d[3] * 3; board.Cells[moon] = SphereIds.Moon;
            moves = SingularityRules.Pull(board);
            Expect(board.Cells[moon] == SphereIds.Moon && board.Cells[Vector2Int.zero] == SphereIds.Core && moves.Count == 0, "a floating Moon and the core stay put");

            // A natural sphere never moves next to the core.
            board = Core(); board.Cells[d[1]] = SphereIds.Fire; var spirit = d[0] * 2; board.Cells[d[0] + d[1]] = SphereIds.Water; board.Cells[spirit] = SphereIds.Spirit;
            moves = SingularityRules.Pull(board, cell => cell == spirit);
            Expect(board.Cells[spirit] == SphereIds.Spirit && !moves.Any(m => m.from == spirit) && moves.Count == 1, "a natural sphere stays clear of the core (the Water beside it still moves in)");
        }

        // Run with -singularitySmoke (DEV mode): configures the catalog, then opens the System screen.
        public static void Smoke() { WorldCatalogTools.Configure(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SystemSceneTools.ScenePath); EditorApplication.isPlaying = true; }
    }
}
