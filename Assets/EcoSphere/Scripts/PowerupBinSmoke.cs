using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real shots, with storage two short of full: four six-sphere matches (Water, Ice, Water, Ice) each award the matched
        // sphere's power-up through the level's one award path. The first two are stored; storage is then full and the last two are
        // lost. Every award is recorded in order either way. A Time Warp's capture taken before a shot takes that shot's award
        // back off the record too.
        internal IEnumerator EarnPowerupsForBinSmoke(int storage)
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Power-up bin: " + message); }
            var catalog = PowerupCatalog.Current; var profile = GameServices.Profile;
            var mirror = catalog.Get("mirror-shot"); var stasis = catalog.Get("stasis");
            Expect(Definition(SphereIds.Water).powerup == mirror && Definition(SphereIds.Ice).powerup == stasis, "Water awards the Mirror Shot and Ice the Stasis");
            int[] order = { SphereIds.Water, SphereIds.Ice, SphereIds.Water, SphereIds.Ice };
            // Five of the type in a knot below the core, Fire above it so the board never empties; the shot makes the sixth.
            IEnumerator Shot(int type)
            {
                SetTestBoard("Power-up bin test", (0, -1, type, false), (1, -1, type, false), (0, -2, type, false), (1, -2, type, false), (2, -2, type, false),
                    (0, 1, SphereIds.Fire, false), (-1, 1, SphereIds.Fire, false));
                yield return AimRealShot(type, new Vector2Int(1, -2));
                while (tutorialPaused) { ContinueTutorial(); yield return null; }   // Genesis Beta's lessons pause the level
                while (Time.frameCount <= tutorialResumeFrame) yield return null;
                yield return ClickToFire();
                while (projectile || !ready) yield return null;
            }
            for (int i = 0; i < order.Length; i++)
            {
                int type = order[i];
                if (i == order.Length - 1)
                {
                    // A rewound shot's award is taken back off the record (and out of storage), as Time Warp does.
                    while (!ready || projectile || armBusy) yield return null;
                    var putBack = CaptureCannon(); int before = powerupAwards.Count;
                    yield return Shot(type);
                    Expect(powerupAwards.Count == before + 1, "the rewound shot awarded its power-up");
                    putBack();
                    Expect(powerupAwards.Count == before, "a rewound shot's award leaves the record");
                }
                yield return Shot(type);
                Expect(powerupAwards.Count == i + 1 && powerupAwards[i].powerup == Definition(type).powerup,
                    "shot " + (i + 1) + " records " + Definition(type).powerup.displayName + " (recorded " + powerupAwards.Count + ")");
                Expect(powerupAwards[i].stored == (i < 2), "award " + (i + 1) + (i < 2 ? " is stored" : " is lost, storage being full"));
            }
            Expect(profile.Powerups.Count == storage && PowerupsAwarded == 2, "storage is full, holding the two stored awards");
            CaptureGameplay("Powerup-bin-level.png");
        }
    }

    // Run with ResultsTools.Smoke -powerupBinSmoke -noDevMode: a level awards more power-ups than storage holds, through real shots,
    // and is won; Results drops the stored ones into its open bin, then closes it and bounces the rest off its lid. Then the
    // first-award and storage-full lessons point at the bin in turn, each closed with a real click.
    public sealed class PowerupBinSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch() { if (LaunchFlags.Has("-powerupBinSmoke")) new GameObject("Power-up bin checks").AddComponent<PowerupBinSmoke>(); }
        static void Expect(bool value, string message) { if (!value) throw new Exception("Power-up bin: " + message); }

        // A failed check ends the run with an error, rather than leaving it waiting.
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            // Nested steps run here too (not as Unity coroutines), so a failure deep in a shot is caught.
            var steps = new Stack<IEnumerator>(); steps.Push(Run());
            while (steps.Count > 0)
            {
                object next;
                try
                {
                    if (!steps.Peek().MoveNext()) { steps.Pop(); continue; }
                    next = steps.Peek().Current;
                }
                catch (Exception error)
                {
                    Debug.LogError("ECOSPHERE_POWERUP_BIN_SMOKE_FAILED: " + error);
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.Exit(1);
#endif
                    yield break;
                }
                if (next is IEnumerator step) steps.Push(step); else yield return next;
            }
        }

        IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(.3f);
            LevelPrepView.SystemNumber = 2; LevelPrepView.PlanetIndex = 1;
            var game = FindAnyObjectByType<EcoSpherePrototype>();
            var profile = GameServices.Profile; var laser = PowerupCatalog.Current.Get("laser");
            profile.Active.powerups.Clear();
            // A fresh profile stores one (Void); finding Fire's recipes (Spark + Oil) gives a second slot.
            foreach (var recipe in RecipeProgress.RecipesFor(SphereCatalog.Current.Get(SphereIds.Fire)))
                if (!profile.Active.foundRecipes.Contains(RecipeProgress.Key(recipe))) profile.Active.foundRecipes.Add(RecipeProgress.Key(recipe));
            int storage = profile.PowerupStorage;
            Expect(storage >= 2, "storage holds at least two");
            for (int i = 0; i < storage - 2; i++) Expect(profile.GrantPowerup(laser), "storage takes a Laser");
            profile.ClearNewPowerups(); profile.Active.seenLessons.Clear();   // a profile that has never earned one
            yield return game.EarnPowerupsForBinSmoke(storage);
            Expect(profile.IsNewPowerup("mirror-shot") && profile.IsNewPowerup("stasis") && !profile.IsNewPowerup("laser"),
                "the stored awards are marked new for setup's red dots; the Lasers stored before aren't");
            var awarded = new List<PowerupAward>(game.PowerupAwards);
            game.CompleteForResultsSmoke();
            float deadline = Time.realtimeSinceStartup + 20;
            while (SceneManager.GetActiveScene().name != "Results" && Time.realtimeSinceStartup < deadline)
            {
                var rating = FindAnyObjectByType<StarRatingPresentation>(); if (rating && rating.RevealComplete) rating.ContinueButton.onClick.Invoke();
                yield return null;
            }
            Expect(SceneManager.GetActiveScene().name == "Results", "winning opens Results");
            yield return null;
            var results = FindAnyObjectByType<ResultsView>();
            // Whatever the level discovered is collected first; the bin waits for that.
            deadline = Time.realtimeSinceStartup + 40;
            while (!results.Settled && Time.realtimeSinceStartup < deadline)
            {
                Expect(!results.PowerupBin || results.PowerupsDropped + results.DropsInFlight == 0, "the bin waits for the discoveries");
                foreach (var button in new[] { results.OkButton, results.AnomalyButton })
                    if (button && button.interactable && button.gameObject.activeInHierarchy) button.onClick.Invoke();
                yield return null;
            }
            Expect(results.Settled, "Results settles once its discoveries are collected");
            Expect(results.PowerupBin && results.PowerupBinShowsOpen, "Results shows the open Powerups bin");
            // Results' list is the level's own record of every award, in order (the setup Lasers aren't awards).
            Expect(results.PowerupBinAwards.Count == awarded.Count && awarded.Count >= 4, "Results gets every award (" + results.PowerupBinAwards.Count + " of " + awarded.Count + ")");
            for (int i = 0; i < awarded.Count; i++)
                Expect(results.PowerupBinAwards[i].powerup == awarded[i].powerup && results.PowerupBinAwards[i].stored == awarded[i].stored, "award " + (i + 1) + " reaches Results unchanged");
            int stored = awarded.FindAll(award => award.stored).Count, lost = awarded.Count - stored;
            Expect(!results.PowerupBinClosed, "the bin starts open");
            CheckLayout(results, 900, 1600); CheckLayout(results, 1600, 900); CheckLayout(results, 1200, 1600);

            deadline = Time.realtimeSinceStartup + 5;
            while (results.DropsInFlight == 0 && Time.realtimeSinceStartup < deadline) yield return null;
            Expect(results.DropsInFlight > 0, "a stored award drops toward the bin");
            yield return new WaitForSecondsRealtime(PowerupBinStyle.Current.fallSeconds * .88f);   // passing the lid, into the box
            Capture(results, "drop", 900, 1600);
            Capture(results, "drop-wide", 1600, 900);
            while (results.BouncesInFlight == 0 && Time.realtimeSinceStartup < deadline + 5) yield return null;
            Expect(results.PowerupsDropped == stored && results.PowerupBinClosed && !results.PowerupBinShowsOpen,
                "every stored award lands in the bin before it turns to its closed picture for the first lost one (dropped " + results.PowerupsDropped + ")");
            yield return new WaitForSecondsRealtime(PowerupBinStyle.Current.fallSeconds * .995f);   // striking the closed lid
            Capture(results, "strike", 900, 1600);
            yield return new WaitForSecondsRealtime(PowerupBinStyle.Current.bounceSeconds * .3f);
            Capture(results, "bounce", 900, 1600);
            Capture(results, "bounce-wide", 1600, 900);
            deadline = Time.realtimeSinceStartup + 10;
            while (!results.PowerupBinFinished && Time.realtimeSinceStartup < deadline) yield return null;
            Expect(results.PowerupBinFinished && results.PowerupsDropped == stored && results.PowerupsBounced == lost, "each stored award drops in and each lost one bounces away (" + results.PowerupsDropped + " in, " + results.PowerupsBounced + " away)");
            // The first power-up a profile stores, then the first storage turns away: once the drops and bounces finish, a lesson
            // for each points at the bin in turn; Continue waits for them.
            var lesson = results.PowerupLesson; var style = PowerupBinStyle.Current;
            foreach (var (trigger, id, text, file) in new[] {
                (PowerupBinLessonTrigger.Stored, "powerup-bin", "Clearing a large number of spheres in a single shot could grant you a powerup to use on future levels.", "lesson"),
                (PowerupBinLessonTrigger.Bounced, "powerup-storage-full", "Powerup storage is full. Unlock more storage by finding every combination to an element.", "lesson-storage-full") })
            {
                Expect(lesson && lesson.IsOpen && lesson.Target == results.PowerupBin && results.ShownPowerupLesson == style.Lesson(trigger) &&
                    style.Lesson(trigger).id == id && lesson.Message == text, "the " + id + " lesson opens, pointing at the bin");
                Expect(!GameServices.Profile.LessonSeen(id), id + " isn't recorded until it is dismissed");
                yield return null;   // the lesson's canvas may have just been created
                CaptureLesson(results, lesson, file);
                bool blocked = false;
                try { PointerTestInput.ClickUI(results.View, results.ContinueButton.transform, "Results Continue").MoveNext(); } catch (Exception) { blocked = true; }
                Expect(blocked, "Results Continue is behind the " + id + " lesson");
                yield return PointerTestInput.ClickUI(null, lesson.ContinueButton.transform, "the " + id + " lesson's Continue");
                Expect(GameServices.Profile.LessonSeen(id) && SceneManager.GetActiveScene().name == "Results",
                    "the " + id + " lesson's Continue records it seen and doesn't also press Results' Continue");
            }
            Expect(!lesson.IsOpen, "no lesson is left open");
            Expect(style.gainedSound && style.deniedSound && results.BinSoundsPlayed == stored + lost + (style.closeSound ? 1 : 0), "the gained sound for each drop and the denied sound for each bounce (" + results.BinSoundsPlayed + ")");
            yield return null;   // Destroy takes effect at the frame's end
            Expect(results.PowerupBin.Find("Dropping powerups").childCount == 0 && results.PowerupBin.Find("Bouncing powerups").childCount == 0, "nothing is left in flight");
            Capture(results, "done", 900, 1600);

            // A revisited world shows no bin: the awards belonged to that play.
            var completed = GameServices.Progress.Find(2, 1);
            Expect(completed != null && GameServices.Progress.TryOpenCompletedResults(2, 1), "the completed world reopens");
            SceneManager.LoadScene("Results"); yield return null; yield return null;
            results = FindAnyObjectByType<ResultsView>();
            Expect(!results.PowerupBin, "revisited Results shows no bin");
            Debug.Log("ECOSPHERE_POWERUP_BIN_SMOKE_PASSED: real shots awarded " + awarded.Count + " power-ups (" + stored + " stored, " + lost + " lost); Results dropped and bounced each in order, then showed the first-award and storage-full lessons at the bin");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }

        // The bin sits beside Continue, under the frames, inside the screen, overlapping neither.
        static void CheckLayout(ResultsView results, int width, int height)
        {
            var camera = results.View; float aspect = camera.aspect; var target = new RenderTexture(width, height, 24);
            camera.targetTexture = target; camera.aspect = (float)width / height; results.Reflow(); Canvas.ForceUpdateCanvases();
            Rect Bounds(RectTransform rect)
            {
                var corners = new Vector3[4]; rect.GetWorldCorners(corners);
                Vector2 a = camera.WorldToScreenPoint(corners[0]), b = camera.WorldToScreenPoint(corners[2]);
                return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
            }
            var bin = Bounds(results.PowerupBin); var label = results.PowerupBinLabel ? Bounds(results.PowerupBinLabel.rectTransform) : bin;
            var button = Bounds((RectTransform)results.ContinueButton.transform);
            var frame = Bounds((RectTransform)results.Root.Find("Discovered elements"));
            var screen = new Rect(0, 0, width, height);
            Expect(screen.Contains(bin.min) && screen.Contains(bin.max) && screen.Contains(label.min), "at " + width + "x" + height + " the bin is on screen (" + bin + ")");
            Expect(!bin.Overlaps(button) && !label.Overlaps(button) && !bin.Overlaps(frame), "at " + width + "x" + height + " the bin overlaps neither Continue nor the frames (bin " + bin + ", Continue " + button + ", frame " + frame + ")");
            camera.targetTexture = null; camera.aspect = aspect; results.Reflow(); target.Release(); Destroy(target);
        }

        static void CaptureLesson(ResultsView results, TutorialPopup lesson, string name)
        {
            var overlay = lesson.DialogCanvas;
            foreach (var size in new[] { new Vector2Int(900, 1600), new Vector2Int(1600, 900) })
            {
                overlay.renderMode = RenderMode.ScreenSpaceCamera; overlay.worldCamera = results.View; overlay.planeDistance = 1;
                var target = new RenderTexture(size.x, size.y, 24);
                var camera = results.View; float aspect = camera.aspect;
                camera.targetTexture = target; camera.aspect = (float)size.x / size.y;
                results.Reflow(); Canvas.ForceUpdateCanvases(); camera.Render(); lesson.RefreshLayout(camera); Canvas.ForceUpdateCanvases();
                camera.Render();
                var previous = RenderTexture.active; RenderTexture.active = target;
                var pixels = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
                pixels.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0); pixels.Apply();
                File.WriteAllBytes(Path.Combine(Application.dataPath, "../Logs/powerup-bin-" + name + "-" + size.x + "x" + size.y + ".png"), pixels.EncodeToPNG());
                RenderTexture.active = previous; camera.targetTexture = null; camera.aspect = aspect;
                overlay.renderMode = RenderMode.ScreenSpaceOverlay; overlay.worldCamera = null;
                results.Reflow(); lesson.RefreshLayout(); target.Release(); Destroy(target); Destroy(pixels);
            }
        }

        static void Capture(ResultsView results, string name, int width, int height)
        {
            var target = new RenderTexture(width, height, 24);
            var camera = results.View; float aspect = camera.aspect;
            camera.targetTexture = target; camera.aspect = (float)width / height;
            results.Reflow(); Canvas.ForceUpdateCanvases();
            foreach (var preview in FindObjectsByType<SpherePreview>()) if (preview.PreviewCamera) preview.PreviewCamera.Render();
            camera.Render();
            var previous = RenderTexture.active; RenderTexture.active = target;
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0); pixels.Apply();
            File.WriteAllBytes(Path.Combine(Application.dataPath, "../Logs/powerup-bin-" + name + ".png"), pixels.EncodeToPNG());
            RenderTexture.active = previous; camera.targetTexture = null; camera.aspect = aspect;
            results.Reflow(); target.Release(); Destroy(target); Destroy(pixels);
        }
    }
}
