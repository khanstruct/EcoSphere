using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace EcoSphere
{
    // Normal progression (-noDevMode): Previous and Next show only when that system can be visited; completing every world
    // of a system creates the next one, and real pointer clicks move between them. Renders 4-, 5- and 6-planet systems.
    public sealed class SystemNavigationSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-systemNavigationSmoke"))new GameObject("System navigation checks").AddComponent<SystemNavigationSmoke>();}
        static void Expect(bool value,string message){if(!value)throw new Exception("System navigation: "+message);}

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            Expect(!DevelopmentMode.Enabled,"run with -noDevMode");
            var view=FindAnyObjectByType<SystemView>();view.DismissIntroductionForSmoke();yield return null;
            Expect(view.systemNumber==1 && view.PreviousSystem && view.NextSystem,"the System screen opens on System 1 with its navigation buttons");
            Expect(!view.PreviousSystem.gameObject.activeSelf && !view.NextSystem.gameObject.activeSelf,"System 1 has no previous system, and the next is locked until it is complete");
            Expect(SystemView.NewSystemAnnouncements==0 && !GameServices.Session.NewSystemAvailable,"the very first system is not announced");
            Expect(view.planets.Length==WorldCatalog.MaximumSystemSlots,"the screen has a slot for every planet a system can have");

            var first=GameServices.Progress.GetSystem(1);
            for(int i=0;i<first.worlds.Count;i++)
            {
                Expect(!GameServices.Profile.TryGetSystem(2,out _),"System 2 must not exist before System 1 is complete");
                GameServices.Progress.Complete(1,i,0,0,null);
            }
            Expect(GameServices.Profile.TryGetSystem(2,out var second),"completing System 1's last world creates System 2");
            // Returning to the System screen announces the new system once.
            GameServices.Session.SystemNumber=1;GameServices.UI.ShowSystem();
            for(int i=0;i<4 || !FindAnyObjectByType<SystemView>();i++)yield return null;
            view=FindAnyObjectByType<SystemView>();view.DismissIntroductionForSmoke();yield return null;
            Expect(SystemView.NewSystemAnnouncements==1 && !GameServices.Session.NewSystemAvailable && GameObject.Find("New system announcement"),
                "back on the System screen, new-system-available plays once");
            view.RefreshSystemHeading();yield return null;
            Expect(view.NextSystem.gameObject.activeSelf && !view.PreviousSystem.gameObject.activeSelf,"Next shows once System 1 is complete");

            yield return Click(view.NextSystem);
            Expect(view.systemNumber==2,"a real click on Next opens System 2");
            Expect(view.VisiblePlanets==second.worlds.Count && second.worlds.Count>=4 && second.worlds.Count<=6,"System 2 shows its 4-6 planets");
            for(int i=0;i<view.planets.Length;i++)Expect(view.planets[i].gameObject.activeSelf==(i<second.worlds.Count),"planet slot "+(i+1)+" visibility");
            Expect(view.PreviousSystem.gameObject.activeSelf && !view.NextSystem.gameObject.activeSelf,"System 2 has Previous, and no Next until it is complete");
            var sun=WorldCatalog.Current.Sun(second.sunTypeId);
            Expect(sun!=null && sun.isStar && sun.colorWeight>0,"System 2 has a star of a random color (black holes are still locked)");

            yield return Click(view.PreviousSystem);
            Expect(view.systemNumber==1 && view.NextSystem.gameObject.activeSelf && !view.PreviousSystem.gameObject.activeSelf,"a real click on Previous returns to System 1");

            // Renders: find generated systems with 4, 5 and 6 planets.
            var shown=new HashSet<int>();
            for(int number=2;number<40 && shown.Count<3;number++)
            {
                int count=GameServices.Progress.GetSystem(number).worlds.Count;
                if(!shown.Add(count))continue;
                view.SetSystemNumber(number);yield return null;
                Capture(view,$"System-{count}-planets-{GameServices.Progress.GetSystem(number).sunTypeId}.png");
            }
            Expect(shown.Count==3,"generated systems include 4, 5 and 6 planets");
            Debug.Log("ECOSPHERE_SYSTEM_NAVIGATION_PASSED: Next appears once a system is complete (creating the next system), Previous from System 2; real clicks move between them; systems show 4-6 planets around a random star color");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }

        static IEnumerator Click(Button button)
        {
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var mouse=Mouse.current ?? InputSystem.AddDevice<Mouse>();
            Canvas.ForceUpdateCanvases();
            var corners=new Vector3[4];((RectTransform)button.transform).GetWorldCorners(corners);
            Vector2 point=(RectTransformUtility.WorldToScreenPoint(null,corners[0])+RectTransformUtility.WorldToScreenPoint(null,corners[2]))*.5f;
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},hits);
            Expect(hits.Count>0 && hits[0].gameObject.transform.IsChildOf(button.transform),button.name+" is blocked from pointer input");
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point});yield return null;yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point,buttons=1});yield return null;yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point});yield return null;yield return null;
        }

        static void Capture(SystemView view,string file)
        {
            var target=new RenderTexture(900,1600,24);target.Create();
            var camera=Camera.main;camera.targetTexture=target;
            var canvas=view.GetComponent<Canvas>();var mode=canvas.renderMode;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
            view.GetComponent<SystemResponsiveLayout>().Apply(camera);
            Canvas.ForceUpdateCanvases();camera.Render();
            RenderTexture.active=target;
            var image=new Texture2D(900,1600,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,900,1600),0,0);image.Apply();
            File.WriteAllBytes("Logs/"+file,image.EncodeToPNG());
            RenderTexture.active=null;camera.targetTexture=null;canvas.renderMode=mode;view.GetComponent<SystemResponsiveLayout>().Apply();
            target.Release();Destroy(target);Destroy(image);
        }
    }
}
