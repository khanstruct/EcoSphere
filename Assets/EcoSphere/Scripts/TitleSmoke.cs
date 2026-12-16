using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace EcoSphere
{
    // Run with -titleSmoke -noDevMode (TitleTools.Smoke). The title opens first in the build; its logo, Play, profile circle and
    // bottom row sit where they should; the globe turns with the sun rising from behind it; real mouse clicks on Home World and
    // Settings show their notices (OK closes them), Exit asks "Exit the Game?" (No stays, Yes quits), and Play opens the Galaxy.
    // Captures the screen portrait and wide, and each popup.
    public sealed class TitleSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch() { if (LaunchFlags.Has("-titleSmoke")) new GameObject("Title checks").AddComponent<TitleSmoke>(); }
        static void Expect(bool value, string message) { if (!value) throw new Exception("Title: " + message); }
        Mouse mouse;

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
#if UNITY_EDITOR
            Application.logMessageReceived += (message, trace, type) =>
            {
                if (type != LogType.Exception || !message.Contains("Title:")) return;
                Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/title-smoke-failure.txt", message + Environment.NewLine + trace);
                UnityEditor.EditorApplication.Exit(1);
            };
            var scenes = UnityEditor.EditorBuildSettings.scenes;
            Expect(scenes.Length > 1 && scenes[0].path.EndsWith("/" + SceneNavigation.TitleScene + ".unity") && scenes[1].path.EndsWith("/" + SceneNavigation.GalaxyScene + ".unity"),
                "the build opens on the title, then the Galaxy");
#endif
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            yield return null; yield return null;
            Expect(!DevelopmentMode.Enabled, "run with -noDevMode");
            var title = FindAnyObjectByType<TitleView>();
            Expect(title && GameServices.Session.Phase == GamePhase.Title, "the Title scene opens with its view");
            var settings = title.Settings;
            Canvas.ForceUpdateCanvases();

            // Layout, in screen pixels.
            Rect logo = ScreenRect(title.Logo), play = ScreenRect((RectTransform)title.PlayButton.transform), circle = ScreenRect(title.ProfileCircle);
            Rect label = ScreenRect(title.ProfileLabel.rectTransform);
            float w = Screen.width, h = Screen.height;
            Expect(Mathf.Abs(logo.center.x - w / 2) < 2 && logo.yMax > h * .9f, "the logo is at the top centre");
            Expect(Mathf.Abs(play.center.x - w / 2) < 2 && play.center.y < h / 2 && play.yMax > h * .4f, "Play sits just below the centre");
            Expect(circle.xMax < play.xMin && Mathf.Abs(circle.center.y - play.center.y) < 2, "the profile circle is left of Play");
            Expect(circle.xMin >= 0, "the profile circle stays on screen");
            // With no profile the label invites one (ProfileSmoke covers a named profile and the circle's click).
            Expect(title.ProfileLabel.text == settings.createProfileText && label.yMin >= circle.yMax && Mathf.Abs(label.center.x - circle.center.x) < 2, "\"Create a Profile\" is above the circle");
            Expect(!title.ProfileSphere.ShowsSphere, "the empty profile circle shows only its ring");
            var row = new List<Rect>();
            foreach (var entry in settings.bottomButtons) row.Add(ScreenRect((RectTransform)title.Buttons[entry.id].transform));
            Expect(settings.bottomButtons[0].id == TitleMenuEntry.ExitId && settings.bottomButtons[1].id == TitleMenuEntry.HomeWorldId && settings.bottomButtons[2].id == TitleMenuEntry.SettingsId,
                "the bottom row is Exit, Home World, Settings");
            float step = row[1].center.x - row[0].center.x;
            for (int i = 0; i < row.Count; i++)
            {
                Expect(row[i].yMin < h * .12f && Mathf.Abs(row[i].center.y - row[0].center.y) < 1, "the bottom row lines up along the bottom");
                if (i > 0) Expect(step > 0 && Mathf.Abs(row[i].center.x - row[i - 1].center.x - step) < 1, "the bottom row is evenly spaced left to right");
            }
            Expect(Mathf.Abs(row[0].center.x - (w - row[row.Count - 1].center.x)) < 2, "the row is centred");
            foreach (var entry in settings.bottomButtons)
            {
                var ring = title.Buttons[entry.id].GetComponent<Image>();
                if (!entry.frame) { Expect(ring.sprite == entry.icon, entry.label + " shows its icon"); continue; }
                var icon = (Image)title.Buttons[entry.id].targetGraphic;
                Expect(ring.sprite == entry.frame && icon.sprite == entry.icon && icon.transform.parent == ring.transform, entry.label + " sits inside its gold ring");
            }
            Expect(settings.bottomButtons.Find(entry => entry.id == TitleMenuEntry.HomeWorldId).frame == settings.profileFrame, "Home World has the profile circle's ring");

            // The globe fills the bottom, showing only its upper half; the sun rises from behind it.
            var cam = title.View; float viewHeight = cam.orthographicSize * 2;
            Vector3 middle = title.Planet.position; float radius = title.PlanetRadius;
            Expect(Mathf.Abs(middle.y - (cam.transform.position.y - viewHeight / 2)) < .01f, "the globe's centre is on the bottom edge");
            Expect(radius > viewHeight * .3f, "the globe takes up most of the bottom");
            Expect(Mathf.Max(settings.planetSurface.width, settings.planetSurface.height) == TitleSettings.PlanetSurfaceMaxSize, "the globe's surface imports at its authorized size");
            Expect(title.Sun && title.Sun.sharedMaterial && title.Sun.sharedMaterial.shader.name.Contains("Animated Sun"), "the sun uses the animated sun material");
            Vector3 sun = title.Sun.transform.position; float surface = middle.y + Mathf.Sqrt(Mathf.Max(0, radius * radius - (sun.x - middle.x) * (sun.x - middle.x)));
            Expect(sun.y - title.SunRadius < surface && sun.y + title.SunRadius > surface, "the sun is partly behind the globe");
            Expect(sun.z > middle.z + radius, "the sun is behind the globe");
            Quaternion before = title.Planet.GetChild(0).localRotation;
            yield return new WaitForSeconds(.5f);
            Expect(Quaternion.Angle(before, title.Planet.GetChild(0).localRotation) > .5f, "the globe turns");

            Capture(title, "Title-portrait.png", 900, 1600);
            Capture(title, "Title-wide.png", 1600, 900);

            // Real clicks. Home World and Settings show their notices; Exit asks first; Play opens the Galaxy.
            var chosen = new List<string>(); title.Selected += chosen.Add;
            int quits = 0; GameServices.UI.QuitHandler = () => quits++;
            var popup = title.Popup;
            Expect(popup && !popup.IsOpen, "the title's popup starts closed");
            foreach (var (id, text, file) in new[] { (TitleMenuEntry.HomeWorldId, "Home World Feature Coming Soon", "Title-home-world-popup.png"),
                (TitleMenuEntry.SettingsId, "Settings Not Yet Available", "Title-settings-popup.png") })
            {
                yield return Click(title.Buttons[id]);
                Expect(chosen[chosen.Count - 1] == id && settings.Entry(id).notice == text, id + " reports its id and has its notice");
                Expect(popup.IsOpen && popup.Message == text && !popup.CancelButton.gameObject.activeSelf && Label(popup.ContinueButton) == settings.noticeCloseLabel,
                    id + " says \"" + text + "\" with one " + settings.noticeCloseLabel + " button");
                Expect(Blocked(title.PlayButton), "the popup keeps clicks off the title behind it");
                Capture(title, file, 900, 1600);
                yield return Click(popup.ContinueButton);
                Expect(!popup.IsOpen && FindAnyObjectByType<TitleView>() == title && quits == 0, settings.noticeCloseLabel + " closes the " + id + " notice and stays on the title");
            }
            yield return Click(title.Buttons[TitleMenuEntry.ExitId]);
            Rect no = ScreenRect((RectTransform)popup.CancelButton.transform), yes = ScreenRect((RectTransform)popup.ContinueButton.transform);
            Expect(popup.IsOpen && popup.Message == "Exit the Game?" && quits == 0, "Exit asks \"Exit the Game?\" before quitting");
            Expect(Label(popup.CancelButton) == "No" && Label(popup.ContinueButton) == "Yes" && no.xMax < yes.xMin && Mathf.Abs(no.center.y - yes.center.y) < 1,
                "No sits lower left and Yes lower right");
            Expect(no.center.y < ScreenRect(popup.Box).center.y && yes.center.y < ScreenRect(popup.Box).center.y, "both buttons sit in the window's lower half");
            Capture(title, "Title-exit-popup.png", 900, 1600);
            Capture(title, "Title-exit-popup-wide.png", 1600, 900);
            yield return Click(popup.CancelButton);
            Expect(!popup.IsOpen && quits == 0 && FindAnyObjectByType<TitleView>() == title, "No closes the question and keeps playing");
            yield return Click(title.Buttons[TitleMenuEntry.ExitId]);
            yield return Click(popup.ContinueButton);
            Expect(quits == 1 && !popup.IsOpen, "Yes quits the game");
            yield return Click(title.PlayButton);
            GalaxyView galaxy = null;
            float end = Time.realtimeSinceStartup + 5;
            while ((galaxy = FindAnyObjectByType<GalaxyView>()) == null) { Expect(Time.realtimeSinceStartup < end, "Play opens the Galaxy"); yield return null; }
            Expect(GameServices.Session.Phase == GamePhase.Galaxy, "the Galaxy phase begins");

            Debug.Log("ECOSPHERE_TITLE_PASSED: opens first; logo top centre, Play below centre with the profile circle left of it, Exit / Home World / Settings evenly along the bottom; " +
                "the globe turns with the animated sun rising behind it; real clicks show the Home World and Settings notices, ask \"Exit the Game?\" (No stays, Yes quits) and open the Galaxy on Play");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }

        static string Label(Button button) => button.GetComponent<CelestialButton>().label.text;

        // Whether something else takes a click at the middle of this button.
        static bool Blocked(Button button)
        {
            Canvas.ForceUpdateCanvases();
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = ScreenRect((RectTransform)button.transform).center }, hits);
            return hits.Count > 0 && !hits[0].gameObject.transform.IsChildOf(button.transform);
        }

        static Rect ScreenRect(RectTransform rect)
        {
            var corners = new Vector3[4]; rect.GetWorldCorners(corners);   // overlay canvas: world corners are screen pixels
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        IEnumerator Click(Button button)
        {
            Canvas.ForceUpdateCanvases();
            Vector2 point = ScreenRect((RectTransform)button.transform).center;
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            Expect(hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(button.transform), button.name + " is blocked from pointer input" + (hits.Count > 0 ? " by " + hits[0].gameObject.name : ""));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = 1 }); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return null; yield return null;
        }

        static void Capture(TitleView title, string file, int width, int height)
        {
            var target = new RenderTexture(width, height, 24); target.Create();
            var camera = title.View; camera.targetTexture = target;
            var canvas = title.GetComponent<Canvas>(); var mode = canvas.renderMode;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
            title.Relayout(camera);
            // An open popup draws in front of the title.
            var popup = title.Popup.IsOpen ? title.Popup.DialogCanvas : null;
            if (popup) { popup.renderMode = RenderMode.ScreenSpaceCamera; popup.worldCamera = camera; popup.planeDistance = 1; title.Popup.RefreshLayout(camera); }
            Canvas.ForceUpdateCanvases(); camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
            Directory.CreateDirectory("Logs"); File.WriteAllBytes("Logs/" + file, image.EncodeToPNG());
            RenderTexture.active = null; camera.targetTexture = null; canvas.renderMode = mode; title.Relayout();
            if (popup) { popup.renderMode = RenderMode.ScreenSpaceOverlay; title.Popup.RefreshLayout(); }
            target.Release(); Destroy(target); Destroy(image);
        }
    }
}
