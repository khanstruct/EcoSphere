using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace EcoSphere
{
    // Normal progression (-noDevMode -galaxySmoke), all through real pointer input: the game opens on the Galaxy with System 1's
    // yellow sun; its sun enters System 1, which has a Galaxy button and a sun info popup but no Previous/Next. Completing
    // System 1 returns to the Galaxy, announces it, draws three paths to three distinct suns, survives a reload without
    // re-rolling, and a click on a candidate saves it and brings it to "here". The wheel, a mouse drag and a touch swipe scroll
    // back along the trail, and a previous system's sun enters it again. Captures the map portrait and wide.
    public sealed class GalaxySmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch() { if (LaunchFlags.Has("-galaxySmoke")) new GameObject("Galaxy checks").AddComponent<GalaxySmoke>(); }
        static void Expect(bool value, string message) { if (!value) throw new Exception("Galaxy: " + message); }
        Mouse mouse; Touchscreen touch;

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
#if UNITY_EDITOR
            // A failed check ends the run at once instead of leaving play mode waiting.
            Application.logMessageReceived += (message, trace, type) =>
            {
                if (type != LogType.Exception || !message.Contains("Galaxy:")) return;
                Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/galaxy-smoke-failure.txt", message + System.Environment.NewLine + trace);
                UnityEditor.EditorApplication.Exit(1);
            };
#endif
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            touch = Touchscreen.current ?? InputSystem.AddDevice<Touchscreen>();
            yield return null; yield return null;
            Expect(!DevelopmentMode.Enabled, "run with -noDevMode");

            // The game opens on the Galaxy with only System 1's yellow sun.
            var galaxy = FindAnyObjectByType<GalaxyView>();
            Expect(galaxy && galaxy.Trail.Count == 1 && galaxy.Candidates.Count == 0, "the game opens on the Galaxy with one sun and no paths");
            Expect(galaxy.Trail[0].Sun.id == WorldCatalog.Current.defaultSunTypeId, "System 1's sun is the yellow star");
            Canvas.ForceUpdateCanvases();
            Expect(galaxy.Subtitle.gameObject.activeInHierarchy && galaxy.Subtitle.text == GalaxySettings.Current.subtitle && galaxy.Subtitle.fontSize < 44, "a smaller \"" + GalaxySettings.Current.subtitle + "\" line sits under the title");
            var titleButton = ScreenRect((RectTransform)galaxy.ReturnToTitleButton.transform);
            Expect(galaxy.ReturnToTitleButton.gameObject.activeInHierarchy && titleButton.xMin < Screen.width * .2f && titleButton.yMin < Screen.height * .12f &&
                galaxy.ReturnToTitleButton.GetComponent<CelestialButton>().label.text == GalaxySettings.Current.returnToTitleLabel, "Return to Title sits in the lower left");
            yield return Settle(galaxy);
            Expect(Near(galaxy.ScreenPoint(galaxy.Trail[0].Rect), galaxy.HereScreenPoint), "the current sun sits at the here point");

            // Its info popup, from the button beside it.
            yield return Click(galaxy.Trail[0].InfoButton);
            var popup = SunInfoPopup.Current;
            Expect(popup && popup.IsOpen && popup.Sun.id == "yellow-star" && !string.IsNullOrEmpty(popup.Flavor), "the info button opens the yellow star's popup");
            Expect(!popup.Sections.Contains(GalaxySettings.Current.neverHeading), "sections with no data are left out");
            yield return Click(popup.CloseButton);
            Expect(!popup.IsOpen, "Close closes the popup");

            // Entering System 1 from its sun.
            yield return Click(galaxy.Trail[0].Button);
            SystemView view = null;
            yield return Until(() => (view = FindAnyObjectByType<SystemView>()) != null, "System 1 opens from its sun");
            yield return null; view.DismissIntroductionForSmoke(); yield return null;
            Expect(view.systemNumber == 1, "the sun enters System 1");
            Expect(!view.GetComponentsInChildren<Transform>(true).Any(t => t.name == "Previous System" || t.name == "Next System"), "the System screen has no Previous/Next");
            Expect(view.CornerButtons.Buttons.ContainsKey(SystemMenuEntry.GalaxyId), "the System screen has a Galaxy button");
            Canvas.ForceUpdateCanvases();
            var galaxyEntry = SystemMenuSettings.Current.entries.Find(entry => entry.id == SystemMenuEntry.GalaxyId);
            Expect(view.CornerButtons.Captions.TryGetValue(SystemMenuEntry.GalaxyId, out var caption) && caption.text == galaxyEntry.caption && caption.text == "Return to Galaxy",
                "the Galaxy button is captioned \"Return to Galaxy\"");
            Rect galaxyButton = ScreenRect((RectTransform)view.CornerButtons.Buttons[SystemMenuEntry.GalaxyId].transform), captionText = TextBounds(caption);
            Expect(captionText.yMin >= galaxyButton.yMax && captionText.yMin - galaxyButton.yMax < galaxyButton.height * .5f && captionText.xMin >= 0 && captionText.xMax <= Screen.width &&
                Mathf.Abs(captionText.xMin - galaxyButton.xMin) < galaxyButton.width * .5f, "the caption sits just above the Galaxy button, on screen");
            yield return Click(view.SunInfoButton);
            Expect(SunInfoPopup.Current.IsOpen && SunInfoPopup.Current.Sun.id == "yellow-star", "the System screen's info button opens the sun popup");
            yield return ClickAt(new Vector2(6, 6), SunInfoPopup.Current.OutsideButton.transform);
            Expect(!SunInfoPopup.Current.IsOpen, "tapping outside closes the popup");
            yield return Click(view.SunTapTarget);
            Expect(SunInfoPopup.Current.IsOpen, "tapping the sun opens its popup");
            yield return Click(SunInfoPopup.Current.CloseButton);

            // Completing System 1 offers (and saves) three paths, then Results leaves for the Galaxy.
            var first = GameServices.Progress.GetSystem(1);
            for (int i = 0; i < first.worlds.Count; i++) GameServices.Progress.Complete(1, i, 0, 0, null);
            Expect(!GameServices.Profile.TryGetSystem(2, out _) && GameServices.Profile.Active.candidates.Count == 3, "completing a system saves three candidates and no new system");
            Expect(GameServices.Session.NewSystemAvailable, "completing the last world marks new paths");
            GameServices.UI.LeaveResults(1);
            yield return Until(() => (galaxy = FindAnyObjectByType<GalaxyView>()) != null && galaxy.Candidates.Count == 3, "Results continues to the Galaxy");
            Expect(galaxy.Busy && galaxy.Candidates.All(node => node.Group.alpha < .01f), "the candidate suns start hidden");
            yield return Until(() => galaxy.CandidatePaths[0].reveal > .05f && galaxy.CandidatePaths[0].reveal < .95f, "the paths draw forward", 20);
            var voice = GameAudioSettings.Current.newSystemAvailable;
            Expect(GalaxyView.Announcements == 1, "the system-complete voice starts with the paths");
            Expect(!voice || galaxy.RevealElapsed < voice.length, "the paths draw while the voice is still playing");
            yield return Until(() => !galaxy.Busy, "the candidate suns appear", 20);
            var suns = galaxy.Candidates.Select(node => node.Sun.id).ToList();
            Expect(suns.Distinct().Count() > 1 && galaxy.Candidates.All(node => node.Group.alpha > .99f), "three candidate suns, not all one type: " + string.Join(",", suns));
            Capture(galaxy, "Galaxy-candidates-portrait.png", 900, 1600);
            Capture(galaxy, "Galaxy-candidates-wide.png", 1600, 900);

            yield return Click(galaxy.Candidates[1].InfoButton);
            Expect(SunInfoPopup.Current.IsOpen && SunInfoPopup.Current.Sun == galaxy.Candidates[1].Sun, "a candidate's info button opens its sun's popup");
            CapturePopup("Galaxy-sun-info-" + galaxy.Candidates[1].Sun.id + ".png");
            yield return Click(SunInfoPopup.Current.CloseButton);
            // Only unlocked modifiers are listed: a star-only modifier behind an anomaly (Eclipse) stays out of the Black Hole's
            // Never list until that anomaly is found; ones available from the start are listed at once.
            var catalog = WorldCatalog.Current; var blackHoleSun = catalog.Sun("black-hole"); var profile = GameServices.Profile.Active;
            var starOnly = blackHoleSun.NeverModifiers(catalog);
            List<string> Unlocked() => starOnly.FindAll(modifier => modifier.IsAvailableTo(profile)).Select(modifier => modifier.id).ToList();
            var locked = starOnly.Find(modifier => modifier.unlockedBy && !modifier.IsAvailableTo(profile));
            Expect(locked, "this run starts with a star-only modifier still locked");
            var blackHole = SunInfoPopup.Open(blackHoleSun); yield return null;   // a reopened canvas takes pointer input from the next frame
            Expect(blackHole.ListedModifiers.SequenceEqual(Unlocked()) && !blackHole.ListedModifiers.Contains(locked.id), $"locked {locked.id} is not listed ({string.Join(",", blackHole.ListedModifiers)})");
            yield return Click(blackHole.CloseButton);
            Expect(GameServices.Profile.GrantAnomaly(locked.unlockedBy.id), "the locked modifier's anomaly can be unlocked");
            blackHole = SunInfoPopup.Open(blackHoleSun); yield return null;
            Expect(blackHole.ListedModifiers.Contains(locked.id) && blackHole.ListedModifiers.SequenceEqual(Unlocked()), "once unlocked, it joins the Never list");
            Expect(blackHole.Sections.Contains(GalaxySettings.Current.neverHeading) && !blackHole.Sections.Contains(GalaxySettings.Current.oftenHeading), "empty sections stay hidden");
            yield return null; CapturePopup("Galaxy-sun-info-black-hole.png");
            yield return Click(blackHole.CloseButton);

            // A reload before choosing shows the same three systems, without announcing them again.
            var offered = GameServices.Profile.Active.candidates.Select(c => c.sunTypeId + ":" + c.seed).ToList();
            yield return Reload();
            galaxy = FindAnyObjectByType<GalaxyView>();
            Expect(GameServices.Profile.Active.candidates.Select(c => c.sunTypeId + ":" + c.seed).SequenceEqual(offered) && galaxy.Candidates.Select(n => n.System.sunTypeId + ":" + n.System.seed).SequenceEqual(offered),
                "a reload offers exactly the same candidates");
            Expect(galaxy.CandidatesReady && GalaxyView.Announcements == 1, "after a reload the paths show at once");

            // Choosing the left path saves it immediately; the transition brings its sun to "here", then its system opens.
            string chosenSun = galaxy.Candidates[0].Sun.id;
            yield return Click(galaxy.Candidates[0].Button);
            Expect(GameServices.Profile.TryGetSystem(2, out var second) && second.turn == -1 && second.sunTypeId == chosenSun && GameServices.Profile.Active.candidates.Count == 0 && GameServices.Progress.CurrentSystem == 2,
                "a click on a candidate saves it as System 2 at once");
            Expect(galaxy.Busy, "the transition is playing");
            yield return Until(() => galaxy.Arrived, "the transition finishes", 10);
            Expect(galaxy.Busy, "input stays blocked until the chosen system opens");
            Expect(galaxy.Trail.Count == 2 && galaxy.Candidates.Count == 0 && galaxy.Trail[1].Sun.id == chosenSun, $"the chosen sun is the current system (trail {galaxy.Trail.Count}, candidates {galaxy.Candidates.Count}, newest {(galaxy.Trail.Count > 0 ? galaxy.Trail[galaxy.Trail.Count - 1].Sun.id : "-")}, chosen {chosenSun})");
            Expect(Near(galaxy.ScreenPoint(galaxy.Trail[1].Rect), galaxy.HereScreenPoint), "the chosen sun sits at the here point");
            Expect(Mathf.Abs(Mathf.DeltaAngle(galaxy.Root.localEulerAngles.z, -GalaxySettings.Current.turnAngle)) < 1, "the map turned so the chosen path points straight ahead");
            yield return Until(() => (view = FindAnyObjectByType<SystemView>()) != null, "the chosen system opens without another click", 10);
            yield return null;
            Expect(view.systemNumber == 2, $"the chosen system's scene opens (System {view.systemNumber})");

            // The choice survives a reload.
            yield return Reload();
            galaxy = FindAnyObjectByType<GalaxyView>();
            Expect(galaxy.Trail.Count == 2 && galaxy.Trail[1].System.turn == -1 && galaxy.Trail[1].Sun.id == chosenSun && galaxy.Candidates.Count == 0, "the choice persists after a reload");
            yield return Settle(galaxy);
            Expect(Mathf.Abs(galaxy.Place - 1) < .01f, "the map opens on the current system");

            // Scroll back with the wheel, forward with a mouse drag, back with a touch swipe.
            var here = galaxy.HereScreenPoint;
            for (int i = 0; i < 4; i++) yield return Wheel(here + Vector2.right * 200, -120);
            yield return Settle(galaxy);
            Expect(galaxy.Place < .01f && Near(galaxy.ScreenPoint(galaxy.Trail[0].Rect), galaxy.HereScreenPoint), "the mouse wheel scrolls back to System 1");
            float units = Screen.height * .25f;
            yield return MouseDrag(here + Vector2.right * 200, here + new Vector2(200, -units));
            yield return Settle(galaxy);
            Expect(galaxy.Place > .05f, $"dragging the map down moves forward along the trail ({galaxy.Place:0.00})");
            float dragged = galaxy.Place;
            yield return TouchSwipe(here + Vector2.right * 200, here + new Vector2(200, units * 2));
            yield return Settle(galaxy);
            Expect(galaxy.Place < dragged - .05f, $"a touch swipe up moves back along the trail ({galaxy.Place:0.00})");
            for (int i = 0; i < 4; i++) yield return Wheel(here + Vector2.right * 200, -120);
            yield return Settle(galaxy);

            // A previous system stays revisitable.
            yield return Click(galaxy.Trail[0].Button);
            yield return Until(() => (view = FindAnyObjectByType<SystemView>()) != null, "System 1 opens again from the trail");
            yield return null;
            Expect(view.systemNumber == 1 && GameServices.Progress.Find(1, 0) != null, "the previous system is entered with its completed worlds");
            yield return Click(view.CornerButtons.Buttons[SystemMenuEntry.GalaxyId]);
            yield return Until(() => (galaxy = FindAnyObjectByType<GalaxyView>()) != null, "the Galaxy button opens the map");
            yield return Settle(galaxy);
            Expect(Mathf.Abs(galaxy.Place) < .01f && galaxy.Trail.Count == 2, "the map opens on the system last visited");

            // Return to Title, in the lower left, goes back to the title.
            yield return Click(galaxy.ReturnToTitleButton);
            yield return Until(() => FindAnyObjectByType<TitleView>() != null, "Return to Title opens the title");

            Debug.Log("ECOSPHERE_GALAXY_PASSED: opens on System 1's sun; real clicks enter systems and open sun popups (Galaxy and System); completing a system announces and draws three distinct candidates; " +
                $"the choice ({chosenSun}, left) saves at once, slides to here, opens its system and survives reloads; wheel, mouse drag and touch swipe scroll back; previous systems revisit; the map has its subtitle and Return to Title, the System screen's Galaxy button its caption");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }

        static bool Near(Vector2 a, Vector2 b) => Vector2.Distance(a, b) < 3;

        static Rect ScreenRect(RectTransform rect)
        {
            var canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.min)), max = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.max));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        // Where a text's glyphs actually draw, on screen.
        static Rect TextBounds(TMPro.TMP_Text text)
        {
            text.ForceMeshUpdate();
            var bounds = text.textBounds; var canvas = text.canvas.rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, text.transform.TransformPoint(bounds.min)), max = RectTransformUtility.WorldToScreenPoint(camera, text.transform.TransformPoint(bounds.max));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        IEnumerator Reload()
        {
            var previous = FindAnyObjectByType<GalaxyView>();
            GameServices.Profile.ReplaceForReload(WorldSaveStore.Deserialize(JsonUtility.ToJson(GameServices.Profile.Active)));
            GameServices.UI.ShowGalaxy();
            // The old map lingers until the new scene replaces it.
            yield return Until(() => { var found = FindAnyObjectByType<GalaxyView>(); return found != null && found != previous; }, "the Galaxy reloads");
            yield return null;
        }

        static IEnumerator Settle(GalaxyView galaxy)
        {
            yield return Until(() => !galaxy.Busy && Mathf.Abs(galaxy.Place - galaxy.TargetPlace) < .001f, "the map settles", 10);
            yield return null; Canvas.ForceUpdateCanvases();
        }

        static IEnumerator Until(Func<bool> condition, string message, float seconds = 5)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!condition()) { Expect(Time.realtimeSinceStartup < end, message); yield return null; }
        }

        IEnumerator Click(Button button)
        {
            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)button.transform;
            var canvas = button.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            yield return ClickAt(RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center)), button.transform);
        }

        IEnumerator ClickAt(Vector2 point, Transform expected)
        {
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            Expect(hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(expected), expected.name + " is blocked from pointer input" + (hits.Count > 0 ? " by " + hits[0].gameObject.name : ""));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = 1 }); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return null; yield return null;
        }

        IEnumerator Wheel(Vector2 point, float amount)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point, scroll = new Vector2(0, amount) }); yield return null; yield return null;
        }

        IEnumerator MouseDrag(Vector2 from, Vector2 to)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = from }); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = from, buttons = 1 }); yield return null; yield return null;
            for (int step = 1; step <= 12; step++) { InputSystem.QueueStateEvent(mouse, new MouseState { position = Vector2.Lerp(from, to, step / 12f), buttons = 1 }); yield return null; }
            InputSystem.QueueStateEvent(mouse, new MouseState { position = to }); yield return null; yield return null;
        }

        IEnumerator TouchSwipe(Vector2 from, Vector2 to)
        {
            InputSystem.QueueStateEvent(touch, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Began, position = from }); yield return null; yield return null;
            for (int step = 1; step <= 12; step++)
            { InputSystem.QueueStateEvent(touch, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Moved, position = Vector2.Lerp(from, to, step / 12f) }); yield return null; }
            InputSystem.QueueStateEvent(touch, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = to }); yield return null; yield return null;
        }

        static void CapturePopup(string file)
        {
            var popup = SunInfoPopup.Current; var canvas = popup.GetComponent<Canvas>();
            var target = new RenderTexture(900, 1600, 24); target.Create();
            var camera = Camera.main; camera.targetTexture = target;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
            popup.Layout(camera); Canvas.ForceUpdateCanvases(); camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(900, 1600, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, 900, 1600), 0, 0); image.Apply();
            File.WriteAllBytes("Logs/" + file, image.EncodeToPNG());
            RenderTexture.active = null; camera.targetTexture = null; canvas.renderMode = RenderMode.ScreenSpaceOverlay; popup.Layout();
            target.Release(); Destroy(target); Destroy(image);
        }

        static void Capture(GalaxyView galaxy, string file, int width, int height)
        {
            var target = new RenderTexture(width, height, 24); target.Create();
            var camera = Camera.main; camera.targetTexture = target;
            var canvas = galaxy.GetComponent<Canvas>(); var mode = canvas.renderMode;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
            galaxy.Relayout(camera);
            Canvas.ForceUpdateCanvases(); camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
            Directory.CreateDirectory("Logs"); File.WriteAllBytes("Logs/" + file, image.EncodeToPNG());
            RenderTexture.active = null; camera.targetTexture = null; canvas.renderMode = mode; galaxy.Relayout();
            target.Release(); Destroy(target); Destroy(image);
        }
    }
}
