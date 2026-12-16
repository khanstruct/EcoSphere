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
    // that look; Cancel restores it; Apply then Back keeps the picks; Apply, a typed name and Enter (later, Create) add the profile with a fresh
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
            yield return Enter(view.NameField);
            Expect(view.Current == ProfileView.Mode.Naming && GameServices.DeviceProfiles.Profiles.Count == 0, "Enter without a name creates nothing");
            yield return Click(view.BackButton, "Back");
            Expect(view.Current == ProfileView.Mode.Picking && view.Draft.iconId == icon.id && view.Draft.textureId == texture.id && view.New.sphere.ShowsSphere,
                "Back returns to the picker with the picks kept");

            // 4. Apply, type a name, Create: the profile joins the row with a fresh New to its right.
            yield return Click(view.ApplyButton, "Apply");
            yield return Click(view.NameField, "the name field");
            // Keys go through the field's own key handling; its keyboard path then redraws the label, as ForceLabelUpdate does here.
            yield return Type(view.NameField, Name);
            Expect(view.NameField.text == Name && view.CreateButton.interactable, "the typed name enables Create");
            Capture(view.View, view.GetComponent<Canvas>(), view.Relayout, "Profiles-naming.png");
            Capture(view.View, view.GetComponent<Canvas>(), view.Relayout, "Profiles-naming-wide.png", 1600, 900);
            // Enter on the keyboard presses Create (later profiles use the Create button itself).
            Expect(view.NameField.isFocused, "the name field still has focus for the keyboard");
            yield return Enter(view.NameField);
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

            // 5. The selected profile's stats, read from its own progress through the shared rules. The first profile keeps the
            // progress played before it existed. Back sits lower left and Delete Profile lower right.
            var profiles = GameServices.DeviceProfiles;
            var novaProgress = profiles.Progress(made);
            Expect(GameServices.Profile.Active == novaProgress && novaProgress.id == made.id, "the first profile plays the progress so far, under its own id");
            ExpectStats(view, novaProgress);
            Rect back = ScreenRect((RectTransform)view.LeaveButton.transform), delete = ScreenRect((RectTransform)view.DeleteButton.transform), stats = ScreenRect((RectTransform)view.Stats.transform);
            Expect(back.xMin < Screen.width * .2f && back.yMin < Screen.height * .12f && delete.xMax > Screen.width * .8f && delete.yMin < Screen.height * .12f && view.DeleteButton.interactable,
                "Back sits lower left and Delete Profile lower right");
            Expect(stats.yMax <= ScreenRect((RectTransform)view.Entries[0].sphere.transform).yMin && stats.yMin > back.yMax, "the stats sit between the profiles and the buttons");
            Capture(view.View, view.GetComponent<Canvas>(), view.Relayout, "Profiles-stats.png");
            Capture(view.View, view.GetComponent<Canvas>(), view.Relayout, "Profiles-stats-wide.png", 1600, 900);

            // 6. Each profile has its own progress: Nova unlocks a sphere; a second profile starts fresh; picking Nova shows hers again.
            var locked = SphereCatalog.Current.spheres.Find(sphere => sphere && sphere.selectable && sphere.AmmoEligible && !GameServices.Profile.OwnsSphere(sphere.id));
            Expect(locked && GameServices.Profile.UnlockSphere(locked.id), "Nova can unlock another sphere");
            int novaSpheres = ProfileService.OwnedSphereCount(novaProgress);
            yield return CreateProfile(view, "Orion", settings.icons[1].id, texture.id);
            var orion = profiles.Current;
            Expect(orion.name == "Orion" && profiles.Progress(orion) != novaProgress && GameServices.Profile.Active == profiles.Progress(orion), "a new profile starts its own progress");
            Expect(ProfileService.OwnedSphereCount(profiles.Progress(orion)) == novaSpheres - 1, "the new profile doesn't have Nova's unlock");
            ExpectStats(view, profiles.Progress(orion));
            yield return Click(view.Entries[0].button, "Nova's sphere");
            Expect(profiles.Current == made && GameServices.Profile.Active == novaProgress && view.Stats.Spheres.text == novaSpheres.ToString(), "picking Nova plays and shows her progress");

            // 7. At most three profiles: the third takes the New sphere's place.
            yield return CreateProfile(view, "Lyra", settings.icons[2].id, texture.id);
            Expect(profiles.Profiles.Count == settings.maxProfiles && settings.maxProfiles == 3 && view.Entries.Count == 3 && view.New == null && !profiles.CanAdd,
                "with three profiles there is no New sphere");
            Capture(view.View, view.GetComponent<Canvas>(), view.Relayout, "Profiles-full.png");

            // 8. Delete Profile asks for the exact name, then for confirmation; Cancel keeps the profile, Delete removes it and its progress.
            yield return Click(view.Entries[0].button, "Nova's sphere");
            yield return Click(view.DeleteButton, "Delete Profile");
            yield return null;
            Expect(view.Current == ProfileView.Mode.DeletingName && view.DeleteNameField.isFocused && view.DeletePromptHeading.text.Contains(Name) && !view.DeleteContinueButton.interactable,
                "Delete Profile asks for the profile's name, with the keyboard up");
            yield return Click(view.DeleteNameField, "the delete name field");
            yield return Type(view.DeleteNameField, Name.ToLowerInvariant());
            Expect(!view.DeleteContinueButton.interactable, "a name that isn't exact doesn't continue");
            for (int i = 0; i < Name.Length; i++) { view.DeleteNameField.ProcessEvent(new Event { type = EventType.KeyDown, keyCode = KeyCode.Backspace }); view.DeleteNameField.ForceLabelUpdate(); yield return null; }
            yield return Type(view.DeleteNameField, Name);
            Expect(view.DeleteContinueButton.interactable, "the exact name continues");
            Capture(view.View, view.GetComponent<Canvas>(), view.Relayout, "Profiles-delete-name.png");
            yield return Click(view.DeleteContinueButton, "Continue");
            Expect(view.Current == ProfileView.Mode.ConfirmingDelete && view.DeleteConfirmHeading.text.Contains(Name), "Continue asks for a final confirmation");
            Capture(view.View, view.GetComponent<Canvas>(), view.Relayout, "Profiles-delete-confirm.png");
            yield return Click(view.ConfirmCancelButton, "Cancel");
            Expect(view.Current == ProfileView.Mode.Browsing && profiles.Find(made.id) == made, "Cancel keeps the profile");
            yield return Click(view.DeleteButton, "Delete Profile");
            yield return Click(view.DeleteNameField, "the delete name field");
            yield return Type(view.DeleteNameField, Name);
            yield return Click(view.DeleteContinueButton, "Continue");
            yield return Click(view.ConfirmDeleteButton, "Delete");
            yield return null;
            Expect(profiles.Find(made.id) == null && profiles.Profiles.Count == 2 && profiles.Current == orion && GameServices.Profile.Active == profiles.Progress(orion),
                "Delete removes the profile, and the first remaining one takes over");
            Expect(view.Entries.Count == 3 && view.Entries[0].profile == orion && view.New != null && view.New.sphere.Caption == settings.newLabel, "a New sphere returns once there is room");
            ExpectStats(view, profiles.Progress(orion));

            // 9. Back on the title, the circle shows the current profile's name and sphere.
            yield return Click(view.LeaveButton, "the Profiles screen's Back");
            end = Time.realtimeSinceStartup + 5;
            while ((title = FindAnyObjectByType<TitleView>()) == null) { Expect(Time.realtimeSinceStartup < end, "Back returns to the title"); yield return null; }
            yield return null; yield return new WaitForSeconds(.2f);
            Expect(title.ProfileLabel.text == orion.name && title.ProfileSphere.ShowsSphere && title.ProfileSphere.Look.iconId == orion.look.iconId, "the title shows the current profile's name and sphere");
            Capture(title.View, title.GetComponent<Canvas>(), title.Relayout, "Profiles-title-named.png");

            Debug.Log("ECOSPHERE_PROFILES_SMOKE_PASSED: real clicks open the Profiles screen from \"Create a Profile\"; New's picker turns the New sphere into the picked icon " +
                "over the turning texture; Cancel restores it; Apply / Back keep the picks; a typed name and Enter (or Create) add the profile with a fresh New to its right; " +
                "its stats (spheres, system, worlds, storage, modifiers) come from its own progress; three profiles at most; Delete Profile needs the exact name and a confirmation; the title shows the current profile");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }

        // Keys go through the field's own key handling; its keyboard path then redraws the label, as ForceLabelUpdate does here.
        static IEnumerator Type(TMP_InputField field, string text)
        {
            foreach (char letter in text) { field.ProcessEvent(new Event { type = EventType.KeyDown, character = letter }); field.ForceLabelUpdate(); yield return null; }
        }

        // Enter on a real keyboard while the field is selected: the UI input module submits it, as a player's Enter does.
        static IEnumerator Enter(TMP_InputField field)
        {
            Expect(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject == field.gameObject, field.name + " is selected for the keyboard");
            yield return PointerTestInput.PressKey(UnityEngine.InputSystem.Key.Enter);
        }

        // New, an icon, the Textures tab, a texture, Apply, the name, Create: all by pointer.
        static IEnumerator CreateProfile(ProfileView view, string name, string icon, string texture)
        {
            yield return Click(view.New.button, "New");
            yield return Click(view.Options[icon], "an icon");
            yield return Click(view.TexturesTab, "the Textures tab");
            yield return Click(view.Options[texture], "a texture");
            yield return Click(view.ApplyButton, "Apply");
            yield return Click(view.NameField, "the name field");
            yield return Type(view.NameField, name);
            yield return Click(view.CreateButton, "Create");
            yield return null;
            Expect(GameServices.DeviceProfiles.Current != null && GameServices.DeviceProfiles.Current.name == name, "Create makes " + name);
        }

        // The stats panel shows this progress, by the shared rules.
        static void ExpectStats(ProfileView view, PlayerProfile progress)
        {
            var stats = view.Stats; var settings = view.Settings;
            Rect hint = ScreenRect(stats.Hint.rectTransform);
            foreach (var circle in stats.HintCircles)
            {
                Rect drawn = ScreenRect(circle.rectTransform);
                Expect(circle.TryGetComponent<CanvasRenderer>(out _) && circle.isActiveAndEnabled && drawn.xMin >= hint.xMax && drawn.xMax <= Screen.width && Mathf.Abs(drawn.center.y - hint.center.y) < hint.height,
                    "the storage hint's gold circles draw just after its text");
            }
            Expect(stats.gameObject.activeInHierarchy, "the selected profile's stats show");
            Expect(stats.Spheres.text == ProfileService.OwnedSphereCount(progress).ToString() && ProfileService.OwnedSphereCount(progress) > 0, "the stats count the spheres owned, starting spheres included");
            Expect(stats.SystemNumber.text == ProfileService.CurrentSystem(progress).ToString() && stats.Worlds.text == ProfileService.CompletedWorlds(progress).ToString(), "the stats give the system and worlds completed");
            Expect(stats.Storage.text == settings.storageLabel + " " + progress.powerups.Count + "/" + RecipeProgress.StorageSlots(progress), "the stats give power-up storage as filled/slots");
            Expect(stats.Hint.text == settings.storageHint && stats.HintCircles.Count == 2 && stats.HintCircles[0].Filled && !stats.HintCircles[1].Filled &&
                stats.HintCircles[0].color == RecipeCircles.Gold, "the storage hint ends with a filled and an empty gold circle");
            int available = 0; foreach (var modifier in WorldCatalog.Current.proceduralModifiers) if (modifier && modifier.IsAvailableTo(progress)) available++;
            Expect(stats.Modifiers.Count == available && stats.ModifierItems.Count == available && stats.NoModifiers.gameObject.activeSelf == (available == 0), "the stats show every level modifier unlocked");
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
