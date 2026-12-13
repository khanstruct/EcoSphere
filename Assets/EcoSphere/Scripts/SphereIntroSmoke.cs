using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Checks a sphere entirely from its definition: board presence and body shape, element yield through the real
        // removal path, one visualizer bar per contributed element in the shared colors, streak color and voice.
        internal void CheckSphereIntro(SphereDefinition sphere)
        {
            void Expect(bool value,string message){if(!value)throw new Exception(sphere.displayName+" intro: "+message);}
            var cells=new List<Vector2Int>();foreach(var cell in board.Cells)if(cell.Value==sphere.id)cells.Add(cell.Key);
            Expect(cells.Count>=2,"sphere missing from the selected board");
            foreach(var cell in cells)Expect(visuals[cell].GetComponent<SphereAppearance>().shape==sphere.shape,"board body does not follow the sphere shape");
            var before=(double[])totals.Clone();
            var visual=visuals[cells[0]];
            RemoveCells(new HashSet<Vector2Int>{cells[0]},ElementScoring.Breakaway,true);UpdateVisualizer();
            // Every line yields its share of the breakaway points.
            var expected=new double[totals.Length];sphere.AddContributions(expected,ElementScoring.Breakaway);
            for(int i=0;i<totals.Length;i++)Expect(Math.Abs(totals[i]-before[i]-expected[i])<1e-9,"breakaway yield wrong for "+(ElementId)i);
            foreach(var entry in sphere.contributions)
            {
                int bar=displayedElements.IndexOf(entry.element);
                Expect(bar>=0 && energyBars[bar].color==Catalog.ElementColor(entry.element) && resourceLabels[bar].text==Catalog.ElementName(entry.element),"missing or miscolored "+entry.element+" bar");
                Expect(energyBars[bar].Gradient==Catalog.ElementGradient(entry.element),"the "+entry.element+" bar must carry its element's gradient (or none)");
            }
            if(sphere.HasGradient)CaptureGameplay(sphere.displayName+"-gameplay.png");   // the multicolor bar, for review
            Expect(!sphere.HasNamesake || Catalog.ElementColor(sphere.namesakeElement)==sphere.color,"namesake element must use the sphere color");
            Expect(visual.GetComponent<TrailRenderer>().startColor==sphere.color,"streak must use the sphere color");
            Expect(sphere.resourceVoice && LevelAudio.MatchVoice(sphere.id,GameAudioSettings.Current.minimumMatchedSpheresForVoice)==sphere.resourceVoice,"large matches must play the sphere voice");
        }
    }

    // -sphereIntroSmoke <sphere id>: DEV/normal availability, setup selection, gameplay data, recipe discoveries and preview for one sphere.
    public sealed class SphereIntroSmoke : MonoBehaviour
    {
        // A world not yet completed that allows recipe discoveries (a completed one only reopens its old results).
        static (int system,int planet) OpenWorld()
        {
            for(int system=2;system<200;system++)
                for(int planet=0;planet<GameServices.Progress.GetSystem(system).worlds.Count;planet++)
                    if(GameServices.Progress.Find(system,planet)==null && WorldLevels.Get(system,planet).rules.recipeDiscoveries)return (system,planet);
            throw new Exception("no open world for a recipe discovery");
        }
        // Outside DEV, every recipe that makes the sphere and every recipe its element feeds is discovered through a completed
        // world's element totals (the Results path), recording the recipe and owning its output. The profile is restored after.
        static void CheckRecipeDiscoveries(SphereDefinition sphere,Action<bool,string> expect)
        {
            var recipes=new List<ElementRecipe>();
            foreach(var recipe in SphereCatalog.Current.recipeBook.recipes)
                if(recipe.output==sphere || (sphere.HasNamesake && (recipe.first==sphere.namesakeElement || recipe.second==sphere.namesakeElement)))recipes.Add(recipe);
            expect(recipes.Exists(r=>r.output==sphere) || sphere.availableAtStart || sphere.naturalWeight>0,"no recipe makes it");
            var settings=Resources.Load<DevelopmentSettings>("DevelopmentSettings");bool previous=settings.devModeEnabled;
            var profile=GameServices.Profile.Active;var owned=new List<int>(profile.unlockedSpheres);var found=new List<string>(profile.foundRecipes);
            try
            {
                settings.devModeEnabled=false;
                foreach(var recipe in recipes)
                {
                    profile.unlockedSpheres.Remove(recipe.output.id);profile.foundRecipes.Clear();
                    var totals=new double[ElementComposition.Capacity];totals[(int)recipe.first]+=600;totals[(int)recipe.second]+=600;
                    var (system,planet)=OpenWorld();
                    var result=GameServices.Progress.Complete(system,planet,-.02f,0,null,totals);
                    string name=recipe.first+" + "+recipe.second+" -> "+recipe.output.displayName;
                    expect(result.discoveryDetails.Exists(d=>d.sphereId==recipe.output.id && (d.kind==DiscoveryKind.Recipe || d.kind==DiscoveryKind.NewRecipe)) &&
                        profile.foundRecipes.Contains(RecipeProgress.Key(recipe)) && ProfileService.Owns(profile,recipe.output.id),name+" must be discovered on a completed world");
                    Debug.Log("ECOSPHERE_SPHERE_INTRO_RECIPE: "+name);
                }
            }
            finally
            {
                settings.devModeEnabled=previous;
                profile.unlockedSpheres.Clear();profile.unlockedSpheres.AddRange(owned);profile.foundRecipes.Clear();profile.foundRecipes.AddRange(found);
            }
        }
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-sphereIntroSmoke"))new GameObject("Sphere intro checks").AddComponent<SphereIntroSmoke>();}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            var sphere=SphereCatalog.Current.Get(int.Parse(LaunchFlags.Value("-sphereIntroSmoke")));
            void Expect(bool value,string message){if(!value)throw new Exception(sphere.displayName+" intro: "+message);}
            Expect(GameServices.Progress.IsSphereAvailable(sphere.id),"unavailable in the DEV collection");
            var settings=Resources.Load<DevelopmentSettings>("DevelopmentSettings");bool previous=settings.devModeEnabled;
            try{settings.devModeEnabled=false;Expect(GameServices.Progress.IsSphereAvailable(sphere.id)==sphere.availableAtStart,"normal availability must follow availableAtStart");}
            finally{settings.devModeEnabled=previous;}
            FindAnyObjectByType<SystemView>().OpenPlanet(3);yield return null;yield return null;
            var prep=FindAnyObjectByType<LevelPrepView>();
            var picks=new List<int>(SphereCatalog.Current.openingSpheres);picks.Add(SphereIds.Stone);picks.Add(sphere.id);
            prep.ChooseForTest(picks.ToArray());
            Expect(prep.Begin.interactable,"not selectable in setup");
            prep.Begin.onClick.Invoke();yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();
            for(float t=0;t<1.5f;t+=Time.deltaTime)yield return null;
            game.CheckSphereIntro(sphere);
            CheckRecipeDiscoveries(sphere,Expect);
            // Preview render for review, built from the definition like setup and results.
            var canvas=new GameObject("Intro preview canvas",typeof(Canvas)).GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var image=new GameObject("Intro preview",typeof(RectTransform),typeof(RawImage));image.transform.SetParent(canvas.transform,false);
            var preview=image.AddComponent<SpherePreview>();preview.definition=sphere;
            for(float t=0;t<1f;t+=Time.deltaTime)yield return null;
            preview.PreviewCamera.Render();
            var texture=(RenderTexture)image.GetComponent<RawImage>().texture;var active=RenderTexture.active;RenderTexture.active=texture;
            var pixels=new Texture2D(texture.width,texture.height,TextureFormat.RGBA32,false);pixels.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);pixels.Apply();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath,"../Logs/"+sphere.displayName+"-preview.png"),pixels.EncodeToPNG());
            RenderTexture.active=active;Destroy(pixels);Destroy(canvas.gameObject);
            Debug.Log("ECOSPHERE_SPHERE_INTRO_PASSED: "+sphere.displayName+" availability, setup, board shape, yield "+sphere.ContributionSummary()+", bars/colors, streak, voice, preview");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
