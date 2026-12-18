using TMPro;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace EcoSphere
{
    public sealed class SystemView : MonoBehaviour
    {
        public Button[] planets;
        public TMP_Text selection;
        [Min(1)] public int systemNumber = 1;
        public TMP_Text systemLabel;
        public RectTransform leftAdornment, rightAdornment;
        public Material completedWorldMaterial;
        [Min(0), Tooltip("Completed planet rotation in degrees per second.")]
        public float completedPlanetRotationSpeed = 8f;
        public Sprite tutorialFrame;
        public GameObject tutorialButtonPrefab;
        public SystemDialog Dialog { get; private set; }
        int dialogDismissFrame = -1;
        int displayedSystem = -1;
        public Color orbitColor = new Color(1, .76f, .24f);
        public int SelectedPlanet { get; private set; } = -1;
        public SystemCornerButtons CornerButtons { get; private set; }
        [Tooltip("Each planet slot's horizontal place on its orbit (fraction of the width from centre), nearest the sun first.")]
        public float[] planetXs = { -.32f, .24f, -.12f, .28f, -.26f, .18f };
        // The sun's info button and the tappable disc on the sun; both open the sun info popup.
        public Button SunInfoButton { get; private set; }
        public Button SunTapTarget { get; private set; }
        public int VisiblePlanets { get; private set; }
        // The shown system's boss stands at the centre of the screen with its level at its heart (BossDefinition.centredOnSystemScreen).
        public bool CentredSun { get; private set; }

        void Awake()
        {
            GameServices.Session.Phase=GamePhase.System;
            if (Camera.main) Camera.main.cullingMask &= ~(1 << 30);
            if (!GetComponent<SystemResponsiveLayout>()) gameObject.AddComponent<SystemResponsiveLayout>();
            // Created before the responsive layout's Start, so it moves into the safe area with the rest of the screen.
            CornerButtons = SystemCornerButtons.Create(transform);
            if (GameServices.Session.ReturningToSystem) { systemNumber = GameServices.Session.SystemNumber; GameServices.Session.ReturningToSystem = false; }
            else systemNumber = GameServices.Progress.CurrentSystem;
            // Opening a system makes it the one last visited (the Galaxy map reopens on it).
            GameServices.Progress.VisitSystem(systemNumber);
            EnsurePlanetSlots();
            CornerButtons.Selected += id =>
            {
                if (Dialog && Dialog.IsOpen) return;
                if (id == SystemMenuEntry.GalaxyId) GameServices.UI.ShowGalaxy();
                else if (id == SystemMenuEntry.CollectionId) { GameServices.Session.SystemNumber = systemNumber; GameServices.UI.ShowCatalogue(); }
            };
            CreateSunInfo();
            RefreshSystemHeading();
            for (int i = 0; i < planets.Length; i++)
            {
                int index = i;
                ButtonClickSound.Attach(planets[i]);
                planets[i].onClick.AddListener(() => OpenPlanet(index));
            }
        }

        // The scene has five planet slots; more (up to WorldCatalog.MaximumSystemSlots) are copies of the last slot and its
        // orbit. The layout (SystemResponsiveLayout) places however many the shown system has.
        void EnsurePlanetSlots()
        {
            if (planets.Length >= WorldCatalog.MaximumSystemSlots) return;
            var slots = new List<Button>(planets);
            var template = planets[planets.Length - 1];
            var orbitTemplate = template.transform.parent.Find("Orbit " + planets.Length).GetComponent<SystemMapGraphic>();
            while (slots.Count < WorldCatalog.MaximumSystemSlots)
            {
                int number = slots.Count + 1;
                var orbit = Instantiate(orbitTemplate, orbitTemplate.transform.parent); orbit.name = "Orbit " + number;
                orbit.transform.SetSiblingIndex(orbitTemplate.transform.GetSiblingIndex() + 1);
                var slot = Instantiate(template, template.transform.parent); slot.name = "Planet " + number;
                slot.transform.SetSiblingIndex(template.transform.GetSiblingIndex() + 1);
                slot.onClick = new Button.ButtonClickedEvent();
                var completed = slot.transform.Find("Completed world"); if (completed) DestroyImmediate(completed.gameObject);
                orbit.planetSlot = (RectTransform)slot.transform;
                slots.Add(slot);
            }
            planets = slots.ToArray();
        }

        public RectTransform SunRect { get; private set; }
        // Systems are left and chosen on the Galaxy map (the corner Galaxy button); the sun opens its info popup.
        void CreateSunInfo()
        {
            foreach (var image in GetComponentsInChildren<Image>(true)) if (image.name == "Yellow Sun") SunRect = image.rectTransform;
            if (!SunRect) return;
            var settings = GalaxySettings.Current;
            var tap = new GameObject("Sun Tap Target", typeof(RectTransform), typeof(Image), typeof(CircleHitArea)).GetComponent<RectTransform>();
            tap.SetParent(SunRect, false); tap.anchorMin = tap.anchorMax = new Vector2(.5f, .5f);
            tap.GetComponent<Image>().color = Color.clear;
            SunTapTarget = tap.gameObject.AddComponent<Button>(); SunTapTarget.transition = Selectable.Transition.None;
            var info = new GameObject("Sun Info", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            info.SetParent(SunRect.parent, false); info.SetSiblingIndex(SunRect.GetSiblingIndex() + 1);
            info.sizeDelta = Vector2.one * settings.infoButtonSize;
            var icon = info.GetComponent<Image>(); icon.sprite = settings.infoIcon; icon.preserveAspect = true;
            SunInfoButton = info.gameObject.AddComponent<Button>();
            foreach (var button in new[] { SunTapTarget, SunInfoButton })
            {
                ButtonClickSound.Attach(button);
                button.onClick.AddListener(() => { if (!(Dialog && Dialog.IsOpen) && SunRect.GetComponent<SunView>()) SunInfoPopup.Open(SunRect.GetComponent<SunView>().Current, SunRect.GetComponent<SunView>().Structure); });
            }
        }

        // Keeps the info button on the edge of the sun's corona and the tappable disc on its visible core, whatever the layout
        // or sun type (the offset follows the drawn size, so larger-drawn suns keep it on their own corona).
        internal void PlaceSunInfo()
        {
            if (!SunRect || !SunInfoButton) return;
            var settings = GalaxySettings.Current;
            var view = SunRect.GetComponent<SunView>();
            float scale = view && view.Current != null ? view.Current.displayScale : 1;
            var info = (RectTransform)SunInfoButton.transform;
            info.anchorMin = info.anchorMax = SunRect.anchorMin;
            info.anchoredPosition = SunRect.anchoredPosition + Vector2.Scale(SunRect.sizeDelta * scale, settings.systemInfoOffset);
            ((RectTransform)SunTapTarget.transform).sizeDelta = SunRect.sizeDelta * settings.systemSunHitFraction / scale;
        }

        void Start()
        {
            RefreshCompletedWorlds();
        }

        SystemDialog EnsureDialog()
        {
            if (!Dialog)
            {
                Dialog = new GameObject("System dialog overlay").AddComponent<SystemDialog>();
                Dialog.Initialize(this, tutorialFrame, tutorialButtonPrefab, selection.font);
            }
            return Dialog;
        }
        internal void DialogDismissed() { dialogDismissFrame = Time.frameCount; }
        // Checks: closes any open System popup.
        internal void DismissIntroductionForSmoke()
        {
            while (Dialog && Dialog.IsOpen) Dialog.ContinueButton.onClick.Invoke();
        }
        void OnDestroy() { if (Dialog) Destroy(Dialog.gameObject); }

        void RefreshCompletedWorlds()
        {
            bool any = false;
            for (int i = 0; i < planets.Length; i++)
            {
                var previous = planets[i].transform.Find("Completed world");
                if (previous) { previous.gameObject.SetActive(false); Destroy(previous.gameObject); }
                var world = GameServices.Progress.Find(systemNumber, i);
                if (world == null || !completedWorldMaterial) continue;
                any = true;
                var image = new GameObject("Completed world", typeof(RectTransform), typeof(RawImage));
                var rect = (RectTransform)image.transform; rect.SetParent(planets[i].transform, false);
                rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.sizeDelta = Vector2.one * -12;
                image.GetComponent<RawImage>().raycastTarget = false;
                var preview = image.AddComponent<SpherePreview>();
                preview.ConfigurePlanet(world,completedWorldMaterial,completedPlanetRotationSpeed);
            }
            if (any && !GameObject.Find("Completed world light"))
            {
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(.48f, .5f, .6f);
                var light = new GameObject("Completed world light").AddComponent<Light>();
                light.type = LightType.Directional; light.intensity = 1.35f;
                light.transform.rotation = Quaternion.Euler(35, -30, 0);
            }
        }

        public void OpenPlanet(int index)
        {
            if (index < 0 || index >= planets.Length || (Dialog && Dialog.IsOpen) || Time.frameCount <= dialogDismissFrame) return;
            SelectPlanet(index);
            var world = WorldLevels.Get(systemNumber,index);
            if (!GameServices.Progress.CanEnter(systemNumber,index))
            {
                EnsureDialog().ShowInsufficientSpheres();
                return;
            }
            GameServices.Session.SystemNumber = systemNumber;
            GameServices.Session.PlanetIndex = index;
            if(GameServices.Progress.TryOpenCompletedResults(systemNumber,index))GameServices.UI.ShowResults();else GameServices.UI.ShowSetup();
        }

        void LateUpdate()
        {
            if (displayedSystem != systemNumber)
            {
                GameServices.Progress.VisitSystem(systemNumber);
                RefreshSystemHeading();
                RefreshCompletedWorlds();
            }
        }

        public void SetSystemNumber(int number)
        {
            if (Mathf.Max(1, number) != systemNumber) ClearSelection();
            systemNumber = Mathf.Max(1, number);
            GameServices.Progress.VisitSystem(systemNumber);
            RefreshSystemHeading();
            RefreshCompletedWorlds();
        }

        public void RefreshSystemHeading()
        {
            systemNumber = Mathf.Max(1, systemNumber);
            displayedSystem = systemNumber;
            var generated = GameServices.Progress.GetSystem(systemNumber);
            var sun=WorldCatalog.Current.Sun(generated.sunTypeId);
            if(sun!=null)
                foreach(var image in GetComponentsInChildren<Image>())
                    if(image.name=="Yellow Sun")
                    {
                        var view=image.GetComponent<SunView>();
                        if(!view)view=image.gameObject.AddComponent<SunView>();
                        view.Show(sun,WorldCatalog.Current.SunMaterial(sun),WorldCatalog.Current.Structure(generated));
                    }
            VisiblePlanets = Mathf.Min(planets.Length, generated.worlds.Count);
            var boss = WorldCatalog.Current.Boss(generated); CentredSun = boss && boss.centredOnSystemScreen;
            var layout = GetComponent<SystemResponsiveLayout>(); if (layout) layout.Apply();
            PlaceSunInfo();
            for (int i = 0; i < planets.Length; i++)
            {
                planets[i].gameObject.SetActive(i < generated.worlds.Count);
                if (i >= generated.worlds.Count) continue;
                var world = generated.worlds[i];
                planets[i].name = world.displayName;
                var count = planets[i].transform.Find("Sphere Requirement/Sphere Count");
                if (count) count.GetComponent<TMP_Text>().text = world.RequiredSpheres.ToString();
                RefreshWorldBadges(planets[i].transform,world,GameServices.Progress.Find(systemNumber,i)!=null);
                DimIfUnavailable(planets[i],i);
            }
            if (selection && SelectedPlanet >= 0 && SelectedPlanet < generated.worlds.Count)
                selection.text = generated.worlds[SelectedPlanet].displayName;
            if (!systemLabel) return;
            systemLabel.text = generated.displayName.ToUpperInvariant();
            float offset = systemLabel.preferredWidth * .5f + 68;
            if (leftAdornment) leftAdornment.anchoredPosition = new Vector2(-offset, 50);
            if (rightAdornment) rightAdornment.anchoredPosition = new Vector2(offset, 50);
        }

        // A world the collection can't enter yet is dimmed, so the playable ones stand out; it still takes a click (the popup says why).
        void DimIfUnavailable(Button planet,int index)
        {
            var group=planet.GetComponent<CanvasGroup>();
            if(!group)group=planet.gameObject.AddComponent<CanvasGroup>();
            group.alpha=GameServices.Progress.CanEnter(systemNumber,index) ? 1 : GalaxySettings.Current.unavailableWorldAlpha;
        }
        internal bool IsDimmed(int index)=>planets[index].GetComponent<CanvasGroup>() is CanvasGroup group && group.alpha<1;

        void RefreshWorldBadges(Transform planet,WorldRecord world,bool completed)
        {
            var requirement=planet.Find("Sphere Requirement") as RectTransform;
            if(!requirement)return;
            requirement.Find("Sphere Icon").gameObject.SetActive(!completed);
            requirement.Find("Sphere Count").gameObject.SetActive(!completed);
            var stars=requirement.Find("World Stars") as RectTransform;
            if(!stars)
            {
                stars=new GameObject("World Stars",typeof(RectTransform)).GetComponent<RectTransform>();
                stars.SetParent(requirement,false);stars.anchorMin=stars.anchorMax=new Vector2(.5f,.5f);stars.sizeDelta=Vector2.zero;
            }
            stars.gameObject.SetActive(completed);
            if(completed)
            {
                int count=world.EarnedStars;
                requirement.sizeDelta=new Vector2(Mathf.Max(1,count)*72-8,64);
                requirement.anchoredPosition=new Vector2(0,-62);
                var oldModifiers=requirement.Find("World Modifiers");if(oldModifiers)oldModifiers.gameObject.SetActive(false);
                for(int i=0;i<Mathf.Max(count,stars.childCount);i++)
                {
                    Image star;
                    if(i<stars.childCount)star=stars.GetChild(i).GetComponent<Image>();
                    else
                    {
                        star=new GameObject("Star "+(i+1),typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                        star.transform.SetParent(stars,false);
                    }
                    star.gameObject.SetActive(i<count);star.sprite=WorldCatalog.Current.ratingStar;
                    star.color=Color.white;star.preserveAspect=true;star.raycastTarget=false;
                    star.rectTransform.sizeDelta=Vector2.one*64;
                    star.rectTransform.anchoredPosition=new Vector2((i-(count-1)*.5f)*72,0);
                }
                return;
            }
            var modifiers=requirement.Find("World Modifiers") as RectTransform;
            if(!modifiers)
            {
                modifiers=new GameObject("World Modifiers",typeof(RectTransform)).GetComponent<RectTransform>();
                modifiers.SetParent(requirement,false);modifiers.anchorMin=modifiers.anchorMax=new Vector2(.5f,.5f);modifiers.sizeDelta=Vector2.zero;
            }
            modifiers.gameObject.SetActive(true);
            var definitions=new List<WorldModifierDefinition>();var seen=new HashSet<string>();
            foreach(var definition in world.ModifierDefinitions)if(seen.Add(definition.id))definitions.Add(definition);
            for(int i=0;i<modifiers.childCount;i++)modifiers.GetChild(i).gameObject.SetActive(i<definitions.Count);
            const float size=64,step=72;const int maximumColumns=4;
            int total=definitions.Count+1,columns=Mathf.Min(maximumColumns,total),rows=Mathf.CeilToInt(total/(float)maximumColumns);
            requirement.sizeDelta=new Vector2(columns*step-8,rows*step-8);
            requirement.anchoredPosition=new Vector2(0,-62-(rows-1)*step*.5f);
            Vector2 Position(int index)
            {
                int row=index/maximumColumns,rowCount=Mathf.Min(maximumColumns,total-row*maximumColumns);
                return new Vector2((index%maximumColumns-(rowCount-1)*.5f)*step,(rows-1)*step*.5f-row*step);
            }
            ((RectTransform)requirement.Find("Sphere Icon")).anchoredPosition=Position(0);
            ((RectTransform)requirement.Find("Sphere Count")).anchoredPosition=Position(0);
            for(int i=0;i<definitions.Count;i++)
            {
                Image image;
                if(i<modifiers.childCount)image=modifiers.GetChild(i).GetComponent<Image>();
                else
                {
                    image=new GameObject("Modifier",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                    image.transform.SetParent(modifiers,false);image.rectTransform.anchorMin=image.rectTransform.anchorMax=new Vector2(.5f,.5f);
                }
                image.gameObject.name=definitions[i].id;image.sprite=definitions[i].icon;image.color=Color.white;
                image.preserveAspect=true;image.raycastTarget=false;image.rectTransform.sizeDelta=Vector2.one*size;
                image.rectTransform.anchoredPosition=Position(i+1);
            }
        }

        void ClearSelection()
        {
            SelectedPlanet = -1;
            foreach (var planet in planets)
            {
                var ring = planet.GetComponent<SystemMapGraphic>();
                ring.selected = false; ring.color = orbitColor; ring.thickness = 2; ring.SetVerticesDirty();
            }
            if (selection) selection.text = "Choose a planet";
        }

        public void SelectPlanet(int index)
        {
            if (index < 0 || index >= planets.Length) return;
            SelectedPlanet = index;
            for (int i = 0; i < planets.Length; i++)
            {
                var ring = planets[i].GetComponent<SystemMapGraphic>();
                ring.selected = i == index;
                ring.color = i == index ? Color.white : orbitColor;
                ring.thickness = i == index ? 3 : 2;
                ring.SetVerticesDirty();
            }
            selection.text = WorldLevels.Name(systemNumber, index);
        }
    }
}
