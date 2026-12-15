using System;
using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // Run with -profileSmoke -noDevMode (ProfileTools.Smoke). Real mouse clicks walk profile creation end to end: the title's
    // "Create a Profile" circle opens the Profiles screen with only New; picking an icon and a texture turns the New sphere into
    // that look; Cancel restores it; Apply then Back keeps the picks; Apply, a typed name and Create add the profile with a fresh
    // New to its right; back on the title the circle shows its sphere and name. Captures each step.
    public sealed class ProfileSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch() { if (LaunchFlags.Has("-profileSmoke")) new GameObject("Profile checks").AddComponent<ProfileSmoke>(); }
        static void Expect(bool value, string message) { if (!value) throw new Exception("Profiles: " + message); }
        const string Name = "Nova";

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
#if UNITY_EDITOR
            Application.logMessageReceived += (message, trace, type) =>
            {
                // Only the game's own failures (the editor's search indexing can throw unrelated ones in batch mode).
                if (type != LogType.Exception || !(message.Contains("Profiles:") || trace.Contains("EcoSphere."))) return;
                Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/profile-smoke-failure.txt", message + Environment.NewLine + trace);
                UnityEditor.EditorApplication.Exit(1);
            };
            Expect(Array.Exists(UnityEditor.EditorBuildSettings.scenes, scene => scene.enabled && scene.path.EndsWith("/" + SceneNavigation.ProfilesScene + ".unity")),
                "the Profiles scene is in the build");
