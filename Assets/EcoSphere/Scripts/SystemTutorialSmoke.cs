using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace EcoSphere
{
    public sealed class SystemTutorialSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch()
        {
            if (LaunchFlags.Has("-systemTutorialSmoke"))
                new GameObject("System tutorial checks").AddComponent<SystemTutorialSmoke>();
        }

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject); yield return null; yield return null;
            var system = FindAnyObjectByType<SystemView>();
            Expect(SceneUtility.GetScenePathByBuildIndex(0).EndsWith(SceneNavigation.TitleScene+".unity") && SceneUtility.GetBuildIndexByScenePath("Assets/EcoSphere/Scenes/System.unity")>0,"Title must be the game entry scene, with System in the build");
            // No lesson: the worlds the collection can't enter are dimmed instead, so the playable one stands out.
            Expect(!system.Dialog && Time.timeScale == 1,"System 1 must open with no lesson");
            Expect(GameServices.Progress.AvailableSphereCount == 2 && WorldLevels.Get(1,1).RequiredSpheres == 3,"a fresh collection has two spheres, and Genesis Beta needs three");
            Expect(!system.IsDimmed(0) && system.IsDimmed(1),"Genesis Alpha (two spheres) must be bright and Genesis Beta (three) dimmed");
            // A dimmed world still takes a real pointer click, which explains why it can't be played.
            Canvas.ForceUpdateCanvases();
            var click = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null,system.planets[1].transform.position) };
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(click,hits);
            Expect(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<UnityEngine.UI.Button>() == system.planets[1],"a dimmed world must still take a pointer click");
            ExecuteEvents.Execute(hits[0].gameObject,click,ExecuteEvents.pointerClickHandler);
            var dialog = system.Dialog;
            Expect(SceneManager.GetActiveScene().name == "System" && dialog && dialog.IsOpen && Time.timeScale == 0,"clicking a dimmed world must open the not-enough-spheres popup");
            Expect(dialog.Message == "You do not have enough spheres for this world. Unlock new elements and try again.","insufficient-spheres wording");
            Expect(!dialog.PointerVisible,"insufficient popup points at nothing");
            yield return null;   // the popup's canvas was just created
            Reachable(dialog); Capture(system,dialog,"insufficient");
            system.OpenPlanet(0); Expect(SceneManager.GetActiveScene().name == "System","insufficient popup did not shield selection");
            int clicks = UIClickAudio.PlayCount;
            dialog.ContinueButton.onClick.Invoke();
            Expect(UIClickAudio.PlayCount == clicks+1,"paused Continue click audio");
            Expect(!dialog.IsOpen && Time.timeScale == 1,"insufficient popup did not dismiss/unpause");
            system.OpenPlanet(0); Expect(SceneManager.GetActiveScene().name == "System","popup dismissal clicked through");
            yield return null;
            // Control wording follows the device: touch screens get touch instructions, desktops mouse ones.
            var steps=WorldCatalog.Current.Find("genesis-alpha").setupTutorial;
            Expect(steps.Count == 1 && steps[0].target == SetupTutorialTarget.OwnedSpheres,"Genesis Alpha's setup has one lesson, pointing at the spheres");
            try
            {
                InputModes.Override=false;
                Expect(EcoSpherePrototype.AimStatus=="AIM · CLICK TO FIRE" && EcoSpherePrototype.TutorialMessage(EcoSpherePrototype.AimLesson)=="Move the mouse to aim, then click to fire." &&
                    steps[0].Message=="Click spheres to add them to the level.","desktop wording");
                InputModes.Override=true;
                Expect(EcoSpherePrototype.AimStatus=="TOUCH TO AIM · RELEASE TO FIRE" &&
                    EcoSpherePrototype.TutorialMessage(EcoSpherePrototype.AimLesson)=="Touch and drag to aim, then release to fire. To cancel, drag back below the cannon." &&
                    steps[0].Message=="Tap spheres to add them to the level.","touch wording");
                Expect(EcoSpherePrototype.TutorialMessage(EcoSpherePrototype.MatchLineLesson)==EcoSpherePrototype.TutorialMessage(EcoSpherePrototype.MatchLineLesson),"lessons without controls read the same on both");
            }
            finally{InputModes.Override=null;}
            // Completing Genesis Alpha unlocks a third sphere: back on the map, Genesis Beta is bright, with no lesson pointing at it.
            var gains = new double[Enum.GetValues(typeof(ElementId)).Length];
            gains[(int)ElementId.Fire] = gains[(int)ElementId.Void] = 620;
            GameServices.Progress.Complete(1,0,-.02f,0,null,gains); GameServices.Progress.ClearPending();
            Expect(GameServices.Progress.AvailableSphereCount == 3,"unlock did not change the collection count");
            SceneManager.LoadScene("System"); yield return null; yield return null;
            system = FindAnyObjectByType<SystemView>();
            Expect(!system.IsDimmed(0) && !system.IsDimmed(1) && !system.Dialog && Time.timeScale == 1,"with three spheres Genesis Beta must be bright, and no lesson points at it");
            Capture(system,null,"beta-available");
            system.OpenPlanet(1); yield return null; yield return null;
            var prep = FindAnyObjectByType<LevelPrepView>();
            Expect(prep && prep.Title.text == "Genesis Beta" && LevelPrepView.RequiredSpheres == 3,"sufficient collection did not reach setup");
            GameObject.Find("Back").GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); yield return null; yield return null;
            system = FindAnyObjectByType<SystemView>();
            var completed = GameServices.Progress.Complete(2,0,.4f,50,null).world; GameServices.Progress.ClearPending();
            system.SetSystemNumber(2);
            Expect(GameServices.Progress.AvailableSphereCount < WorldLevels.Get(2,0).RequiredSpheres,"completed-world bypass precondition");
            system.OpenPlanet(0); yield return null; yield return null;
            Expect(SceneManager.GetActiveScene().name == "Results" && GameServices.Progress.Pending.world == completed,"collection gate blocked completed-world results");
            Debug.Log("ECOSPHERE_SYSTEM_TUTORIAL_SMOKE_PASSED: no lessons, unplayable worlds dimmed yet clickable (pointer), the not-enough-spheres popup with pause/shield/click protection, device wording, Beta bright once Alpha unlocks a sphere, sufficient collections and completed-world results");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }

        static void Expect(bool value,string message) { if (!value) throw new Exception("System tutorial: " + message); }
        static void Reachable(SystemDialog dialog)
        {
            Canvas.ForceUpdateCanvases();
            var pointer = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null,dialog.ContinueButton.transform.position) };
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(pointer,hits);
            Expect(hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(dialog.ContinueButton.transform),"Continue is behind its input shield");
        }
        static void Capture(SystemView system,SystemDialog dialog,string name)
        {
            var camera = Camera.main; var mainCanvas = system.GetComponent<Canvas>(); var overlay = dialog ? dialog.DialogCanvas : null;   // no popup: the map alone
            float aspect = camera.aspect;
            foreach (var size in new[] { new Vector2Int(900,1600),new Vector2Int(1600,900) })
            {
                var target = new RenderTexture(size.x,size.y,24); target.Create(); camera.targetTexture = target; camera.aspect = (float)size.x/size.y;
                mainCanvas.renderMode = RenderMode.ScreenSpaceCamera; mainCanvas.worldCamera = camera; mainCanvas.planeDistance = 5;
                if (overlay) { overlay.renderMode = RenderMode.ScreenSpaceCamera; overlay.worldCamera = camera; overlay.planeDistance = 1; }
                system.GetComponent<SystemResponsiveLayout>().Apply(camera); Canvas.ForceUpdateCanvases();
                // Refresh camera/canvas projection after changing the capture aspect ratio.
                camera.Render(); if (dialog) dialog.RefreshLayout(camera);
                foreach (var text in FindObjectsByType<TMP_Text>(FindObjectsSortMode.None)) text.ForceMeshUpdate();
                Canvas.ForceUpdateCanvases(); camera.Render(); var old = RenderTexture.active; RenderTexture.active = target;
                var pixels = new Texture2D(size.x,size.y,TextureFormat.RGB24,false); pixels.ReadPixels(new Rect(0,0,size.x,size.y),0,0); pixels.Apply();
                File.WriteAllBytes(Path.Combine(Application.dataPath,"../Logs/SystemTutorial-"+name+"-"+size.x+"x"+size.y+".png"),pixels.EncodeToPNG());
                RenderTexture.active = old; camera.targetTexture = null; target.Release(); Destroy(target); Destroy(pixels);
            }
            camera.aspect = aspect; mainCanvas.renderMode = RenderMode.ScreenSpaceOverlay; if (overlay) overlay.renderMode = RenderMode.ScreenSpaceOverlay;
            system.GetComponent<SystemResponsiveLayout>().Apply(); if (dialog) dialog.RefreshLayout(); Canvas.ForceUpdateCanvases();
        }
    }
}
