using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace EcoSphere
{
    // Run with -catalogueSmoke -noDevMode (CatalogueTools.Smoke), from the System scene. Checks the hint rule (stars pay hints, only
    // unlocked elements and owned results are revealed, a hint with nothing to reveal is still spent, discovered recipes show
    // everything), then walks the screen with real mouse clicks: the System screen's Collection button opens the Catalogue, its
    // counters and rows match the profile, Hide Completed hides discovered rows, Hide Unknown (beside it) hides rows with nothing revealed, and Back returns to the same system.
    public sealed class CatalogueSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch() { if (LaunchFlags.Has("-catalogueSmoke")) new GameObject("Catalogue checks").AddComponent<CatalogueSmoke>(); }
        static void Expect(bool condition, string message) { if (!condition) throw new Exception("Catalogue: " + message); }
        Mouse mouse;

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            yield return null; yield return null;
            Expect(!DevelopmentMode.Enabled, "run with -noDevMode (DEV finds every recipe)");
            var system = FindAnyObjectByType<SystemView>(); system.DismissIntroductionForSmoke(); yield return null;
            int systemNumber = system.systemNumber;
            var catalog = WorldCatalog.Current; int perHint = catalog.starsPerRecipeHint;
            try { CheckRules(); }
            finally { catalog.starsPerRecipeHint = perHint; }   // the rules use a small hint size; the screen shows the real one
            var profile = GameServices.Profile.Active;

            mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Canvas.ForceUpdateCanvases();
            yield return Click(system.CornerButtons.Buttons[SystemMenuEntry.CollectionId].transform);
            CatalogueView view = null;
            for (int frame = 0; frame < 30 && !(view = FindAnyObjectByType<CatalogueView>()); frame++) yield return null;
            Expect(view && GameServices.Session.Phase == GamePhase.Catalogue, "the Collection button did not open the Catalogue");
            yield return null; Canvas.ForceUpdateCanvases();

            var book = CatalogueRecipe.All;
            int found = 0; foreach (var recipe in book) if (recipe.Found(profile)) found++;
            Expect(book.Exists(recipe => recipe.IsUnlock && !recipe.Found(profile)), "anomalies are listed with the recipes");
            Expect(found > 0, "the rules left a discovered recipe");
            Expect(view.TotalText.text == string.Format(view.Settings.totalLabel, found, book.Count), "total reads " + view.TotalText.text);
            Expect(view.StarText.text == string.Format(view.Settings.starLabel, RecipeHints.StarsTowardNext(profile), perHint), "star counter reads " + view.StarText.text);
            Expect(view.Rows.Count == book.Count, "one row per recipe");
            for (int i = 0; i < view.Rows.Count; i++)
            {
                var row = view.Rows[i];
                Expect(row.discovered == (i < found), "discovered recipes lead the list");
                for (int p = 0; p < RecipeHints.Parts.Length; p++)
                {
                    bool revealed = RecipeHints.IsRevealed(profile, row.recipe, RecipeHints.Parts[p]);
                    Expect(row.revealed[p] == revealed && (row.unknown[p] == null) == revealed, "row " + i + " shows part " + RecipeHints.Parts[p] + " wrongly");
                }
            }
            // Header: the total on the left, the star just left of its right-justified count.
            Rect total = ScreenRect(view.TotalText.rectTransform), star = ScreenRect(view.StarIcon.rectTransform), count = ScreenRect(view.StarText.rectTransform);
            Expect(total.center.x < Screen.width * .5f && star.xMax <= count.xMin + 1 && count.xMax > Screen.width * .5f, "header layout");
            Rect caption = ScreenRect(view.StarCaption.rectTransform);
            Expect(view.StarCaption.text == view.Settings.starCaption && caption.yMax <= Mathf.Min(star.center.y, count.center.y) && caption.center.x > star.xMin && caption.center.x < count.xMax, "the hint caption sits under the star counter");
            // Revealed parts are turning spheres (one shared render per sphere); hidden spheres are plain circles.
            Expect(view.GetComponentsInChildren<SpherePreview>(true).Length > 0, "revealed parts show their turning spheres");
            Expect(Screen.safeArea.Contains(count.max) && Screen.safeArea.Contains(ScreenRect((RectTransform)view.BackButton.transform).min), "header or Back leaves the safe area");

            Capture(view, 900, 1600, "Catalogue-portrait"); Capture(view, 1600, 900, "Catalogue-wide");

            // Hide Completed, by a real click on its label.
            Expect(!view.HideCompleted.isOn, "Hide Completed starts unticked");
            int sounds = UIClickAudio.PlayCount;
            yield return Click(view.HideCompleted.transform);
            Expect(view.HideCompleted.isOn && CatalogueView.HidesCompleted && UIClickAudio.PlayCount == sounds + 1, "clicking Hide Completed ticks it once");
            foreach (var row in view.Rows) Expect(row.rect.gameObject.activeSelf == !row.discovered, "Hide Completed must hide only discovered rows");
            yield return Click(view.HideCompleted.transform);
            Expect(!view.HideCompleted.isOn, "a second click unticks it");

            // Hide Unknown sits beside Hide Completed and hides the recipes with no part revealed, by a real click.
            Rect completedBox = ScreenRect((RectTransform)view.HideCompleted.transform), unknownBox = ScreenRect((RectTransform)view.HideUnknown.transform);
            Expect(unknownBox.xMin >= completedBox.xMax && Mathf.Abs(unknownBox.center.y - completedBox.center.y) < 1 && unknownBox.xMax <= Screen.width, "Hide Unknown sits beside Hide Completed");
            Expect(view.Rows.Count(CatalogueView.IsUnknown) > 0 && view.Rows.Count(row => !row.discovered && !CatalogueView.IsUnknown(row)) > 0, "the rules left both unknown and hinted recipes");
            Expect(!view.HideUnknown.isOn, "Hide Unknown starts unticked");
            sounds = UIClickAudio.PlayCount;
            yield return Click(view.HideUnknown.transform);
            Expect(view.HideUnknown.isOn && CatalogueView.HidesUnknown && !view.HideCompleted.isOn && UIClickAudio.PlayCount == sounds + 1, "clicking Hide Unknown ticks only it, once");
            foreach (var row in view.Rows) Expect(row.rect.gameObject.activeSelf == !CatalogueView.IsUnknown(row), "Hide Unknown must hide only recipes with nothing revealed");
            yield return Click(view.HideCompleted.transform);
            foreach (var row in view.Rows) Expect(row.rect.gameObject.activeSelf == (!row.discovered && !CatalogueView.IsUnknown(row)), "both checkboxes leave only hinted, undiscovered recipes");
            yield return Click(view.HideCompleted.transform); yield return Click(view.HideUnknown.transform);
            Expect(!view.HideCompleted.isOn && !view.HideUnknown.isOn, "both untick");
            foreach (var row in view.Rows) Expect(row.rect.gameObject.activeSelf, "unticked, every recipe shows");

            yield return Click(view.BackButton.transform);
            SystemView back = null;
            for (int frame = 0; frame < 30 && !(back = FindAnyObjectByType<SystemView>()); frame++) yield return null;
            Expect(back && back.systemNumber == systemNumber, "Back did not return to the same system");
            Debug.Log("ECOSPHERE_CATALOGUE_PASSED: hints from stars (unlocked elements, owned results, spent when empty), discovered recipes first and whole, Collection opens it, Hide Completed, Hide Unknown, Back to the system");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }

        static void CheckRules()
        {
            var profile = GameServices.Profile.Active;
            var worlds = new List<WorldRecord>(GameServices.Profile.GetSystem(1).worlds);
            Expect(worlds.Count >= 2 && RecipeHints.TotalStars(profile) == 0 && profile.recipeHintsAwarded == 0, "a fresh profile has no stars or hints");
            WorldCatalog.Current.starsPerRecipeHint = 3;
            worlds[0].highestScore = worlds[0].rules.StarScore(2);
            Expect(RecipeHints.Award(profile).Count == 0 && RecipeHints.StarsTowardNext(profile) == 2, "two stars pay no hint");
            worlds[0].highestScore = worlds[0].rules.StarScore(3); worlds[1].highestScore = worlds[1].rules.StarScore(1);
            var revealed = RecipeHints.Award(profile);
            Expect(profile.recipeHintsAwarded == 1 && RecipeHints.StarsTowardNext(profile) == 1, "four stars pay one hint and leave one");
            Expect(revealed.Count == 1 && profile.revealedRecipeParts.Contains(revealed[0]), "the hint revealed a part");
            // Every revealed part is allowed: an unlocked ingredient or an owned result.
            foreach (var recipe in CatalogueRecipe.All)
                foreach (var part in RecipeHints.Parts)
                    if (profile.revealedRecipeParts.Contains(RecipeHints.PartKey(recipe, part)))
                        Expect(part == RecipeHints.Part.Result ? recipe.ResultOwned(profile) : RecipeHints.ElementUnlocked(profile, RecipeHints.Ingredient(recipe, part)),
                            "revealed a part the player has not unlocked: " + RecipeHints.PartKey(recipe, part));
            // With nothing left to reveal, a hint is still spent and the counter still starts over.
            foreach (var (recipe, part) in RecipeHints.Eligible(profile)) profile.revealedRecipeParts.Add(RecipeHints.PartKey(recipe, part));
            int parts = profile.revealedRecipeParts.Count;
            worlds[1].highestScore = worlds[1].rules.StarScore(3);
            Expect(RecipeHints.Award(profile).Count == 0 && profile.recipeHintsAwarded == 2 && profile.revealedRecipeParts.Count == parts && RecipeHints.StarsTowardNext(profile) == 0,
                "a hint with nothing to reveal is spent without revealing anything");
            // A locked element is never revealed, even when it is the only hidden part left.
            foreach (var recipe in CatalogueRecipe.All)
                foreach (var part in RecipeHints.Parts)
                    if (!RecipeHints.IsRevealed(profile, recipe, part)) Expect(!RecipeHints.CanReveal(profile, recipe, part), "an allowed part was left hidden");
            // A discovered recipe shows every part.
            var first = CatalogueRecipe.All.Find(recipe => !recipe.IsUnlock);
            Expect(GameServices.Profile.RecordRecipe(first.recipe), "recording a recipe");
            foreach (var part in RecipeHints.Parts) Expect(RecipeHints.IsRevealed(profile, first, part), "a discovered recipe hides its " + part);
            GameServices.Profile.Save();
        }

        IEnumerator Click(Transform target)
        {
            Vector2 point = ScreenRect((RectTransform)target).center;
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            Expect(hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(target), target.name + " is blocked from pointer raycasts");
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = 1 }); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return null; yield return null;
        }

        static Rect ScreenRect(RectTransform rect)
        {
            var corners = new Vector3[4]; rect.GetWorldCorners(corners);
            Vector2 min = RectTransformUtility.WorldToScreenPoint(null, corners[0]), max = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        static void Capture(CatalogueView view, int width, int height, string name)
        {
            var camera = Camera.main; var target = new RenderTexture(width, height, 24); target.Create(); camera.targetTexture = target;
            var canvas = view.GetComponent<Canvas>(); var mode = canvas.renderMode;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
            view.Relayout(camera); Canvas.ForceUpdateCanvases();
            camera.Render();
            var previous = RenderTexture.active; RenderTexture.active = target;
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false); pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0); pixels.Apply();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath, "../Logs/" + name + ".png"), pixels.EncodeToPNG());
            RenderTexture.active = previous; camera.targetTexture = null; canvas.renderMode = mode;
            view.Relayout(); Canvas.ForceUpdateCanvases();
            target.Release(); Destroy(target); Destroy(pixels);
        }
    }
}
