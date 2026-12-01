using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        Rect playableScreen;
        public Rect PlayableScreenRect => playableScreen;
        Canvas gameplayCanvas;
        RectTransform gameplayRoot,resourcePanel;
        TMP_Text gameplayTitle,instructions;
        public TMP_Text TemperatureLabel {get;private set;}
        int displayedTemperature=int.MinValue;

        Vector2 previousPresentation;
        Rect previousPresentationSafe;
        Vector2 previousViewport;
        Rect previousViewportSafe;
        bool previousTouch;
        // Canvas height of the portrait hint line's band, above the meters.
        const float HintBand=45;
        // Canvas distance from the top wall down to the temperature line's center.
        const float TemperatureBelowWall=44;

        void FitPresentation()
        {
            int width=view.targetTexture?view.targetTexture.width:Screen.width;
            int height=view.targetTexture?view.targetTexture.height:Screen.height;
            Rect safe=ScreenLayout.SafeArea(width,height,view.targetTexture);
            var viewport=new Vector2(width,height);
            bool touch=InputModes.TouchPrimary;
            if(previousViewport==viewport && previousViewportSafe==safe && previousTouch==touch && previousPresentation!=Vector2.zero)return;
            previousViewport=viewport;previousViewportSafe=safe;previousTouch=touch;previousPresentation=Vector2.zero;
            var metrics=ScreenLayout.Measure(width,height,safe);
            float panelHeight=metrics.wide ? 200 : 260;
            // In portrait the mouse/keyboard hint gets its own line between the playfield and the meters; touch screens have none.
            float hintBand=!metrics.wide && !touch ? HintBand : 0;
            float reserved=(panelHeight+20+hintBand)*metrics.scale;
            var boardSafe=new Rect(safe.x,safe.y+reserved,safe.width,safe.height-reserved);
            Rect field=ScreenLayout.Playfield(boardSafe);
            playableScreen=field;
            float worldPerPixel=GameplayGeometry.PlayfieldWidth/field.width;
            view.rect=new Rect(0,0,1,1);
            view.aspect=(float)width/height;
            view.orthographicSize=height*worldPerPixel*.5f;
            // The field rectangle's center is world (0, FieldCenterY).
            view.transform.position=new Vector3(-(field.center.x-width*.5f)*worldPerPixel,-(field.center.y-height*.5f)*worldPerPixel+GameplayGeometry.FieldCenterY,-25);
            view.cullingMask=~0;
            view.clearFlags=CameraClearFlags.SolidColor;
            PositionLevelSun();
            if(!gameplayCanvas)return;
            instructions.gameObject.SetActive(!touch);
            var m=ScreenLayout.Apply(gameplayCanvas,gameplayRoot,view);
            if(previousPresentation==new Vector2(m.width,m.height)&&previousPresentationSafe==safe)return;
            previousPresentation=new Vector2(m.width,m.height); previousPresentationSafe=safe;

            float halfH=m.height*.5f;
            if(m.wide)
            {
                float boardWidth=m.height*GameplayGeometry.PlayfieldAspect;
                float side=Mathf.Min(460,(m.width-boardWidth)*.5f-45);
                float x=boardWidth*.5f+side*.5f+15;
                ScreenLayout.Place(gameplayTitle.rectTransform,new Vector2(side,90),new Vector2(-x,halfH-100));
                ScreenLayout.Place(status.rectTransform,new Vector2(side,100),new Vector2(-x,100));
                ScreenLayout.Place(TemperatureLabel.rectTransform,new Vector2(side,60),new Vector2(-x,halfH-190));
                ScreenLayout.Place(instructions.rectTransform,new Vector2(side,100),new Vector2(-x,-170));
            }
            else
            {
                // The top text sits in the playfield's top band and the hint just under it, wherever the playfield lands
                // (taller screens center it in the space above the meters).
                float safeMiddle=safe.y+safe.height*.5f;
                float fieldTop=(field.yMax-safeMiddle)/m.scale,fieldBottom=(field.yMin-safeMiddle)/m.scale;
                ScreenLayout.Place(gameplayTitle.rectTransform,new Vector2(850,60),new Vector2(0,fieldTop-45));
                ScreenLayout.Place(status.rectTransform,new Vector2(850,45),new Vector2(0,fieldTop-100));
                // The temperature line sits just inside the top wall; the band above it scales with the playfield's width.
                float topWall=fieldTop-(GameplayGeometry.FieldTop-GameplayGeometry.Top)*field.width/GameplayGeometry.PlayfieldWidth/m.scale;
                ScreenLayout.Place(TemperatureLabel.rectTransform,new Vector2(850,35),new Vector2(0,topWall-TemperatureBelowWall));
                ScreenLayout.Place(instructions.rectTransform,new Vector2(850,35),new Vector2(0,fieldBottom-HintBand*.5f));
            }
            ScreenLayout.Place(resourcePanel,new Vector2(Mathf.Min(m.width-40,field.width/m.scale),panelHeight),new Vector2(0,-halfH+panelHeight*.5f+10));
            resourcePanel.localScale=Vector3.one;
            LayoutResourceChannels();
            UpdateVisualizer();
        }
        public Camera GameplayView => view;
        // For layout checks: the lowest world point of the cannon row (cannon, chambers, power-up slots), and the hint line.
        internal float CannonRowBottom
        {
            get
            {
                float low=float.MaxValue;
                foreach(var root in new[]{gun,chamberRoot})
                    if(root)foreach(var part in root.GetComponentsInChildren<SpriteRenderer>())if(part.enabled && part.sprite)low=Mathf.Min(low,part.bounds.min.y);
                return low;
            }
        }
        internal TMP_Text HintLine => instructions;
        internal TMP_Text StatusLine => status;
        internal TMP_Text TitleLine => gameplayTitle;
        internal TMP_Text TemperatureLine => TemperatureLabel;
        internal RectTransform MetersPanel => resourcePanel;
        public void SetPreviewTarget(RenderTexture target)
        {
            view.targetTexture=target; FitPresentation();
        }
        public void RenderPresentation()
        {
            Canvas.ForceUpdateCanvases(); view.Render();
        }
    }
}
