using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace EcoSphere
{
    // Which list setup's collection panel shows: owned spheres (the default) or stored power-ups.
    public enum SetupCollectionView { Spheres, Powerups }

    // The collection panel's two lists share one panel, one set of category tabs and one filter. The View button in its upper
    // left switches between them: spheres are filtered by SphereCategory (only categories the player owns), power-ups by
    // PowerupCategory (All, Ammo, Gear, Events).
    public sealed partial class LevelPrepView
    {
        sealed class CategoryTab
        {
            public int? key;   // the category's enum value in the current view; null = All
            public SphereCategory? category => key.HasValue ? (SphereCategory?)key.Value : null;
            public PowerupCategory? powerupCategory => key.HasValue ? (PowerupCategory?)key.Value : null;
            public Image image;
            public TMP_Text label;
            public RectTransform underline;
            public RectTransform light;
        }
        // The shared button keeps its own proportions and is scaled down as a whole (its art doesn't resize cleanly).
        const float ViewToggleScale=.5f,ViewToggleFontSize=36;
        const string SpheresHeading = "Discovered Spheres", PowerupsHeading = "Powerups", ViewPowerupsLabel = "View Powerups", ViewSpheresLabel = "View Spheres";
        readonly List<CategoryTab> categoryTabs=new List<CategoryTab>();
        readonly List<int> visibleTileIndices=new List<int>();
        RectTransform categoryViewport,categoryContent,sphereList;
        ScrollRect categoryScroll,collectionScroll;
        Button previousCategoryPage,nextCategoryPage;
        TMP_Text collectionHeading,viewToggleLabel;
        int? selectedKey;
        public SetupCollectionView CollectionView {get;private set;}
        public Button ViewToggle {get;private set;}
        public TMP_Text CollectionHeading=>collectionHeading;
        public SphereCategory? SelectedCategory => CollectionView==SetupCollectionView.Spheres && selectedKey.HasValue ? (SphereCategory?)selectedKey.Value : null; // null = All
        public PowerupCategory? SelectedPowerupCategory => CollectionView==SetupCollectionView.Powerups && selectedKey.HasValue ? (PowerupCategory?)selectedKey.Value : null;
        // The tiles and list the panel currently shows.
        List<Image> ActiveTiles => CollectionView==SetupCollectionView.Spheres ? tiles : powerupTiles;
        RectTransform ActiveList => CollectionView==SetupCollectionView.Spheres ? sphereList : powerupList;
        int CategoryKey(int index) => CollectionView==SetupCollectionView.Spheres ? (int)SphereCatalog.Current.Get(collectionTypes[index]).category
            : (int)PowerupCatalog.Current.Get(powerupIds[index]).category;
        // The tabs of a view, in enum order after All: spheres show only categories the player owns; power-ups show every category.
        List<int> CategoryKeys(SetupCollectionView view)
        {
            var keys=new List<int>();
            if(view==SetupCollectionView.Spheres)
            {
                var owned=new HashSet<SphereCategory>();
                foreach(int type in collectionTypes)owned.Add(SphereCatalog.Current.Get(type).category);
                foreach(SphereCategory category in Enum.GetValues(typeof(SphereCategory)))if(owned.Contains(category))keys.Add((int)category);
            }
            else foreach(PowerupCategory category in Enum.GetValues(typeof(PowerupCategory)))keys.Add((int)category);
            return keys;
        }
        string CategoryTitle(int? key) => !key.HasValue ? "All" : CollectionView==SetupCollectionView.Spheres ? ((SphereCategory)key.Value).ToString() : ((PowerupCategory)key.Value).ToString();

        void BuildCategoryTabs(Transform panel)
        {
            collectionScroll=panel.GetComponent<ScrollRect>();
            collectionHeading=panel.Find("Collection heading").GetComponent<TMP_Text>();
            // The shared button (as Back and Begin), at a smaller size.
            var toggle=Instantiate(buttonPrefab,panel);toggle.name="View toggle";toggle.transform.localScale=Vector3.one*ViewToggleScale;
            viewToggleLabel=toggle.GetComponent<CelestialButton>().label;viewToggleLabel.text=ViewPowerupsLabel;viewToggleLabel.fontSize=ViewToggleFontSize;
            ViewToggle=toggle.GetComponent<Button>();
            if(GameServices.Profile.HasNewPowerups)AddNewDot((RectTransform)toggle.transform);
            ViewToggle.onClick.AddListener(()=>ShowCollection(CollectionView==SetupCollectionView.Spheres ? SetupCollectionView.Powerups : SetupCollectionView.Spheres));
            categoryViewport=Rect("Category tabs",panel,new Vector2(500,58),Vector2.zero);
            categoryViewport.gameObject.AddComponent<RectMask2D>();
            categoryViewport.gameObject.AddComponent<Image>().color=Color.clear;
            categoryContent=Rect("Tab list",categoryViewport,new Vector2(500,58),Vector2.zero);
            categoryContent.anchorMin=categoryContent.anchorMax=categoryContent.pivot=new Vector2(0,.5f);
            categoryScroll=categoryViewport.gameObject.AddComponent<ScrollRect>();
            categoryScroll.viewport=categoryViewport;categoryScroll.content=categoryContent;
            categoryScroll.horizontal=true;categoryScroll.vertical=false;categoryScroll.movementType=ScrollRect.MovementType.Clamped;
            categoryScroll.scrollSensitivity=24;
            previousCategoryPage=CategoryArrow(panel,"Previous categories","<",-.55f);
            nextCategoryPage=CategoryArrow(panel,"More categories",">",.55f);
            categoryScroll.onValueChanged.AddListener(_=>UpdateCategoryArrows());
            RebuildCategoryTabs();
        }
        void RebuildCategoryTabs()
        {
            foreach(var tab in categoryTabs){tab.image.gameObject.SetActive(false);tab.image.transform.SetParent(null,false);Destroy(tab.image.gameObject);}
            categoryTabs.Clear();
            AddCategoryTab(null);
            foreach(int key in CategoryKeys(CollectionView))AddCategoryTab(key);
        }
        // Switches the panel's list. Each view opens on All, scrolled to the top.
        public void ShowCollection(SetupCollectionView view)
        {
            if(SetupInputBlocked || view==CollectionView)return;
            CollectionView=view;selectedKey=null;NoteCollectionShown(view);
            sphereList.gameObject.SetActive(view==SetupCollectionView.Spheres);powerupList.gameObject.SetActive(view==SetupCollectionView.Powerups);
            collectionScroll.StopMovement();collectionScroll.content=ActiveList;ActiveList.anchoredPosition=Vector2.zero;
            collectionHeading.text=view==SetupCollectionView.Spheres ? SpheresHeading : PowerupsHeading;
            viewToggleLabel.text=view==SetupCollectionView.Spheres ? ViewPowerupsLabel : ViewSpheresLabel;
            RebuildCategoryTabs();ApplyCategoryFilter();Refresh();
        }
        Button CategoryArrow(Transform panel,string name,string glyph,float offset)
        {
            var label=Text(name,panel,glyph,30,new Vector2(32,54),Vector2.zero);label.raycastTarget=true;
            var button=label.gameObject.AddComponent<Button>();button.targetGraphic=label;ButtonClickSound.Attach(button);
            button.onClick.AddListener(()=>
            {
                if(SetupInputBlocked)return;
                categoryScroll.StopMovement();categoryScroll.horizontalNormalizedPosition=Mathf.Clamp01(categoryScroll.horizontalNormalizedPosition+offset);
                UpdateCategoryArrows();
            });
            return button;
        }
        void UpdateCategoryArrows()
        {
            if(!previousCategoryPage || !nextCategoryPage)return;
            float position=categoryScroll.horizontalNormalizedPosition;
            previousCategoryPage.interactable=position>.001f;
            nextCategoryPage.interactable=position<.999f;
        }
        void AddCategoryTab(int? key)
        {
            string title=CategoryTitle(key);
            var image=Frame(title+" tab",categoryContent,new Vector2(120,54),Vector2.zero);
            image.raycastTarget=true;
            var label=Text("Label",image.transform,title,22,new Vector2(100,42),Vector2.zero);
            var light=Rect("Selected light",image.transform,new Vector2(26,26),Vector2.zero);
            light.gameObject.AddComponent<TabSelectionLight>().raycastTarget=false;
            var underline=Rect("Selected underline",image.transform,new Vector2(92,3),new Vector2(0,-22));
            var line=underline.gameObject.AddComponent<Image>();line.color=new Color(1,.78f,.33f);line.raycastTarget=false;
            var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;
            ButtonClickSound.Attach(button);button.onClick.AddListener(()=>SelectTab(key));
            categoryTabs.Add(new CategoryTab{key=key,image=image,label=label,underline=underline,light=light});
        }
        public void SelectCategory(SphereCategory? category)
        {
            if(CollectionView==SetupCollectionView.Spheres)SelectTab(category.HasValue ? (int?)category.Value : null);
        }
        public void SelectPowerupCategory(PowerupCategory? category)
        {
            if(CollectionView==SetupCollectionView.Powerups)SelectTab(category.HasValue ? (int?)category.Value : null);
        }
        void SelectTab(int? key)
        {
            if(SetupInputBlocked || !categoryTabs.Exists(tab=>tab.key==key))return;
            selectedKey=key;ApplyCategoryFilter();
            // A new category shows a different list, so it starts at the top.
            ActiveList.anchoredPosition=Vector2.zero;
            Reflow();
        }
        void ApplyCategoryFilter()
        {
            visibleTileIndices.Clear();
            var active=ActiveTiles;
            for(int i=0;i<active.Count;i++)
            {
                bool visible=!selectedKey.HasValue || CategoryKey(i)==selectedKey.Value;
                active[i].gameObject.SetActive(visible);if(visible)visibleTileIndices.Add(i);
            }
            foreach(var tab in categoryTabs)
            {
                bool selected=tab.key==selectedKey;
                tab.image.color=selected ? new Color(1,.8f,.4f,1) : new Color(.38f,.39f,.41f,.35f);
                tab.label.color=selected ? new Color(1,.92f,.7f) : new Color(.48f,.49f,.51f);
                tab.underline.gameObject.SetActive(selected);
                tab.light.gameObject.SetActive(selected);
            }
        }
        // The View button sits in the panel's upper left; the heading centres in the space to its right.
        void LayoutCollectionHeader(RectTransform panel,float width,float y)
        {
            var toggle=ViewToggle.GetComponent<RectTransform>();
            float toggleWidth=toggle.sizeDelta.x*ViewToggleScale,left=-width*.5f+28;
            toggle.anchorMin=toggle.anchorMax=new Vector2(.5f,.5f);toggle.anchoredPosition=new Vector2(left+toggleWidth*.5f,y);
            float headingLeft=left+toggleWidth+10,headingRight=width*.5f-25;
            ScreenLayout.Place(collectionHeading.rectTransform,new Vector2(headingRight-headingLeft,60),new Vector2((headingLeft+headingRight)*.5f,y));
            collectionHeading.enableAutoSizing=true;collectionHeading.fontSizeMin=18;collectionHeading.fontSizeMax=29;
        }
        void LayoutCategoryTabs(float width,float y)
        {
            float x=0;
            foreach(var tab in categoryTabs)
            {
                float tabWidth=Mathf.Max(70,tab.label.preferredWidth+50);
                var rect=tab.image.rectTransform;rect.anchorMin=rect.anchorMax=new Vector2(0,.5f);
                rect.sizeDelta=new Vector2(tabWidth,54);rect.anchoredPosition=new Vector2(x+tabWidth*.5f,0);
                ((RectTransform)rect.Find("Midnight backing")).sizeDelta=rect.sizeDelta-new Vector2(22,18);
                tab.label.rectTransform.sizeDelta=new Vector2(tabWidth-36,42);
                tab.label.rectTransform.anchoredPosition=new Vector2(8,0);
                tab.light.anchoredPosition=new Vector2(8-tab.label.preferredWidth*.5f-14,0);
                tab.underline.sizeDelta=new Vector2(tabWidth-22,3);
                x+=tabWidth+8;
            }
            bool overflow=x-8>width;
            float viewportWidth=overflow ? width-64 : width;
            ScreenLayout.Place(categoryViewport,new Vector2(viewportWidth,58),new Vector2(0,y));
            categoryContent.sizeDelta=new Vector2(Mathf.Max(viewportWidth,x-8),58);
            previousCategoryPage.gameObject.SetActive(overflow);nextCategoryPage.gameObject.SetActive(overflow);
            ScreenLayout.Place(previousCategoryPage.GetComponent<RectTransform>(),new Vector2(32,54),new Vector2(-width*.5f+16,y));
            ScreenLayout.Place(nextCategoryPage.GetComponent<RectTransform>(),new Vector2(32,54),new Vector2(width*.5f-16,y));
            if(!overflow)categoryScroll.horizontalNormalizedPosition=0;
            UpdateCategoryArrows();
        }
    }
}
