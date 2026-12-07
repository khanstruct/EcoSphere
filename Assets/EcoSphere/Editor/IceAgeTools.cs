using System;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // The Ice Age modifier, unlocked by the Ice Age anomaly (Glacier + Time). Seeded once; Inspector edits stay.
    public static class IceAgeTools
    {
        const string Icon = "Assets/EcoSphere/Art/UI/Modifiers/ice-age-v1.png";
        const string Frost = "Assets/EcoSphere/Art/Effects/sphere-frost-overlay-v1.png";
        const string Snowball = "Assets/EcoSphere/Art/Spheres/Snowball/snowball-surface-v1.png";
        const string FreezeSound = "Assets/EcoSphere/Audio/sphere-freeze.mp3", BreakSound = "Assets/EcoSphere/Audio/snowball.mp3";
        const string ModifierPath = "Assets/EcoSphere/Data/Worlds/Modifiers/ice-age.asset";
        public const string ModifierText = "The ages have turned cold. A shot that makes no match lets the frost creep in, and frosted spheres freeze into snowballs that never match. Shoot through them to break them.";
        public const float Chance = .15f, FarFromSunScale = 1.5f;

        // The icon and frost overlay as 256px transparent sprites and the snowball's surface texture; runs before anything
        // validates the catalog (an existing Ice Age modifier validates them).
        public static void PrepareAssets()
        {
            AnomalyTools.ImportImage(Icon); AnomalyTools.ImportImage(Frost);
            SphereCatalogTools.ImportSphereArt("Snowball");
        }

        // Runs after AnomalyTools.Configure (the Ice Age anomaly) and ClimateModifierTools.Configure (the sun-distance modifiers).
        public static void Seed(WorldCatalog catalog)
        {
            var anomaly = catalog.Anomaly("ice-age") ?? throw new Exception("Ice Age: the Ice Age anomaly must exist first");
            var close = catalog.Modifier("close-to-sun") ?? throw new Exception("Ice Age: Close to the Sun must exist first");
            var far = catalog.Modifier("far-from-sun") ?? throw new Exception("Ice Age: Far From the Sun must exist first");
            var iceAge = AssetDatabase.LoadAssetAtPath<IceAgeModifierDefinition>(ModifierPath);
            if (!iceAge)
            {
                iceAge = ScriptableObject.CreateInstance<IceAgeModifierDefinition>();
                iceAge.id = "ice-age"; iceAge.displayName = "Ice Age"; iceAge.description = ModifierText; iceAge.proceduralChance = Chance;
                iceAge.icon = AssetDatabase.LoadAssetAtPath<Sprite>(Icon); iceAge.unlockedBy = anomaly;
                iceAge.frostOverlay = AssetDatabase.LoadAssetAtPath<Sprite>(Frost);
                iceAge.snowballSurface = AssetDatabase.LoadAssetAtPath<Texture2D>(Snowball);
                iceAge.freezeSound = AssetDatabase.LoadAssetAtPath<AudioClip>(FreezeSound); iceAge.snowballSound = AssetDatabase.LoadAssetAtPath<AudioClip>(BreakSound);
                iceAge.chanceWith.Add(new ModifierChanceScale(close, 0));   // never on a world close to its sun
                iceAge.chanceWith.Add(new ModifierChanceScale(far, FarFromSunScale));   // a little more likely far from it
                AssetDatabase.CreateAsset(iceAge, ModifierPath);
            }
            if (!catalog.proceduralModifiers.Contains(iceAge)) catalog.proceduralModifiers.Add(iceAge);
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Ice Age: " + message); }
            var catalog = WorldCatalog.Current;
            var iceAge = catalog.Modifier("ice-age") as IceAgeModifierDefinition;
            Expect(iceAge && iceAge.HasGameplay && iceAge.unlockedBy == catalog.Anomaly("ice-age") && iceAge.proceduralChance > 0, "Ice Age is a playable modifier unlocked by the Ice Age anomaly");
            iceAge.Validate();
            Expect(iceAge.icon.texture.name == "ice-age-v1" && iceAge.frostOverlay.texture.name == "sphere-frost-overlay-v1" && iceAge.snowballSurface.name == "snowball-surface-v1", "Ice Age uses its icon, the frost overlay and the snowball surface");
            foreach (var texture in new[] { iceAge.icon.texture, iceAge.frostOverlay.texture, iceAge.snowballSurface })
                Expect(texture.width <= 256 && texture.height <= 256, texture.name + " stays within 256px");
            Expect(iceAge.freezeSound.name == "sphere-freeze" && iceAge.snowballSound.name == "snowball", "freezing plays sphere-freeze and a breaking snowball plays snowball");
            Expect(iceAge.snowballBurst == SphereBurst.Shatter && iceAge.snowballBurstColor == Color.white, "snowballs shatter in white");
            Expect(iceAge.snowballChance > .5f && iceAge.snowballChance < 1, "with frost on the board, a snowball is likelier than new frost, but new frost can still come");

            // Chances: never close to the sun, a little likelier far from it, moderate elsewhere; it rolls once those are settled.
            Expect(iceAge.RollsAfterOthers, "Ice Age rolls after the sun-distance modifiers");
            Expect(iceAge.ChanceScaleWith(new[] { "close-to-sun" }) == 0 && iceAge.ChanceScaleWith(new[] { "far-from-sun" }) > 1 &&
                iceAge.ChanceScaleWith(new[] { "far-from-sun" }) <= 2 && iceAge.ChanceScaleWith(new[] { "smog" }) == 1, "never Close to the Sun, a little likelier Far From the Sun");
            foreach (var other in catalog.proceduralModifiers)
            {
                if (!other || other == iceAge || !other.HasGameplay) continue;
                var world = new WorldRecord { rules = catalog.proceduralRules.Copy() }; world.modifiers.AddRange(new[] { other.id, "ice-age" });
                WorldModifierRules.Apply(world, catalog);
                if (iceAge.Excludes(other)) Expect(!(world.modifiers.Contains("ice-age") && world.modifiers.Contains(other.id)), other.id + " never shares a world with Ice Age");
                else Expect(world.modifiers.Contains("ice-age"), other.id + " plays alongside Ice Age once both are on a world");
            }

            // Rules on a small board: a line of five from the core, the last two infested and smogged.
            var board = new BoardRules(); var d = BoardRules.Directions[0];
            for (int i = 1; i <= 5; i++) board.Cells.Add(d * i, SphereIds.Fire);
            board.Infested.Add(d * 4); board.Smogged.Add(d * 5);
            var random = new System.Random(3);
            Expect(IceAgeRules.TryAdvance(board, random, 1, null, out var first, out bool snowball) && !snowball && board.Frosted.Count == 1 && first.x >= 1 && first.x <= 3,
                "with no frost yet, a plain sphere frosts over (never an infested or smogged one)");
            Expect(IceAgeRules.TryAdvance(board, random, 1, null, out var second, out snowball) && snowball && second == first && board.Snowballs.SetEquals(new[] { first }) && board.Frosted.Count == 0,
                "a frosted sphere freezes into a snowball");
            Expect(IceAgeRules.TryAdvance(board, random, 0, null, out var third, out snowball) && !snowball && third != first && board.Frosted.Count == 1,
                "new frost can still come instead");
            // Matching on a plain line of three: a snowball in the middle splits it, a frosted sphere still matches.
            var line = new BoardRules();
            for (int i = 1; i <= 3; i++) line.Cells.Add(d * i, SphereIds.Fire);
            line.Snowballs.Add(d * 2);
            Expect(line.MatchFrom(d * 1).Count == 0 && line.MatchFrom(d * 2).Count == 0 && line.MatchFrom(d * 3).Count == 0, "a snowball never matches and splits a line");
            line.Snowballs.Clear(); line.Frosted.Add(d * 2);
            Expect(line.MatchFrom(d * 1).Count == 3, "a frosted sphere still matches");
            Expect(!IceAgeRules.TryAdvance(new BoardRules(), random, .5f, null, out _, out _), "nothing happens on an empty board");
            Debug.Log("ECOSPHERE_ICE_AGE_DATA_PASSED: Ice Age unlocks from the Ice Age anomaly at " + iceAge.proceduralChance.ToString("0%") + " per new world (x" + FarFromSunScale + " far from the sun, never close to it)");
        }

        // Run with -iceAgeSmoke (DEV mode).
        public static void Smoke() { WorldCatalogTools.Configure(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SystemSceneTools.ScenePath); EditorApplication.isPlaying = true; }
    }
}
