using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EcoSphere.Editor
{
    // The Galaxy map: its settings asset, placeholder icons (gold, 256 px), sun info flavor text, the Galaxy scene (opened
    // from the title), the System screen's Galaxy corner button, and the data checks for branching systems.
    public static class GalaxyTools
    {
        public const string ScenePath = "Assets/EcoSphere/Scenes/Galaxy.unity";
        const string SettingsPath = "Assets/EcoSphere/Resources/GalaxySettings.asset";
        const string IconFolder = "Assets/EcoSphere/Art/UI/Galaxy/";
        const string InfoIconPath = IconFolder + "sun-info-v1.png", GalaxyIconPath = IconFolder + "galaxy-v1.png";

        // Seeded once; later Inspector edits stay.
        static readonly Dictionary<string, string> Flavor = new Dictionary<string, string>
        {
            { "yellow-star", "A steady, middle-aged star. Its worlds are forgiving." },
            { "red-star", "A cool, ancient ember that has burned for aeons." },
            { "green-star", "A rare green fire, humming with nourishing energy." },
            { "blue-star", "A young giant, blazing hot and quick to temper." },
            { "white-star", "A brilliant white star that hides nothing in its light." },
            { "purple-star", "A violet star whose light bends in unusual ways." },
            { BlackHoleTools.SunId, "A collapsed star. Nothing escapes it, not even light." },
            { NeutronStarTools.Id, NeutronStarTools.Flavor },
        };

        [MenuItem("EcoSphere/Configure Galaxy")]
        public static void Configure()
        {
            WorldCatalogTools.Configure();
            var info = Icon(InfoIconPath, DrawInfo);
            var galaxyIcon = Icon(GalaxyIconPath, DrawGalaxy);
            var settings = AssetDatabase.LoadAssetAtPath<GalaxySettings>(SettingsPath);
            if (!settings) { settings = ScriptableObject.CreateInstance<GalaxySettings>(); AssetDatabase.CreateAsset(settings, SettingsPath); }
            if (!settings.infoIcon) settings.infoIcon = info;
            if (!settings.popupFrame) settings.popupFrame = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/EcoSphere/Art/UI/Frames/panel-frame-v1.png");
            if (!settings.popupButtonPrefab) settings.popupButtonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CelestialButtonTools.PrefabPath);
            if (!settings.font) settings.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontTools.FontAssetPath);
            EditorUtility.SetDirty(settings);
            settings.Validate();

            var menu = SystemMenuSettings.Current;
            if (!menu.entries.Exists(entry => entry.id == SystemMenuEntry.GalaxyId))
            {
                menu.entries.Add(new SystemMenuEntry { id = SystemMenuEntry.GalaxyId, label = "Galaxy", icon = galaxyIcon, corner = ScreenCorner.BottomLeft });
                EditorUtility.SetDirty(menu);
            }
            menu.Validate();

            var catalog = WorldCatalog.Current;
            foreach (var sun in catalog.sunTypes)
            {
                if (sun.info == null) sun.info = new SunInfo();
                if (string.IsNullOrWhiteSpace(sun.info.flavor) && Flavor.TryGetValue(sun.id, out string flavor)) sun.info.flavor = flavor;
            }
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            BuildScene();
            RemoveSystemNavigation();
            Debug.Log("ECOSPHERE_GALAXY_CONFIGURED: settings, icons, sun flavor, Galaxy scene after the title in the build, System Galaxy button");
        }

        static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camera.tag = "MainCamera"; camera.transform.position = new Vector3(0, 0, -10);
            var view = camera.GetComponent<Camera>();
            view.orthographic = true; view.clearFlags = CameraClearFlags.SolidColor; view.backgroundColor = new Color(.015f, .02f, .045f);
            MenuMusicTools.Configure();
            var canvas = new GameObject("Galaxy Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(900, 1600); scaler.matchWidthOrHeight = .5f;
            var starfield = new GameObject("Starfield", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            starfield.SetParent(canvas.transform, false); starfield.anchorMin = Vector2.zero; starfield.anchorMax = Vector2.one; starfield.sizeDelta = Vector2.zero;
            var background = starfield.GetComponent<Image>();
            background.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/EcoSphere/Art/Backgrounds/starfield-v2.png");
            background.color = new Color(.6f, .65f, .8f, 1); background.raycastTarget = false;
            canvas.AddComponent<GalaxyView>();
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            EditorSceneManager.SaveScene(scene, ScenePath);
            BuildSceneOrder.Register(ScenePath);   // after the title
        }

        // Systems are left and chosen on the Galaxy map now, so the System screen has no Previous / Next buttons.
        static void RemoveSystemNavigation()
        {
            var scene = EditorSceneManager.OpenScene(SystemSceneTools.ScenePath);
            bool changed = false;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var transform in root.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Previous System" || t.name == "Next System").ToList())
                { UnityEngine.Object.DestroyImmediate(transform.gameObject); changed = true; }
            if (changed) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); }
        }

        // Run with -galaxySmoke (and -noDevMode): plays from the Galaxy scene, which the title opens.
        public static void Smoke() { Configure(); EditorSceneManager.OpenScene(ScenePath); EditorApplication.isPlaying = true; }

        // Branching generation and saves, without play mode. Run with -quit.
        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Galaxy: " + message); }
            var catalog = WorldCatalog.Current;
            int rareOffers = 0, offers = 0;
            foreach (bool unlocked in new[] { false, true })
                for (int seed = 1; seed <= 60; seed++)
                {
                    var profile = new PlayerProfile { universeSeed = seed * 7919 };
                    if (unlocked) foreach (var sun in catalog.sunTypes) if (sun.unlockedBy) profile.unlockedAnomalies.Add(sun.unlockedBy.id);
                    for (int number = 2; number <= 12; number++)
                    {
                        var first = WorldGeneration.Candidates(profile, catalog, number);
                        var again = WorldGeneration.Candidates(profile, catalog, number);
                        if (catalog.IsBossSystem(number))
                        {
                            // A boss system: one path, straight ahead, to the boss (BossTools.Validate checks the rest).
                            Expect(first.Count == 1 && first[0].turn == 0 && first[0].IsBoss && again[0].seed == first[0].seed, "a boss system offers one path, straight ahead");
                            continue;
                        }
                        Expect(first.Count == 3, "three candidates");
                        Expect(profile.systems.Count == 0 && profile.placedPredefinedWorlds.Count == 0, "making candidates never changes the profile");
                        var suns = first.Select(system => system.sunTypeId).ToList();
                        Expect(suns.Distinct().Count() > 1, $"system {number} offers {suns[0]} three times");
                        Expect(!suns.All(id => catalog.Sun(id).systemChance > 0), "rare suns never fill all three paths");
                        for (int branch = 0; branch < 3; branch++)
                        {
                            Expect(first[branch].turn == branch - 1, "branches are left, straight and right");
                            Expect(first[branch].seed == again[branch].seed && first[branch].sunTypeId == again[branch].sunTypeId &&
                                first[branch].worlds.Select(w => w.displayName).SequenceEqual(again[branch].worlds.Select(w => w.displayName)), "candidates are deterministic");
                        }
                        Expect(first.Select(system => system.seed).Distinct().Count() == 3, "each branch has its own seed");
                        offers++; if (suns.Any(id => catalog.Sun(id).systemChance > 0)) rareOffers++;
                    }
                    if (!unlocked) continue;
                    var straight = WorldGeneration.GetOrCreate(new PlayerProfile { universeSeed = seed * 7919, unlockedAnomalies = profile.unlockedAnomalies }, catalog, 5);
                    Expect(straight.sunTypeId == WorldGeneration.Straight(WorldGeneration.Candidates(profile, catalog, 5)).sunTypeId, "GetOrCreate makes the straight-ahead branch");
                }
            Expect(rareOffers > 0, "unlocked black holes are offered as one of the paths");

            // Choosing saves only the chosen branch; saved candidates survive a reload unchanged.
            var service = new ProfileService();
            service.ReplaceForReload(new PlayerProfile { universeSeed = 4242 });
            service.GetSystem(1);
            var offered = service.NextCandidates().Select(system => system.sunTypeId + system.seed).ToList();
            var json = JsonUtility.ToJson(service.Active);
            var reloaded = WorldSaveStore.Deserialize(json);
            Expect(reloaded.candidates.Select(system => system.sunTypeId + system.seed).SequenceEqual(offered), "pending candidates reload unchanged");
            Expect(reloaded.candidates.All(system => !system.IsComplete) && !reloaded.systems[0].IsComplete, "unfinished worlds reload unfinished (JsonUtility writes empty completions)");
            service.ReplaceForReload(reloaded);
            var chosen = service.ChooseNextSystem(0);
            Expect(service.Active.systems.Count == 2 && service.Active.candidates.Count == 0 && chosen.turn == -1 && service.Active.currentSystem == 2, "only the chosen system is saved");
            var trail = WorldSaveStore.Deserialize(JsonUtility.ToJson(service.Active));
            Expect(trail.systems[1].turn == -1 && trail.systems[1].sunTypeId == chosen.sunTypeId && trail.currentSystem == 2 && !trail.systems[1].IsComplete, "the trail and current system reload");

            // Saves made before the Galaxy (Next button systems, no turns or candidates) load as one straight trail.
            var legacy = new PlayerProfile { universeSeed = 77 };
            for (int number = 1; number <= 3; number++) WorldGeneration.GetOrCreate(legacy, catalog, number);
            string old = JsonUtility.ToJson(legacy).Replace("\"turn\":0,", "").Replace(",\"candidates\":[]", "");
            Expect(!old.Contains("turn") && !old.Contains("candidates"), "the legacy save has no Galaxy fields");
            var migrated = WorldSaveStore.Deserialize(old);
            Expect(migrated.systems.Count == 3 && migrated.systems.All(system => system.turn == 0) && migrated.candidates != null, "legacy saves load as a straight trail");
            var poses = new GalaxyLayout(GalaxySettings.Current).Trail(migrated.systems);
            Expect(poses.All(pose => Mathf.Abs(pose.position.x) < .01f && Mathf.Abs(pose.angle) < .01f), "a legacy trail is drawn as one straight line");

            // Every sun's info: Black Hole never has star-only modifiers; every popup sprite stays within 256 px.
            var blackHole = catalog.Sun(BlackHoleTools.SunId);
            Expect(blackHole.NeverModifiers(catalog).Exists(modifier => modifier.requiresStar), "the Black Hole's Never list holds its star-only modifiers");
            Expect(catalog.Sun(catalog.defaultSunTypeId).NeverModifiers(catalog).Count == 0, "stars exclude nothing");
            foreach (var sun in catalog.sunTypes) Expect(!string.IsNullOrWhiteSpace(sun.info.flavor), sun.id + " has flavor text");
            GalaxySettings.Current.Validate();
            Debug.Log($"ECOSPHERE_GALAXY_DATA_PASSED: {offers} offers of three distinct suns ({rareOffers} with a rare sun, never all rare); deterministic; choice saves one system; reloads and legacy saves keep one trail");
        }

        // ---- Placeholder icons: gold on transparent, 256 px, drawn analytically. ----
        static Sprite Icon(string path, Func<float, float, Color> draw)
        {
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(IconFolder);
                const int size = 256;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                    texture.SetPixel(x, y, draw((x + .5f) / size * 2 - 1, (y + .5f) / size * 2 - 1));
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.maxTextureSize = 256;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Color Gold(float shade, float alpha)
        {
            var dark = new Color(.62f, .36f, .05f); var light = new Color(1, .88f, .45f);
            var color = Color.Lerp(dark, light, Mathf.Clamp01(shade)); color.a = Mathf.Clamp01(alpha); return color;
        }

        static float Edge(float distance) => Mathf.Clamp01(.5f - distance * 128);   // signed distance in [-1,1] space to coverage

        static Color DrawInfo(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float disc = Edge(r - .92f), ring = Edge(Mathf.Abs(r - .84f) - .08f);
            float dot = Edge(Mathf.Sqrt(x * x + (y - .42f) * (y - .42f)) - .13f);
            float bar = Edge(Mathf.Max(Mathf.Abs(x) - .1f, Mathf.Abs(y + .17f) - .36f));
            float gold = Mathf.Max(ring, Mathf.Max(dot, bar));
            var fill = new Color(.03f, .06f, .14f, .92f * disc);
            var glyph = Gold(.55f + y * .45f, gold);
            return Color.Lerp(fill, new Color(glyph.r, glyph.g, glyph.b, Mathf.Max(fill.a, glyph.a)), gold);
        }

        static Color DrawGalaxy(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y), angle = Mathf.Atan2(y, x);
            float core = Edge(r - .2f);
            float arms = 0;
            for (int arm = 0; arm < 2; arm++)
            {
                // A logarithmic spiral: distance to the arm along the angle, thinning toward the edge.
                float phase = angle + arm * Mathf.PI - Mathf.Log(Mathf.Max(r, .05f) / .2f) / .32f;
                float wrapped = Mathf.Abs(Mathf.Repeat(phase + Mathf.PI, 2 * Mathf.PI) - Mathf.PI);
                float width = Mathf.Lerp(.75f, .22f, Mathf.InverseLerp(.2f, .95f, r));
                arms = Mathf.Max(arms, Mathf.Clamp01((width - wrapped) * 6) * Edge(r - .95f));
            }
            float alpha = Mathf.Max(core, arms);
            return Gold(.45f + (1 - r) * .6f + y * .15f, alpha);
        }
    }
}
