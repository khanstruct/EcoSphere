using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace EcoSphere
{
    // From the System screen to setup and into Tutorial 1, with real mouse clicks on every button, planet and sphere tile
    // (PointerTestInput). Setup's own lesson is skipped here; LevelPrepTutorialSmoke walks it.
    public sealed class PrepNavigationSmoke : MonoBehaviour
    {
        // A real click on a UI element, through whichever camera draws its canvas.
        static IEnumerator Click(Component target, string label)
        {
            var canvas = target.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return PointerTestInput.ClickCenter(camera, (RectTransform)target.transform, label);
        }
        static IEnumerator ClickTile(LevelPrepView prep, int type)
        {
            var tile = prep.TileFor(type);
            if (!tile) throw new System.Exception(SphereCatalog.Current.Get(type).displayName + " is not in setup's collection");
            return Click(tile, SphereCatalog.Current.Get(type).displayName + " tile");
        }

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            PointerTestInput.PrepareMouse();
            SceneManager.LoadScene("System"); yield return null; yield return null;
            var system=FindAnyObjectByType<SystemView>();
            while (system.Dialog && system.Dialog.IsOpen) yield return Click(system.Dialog.ContinueButton, "the System popup's Continue");
            yield return null;
            var unlocked = new double[System.Enum.GetValues(typeof(ElementId)).Length];
            unlocked[(int)ElementId.Fire] = unlocked[(int)ElementId.Void] = 620;
            WorldLevels.Get(9,0).naturalSpheres.Add(new NaturalSpherePlacement{sphereId=SphereIds.Stone,cell=Vector2Int.up});
            GameServices.Progress.Complete(9,0,-.02f,0,new int[]{SphereIds.Stone},unlocked); GameServices.Progress.ClearPending();
            system.SetSystemNumber(7); yield return null;
            yield return Click(system.planets[2], "System 7's third planet");
            yield return null; yield return null;
            var prep=FindAnyObjectByType<LevelPrepView>();
            if(!prep || prep.Title.text!=WorldLevels.Name(7,2) || LevelPrepView.SystemNumber!=7 || LevelPrepView.RequiredSpheres!=4)
                throw new System.Exception("System to prep context failed");
            yield return ClickTile(prep, SphereIds.Fire); yield return ClickTile(prep, SphereIds.Void);
            if(prep.Selected.Count!=2 || prep.Begin.interactable)throw new System.Exception("Two picks must fill two of four slots and leave Begin disabled");
            yield return Click(GameObject.Find("Back").GetComponent<UnityEngine.UI.Button>(), "setup's Back");
            yield return null; yield return null;
            system=FindAnyObjectByType<SystemView>();
            if(!system || system.systemNumber!=7)throw new System.Exception("Back did not restore system");
            system.SetSystemNumber(1);
            yield return null;
            yield return Click(system.planets[0], "Genesis Alpha"); yield return null; yield return null;
            prep=FindAnyObjectByType<LevelPrepView>();
            if(prep.Title.text!="Genesis Alpha" || LevelPrepView.RequiredSpheres!=2 || LevelPrepView.PlanetIndex!=0 || LevelPrepView.SystemNumber!=1)
                throw new System.Exception("Tutorial 1 name or world context missing");
            prep.DismissSetupTutorialForSmoke();
            yield return null; yield return null;
            yield return Click(prep.Begin, "Begin (disabled)");
            if(SceneManager.GetActiveScene().name!="LevelPrep")throw new System.Exception("Incomplete selection must not launch gameplay");
            yield return ClickTile(prep, SphereIds.Fire); yield return ClickTile(prep, SphereIds.Void);
            if(!prep.Begin.interactable)throw new System.Exception("Two-slot Begin should enable");
            yield return Click(prep.Begin, "Begin");
            yield return null; yield return null; yield return new WaitForSecondsRealtime(.3f);
            var game=FindAnyObjectByType<EcoSpherePrototype>();
            if(SceneManager.GetActiveScene().name!="Tutorial1" || !game || game.levelLayout!=EcoSpherePrototype.LevelLayout.FirstTutorial || game.CellCount!=GameplayGeometry.CellCount(WorldLevels.Get(1,0).rules.clusterRings) || Time.timeScale!=0)
                throw new System.Exception("Begin did not launch the playable first tutorial");
            // Genesis Alpha opens on its one aim-and-fire lesson (the lesson's own wording, for this device's controls).
            if (!GameObject.Find("Tutorial message").GetComponent<TMPro.TMP_Text>().text.Equals(EcoSpherePrototype.TutorialMessage(EcoSpherePrototype.AimLesson)))
                throw new System.Exception("Genesis Alpha did not start its aim lesson after setup");
            if (!GameObject.Find("Title").GetComponent<TMPro.TMP_Text>().text.Contains("GENESIS ALPHA") || game.RecipesEnabled != WorldLevels.Get(1,0).rules.recipeDiscoveries)
                throw new System.Exception("Genesis Alpha did not apply its authored name and rules");
            if(FindAnyObjectByType<MenuMusic>())throw new System.Exception("Menu music continued into Tutorial 1 gameplay");
            Debug.Log("ECOSPHERE_PREP_NAVIGATION_PASSED: planet click, Tutorial 1 name, context, Back, selection gating, playable Tutorial1 and music transition.");
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
            #endif
        }
    }
}
