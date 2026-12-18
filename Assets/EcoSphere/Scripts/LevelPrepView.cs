using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace EcoSphere
{
    public sealed partial class LevelPrepView : MonoBehaviour
    {
        public static int SystemNumber {get=>GameServices.Session.SystemNumber;set=>GameServices.Session.SystemNumber=value;}
        public static int PlanetIndex {get=>GameServices.Session.PlanetIndex;set=>GameServices.Session.PlanetIndex=value;}
        public static int RequiredSpheres => WorldLevels.Get(SystemNumber,PlanetIndex).RequiredSpheres;
        public static bool ReturningToSystem {get=>GameServices.Session.ReturningToSystem;set=>GameServices.Session.ReturningToSystem=value;}
        static bool smokeStarted;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession()
        {

            smokeStarted = false;
        }
        public TMP_FontAsset font;
        public Sprite frame, line, arch, starfield;
        [Tooltip("Badge in the upper-right corner of a chosen sphere's tile.")]
        public Sprite selectedCheck;

        readonly List<int> collectionTypes = new List<int>();
        readonly List<WorldModifierDefinition> activeModifiers = new List<WorldModifierDefinition>();
        WorldRecord world;
        public static int[] TakeLoadout()=>GameServices.Session.TakeLoadout();
        public GameObject buttonPrefab;
        public TMP_Text Title { get; private set; }
        public Button Begin { get; private set; }
        public readonly List<int> Selected = new List<int>();
        readonly List<RectTransform> slots = new List<RectTransform>();
        readonly List<Image> tiles = new List<Image>();
        TMP_Text count;
        Transform root;
        Camera view;
        Canvas layoutCanvas;
        Vector2 previousScreen;
        Rect previousSafe;

        RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = new Vector2(.5f,.5f);
            rect.sizeDelta = size; rect.anchoredPosition = position; return rect;
        }
        TMP_Text Text(string name, Transform parent, string value, int size, Vector2 box, Vector2 pos)
        {
            var label = Rect(name,parent,box,pos).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font; label.fontSize = size; label.text = value; label.color = new Color(1,.98f,.9f);
            label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false; return label;
        }
        Image Image(string name, Transform parent, Sprite sprite, Vector2 size, Vector2 pos)
        {
            var image = Rect(name,parent,size,pos).gameObject.AddComponent<Image>();
            image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false; return image;
        }
        Image Frame(string name, Transform parent, Vector2 size, Vector2 pos)
        {
            var image = Image(name,parent,frame,size,pos); image.type = UnityEngine.UI.Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 6; image.preserveAspect = false;
            var fill = Rect("Midnight backing",image.transform,size-new Vector2(42,42),Vector2.zero).gameObject.AddComponent<Image>();
            fill.color = new Color(.015f,.035f,.065f,.94f); fill.raycastTarget = false; fill.transform.SetAsFirstSibling();
            return image;
        }
        void Start()
        {
            GameServices.Session.Phase=GamePhase.Setup;
            if (GameServices.Progress.TryOpenCompletedResults(SystemNumber, PlanetIndex))
            {
                GameServices.UI.ShowResults();
                return;
            }
            world = WorldLevels.Get(SystemNumber, PlanetIndex);
            foreach (var modifier in world.ModifierDefinitions) activeModifiers.Add(modifier);
            view = new GameObject("Prep Camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();
            view.transform.position = new Vector3(0,0,-10); view.orthographic = true;
            view.clearFlags = CameraClearFlags.SolidColor; view.backgroundColor = new Color(.01f,.02f,.04f);
            view.cullingMask = ~(1 << 30);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.48f,.5f,.6f);
            var light = new GameObject("Preview light").AddComponent<Light>(); light.type = LightType.Directional;
            light.intensity = 1.35f; light.transform.rotation = Quaternion.Euler(35,-30,0);
            var canvas = new GameObject("Level Prep Canvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)).GetComponent<Canvas>();
            layoutCanvas=canvas;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = view; canvas.planeDistance = 5;
            var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(900,1600); scaler.matchWidthOrHeight = 1;
            root = Rect("Portrait Layout",canvas.transform,new Vector2(900,1600),Vector2.zero);
            var bg = Image("Starfield",root,starfield,new Vector2(900,1600),Vector2.zero); bg.color = new Color(.6f,.65f,.8f);
            bg.transform.SetParent(canvas.transform,false);
            bg.rectTransform.anchorMin=Vector2.zero; bg.rectTransform.anchorMax=Vector2.one; bg.rectTransform.sizeDelta=Vector2.zero;
            bg.rectTransform.anchoredPosition=Vector2.zero; bg.transform.SetAsFirstSibling();
            bg.preserveAspect=false;
            var backgroundFit=bg.gameObject.AddComponent<AspectRatioFitter>();
            backgroundFit.aspectRatio=starfield.rect.width/starfield.rect.height;
            backgroundFit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;
            var system = Text("System",root,"SYSTEM "+SystemNumber.ToString("D2"),22,new Vector2(500,40),new Vector2(0,750));
            system.characterSpacing = 6;
            float offset = system.preferredWidth*.5f+68;
            Image("Left ornament",root,line,new Vector2(170,57),new Vector2(-offset,750));
            Image("Right ornament",root,line,new Vector2(170,57),new Vector2(offset,750)).transform.localScale = new Vector3(-1,1,1);
            Title = Text("Planet",root,world.displayName,44,new Vector2(760,65),new Vector2(0,700));
            Image("Arch",root,arch,new Vector2(500,167),new Vector2(0,653));
            var collection = Frame("Discovered Spheres",root,new Vector2(570,940),new Vector2(-140,120));
            BuildCollection(collection.transform);
            var loadout = Frame("Your Spheres",root,new Vector2(280,940),new Vector2(290,120));
            Text("Loadout heading",loadout.transform,"Chosen Spheres",28,new Vector2(245,60),new Vector2(0,405));
            for(int i=0;i<RequiredSpheres;i++)
            {
                float y = (RequiredSpheres-1)*90 - i*180;
                var slot = Rect("Slot "+(i+1),loadout.transform,new Vector2(140,140),new Vector2(0,y));
                var ring = slot.gameObject.AddComponent<SystemMapGraphic>(); ring.circle=true; ring.thickness=2;
                ring.color=new Color(1,.76f,.24f);
                var button=slot.gameObject.AddComponent<Button>(); button.targetGraphic=ring;
                ButtonClickSound.Attach(button);
                int index=i; button.onClick.AddListener(()=>Remove(index)); slots.Add(slot);
            }
            count=Text("Selection count",loadout.transform,"",24,new Vector2(245,60),new Vector2(0,345));
            BuildPowerupSlots(loadout.transform);
            var conditions=Frame("World Conditions",root,new Vector2(880,270),new Vector2(0,-505));
            Text("Conditions heading",conditions.transform,"World Conditions",29,new Vector2(750,45),new Vector2(0,88));
            var modifierViewport = Rect("Modifier viewport", conditions.transform, new Vector2(780,170), new Vector2(0,-30));
            modifierViewport.gameObject.AddComponent<RectMask2D>();
            modifierViewport.gameObject.AddComponent<Image>().color = Color.clear;
            var modifierContent = Rect("Modifier list", modifierViewport, new Vector2(780,170), Vector2.zero);
            modifierContent.anchorMin = modifierContent.anchorMax = new Vector2(.5f,1); modifierContent.pivot = new Vector2(.5f,1);
            var modifierScroll = conditions.gameObject.AddComponent<ScrollRect>();
            modifierScroll.viewport = modifierViewport; modifierScroll.content = modifierContent;
            modifierScroll.horizontal = false; modifierScroll.movementType = ScrollRect.MovementType.Clamped;
            for (int i=0;i<activeModifiers.Count;i++)
            {
                var modifier = activeModifiers[i];
                Modifier(modifierContent,modifier.icon,modifier.displayName,modifier.description,-50-i*82,modifier.id);
            }
            if (activeModifiers.Count == 0) Text("No modifiers",modifierContent,"No modifiers",23,new Vector2(650,50),new Vector2(0,-45));
            var back=Navigation("Back",new Vector2(-270,-738));
            back.onClick.AddListener(()=>{ReturningToSystem=true; GameServices.UI.ShowSystem();});
            Begin=Navigation("Begin",new Vector2(270,-738));
            Begin.onClick.AddListener(BeginLevel);
            UIInput.EnsureEventSystem();
            Refresh();
            Reflow();
            InitializeSetupTutorial();
            if(LaunchFlags.Has("-setupTutorialSmoke")) StartCoroutine(SetupTutorialSmoke());
            if(!smokeStarted && LaunchFlags.Has("-prepSmoke"))
            { smokeStarted=true; StartCoroutine(Smoke()); }
        }
        void Update()
        {
            if(layoutCanvas&&(previousScreen!=new Vector2(Screen.width,Screen.height)||previousSafe!=Screen.safeArea))Reflow();
        }
        // The chosen-sphere slots fill the loadout panel between its heading and the power-up row, in whichever grid
        // (1 column up to one per sphere) makes them largest.
        void LayoutChosenSlots(float width,float top,float bottom)
        {
            float height=Mathf.Max(30,top-bottom),best=0; int bestCols=1;
            for(int cols=1;cols<=Mathf.Max(1,RequiredSpheres);cols++)
            {
                int rows=Mathf.CeilToInt(RequiredSpheres/(float)cols);
                float size=Mathf.Min(MaxChosenSlot,width/cols-14,height/rows-14);
                if(size>best+.5f){best=size;bestCols=cols;}
            }
            int columns=bestCols,lines=Mathf.CeilToInt(RequiredSpheres/(float)columns);
            float cellX=width/columns,cellY=height/lines,size2=Mathf.Max(16,best),middle=(top+bottom)*.5f;
            for(int i=0;i<slots.Count;i++)
            {
                ScreenLayout.Place(slots[i],Vector2.one*size2,new Vector2((i%columns-(columns-1)*.5f)*cellX,middle+((lines-1)*.5f-i/columns)*cellY));
                var preview=slots[i].Find("Selected sphere") as RectTransform;
                if(preview)preview.sizeDelta=slots[i].sizeDelta-Vector2.one*10;
            }
        }
        const float MaxChosenSlot=150;
        const float ConditionIcon=56,ConditionTextLeft=95,ConditionTitleGap=4,ConditionRowGap=14,ConditionPadding=8,ConditionTextRight=25;
        // Each condition row stacks its name on its own line above its description, both measured at the panel's width, so a
        // description of any length pushes the next row down instead of wrapping into the name above it. The list scrolls
        // when the rows outgrow the viewport.
        RectTransform ConditionList=>(RectTransform)root.Find("World Conditions/Modifier viewport/Modifier list");
        // Measures every condition row at the given panel width; returns the rows and the list height they need.
        List<(RectTransform icon,TMP_Text title,TMP_Text description,float titleHeight,float descriptionHeight)> MeasureConditionRows(float panelWidth,bool wide,out float total)
        {
            var content=ConditionList; float textWidth=panelWidth-50-ConditionTextLeft-ConditionTextRight;
            var rows=new List<(RectTransform icon,TMP_Text title,TMP_Text description,float titleHeight,float descriptionHeight)>();
            total=ConditionPadding;
            foreach(var modifier in activeModifiers)
            {
                var title=content.Find(modifier.id).GetComponent<TMP_Text>();
                var description=content.Find(modifier.id+" description").GetComponent<TMP_Text>();
                title.fontSize=wide?20:22; description.fontSize=wide?17:19;
                float titleHeight=Mathf.Ceil(title.GetPreferredValues(title.text,textWidth,0).y);
                float descriptionHeight=Mathf.Ceil(description.GetPreferredValues(description.text,textWidth,0).y);
                rows.Add(((RectTransform)content.Find(modifier.id+" icon"),title,description,titleHeight,descriptionHeight));
                total+=Mathf.Max(ConditionIcon,titleHeight+ConditionTitleGap+descriptionHeight)+ConditionRowGap;
            }
            if(rows.Count==0)total=50;
            return rows;
        }
        // The panel height that shows every condition row without scrolling, kept between `least` and `most`.
        float ConditionsPanelHeight(float panelWidth,bool wide,float least,float most)
        {
            MeasureConditionRows(panelWidth,wide,out float total);
            return Mathf.Clamp(total+ConditionsChrome,least,Mathf.Max(least,most));
        }
        const float ConditionsChrome=90,PortraitConditionsMax=380;   // the heading and frame around the scrolling list
        void LayoutConditionRows(RectTransform content,float panelWidth,float viewportHeight,bool wide)
        {
            float width=panelWidth-50,textWidth=width-ConditionTextLeft-ConditionTextRight,textX=-width*.5f+ConditionTextLeft+textWidth*.5f;
            var rows=MeasureConditionRows(panelWidth,wide,out float total);
            content.sizeDelta=new Vector2(width,Mathf.Max(viewportHeight,total));
            content.anchoredPosition=Vector2.zero;
            if(rows.Count==0){ScreenLayout.Place((RectTransform)content.Find("No modifiers"),new Vector2(width-20,50),Vector2.zero);return;}
            float top=content.sizeDelta.y*.5f-ConditionPadding;   // children are centred on the list, which hangs from the viewport's top
            foreach(var row in rows)
            {
                float rowHeight=Mathf.Max(ConditionIcon,row.titleHeight+ConditionTitleGap+row.descriptionHeight);
                ScreenLayout.Place(row.icon,Vector2.one*ConditionIcon,new Vector2(-width*.5f+15+ConditionIcon*.5f,top-rowHeight*.5f));
                ScreenLayout.Place(row.title.rectTransform,new Vector2(textWidth,row.titleHeight),new Vector2(textX,top-row.titleHeight*.5f));
                float descriptionTop=top-row.titleHeight-ConditionTitleGap;
                ScreenLayout.Place(row.description.rectTransform,new Vector2(textWidth,row.descriptionHeight),new Vector2(textX,descriptionTop-row.descriptionHeight*.5f));
                top-=rowHeight+ConditionRowGap;
            }
        }
        // Checks: no condition's name shares any height with its description, and each description fits its own box.
        internal void ExpectConditionRowsSeparate()
        {
            var content=ConditionList;
            foreach(var modifier in activeModifiers)
            {
                var title=(RectTransform)content.Find(modifier.id); var description=content.Find(modifier.id+" description").GetComponent<TMP_Text>();
                var text=description.rectTransform;
                float titleBottom=title.anchoredPosition.y-title.sizeDelta.y*.5f,descriptionTop=text.anchoredPosition.y+text.sizeDelta.y*.5f;
                description.ForceMeshUpdate();
                if(titleBottom<descriptionTop-.5f||description.isTextOverflowing||description.textBounds.max.y>text.rect.yMax+.5f)
                    throw new System.Exception("Prep condition rows: "+modifier.id+" name overlaps its description");
            }
        }
        public void Reflow()
        {
            previousScreen=new Vector2(Screen.width,Screen.height); previousSafe=Screen.safeArea;
            var m=ScreenLayout.Apply(layoutCanvas,(RectTransform)root,view);
            RectTransform Child(string name)=>(RectTransform)root.Find(name);
            void Move(string name,Vector2 size,Vector2 position)=>ScreenLayout.Place(Child(name),size,position);
            Move("System",new Vector2(500,40),new Vector2(0,m.height*.5f-50));
            Move("Planet",new Vector2(760,65),new Vector2(0,m.height*.5f-100));
            Move("Arch",new Vector2(500,167),new Vector2(0,m.height*.5f-147));
            var system=Child("System").GetComponent<TMP_Text>();
            float ornamentOffset=system.preferredWidth*.5f+68;
            Move("Left ornament",new Vector2(170,57),new Vector2(-ornamentOffset,m.height*.5f-50));
            Move("Right ornament",new Vector2(170,57),new Vector2(ornamentOffset,m.height*.5f-50));
            float rightWidth=m.wide?Mathf.Clamp(m.width*.32f,440,620):Mathf.Min(340,m.width*.31f);
            float conditionWidth=m.wide?rightWidth:m.width-20;
            // Portrait: the conditions panel spans the bottom and grows (to a cap) with its rows, lifting the panels above it.
            float portraitConditions=m.wide?0:ConditionsPanelHeight(conditionWidth,false,270,PortraitConditionsMax);
            float top=m.height*.5f-210,bottom=-m.height*.5f+(m.wide?135:170+portraitConditions);
            float panelHeight=top-bottom;
            float leftWidth=m.width-rightWidth-50;
            float rightX=m.width*.5f-20-rightWidth*.5f,leftX=-m.width*.5f+20+leftWidth*.5f;
            Move("Discovered Spheres",new Vector2(leftWidth,panelHeight),new Vector2(leftX,(top+bottom)*.5f));
            // Landscape: the conditions panel shares the right column with the loadout, taking between 40% and half of it.
            float conditionsHeight=m.wide?ConditionsPanelHeight(conditionWidth,true,panelHeight*.4f-12,panelHeight*.5f-12):portraitConditions;
            float loadoutHeight=m.wide?panelHeight-conditionsHeight-12:panelHeight;
            Move("Your Spheres",new Vector2(rightWidth,loadoutHeight),new Vector2(rightX,top-loadoutHeight*.5f));
            Move("World Conditions",new Vector2(conditionWidth,conditionsHeight),
                m.wide?new Vector2(rightX,bottom+conditionsHeight*.5f):new Vector2(0,-m.height*.5f+160+conditionsHeight*.5f));
            var collection=Child("Discovered Spheres"); var loadout=Child("Your Spheres"); var conditions=Child("World Conditions");
            void In(Transform parent,string name,Vector2 size,Vector2 pos)=>ScreenLayout.Place((RectTransform)parent.Find(name),size,pos);
            In(collection,"Midnight backing",new Vector2(leftWidth-42,panelHeight-42),Vector2.zero);
            LayoutCollectionHeader(collection,leftWidth,panelHeight*.5f-65);
            LayoutCategoryTabs(leftWidth-65,panelHeight*.5f-125);
            float viewportHeight=panelHeight-230;
            In(collection,"Collection viewport",new Vector2(leftWidth-65,viewportHeight),new Vector2(0,-65));
            var content=ActiveList;
            float listHeight=LayoutCollectionTiles(content,leftWidth-65);   // described rows, one or two columns (LevelPrepTiles)
            // Keep the player's scroll position across relayouts (selecting a sphere relays out); only clamp it to the new bounds.
            content.sizeDelta=new Vector2(leftWidth-65,Mathf.Max(viewportHeight,listHeight+110));
            content.anchoredPosition=new Vector2(0,Mathf.Clamp(content.anchoredPosition.y,0,Mathf.Max(0,content.sizeDelta.y-viewportHeight)));
            // Under the last row, measured from the list's top like the tiles.
            var note=(RectTransform)content.Find("Collection note"); note.anchorMin=note.anchorMax=new Vector2(.5f,1);
            note.sizeDelta=new Vector2(leftWidth-90,80); note.anchoredPosition=new Vector2(0,-listHeight-45);
            In(loadout,"Midnight backing",new Vector2(rightWidth-42,loadoutHeight-42),Vector2.zero);
            In(loadout,"Loadout heading",new Vector2(rightWidth-35,60),new Vector2(0,loadoutHeight*.5f-55));
            // The count sits under the heading so it reads as the sphere count, not the power-ups'.
            In(loadout,"Selection count",new Vector2(rightWidth-35,30),new Vector2(0,loadoutHeight*.5f-92));
            float sphereBottom=LayoutPowerupSlots(loadout,rightWidth,loadoutHeight,m.wide);
            LayoutChosenSlots(rightWidth-45,loadoutHeight*.5f-112,sphereBottom);
            In(conditions,"Midnight backing",new Vector2(conditionWidth-42,conditionsHeight-42),Vector2.zero);
            In(conditions,"Conditions heading",new Vector2((m.wide?rightWidth:m.width)-60,40),new Vector2(0,conditionsHeight*.5f-40));
            var modifierViewport=(RectTransform)conditions.Find("Modifier viewport");
            // Between the heading and the frame's lower border, so a scrolled row is clipped inside the frame rather than on it.
            ScreenLayout.Place(modifierViewport,new Vector2(conditionWidth-50,Mathf.Max(40,conditionsHeight-ConditionsChrome)),new Vector2(0,-20));
            LayoutConditionRows((RectTransform)modifierViewport.Find("Modifier list"),conditionWidth,modifierViewport.sizeDelta.y,m.wide);
            Move("Back",new Vector2(360,120),new Vector2(-m.width*.5f+180,-m.height*.5f+62));
            Move("Begin",new Vector2(360,120),new Vector2(m.width*.5f-180,-m.height*.5f+62));
        }
        void BuildCollection(Transform panel)
        {
            var viewport=Rect("Collection viewport",panel,new Vector2(510,755),new Vector2(-6,-22));
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit=viewport.gameObject.AddComponent<Image>(); hit.color=Color.clear;
            var content=Rect("Sphere list",viewport,new Vector2(510,755),Vector2.zero); sphereList=content;
            content.anchorMin=content.anchorMax=new Vector2(.5f,1); content.pivot=new Vector2(.5f,1);
            var scroll=panel.gameObject.AddComponent<ScrollRect>(); scroll.viewport=viewport; scroll.content=content;
            scroll.horizontal=false; scroll.vertical=true; scroll.movementType=ScrollRect.MovementType.Clamped;
            foreach (var sphere in SphereCatalog.Current.spheres)
                if (sphere.AmmoEligible && GameServices.Progress.IsSphereAvailable(sphere.id)) collectionTypes.Add(sphere.id);
            // The shared player-facing order: alphabetical by name.
            collectionTypes.Sort(SphereCatalog.Current.CompareForDisplay);
            for(int i=0;i<collectionTypes.Count;i++)
            {
                int type = collectionTypes[i];
                var definition = SphereCatalog.Current.Get(type);
                var tile=Frame(definition.displayName,content,new Vector2(245,260),new Vector2(i==0?-128:128,-145));
                tile.rectTransform.anchorMin=tile.rectTransform.anchorMax=new Vector2(.5f,1);
                tile.color=new Color(1,1,1,.35f); tiles.Add(tile);
                var preview=Rect("Rotating sphere",tile.transform,new Vector2(185,185),new Vector2(0,20));
                Preview(preview,type);
                Text("Name",tile.transform,definition.displayName,27,new Vector2(210,50),new Vector2(0,-85));
                DescribeTile(tile.transform,definition.description,SphereCatalog.Current.ContributionLine(definition));   // beside the sphere, with its elements (LevelPrepTiles)
                tile.raycastTarget=true; var button=tile.gameObject.AddComponent<Button>(); button.targetGraphic=tile;
                ButtonClickSound.Attach(button);
                button.transition=Selectable.Transition.None;
                button.onClick.AddListener(()=>ToggleSphere(type));
                RecipeCircles.Create(preview,14,5,8).Show(GameServices.Profile.Active,definition);   // beside the sphere: gold from its top, red at its bottom
                var check=Image("Selected check",tile.transform,selectedCheck,new Vector2(56,56),Vector2.zero);
                check.gameObject.SetActive(false);   // placed in Reflow: just inside the upper-right corner
            }
            var note=Text("Collection note",content,"More spheres await discovery",22,new Vector2(480,80),new Vector2(0, -Mathf.CeilToInt(collectionTypes.Count / 2f) * 275 - 90));
            note.rectTransform.anchorMin=note.rectTransform.anchorMax=new Vector2(.5f,1);
            note.color=new Color(.6f,.66f,.74f);
            BuildPowerupCollection(viewport);
            BuildCategoryTabs(panel);
            ApplyCategoryFilter();
        }
        void Preview(RectTransform parent,int type)
        {
            var raw=parent.gameObject.AddComponent<RawImage>(); raw.raycastTarget=false;
            var preview=parent.gameObject.AddComponent<SpherePreview>();
            preview.definition=SphereCatalog.Current.Get(type);
        }
        void Modifier(Transform parent,Sprite icon,string heading,string detail,float y,string key)
        {
            Image(key+" icon",parent,icon,new Vector2(70,70),new Vector2(-355,y));
            var title=Text(key,parent,heading,24,new Vector2(650,32),new Vector2(30,y+17)); title.alignment=TextAlignmentOptions.TopLeft;
            var description=Text(key+" description",parent,detail,21,new Vector2(650,32),new Vector2(30,y-17));
            description.alignment=TextAlignmentOptions.TopLeft; description.color=new Color(.78f,.81f,.86f);
        }
        Button Navigation(string title,Vector2 position)
        {
            var go=Instantiate(buttonPrefab,root); go.name=title;
            var rect=go.GetComponent<RectTransform>(); rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f); rect.anchoredPosition=position;
            go.GetComponent<CelestialButton>().label.text=title; return go.GetComponent<Button>();
        }
        // Clicking a tile chooses the sphere, or removes it if it is already chosen.
        public void ToggleSphere(int type)
        {
            if(SetupInputBlocked)return;
            int index=Selected.IndexOf(type);
            if(index>=0)Remove(index);else AddSphere(type);
        }
        // Checks: chooses `preferred` first, then fills any further slots the world asks for from the collection in order, so a
        // check never depends on how many spheres its generated world happens to require.
        internal void ChooseForTest(params int[] preferred)
        {
            foreach(int id in preferred)AddSphere(id);
            foreach(int id in collectionTypes){if(Selected.Count>=RequiredSpheres)break;AddSphere(id);}
        }
        public void AddSphere(int type)
        {
            if(SetupInputBlocked)return;
            if(!collectionTypes.Contains(type)||Selected.Contains(type)||Selected.Count>=RequiredSpheres)return;
            Selected.Add(type); Refresh();
        }
        void BeginLevel()
        {
            if(SetupInputBlocked && !CanBeginDuringTutorial)return;
            if(!Begin.interactable || Selected.Count!=RequiredSpheres)return;
            if (GameServices.Progress.TryOpenCompletedResults(SystemNumber, PlanetIndex))
            {
                GameServices.UI.ShowResults();
                return;
            }
            string scene=world.GameplayScene;
            if(!string.IsNullOrEmpty(scene)) { FinishBeginTutorial(); GameServices.Session.PrepareLoadout(Selected.ToArray(),assignedPowerups); GameServices.UI.Play(scene); }
        }
        public void Remove(int index)
        {
            if(SetupInputBlocked)return;
            if(index<0||index>=Selected.Count)return;
            Selected.RemoveAt(index); Refresh();
        }
        void Refresh()
        {
            for(int i=0;i<slots.Count;i++)
            {
                var old=slots[i].Find("Selected sphere");
                if(old){old.gameObject.SetActive(false);old.SetParent(null,false);Destroy(old.gameObject);}
                if(i<Selected.Count) Preview(Rect("Selected sphere",slots[i],slots[i].sizeDelta-Vector2.one*10,Vector2.zero),Selected[i]);
            }
            for(int i=0;i<tiles.Count;i++)
            {
                bool chosen=Selected.Contains(collectionTypes[i]);
                tiles[i].color=new Color(1,1,1,chosen?1:.35f);
                tiles[i].transform.Find("Selected check").gameObject.SetActive(chosen);
            }
            RefreshPowerups();
            count.text=Selected.Count+" / "+RequiredSpheres+" selected";
            Begin.interactable=Selected.Count==RequiredSpheres&&!string.IsNullOrWhiteSpace(world.GameplayScene);
            if(layoutCanvas)Reflow();
            UpdateSetupTutorial();
        }
        IEnumerator Smoke()
        {
            DismissSetupTutorialForSmoke();
            yield return new WaitForSeconds(1);
            var animated=FindAnyObjectByType<SpherePreview>();
            Quaternion initial=animated.SurfaceRotation;
            yield return new WaitForSeconds(.3f);
            if(Quaternion.Angle(initial,animated.SurfaceRotation)<1)throw new System.Exception("Sphere surface must rotate");
            if(Title.text!=WorldLevels.Name(SystemNumber,PlanetIndex)||Begin.interactable)throw new System.Exception("Prep initial state");
            AddSphere(SphereIds.Fire); AddSphere(SphereIds.Fire); AddSphere(SphereIds.Void);
            if(Selected.Count!=2||Begin.interactable!=(RequiredSpheres==2))throw new System.Exception("Prep selection");
            Remove(0); if(Selected.Count!=1||Selected[0]!=SphereIds.Void)throw new System.Exception("Prep removal");
            AddSphere(SphereIds.Fire); yield return new WaitForSeconds(.4f);
            // Portrait keeps its original file name; landscape is captured beside it.
            foreach(var size in new[]{new Vector2Int(900,1600),new Vector2Int(1600,900)})
            {
                var target=new RenderTexture(size.x,size.y,24); view.targetTexture=target; view.aspect=(float)size.x/size.y;
                Reflow();
                yield return null;
                yield return null;
                Canvas.ForceUpdateCanvases();
                foreach(var label in FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))label.ForceMeshUpdate();
                Canvas.ForceUpdateCanvases();
                ExpectConditionRowsSeparate();
                foreach(var preview in FindObjectsByType<SpherePreview>(FindObjectsSortMode.None))if(preview.PreviewCamera)preview.PreviewCamera.Render();
                view.Render(); RenderTexture.active=target;
                var image=new Texture2D(size.x,size.y,TextureFormat.RGB24,false); image.ReadPixels(new Rect(0,0,size.x,size.y),0,0); image.Apply();
                string file=size.x<size.y?"LevelPrep-preview.png":"LevelPrep-preview-wide.png";
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath,"../Logs/"+file),image.EncodeToPNG());
                RenderTexture.active=null; view.targetTexture=null; view.ResetAspect(); target.Release(); Destroy(target); Destroy(image);
            }
            Reflow();
            Debug.Log("ECOSPHERE_PREP_SMOKE_PASSED: titles, unique selection, slot compaction, Begin gating and separate condition names.");
            new GameObject("Prep navigation checks").AddComponent<PrepNavigationSmoke>();
        }
    }
}
