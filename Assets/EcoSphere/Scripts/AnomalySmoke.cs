using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace EcoSphere
{
    // Run with AnomalyTools.Smoke and -anomalySmoke (DEV mode; DEV is switched off where ownership matters).
    // Alien Life is discovered from a Life + Void world, unlocks Alien Infestation for new worlds, and is announced on Results
    // after any sphere discoveries with its image, text and the anomaly-detected voice; Continue waits for a real click.
    public sealed class AnomalySmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-anomalySmoke"))new GameObject("Anomaly checks").AddComponent<AnomalySmoke>();}
        static void Expect(bool value,string message){if(!value)throw new Exception("Anomalies: "+message);}

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            var settings=Resources.Load<DevelopmentSettings>("DevelopmentSettings");bool previousDev=settings.devModeEnabled;
            var alien=WorldCatalog.Current.Anomaly("alien");var infestation=WorldCatalog.Current.Modifier("alien-infestation");
            Expect(alien && infestation.unlockedBy==alien,"Alien Life must unlock Alien Infestation");
            double[] World(params (ElementId element,double amount)[] parts){var totals=new double[ElementComposition.Capacity];foreach(var p in parts)totals[(int)p.element]=p.amount;return totals;}
            try
            {
                settings.devModeEnabled=false;
                var profile=GameServices.Profile.Active;
                Expect(!GameServices.Profile.OwnsAnomaly("alien") && !infestation.IsAvailableTo(profile),"Alien Life must start undiscovered and Alien Infestation locked");
                // Discovery: Life and Void lead a completed world.
                var first=GameServices.Progress.Complete(3,1,-.02f,0,null,World((ElementId.Life,620),(ElementId.Void,620)));
                Expect(first.anomalies.Count==1 && first.anomalies[0]=="alien" && first.world.anomalyDiscoveries.Contains("alien"),"a Life + Void world must discover Alien Life");
                Expect(GameServices.Profile.OwnsAnomaly("alien") && infestation.IsAvailableTo(profile),"discovering Alien Life must unlock Alien Infestation");
                var again=GameServices.Progress.Complete(3,4,-.02f,0,null,World((ElementId.Life,620),(ElementId.Void,620)));
                Expect(again.anomalies.Count==0,"an anomaly is discovered only once");
                var restored=JsonUtility.FromJson<PlayerProfile>(JsonUtility.ToJson(profile));
                Expect(restored.unlockedAnomalies.Contains("alien"),"the unlock must survive a save round trip");
                GameServices.Progress.ClearPending();
                // Sphere discoveries come first: a world that discovers Sunlight and Alien Life shows the sphere, then the anomaly.
                profile.unlockedAnomalies.Remove("alien");
                var both=GameServices.Progress.Complete(3,2,-.02f,0,null,World((ElementId.Fire,620),(ElementId.Void,620)));
                Expect(both.discoveries.Contains(SphereIds.Sunlight),"the test world must also discover a sphere");
                both.anomalies.Add("alien");GameServices.Profile.GrantAnomaly("alien");
            }
            finally{settings.devModeEnabled=previousDev;}

            SceneManager.LoadScene("Results");yield return new WaitForSecondsRealtime(.6f);
            var results=FindAnyObjectByType<ResultsView>();
            Expect(results.ShownAnomaly==null && !results.Settled && !results.ContinueButton.interactable,"the anomaly must wait for the sphere discovery");
            // Finish the sphere reveal through its own controls, then the anomaly panel appears.
            float deadline=Time.realtimeSinceStartup+40;
            while(results.ShownAnomaly==null && Time.realtimeSinceStartup<deadline)
            {
                if(results.OkButton && results.OkButton.interactable && results.OkButton.gameObject.activeInHierarchy)results.OkButton.onClick.Invoke();
                yield return null;
            }
            Expect(results.ShownAnomaly==alien && results.AnomalyPlayCount==1,"after the sphere, Alien Life must be announced with the anomaly-detected voice");
            Expect(!results.Settled && !results.ContinueButton.interactable,"Continue must wait for the anomaly to be dismissed");
            var image=GameObject.Find("Anomaly image").GetComponent<UnityEngine.UI.Image>();
            Expect(image.sprite==alien.image && image.sprite.texture.name=="alien-standalone-v1","the panel must show the alien-standalone image");
            Expect(GameObject.Find("Anomaly description").GetComponent<TMPro.TMP_Text>().text==alien.discoveryText,"the panel must show Alien Life's text");
            yield return new WaitForSecondsRealtime(.4f);
            Capture(results,"Results-anomaly.png");
            yield return Click(results,results.AnomalyButton);
            yield return new WaitForSecondsRealtime(.5f);
            Expect(results.Settled && results.ContinueButton.interactable && !GameObject.Find("Anomaly overlay"),"dismissing the anomaly must unlock Continue");
            Debug.Log("ECOSPHERE_ANOMALY_PASSED: Life + Void discovers Alien Life once (saved), unlocking Alien Infestation; Results shows it after the sphere with its image, text and voice; a real click releases Continue");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }

        static IEnumerator Click(ResultsView results,UnityEngine.UI.Button button)
        {
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var mouse=Mouse.current ?? InputSystem.AddDevice<Mouse>();
            Canvas.ForceUpdateCanvases();
            Vector2 point=RectTransformUtility.WorldToScreenPoint(results.View,button.transform.position);
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},hits);
            Expect(hits.Count>0 && hits[0].gameObject.transform.IsChildOf(button.transform),"the anomaly's Continue button is blocked from pointer input");
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point});yield return null;yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point,buttons=1});yield return null;yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point});yield return null;yield return null;
        }
        static void Capture(ResultsView results,string file)
        {
            var camera=results.View;var target=new RenderTexture(900,1600,24);var previous=camera.targetTexture;camera.targetTexture=target;results.Reflow();
            Canvas.ForceUpdateCanvases();camera.Render();var old=RenderTexture.active;RenderTexture.active=target;
            var pixels=new Texture2D(900,1600,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,900,1600),0,0);pixels.Apply();RenderTexture.active=old;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath,"../Logs/"+file),pixels.EncodeToPNG());
            camera.targetTexture=previous;results.Reflow();target.Release();Destroy(target);Destroy(pixels);
        }
    }
}
