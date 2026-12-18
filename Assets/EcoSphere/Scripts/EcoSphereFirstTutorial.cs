using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        bool FirstTutorialTesting => LaunchFlags.Has("-firstTutorialSmoke");

        IEnumerator FirstTutorialSmokeRun()
        {
            yield return new WaitForSecondsRealtime(.3f);
            if (StoneTutorial) throw new Exception("Genesis Alpha must use its introductory layout");
            yield return IntroTutorialSmokeRun();
            int first = activeSphereTypes[0], second = activeSphereTypes[1];
            int firstElement = (int)Definition(first).contributions[0].element, secondElement = (int)Definition(second).contributions[0].element;
            int ice = 0, sunlight = 0;
            foreach (var cell in board.Cells)
            {
                if (cell.Value == first) ice++;
                else if (cell.Value == second) sunlight++;
                else throw new Exception("Tutorial 1 must contain only the configured opening pair");
                if (!board.Cells.TryGetValue(-cell.Key, out int opposite) || opposite == cell.Value)
                    throw new Exception("Tutorial 1 halves are not balanced about the core");
            }
            int half=GameplayGeometry.CellCount(InitialRings)/2;
            int matchPoints=(half+1)*ElementScoring.MatchRate(half+1);
            if (ice != half || sunlight != half || board.MatchFrom(new Vector2Int(-InitialRings, 0)).Count != half ||
                board.MatchFrom(new Vector2Int(InitialRings, 0)).Count != half)
                throw new Exception("Each tutorial half must be one connected half of the configured cluster");
            CapturePreview();
            File.Copy(Path.Combine(Application.dataPath, "../Logs/EcoSphere-test-level.png"),
                Path.Combine(Application.dataPath, "../Logs/Tutorial1-preview.png"), true);
            int firstAmmo = loadedType;
            var expectedFirst=new double[totals.Length];Definition(firstAmmo).AddContributions(expectedFirst,matchPoints);
            direction = SmokeMatchingDirection(); gun.up = direction; Fire();
            float deadline = Time.realtimeSinceStartup + 15;
            while (!ready && !complete && Time.realtimeSinceStartup < deadline) yield return null;
            if (!ready || complete || board.Cells.Count != half || loadedType == firstAmmo || totals[(int)Definition(firstAmmo).contributions[0].element] != expectedFirst[(int)Definition(firstAmmo).contributions[0].element])
                throw new Exception("First tutorial shot did not clear its half and load the remaining element");
            // After the first shot: the pair lesson, pointing at the leading bar. Genesis Alpha can't self-match yet (too few spheres
            // owned), so it shows no self-match line and no self-line lesson.
            if (!tutorialPaused || tutorialMessage != PairLesson || tutorialText.text != TutorialMessage(PairLesson) || Time.timeScale != 0)
                throw new Exception("After the first shot, Genesis Alpha must explain that the two greatest elements combine");
            RectTransformUtility.ScreenPointToLocalPointInRectangle(tutorialRoot, view.WorldToScreenPoint(LeaderBarCentre().Value), view, out var leaderPoint);
            if (!tutorialTip.gameObject.activeSelf || Vector2.Distance(tutorialTip.anchoredPosition, leaderPoint) > 1)
                throw new Exception("The pair lesson must point at the leading element's bar");
            if (SelfMatchesShown || selfLine.gameObject.activeSelf) throw new Exception("Genesis Alpha must not show the self-match line");
            yield return new WaitForSecondsRealtime(.1f);
            CaptureTutorialPreview("pair");
            yield return new WaitForSecondsRealtime(.2f);
            ClickTutorialForSmoke();
            if (tutorialPaused || Time.timeScale != 1) throw new Exception("The pair lesson did not resume play");
            if (composition.SelfPercent != 75) throw new Exception("Genesis Alpha must use its own 75% self line (" + composition.SelfPercent + ")");
            yield return null;
            direction = SmokeMatchingDirection(); gun.up = direction; Fire();
            deadline = Time.realtimeSinceStartup + 15;
            while (!complete && Time.realtimeSinceStartup < deadline) yield return null;
            var expected=new double[totals.Length];Definition(first).AddContributions(expected,matchPoints);Definition(second).AddContributions(expected,matchPoints);
            if (!complete || board.Cells.Count != 0 || totals[firstElement] != expected[firstElement] || totals[secondElement] != expected[secondElement] || score!=matchPoints*2 || stoneReleased)
                throw new Exception($"Tutorial weighted totals: first={totals[firstElement]}, second={totals[secondElement]}, score={score}");
            UpdateComposition();
            var reward=GameServices.Progress.Complete(GameServices.Session.SystemNumber,GameServices.Session.PlanetIndex,-.02f,0,null,selectedElementTotals,composition.Ranked);
            if(!reward.discoveries.Contains(SphereIds.Sunlight))throw new Exception("Genesis Alpha's weighted opening clear must unlock Sunlight");
            Debug.Log($"ECOSPHERE_TUTORIAL_ONE_SMOKE_PASSED: two actual shots, score={score}, weighted Fire={totals[(int)ElementId.Fire]}, Void={totals[(int)ElementId.Void]}, self line={composition.SelfPercent:0.#}% (self-matches {(composition.SelfMatchesEnabled ? "on" : "off")}); reduced yields may require tutorial balancing");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
