using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace EcoSphere
{
    // Which list setup's collection panel shows: owned spheres (the default) or stored power-ups.
    public enum SetupCollectionView { Spheres, Powerups }

    // The collection panel's two lists share one panel, one set of category tabs and one filter. Its header is two tabs, Spheres on
    // the left and Powerups on the right, that switch between them: spheres are filtered by SphereCategory (only categories the
    // player owns), power-ups by PowerupCategory (All, Ammo, Gear, Events).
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
        const float ViewTabHeight=62,ViewTabGap=12;
        const int ViewTabFontSize=28;
        static readonly (SetupCollectionView view,string title)[] ViewTabTitles={(SetupCollectionView.Spheres,"Spheres"),(SetupCollectionView.Powerups,"Powerups")};
        readonly Dictionary<SetupCollectionView,CategoryTab> viewTabs=new Dictionary<SetupCollectionView,CategoryTab>();
        readonly List<CategoryTab> categoryTabs=new List<CategoryTab>();
        readonly List<int> visibleTileIndices=new List<int>();
        RectTransform categoryViewport,categoryContent,sphereList;
        ScrollRect categoryScroll,collectionScroll;
        Button previousCategoryPage,nextCategoryPage;
        RectTransform collectionPanel;
        int? selectedKey;
        public SetupCollectionView CollectionView {get;private set;}
        // The header tab that shows a list.
        public Button ViewTab(SetupCollectionView view)=>viewTabs[view].image.GetComponent<Button>();
        internal RectTransform CollectionPanel=>collectionPanel;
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
            collectionScroll=panel.GetComponent<ScrollRect>();collectionPanel=(RectTransform)panel;
            // The tabs are the panel's header, in place of a heading.
            panel.Find("Collection heading").gameObject.SetActive(false);
            foreach(var (view,title) in ViewTabTitles)viewTabs[view]=TabButton(title+" view tab",panel,title,ViewTabFontSize,()=>ShowCollection(view));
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
            BuildNewMarks();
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
            CollectionView=view;selectedKey=null;
            sphereList.gameObject.SetActive(view==SetupCollectionView.Spheres);powerupList.gameObject.SetActive(view==SetupCollectionView.Powerups);
            collectionScroll.StopMovement();collectionScroll.content=ActiveList;ActiveList.anchoredPosition=Vector2.zero;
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
            var tab=TabButton(CategoryTitle(key)+" tab",categoryContent,CategoryTitle(key),22,()=>SelectTab(key));
            tab.key=key;categoryTabs.Add(tab);
        }
        // One tab, as the header's view tabs and the category tabs both draw them.
        CategoryTab TabButton(string name,Transform parent,string title,int fontSize,UnityEngine.Events.UnityAction click)
        {
            var image=Frame(name,parent,new Vector2(120,54),Vector2.zero);
            image.raycastTarget=true;
            var label=Text("Label",image.transform,title,fontSize,new Vector2(100,42),Vector2.zero);
            var light=Rect("Selected light",image.transform,new Vector2(26,26),Vector2.zero);
            light.gameObject.AddComponent<TabSelectionLight>().raycastTarget=false;
            var underline=Rect("Selected underline",image.transform,new Vector2(92,3),new Vector2(0,-22));
            var line=underline.gameObject.AddComponent<Image>();line.color=new Color(1,.78f,.33f);line.raycastTarget=false;
            var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;
            ButtonClickSound.Attach(button);button.onClick.AddListener(click);
            return new CategoryTab{image=image,label=label,underline=underline,light=light};
        }
        static void StyleTab(CategoryTab tab,bool selected)
        {
            tab.image.color=selected ? new Color(1,.8f,.4f,1) : new Color(.38f,.39f,.41f,.35f);
            tab.label.color=selected ? new Color(1,.92f,.7f) : new Color(.48f,.49f,.51f);
            tab.underline.gameObject.SetActive(selected);
            tab.light.gameObject.SetActive(selected);
        }
        // Sizes a tab's frame, label, light and underline to the given box.
        static void SizeTab(CategoryTab tab,Vector2 size,Vector2 position)
        {
            var rect=tab.image.rectTransform;rect.sizeDelta=size;rect.anchoredPosition=position;
            ((RectTransform)rect.Find("Midnight backing")).sizeDelta=size-new Vector2(22,18);
            tab.label.rectTransform.sizeDelta=new Vector2(size.x-36,size.y-12);
            tab.label.rectTransform.anchoredPosition=new Vector2(8,0);
            tab.light.anchoredPosition=new Vector2(8-tab.label.preferredWidth*.5f-14,0);
            tab.underline.sizeDelta=new Vector2(size.x-22,3);tab.underline.anchoredPosition=new Vector2(0,-size.y*.5f+5);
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
            foreach(var tab in categoryTabs)StyleTab(tab,tab.key==selectedKey);
            foreach(var pair in viewTabs)StyleTab(pair.Value,pair.Key==CollectionView);
        }
        // The header: the view tabs split the panel's width, Spheres on the left.
        void LayoutCollectionHeader(RectTransform panel,float width,float y)
        {
            float inner=width-56,tabWidth=(inner-ViewTabGap)*.5f;
            for(int i=0;i<ViewTabTitles.Length;i++)
            {
                var tab=viewTabs[ViewTabTitles[i].view];var rect=tab.image.rectTransform;
                rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
                SizeTab(tab,new Vector2(tabWidth,ViewTabHeight),new Vector2(-inner*.5f+tabWidth*.5f+i*(tabWidth+ViewTabGap),y));
            }
        }
        void LayoutCategoryTabs(float width,float y)
        {
            float x=0;
            foreach(var tab in categoryTabs)
            {
                float tabWidth=Mathf.Max(70,tab.label.preferredWidth+50);
                var rect=tab.image.rectTransform;rect.anchorMin=rect.anchorMax=new Vector2(0,.5f);
                SizeTab(tab,new Vector2(tabWidth,54),new Vector2(x+tabWidth*.5f,0));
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
