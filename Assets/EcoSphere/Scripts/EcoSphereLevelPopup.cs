using System.Collections;
using UnityEngine;

namespace EcoSphere
{
    // The level's popup, centred on the screen: power-up prompts ("Activate Time Warp?", EcoSphereTimeWarp; "Activate Stasis?", EcoSphereLasting) and, when the level is
    // lost (FailLevel), "Creation Failed" with Retry (the level again, same loadout) and Continue (back to the System screen).
    public sealed partial class EcoSpherePrototype
    {
        internal const string FailedTitle = "Creation Failed", RetryLabel = "Retry", ContinueLabel = "Continue";
        // The loss sinks in (the result voice starts, aliens finish escaping) before the popup appears.
        const float FailurePopupDelay = 1;
        TutorialPopup levelPopup;
        internal bool LevelPopupOpen => levelPopup && levelPopup.IsOpen;
        // For the checks: the popup, if one has been shown.
        internal TutorialPopup LevelPopupShown => levelPopup;

        TutorialPopup LevelPopup
        {
            get
            {
                if (levelPopup) return levelPopup;
                levelPopup = new GameObject("Level popup").AddComponent<TutorialPopup>();
                levelPopup.Initialize(tutorialFrame, tutorialButtonPrefab, uiFont);
                levelPopup.Centered = true;
                return levelPopup;
            }
        }

        // FailLevel(): the failure notice, unless the level has been reset since (the checks do). It doesn't pause the game.
        IEnumerator ShowFailure()
        {
            yield return new WaitForSecondsRealtime(FailurePopupDelay);
            if (!failed || !this) yield break;
            LevelPopup.Confirm(FailedTitle, () => GameServices.UI.ShowSystem(), () => GameServices.UI.Retry(), ContinueLabel, RetryLabel, pause: false);
        }
    }
}
