using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace EcoSphere
{
    // Shared by the gameplay smokes that need hand-built boards and real pointer shots (erosion, freed spheres…).
    public sealed partial class EcoSpherePrototype
    {
        // Replaces the board with exactly these cells. Infested cells are hazards for the rules only (no alien art).
        internal void SetTestBoard(string label,params (int x,int y,int type,bool infested)[] cells)
        {
            foreach(var model in visuals.Values)Destroy(model);visuals.Clear();board.Cells.Clear();
            foreach(var alien in aliens.Values)Destroy(alien);aliens.Clear();board.Infested.Clear();ClearSmogForTest();ClearIceForTest();
            foreach(var c in cells)
            {
                var cell=new Vector2Int(c.x,c.y);board.Cells.Add(cell,c.type);visuals.Add(cell,MakeSphere(label+" "+cell,c.type,cluster,BoardRules.Position(cell)));
                if(c.infested)board.Infested.Add(cell);
            }
            RefreshFreedGlows();
        }

        // Loads `type`, aims at a board cell and fires through real Input System mouse events (rotation held at 0).
        internal IEnumerator RealShot(int type,Vector2Int aimCell)=>RealShotAt(type,()=>visuals[aimCell].transform.position);
        // The same, aimed at any world point (e.g. the core), read once the cannon is ready.
        internal IEnumerator RealShotAt(int type,Func<Vector3> aimPoint)
        {
            yield return AimRealShotAt(type,aimPoint);
            yield return ClickToFire();
            while(projectile)yield return null;
        }
        Vector2 testPointer;
        // Loads `type` and points the real mouse at a board cell (the aim guide updates); ClickToFire then shoots.
        internal IEnumerator AimRealShot(int type,Vector2Int aimCell)=>AimRealShotAt(type,()=>visuals[aimCell].transform.position);
        internal IEnumerator AimRealShotAt(int type,Func<Vector3> aimPoint)
        {
            var mouse=TestMouse();
            while(!ready || projectile || armBusy)yield return null;
            rotationDegrees=0;
            if(loaded)Destroy(loaded);loadedType=type;loaded=MakeSphere("Loaded "+Definition(type).displayName,type,gun,LoadedLocal);
            yield return null;
            testPointer=view.WorldToScreenPoint(aimPoint());
            InputSystem.QueueStateEvent(mouse,new MouseState{position=testPointer});yield return null;yield return null;
        }
        // Renders the gameplay view (900x1600) to Logs/<file> for visual review, with the level popup when it is open (an overlay,
        // drawn through the gameplay camera for the render).
        internal void CaptureGameplay(string file)
        {
            var dialog=LevelPopupOpen ? levelPopup.DialogCanvas : null;
            if(dialog){dialog.renderMode=RenderMode.ScreenSpaceCamera;dialog.worldCamera=view;dialog.planeDistance=1;}
            var target=new RenderTexture(900,1600,24);target.Create();SetPreviewTarget(target);
            if(dialog)levelPopup.RefreshLayout(view);
            RenderPresentation();
            var old=RenderTexture.active;RenderTexture.active=target;
            var pixels=new Texture2D(900,1600,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,900,1600),0,0);pixels.Apply();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath,"../Logs/"+file),pixels.EncodeToPNG());
            RenderTexture.active=old;SetPreviewTarget(null);target.Release();Destroy(target);Destroy(pixels);
            if(dialog){dialog.renderMode=RenderMode.ScreenSpaceOverlay;dialog.worldCamera=null;levelPopup.RefreshLayout();}
        }
        // The level is lost as a sphere reaching the edge would lose it.
        internal void FailForTest()=>FailLevel("CREATION FAILED · NO REWARDS · R TO RESTART");
        // The level popup is open in the middle of the screen with these buttons, Retry-style on the left.
        internal void ExpectCentredPopup(string message,string left,string right,string label)
        {
            void Expect(bool value,string text){if(!value)throw new System.Exception(label+": "+text);}
            var popup=levelPopup;
            Expect(LevelPopupOpen && popup.Message==message,"the popup says \""+message+"\"");
            Canvas.ForceUpdateCanvases();
            Vector2 box=RectTransformUtility.WorldToScreenPoint(null,popup.Box.position);
            Expect(Mathf.Abs(box.x-Screen.width*.5f)<2 && Mathf.Abs(box.y-Screen.height*.5f)<2,"it is centred on the screen ("+box+" on "+Screen.width+"x"+Screen.height+")");
            Expect(popup.CancelButton.GetComponent<CelestialButton>().label.text==left && popup.ContinueButton.GetComponent<CelestialButton>().label.text==right,"its buttons read "+left+" and "+right);
            Expect(popup.CancelButton.transform.position.x<popup.ContinueButton.transform.position.x && popup.CancelButton.transform.position.y<popup.Box.position.y,
                left+" on the left, "+right+" on the right, along the bottom");
        }
        internal IEnumerator ClickToFire()
        {
            var mouse=TestMouse();
            InputSystem.QueueStateEvent(mouse,new MouseState{position=testPointer,buttons=1});yield return null;yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState{position=testPointer});yield return null;
            if(ready)throw new Exception("Test shot: a real click did not fire");
        }
        static Mouse TestMouse()
        {
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            return Mouse.current ?? InputSystem.AddDevice<Mouse>();
        }
    }
}
