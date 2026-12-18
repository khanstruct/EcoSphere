using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        internal SpriteRenderer LevelSunForChecks => levelSun;
    }

    // Run with BossSmokeTools.Smoke via -bossSmoke (DEV mode). The first boss system (the Brood World) on the System screen: the boss
    // stands enlarged at the centre with its one level at its heart and no orbits, and a mouse click on the level opens it. The info
    // popup shows only the boss's flavor text. In the level the Brood World hangs from the top in the receiving planet's place (the
    // planet still works but is not drawn) and nothing rises at the bottom. Renders Logs/Boss-system.png and Logs/Boss-level.png.
    public sealed class BossSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch() { if (LaunchFlags.Has("-bossSmoke")) new GameObject("Boss checks").AddComponent<BossSmoke>(); }
        static void Expect(bool value, string message)
        {
            if (value) return;
            Debug.LogError("ECOSPHERE_BOSS_LAYOUT_FAILED: " + message);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(1);   // ends a batch run instead of leaving the editor waiting
#endif
            throw new Exception("Boss: " + message);
        }

        IEnumerator Start()
        {
            Application.runInBackground = true;   // keeps playing while the editor window is in the background
            DontDestroyOnLoad(gameObject); yield return null; yield return null;
            var catalog = WorldCatalog.Current;
            int number = catalog.bossSystemInterval;
            // A collection large enough for the boss's full sphere count (without DEV mode a new profile owns only the starters).
            var profile = GameServices.Profile.Active;
            foreach (var sphere in SphereCatalog.Current.spheres)
                if (sphere.AmmoEligible && ProfileService.OwnedSphereCount(profile) < catalog.BossFor(profile).maximumSpheres && !profile.unlockedSpheres.Contains(sphere.id))
                    profile.unlockedSpheres.Add(sphere.id);
            var system = GameServices.Progress.GetSystem(number); var boss = catalog.Boss(system);
            Expect(boss && boss.centredOnSystemScreen && boss.replacesLevelPlanet, "system " + number + " is a boss system shown centred and in the planet's place");
            var view = FindAnyObjectByType<SystemView>(); view.DismissIntroductionForSmoke(); view.SetSystemNumber(number);
            yield return null; yield return null; Canvas.ForceUpdateCanvases();

            Expect(view.CentredSun && view.VisiblePlanets == 1, "the System screen centres the boss and shows its one level");
            var sun = view.SunRect; var shown = sun.GetComponent<SunView>();
            Expect(shown && shown.Current == boss.sun, "the System screen shows the Brood World");
            Expect(sun.anchorMin == new Vector2(.5f, .5f) && sun.anchoredPosition == Vector2.zero, "the boss stands at the centre of the screen");
            for (int i = 1; i <= view.planets.Length; i++)
            {
                var orbit = sun.parent.Find("Orbit " + i);
                Expect(!orbit || !orbit.gameObject.activeInHierarchy, "no orbit lines (Orbit " + i + " shows)");
            }
            var level = (RectTransform)view.planets[0].transform;
            Expect(level.gameObject.activeInHierarchy && level.anchorMin == sun.anchorMin && level.anchoredPosition == sun.anchoredPosition, "the level sits at the boss's heart");
            Capture(Camera.main, "Boss-system.png");

            var popup = SunInfoPopup.Open(boss.sun); yield return null;
            Expect(popup.Flavor == boss.sun.info.flavor && !((IList<string>)popup.Sections).Contains(GalaxySettings.Current.alwaysHeading), "the info popup has the flavor text and no Always section");
            Expect(popup.Sections.Count == 0, "the info popup shows only its text (" + string.Join(", ", popup.Sections) + ")");
            SunInfoPopup.CloseCurrent(); yield return null;

            // The level is chosen with the mouse, through the same pointer path a player uses.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            Canvas.ForceUpdateCanvases();
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, level.position);
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            Expect(hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(level), "the level in the boss's heart takes the pointer (" + (hits.Count > 0 ? hits[0].gameObject.name : "nothing") + ")");
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = 1 }); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return null; yield return null;
            LevelPrepView prep = null;
            for (float t = 0; t < 3 && !prep; t += Time.unscaledDeltaTime) { prep = FindAnyObjectByType<LevelPrepView>(); yield return null; }
            Expect(prep, "clicking the level opens its setup");
            prep.DismissSetupTutorialForSmoke();
            prep.ChooseForTest();   // the collection in order, as many as the boss level asks for
            Expect(prep.Begin.interactable, "setup cannot begin");
            prep.Begin.onClick.Invoke();
            for (float t = 0; t < 2f; t += Time.unscaledDeltaTime) yield return null;

            var game = FindAnyObjectByType<EcoSpherePrototype>(); Expect(game, "the level did not open");
            var art = game.LevelSunForChecks; var planet = game.ReceivingPlanet;
            Expect(game.LevelSunAtPlanet && art && art.sprite == boss.sun.sprite, "the level draws the Brood World in the planet's place");
            Expect((art.transform.position - catalog.LevelPlanetCenter).sqrMagnitude < 1e-4f, "the Brood World hangs from the top where the planet goes");
            float disc = art.bounds.extents.x * art.sharedMaterial.GetFloat("_DiscRadius");
            Expect(Mathf.Abs(disc - catalog.levelPlanetRadius) < .01f, "its disc is the planet's size (" + disc + " of " + catalog.levelPlanetRadius + ")");
            Expect(art.transform.position.y > (GameplayGeometry.Top + GameplayGeometry.Bottom) * .5f, "nothing rises at the bottom");
            Expect(planet && planet.GetComponent<ConcealedPlanet>(), "the receiving planet keeps working, concealed");
            foreach (var renderer in planet.GetComponentsInChildren<Renderer>(true)) Expect(!renderer.enabled, "the planet's " + renderer.name + " is drawn");
            game.CaptureGameplay("Boss-level.png");
            Debug.Log("ECOSPHERE_BOSS_LAYOUT_PASSED: the Brood World centred on the System screen with its level at its heart (no orbits, clicked open), " +
                "flavor-only info, and in the level it hangs from the top in the hidden planet's place with nothing at the bottom");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }

        static void Capture(Camera camera, string file)
        {
            var target = new RenderTexture(900, 1600, 24); var previous = camera.targetTexture; camera.targetTexture = target;
            var canvas = FindAnyObjectByType<SystemView>().GetComponent<Canvas>();
            var mode = canvas.renderMode;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
            foreach (var layout in FindObjectsByType<SystemResponsiveLayout>()) layout.Apply(camera);
            Canvas.ForceUpdateCanvases(); camera.Render();
            var old = RenderTexture.active; RenderTexture.active = target;
            var image = new Texture2D(900, 1600, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, 900, 1600), 0, 0); image.Apply(); RenderTexture.active = old;
            File.WriteAllBytes(Path.Combine(Application.dataPath, "../Logs/" + file), image.EncodeToPNG());
            camera.targetTexture = previous; canvas.renderMode = mode; canvas.worldCamera = null;
            foreach (var layout in FindObjectsByType<SystemResponsiveLayout>()) layout.Apply();
            target.Release(); Destroy(target); Destroy(image);
        }
    }
}
