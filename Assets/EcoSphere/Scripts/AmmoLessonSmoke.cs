using System;
using System.Collections;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // The first level with an ammo chamber opens with the one-time ammo chamber lesson, pointing at the chamber in both
        // wordings; a real click on Continue resumes play and records it on the profile, so it is never due again.
        internal IEnumerator CheckAmmoLesson()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Ammo lesson: " + message); }
            Expect(ChamberCount > 0, "the level has an ammo chamber");
            for (float waited = 0; !(tutorialPaused && tutorialMessage == AmmoChamberLesson); waited += Time.unscaledDeltaTime)
            {
                Expect(waited < 10, "the level opens with the ammo chamber lesson");
                yield return null;
            }
            Expect(Time.timeScale == 0 && !aim.enabled, "the lesson pauses play");
            const string desktop = "Press spacebar or click the ammo chamber to swap your current ammo with the upcoming ammo shown inside it.";
            const string touch = "Tap the ammo chamber to swap your current ammo with the upcoming ammo shown inside it.";
            Expect(tutorialText.text == desktop, "mouse and keyboard wording");
            InputModes.Override = true; Expect(TutorialMessage(AmmoChamberLesson) == touch, "touch wording"); InputModes.Override = null;
            yield return null; Canvas.ForceUpdateCanvases();
            Vector2 tip = RectTransformUtility.WorldToScreenPoint(view, tutorialTip.position);
            Vector2 chamber = view.WorldToScreenPoint(chamberRoot.TransformPoint(SlotLocal(1)));
            Expect(chamberSpheres.Count > 0 && chamberSpheres[0] && Mathf.Approximately(chamberSpheres[0].transform.localScale.x, SlotScale(1)),
                "the upcoming ammo shows full size in the chamber while the lesson pauses");
            Expect(tutorialTip.gameObject.activeInHierarchy && (tip - chamber).magnitude < 12, $"the pointer ends on the chamber ({tip} vs {chamber})");
            CaptureGameplay("AmmoLesson.png");
            Expect(!GameServices.Profile.LessonSeen("ammo-chamber"), "it isn't recorded before it is dismissed");
            yield return PointerTestInput.ClickUI(view, tutorialContinue.transform, "Continue");
            yield return null;
            Expect(!tutorialPaused && Time.timeScale == 1, "Continue resumes play");
            Expect(GameServices.Profile.LessonSeen("ammo-chamber") && DueOnceLesson() < 0, "the lesson is recorded and never due again");
        }
    }

    // Run with -ammoLessonSmoke -noDevMode (WorldCatalogTools.SystemTutorialSmoke opens the System scene): plays the first world after Genesis Beta.
    public sealed class AmmoLessonSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch() { if (LaunchFlags.Has("-ammoLessonSmoke")) new GameObject("Ammo lesson checks").AddComponent<AmmoLessonSmoke>(); }
        IEnumerator Start()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Ammo lesson: " + message); }
            DontDestroyOnLoad(gameObject); PointerTestInput.PrepareMouse();
            yield return null; yield return null;
            Expect(!DevelopmentMode.Enabled, "run with -noDevMode");
            var profile = GameServices.Profile;
            for (int planet = 0; planet < 2; planet++) Expect(profile.AmmoChambers(WorldLevels.Get(1, planet).rules) == 0, "the Genesis worlds have no ammo chamber");
            var world = WorldLevels.Get(1, 2);
            foreach (var sphere in SphereCatalog.Current.spheres)
                if (ProfileService.OwnedSphereCount(profile.Active) < world.RequiredSpheres && sphere.selectable && sphere.AmmoEligible) profile.UnlockSphere(sphere.id);
            FindAnyObjectByType<SystemView>().OpenPlanet(2); yield return null; yield return null;
            var prep = FindAnyObjectByType<LevelPrepView>(); prep.ChooseForTest();
            Expect(prep.Begin.interactable, "setup can begin");
            prep.Begin.onClick.Invoke(); yield return null; yield return null;
            yield return FindAnyObjectByType<EcoSpherePrototype>().CheckAmmoLesson();
            Debug.Log("ECOSPHERE_AMMO_LESSON_PASSED: the first level with an ammo chamber opens with its lesson in both wordings, pointing at the chamber; Continue resumes and it never shows again");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