#endif
            PointerTestInput.PrepareMouse();
            yield return null; yield return null;
            Expect(!DevelopmentMode.Enabled, "run with -noDevMode");
            var settings = ProfileSettings.Current; settings.Validate();
            Expect(settings.icons.Count >= 2 && settings.textures.Count >= 1, "the catalog has the profile art");

            // 1. The title invites a profile; its circle opens the Profiles screen with only New.
            var title = FindAnyObjectByType<TitleView>();
            Expect(title && GameServices.DeviceProfiles.Profiles.Count == 0, "the title opens with no profiles");
            Expect(title.ProfileLabel.text == title.Settings.createProfileText && title.ProfileLabel.text == "Create a Profile", "the title says \"Create a Profile\"");
            Expect(!title.ProfileSphere.ShowsSphere, "the empty profile circle shows only its ring");
            foreach (var text in FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
                Expect(!text.text.Contains("save your progress") && !text.text.Contains("Sign in"), "the sign-in lines are gone");
            Capture(title.View, title.GetComponent<Canvas>(), title.Relayout, "Profiles-title-empty.png");
            yield return Click(title.ProfileButton, "the profile circle");
            var view = (ProfileView)null; float end = Time.realtimeSinceStartup + 5;
            while ((view = FindAnyObjectByType<ProfileView>()) == null) { Expect(Time.realtimeSinceStartup < end, "the profile circle opens the Profiles screen"); yield return null; }
            yield return null;
            Expect(GameServices.Session.Phase == GamePhase.Profiles && view.Current == ProfileView.Mode.Browsing, "the Profiles screen opens browsing");
            Expect(view.Entries.Count == 1 && view.New.profile == null && view.New.sphere.Caption == settings.newLabel && !view.New.sphere.ShowsSphere,
                "with no profiles only the black New sphere shows");
            Expect(view.New.sphere.Disc.color == settings.emptySphereColor && !view.Picker.gameObject.activeInHierarchy, "New is black and no window is open");
            Capture(view.View, view.GetComponent<Canvas>(), view.Relayout, "Profiles-empty.png");

            // 2. New opens the picker; an icon, then a texture, turn the New sphere into that look.
            var icon = settings.icons[0]; var texture = settings.textures[0];
            yield return Click(view.New.button, "New");
            Expect(view.Current == ProfileView.Mode.Picking && view.Picker.gameObject.activeInHierarchy && view.ShownTab == ProfileView.Tab.Icons, "New opens the picker on Icons");
            Expect(view.Options.Count == settings.icons.Count && !view.ApplyButton.interactable, "the Icons tab lists every icon; Apply waits for a complete look");
            yield return Click(view.Options[icon.id], "an icon");
            Expect(view.Draft.iconId == icon.id && view.New.sphere.ShowsSphere && view.New.sphere.Caption == "", "picking an icon hides \"New\" and shows the sphere");
            yield return Click(view.TexturesTab, "the Textures tab");
            Expect(view.ShownTab == ProfileView.Tab.Textures && view.Options.Count == settings.textures.Count, "the Textures tab lists every texture");
            yield return Click(view.Options[texture.id], "a texture");
            Expect(view.Draft.IsComplete && view.ApplyButton.interactable, "an icon and a texture make a complete look");
            var preview = view.New.sphere.Preview;
            yield return null; yield return null;
            Expect(preview.icon == icon.sprite && preview.surface == texture.texture && preview.BodyRenderer && preview.BodyRenderer.sharedMaterial.GetTexture("_BaseMap") == texture.texture,
                "the New sphere draws the chosen icon over the chosen texture");
            var turned = preview.SurfaceRotation; yield return new WaitForSeconds(.4f);
            Expect(Quaternion.Angle(turned, preview.SurfaceRotation) > 1, "the texture turns like a gameplay sphere");
            Capture(view.View, view.GetComponent<Canvas>(), view.Relayout, "Profiles-picking.png");
            Capture(view.View, view.GetComponent<Canvas>(), view.Relayout, "Profiles-picking-wide.png", 1600, 900);

            // 3. Cancel restores the default; a second pick, Apply and Back keep the picks.
            yield return Click(view.CancelButton, "Cancel");
            Expect(view.Current == ProfileView.Mode.Browsing && !view.Picker.gameObject.activeInHierarchy && view.Draft.IsEmpty, "Cancel closes the picker and drops the picks");
            Expect(view.Entries.Count == 1 && view.New.sphere.Caption == settings.newLabel && !view.New.sphere.ShowsSphere, "Cancel restores the New sphere");
            icon = settings.icons[settings.icons.Count - 1];
            yield return Click(view.New.button, "New");
            Expect(view.Draft.IsEmpty && view.New.sphere.Caption == settings.newLabel, "a fresh pick starts empty");
            yield return Click(view.Options[icon.id], "another icon");
            yield return Click(view.TexturesTab, "the Textures tab");
            yield return Click(view.Options[texture.id], "a texture");
            yield return Click(view.ApplyButton, "Apply");
            yield return null;
            Expect(view.Current == ProfileView.Mode.Naming && view.Naming.gameObject.activeInHierarchy && !view.Picker.gameObject.activeInHierarchy, "Apply opens the naming window");
            // Focus is what opens TMP's touchscreen keyboard on phones and tablets (on desktop TMP always reports the soft keyboard hidden).
            Expect(view.NameField.isFocused && view.NameField.keyboardType == TouchScreenKeyboardType.Default && view.NameField.lineType == TMP_InputField.LineType.SingleLine,
                "the name field is focused, so touchscreens bring up the keyboard");
            Expect(!view.CreateButton.interactable, "Create waits for a name");
            yield return Click(view.BackButton, "Back");
            Expect(view.Current == ProfileView.Mode.Picking && view.Draft.iconId == icon.id && view.Draft.textureId == texture.id && view.New.sphere.ShowsSphere,
                "Back returns to the picker with the picks kept");

            // 4. Apply, type a name, Create: the profile joins the row with a fresh New to its right.
            yield return Click(view.ApplyButton, "Apply");
            yield return Click(view.NameField, "the name field");
            // Keys go through the field's own key handling; its keyboard path then redraws the label, as ForceLabelUpdate does here.
            foreach (char letter in Name) { view.NameField.ProcessEvent(new Event { type = EventType.KeyDown, character = letter }); view.NameField.ForceLabelUpdate(); yield return null; }
            Expect(view.NameField.text == Name && view.CreateButton.interactable, "the typed name enables Create");
            Capture(view.View, view.GetComponent<Canvas>(), view.Relayout, "Profiles-naming.png");
            yield return Click(view.CreateButton, "Create");
            yield return null;
            var made = GameServices.DeviceProfiles.Current;
            Expect(made != null && made.name == Name && made.look.iconId == icon.id && made.look.textureId == texture.id && GameServices.DeviceProfiles.Profiles.Count == 1,
                "Create makes the named profile current");
            Expect(view.Current == ProfileView.Mode.Browsing && view.Entries.Count == 2 && view.Entries[0].profile == made && view.Entries[0].name.text == Name, "the profile appears in the row");
            Expect(view.Entries[0].sphere.ShowsSphere && view.Entries[0].sphere.Look.iconId == icon.id, "the profile shows its sphere");
            Expect(view.New.profile == null && view.New.sphere.Caption == settings.newLabel && !view.New.sphere.ShowsSphere, "a fresh New sphere follows it");
            Canvas.ForceUpdateCanvases();
            Expect(ScreenRect((RectTransform)view.New.sphere.transform).center.x > ScreenRect((RectTransform)view.Entries[0].sphere.transform).xMax, "New sits right of the profile");
            yield return new WaitForSeconds(.2f);
            Capture(view.View, view.GetComponent<Canvas>(), view.Relayout, "Profiles-created.png");
            Capture(view.View, view.GetComponent<Canvas>(), view.Relayout, "Profiles-created-wide.png", 1600, 900);

            // 5. Back on the title, the circle shows the profile's name and sphere.
            yield return Click(view.LeaveButton, "the Profiles screen's Back");
            end = Time.realtimeSinceStartup + 5;
            while ((title = FindAnyObjectByType<TitleView>()) == null) { Expect(Time.realtimeSinceStartup < end, "Back returns to the title"); yield return null; }
            yield return null; yield return new WaitForSeconds(.2f);
            Expect(title.ProfileLabel.text == Name && title.ProfileSphere.ShowsSphere && title.ProfileSphere.Look.textureId == texture.id, "the title shows the profile's name and sphere");
            Capture(title.View, title.GetComponent<Canvas>(), title.Relayout, "Profiles-title-named.png");

            Debug.Log("ECOSPHERE_PROFILES_SMOKE_PASSED: real clicks open the Profiles screen from \"Create a Profile\"; New's picker turns the New sphere into the picked icon " +
                "over the turning texture; Cancel restores it; Apply / Back keep the picks; a typed name and Create add the profile with a fresh New to its right; the title shows its name and sphere");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }

        static IEnumerator Click(Selectable target, string label) => PointerTestInput.ClickCenter(null, (RectTransform)target.transform, label);

        static Rect ScreenRect(RectTransform rect)
        {
            var corners = new Vector3[4]; rect.GetWorldCorners(corners);   // overlay canvas: world corners are screen pixels
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        static void Capture(Camera camera, Canvas canvas, Action<Camera> relayout, string file, int width = 900, int height = 1600)
        {
            var target = new RenderTexture(width, height, 24); target.Create();
            camera.targetTexture = target;
            var mode = canvas.renderMode;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
            relayout(camera);
            Canvas.ForceUpdateCanvases(); camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
            Directory.CreateDirectory("Logs"); File.WriteAllBytes("Logs/" + file, image.EncodeToPNG());
            RenderTexture.active = null; camera.targetTexture = null; canvas.renderMode = mode; relayout(null);
            target.Release(); Destroy(target); Destroy(image);
        }
    }
}
