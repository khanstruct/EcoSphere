using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace EcoSphere
{
    public sealed partial class LevelPrepView
    {
        IEnumerator SetupTutorialSmoke()
        {
            yield return null;
            void Expect(bool value,string message) { if(!value)throw new Exception("Setup tutorial: "+message); }
            // One lesson: pointing at the collection, it says to click (or tap) spheres to add them.
            Expect(setupPopup && setupPopup.IsOpen && Time.timeScale==0 && slots.Count==2,"the lesson must open paused, with two empty slots");
            Expect(setupPopup.Message==InputModes.Pick("Click spheres to add them to the level.","Tap spheres to add them to the level."),"selection lesson text");
            Expect(setupPopup.Target==(RectTransform)root.Find("Discovered Spheres/Collection viewport"),"the lesson points at the collection");
            AddSphere(SphereIds.Fire); Expect(Selected.Count==0,"modal allowed sphere selection");
            CaptureSetupTutorial("select");
            setupPopup.ContinueButton.onClick.Invoke();
            Expect(!setupPopup.IsOpen && Time.timeScale==1,"selection was not resumed");
            AddSphere(SphereIds.Fire); Expect(Selected.Count==0,"Continue clicked through to selection");
            yield return null;
            AddSphere(SphereIds.Fire); AddSphere(SphereIds.Void);
            Expect(Selected.Count==2 && !setupPopup.IsOpen && Time.timeScale==1,"no further lesson once the spheres are chosen");
            DontDestroyOnLoad(gameObject);
            Begin.onClick.Invoke();
            yield return null; yield return null; yield return new WaitForSecondsRealtime(.3f);
            Expect(SceneManager.GetActiveScene().name=="Tutorial1","Begin did not launch Genesis Alpha");
            Expect(GameServices.Progress.SetupTutorialStep(world.id)==1,"the lesson was not recorded as seen");
            Debug.Log("ECOSPHERE_SETUP_TUTORIAL_PASSED: one selection lesson, its pointer, paused input, click-through guard, Begin and responsive previews");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
        void CaptureSetupTutorial(string name)
        {
            foreach(var size in new[] { new Vector2Int(900,1600),new Vector2Int(1600,900) })
            {
                var target=new RenderTexture(size.x,size.y,24); target.Create();
                var previousTarget=view.targetTexture; float previousAspect=view.aspect;
                var previousActive=RenderTexture.active;
                setupPopup.DialogCanvas.renderMode=RenderMode.ScreenSpaceCamera; setupPopup.DialogCanvas.worldCamera=view; setupPopup.DialogCanvas.planeDistance=1;
                view.targetTexture=target; view.aspect=(float)size.x/size.y; view.Render();
                Reflow(); Canvas.ForceUpdateCanvases(); setupPopup.RefreshLayout(view); Canvas.ForceUpdateCanvases();
                foreach(var preview in FindObjectsByType<SpherePreview>(FindObjectsSortMode.None)) if(preview.PreviewCamera)preview.PreviewCamera.Render();
                view.Render();
                RenderTexture.active=target;
                var image=new Texture2D(size.x,size.y,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,size.x,size.y),0,0); image.Apply();
                File.WriteAllBytes(Path.Combine(Application.dataPath,"../Logs/Setup-tutorial-"+name+"-"+size.x+"x"+size.y+".png"),image.EncodeToPNG());
                RenderTexture.active=previousActive; view.targetTexture=previousTarget; view.aspect=previousAspect;
                setupPopup.DialogCanvas.renderMode=RenderMode.ScreenSpaceOverlay; setupPopup.DialogCanvas.worldCamera=null;
                target.Release(); Destroy(target); Destroy(image); Reflow(); setupPopup.RefreshLayout();
            }
        }
    }
}
