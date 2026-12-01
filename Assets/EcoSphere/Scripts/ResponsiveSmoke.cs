using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace EcoSphere
{
    public sealed class ResponsiveSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch()
        {
            if(LaunchFlags.Has("-responsiveSmoke"))
                new GameObject("Responsive validation").AddComponent<ResponsiveSmoke>();
        }
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            foreach(var size in new[]{new Vector2Int(900,1600),new Vector2Int(1200,1600),new Vector2Int(1600,900)})
            {
                Rect safe=new Rect(25,50,size.x-50,size.y-75);
                var field=ScreenLayout.Playfield(safe);
                if(Mathf.Abs(field.width/field.height-GameplayGeometry.PlayfieldAspect)>.0001f||!safe.Contains(field.min+Vector2.one)||!safe.Contains(field.max-Vector2.one))
                    throw new System.Exception("Unsafe or distorted playfield");
                var m=ScreenLayout.Measure(size.x,size.y,safe);
                if(m.width*m.scale>safe.width+.1f||m.height*m.scale>safe.height+.1f)throw new System.Exception("Safe layout size");
            }
            foreach(string scene in new[]{"System","LevelPrep","FirstLight"})
            {
                if(SceneManager.GetActiveScene().name!=scene)SceneManager.LoadScene(scene);
                yield return null; yield return null;
                if(scene=="System")
                {
                    var system=FindAnyObjectByType<SystemView>();system.DismissIntroductionForSmoke();yield return null;
                    int original=system.systemNumber;system.SetSystemNumber(original+1);CheckWorldBadges(system);
                    system.SetSystemNumber(original);CheckWorldBadges(system);system.RefreshSystemHeading();CheckWorldBadges(system);
                }
                yield return new WaitForSecondsRealtime(.3f);
                if(scene=="LevelPrep") {var prep=FindAnyObjectByType<LevelPrepView>();prep.DismissSetupTutorialForSmoke();prep.AddSphere(0);prep.AddSphere(1);yield return null;yield return null;}
                foreach(var size in new[]{new Vector2Int(900,1600),new Vector2Int(1200,1600),new Vector2Int(1600,900)})
                {
                    var target=new RenderTexture(size.x,size.y,24);target.Create();
                    Camera camera;
                    Canvas canvas=null;
                    if(scene=="System")
                    {
                        camera=Camera.main; camera.targetTexture=target;
                        var system=FindAnyObjectByType<SystemView>(); canvas=system.GetComponent<Canvas>();
                        canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
                        system.GetComponent<SystemResponsiveLayout>().Apply(camera);
                    }
                    else if(scene=="LevelPrep")
                    {
                        camera=GameObject.Find("Prep Camera").GetComponent<Camera>();camera.targetTexture=target;
                        FindAnyObjectByType<LevelPrepView>().Reflow();
                    }
                    else
                    {
                        var game=FindAnyObjectByType<EcoSpherePrototype>();game.SetPreviewTarget(target);camera=game.GameplayView;
                        var a=camera.WorldToScreenPoint(new Vector3(GameplayGeometry.Left,0,0));
                        var b=camera.WorldToScreenPoint(new Vector3(GameplayGeometry.Right,0,0));
                        if(Mathf.Abs((b.x-a.x)-game.PlayableScreenRect.width)>.01f)
                            throw new System.Exception("Gameplay playfield changed proportions");
                        var pixel=camera.WorldToScreenPoint(new Vector3(1,2,0));
                        var world=camera.ScreenToWorldPoint(pixel);
                        if(Vector2.Distance(world,new Vector2(1,2))>.001f)throw new System.Exception("Pointer projection changed");
                    }
                    yield return null;yield return null;
                    Canvas.ForceUpdateCanvases();
                    foreach(var text in FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))text.ForceMeshUpdate();
                    foreach(var preview in FindObjectsByType<SpherePreview>(FindObjectsSortMode.None))if(preview.PreviewCamera)preview.PreviewCamera.Render();
                    if(scene=="FirstLight")FindAnyObjectByType<EcoSpherePrototype>().RenderPresentation();else camera.Render();
                    RenderTexture.active=target;
                    var image=new Texture2D(size.x,size.y,TextureFormat.RGB24,false);
                    image.ReadPixels(new Rect(0,0,size.x,size.y),0,0);image.Apply();
                    Directory.CreateDirectory("Logs/Responsive");
                    File.WriteAllBytes("Logs/Responsive/"+scene+"-"+size.x+"x"+size.y+".png",image.EncodeToPNG());
                    RenderTexture.active=null;
                    if(scene=="FirstLight")FindAnyObjectByType<EcoSpherePrototype>().SetPreviewTarget(null);else camera.targetTexture=null;
                    target.Release();Destroy(target);Destroy(image);
                }
                if(scene=="System") {LevelPrepView.PlanetIndex=2;}
                if(scene=="FirstLight")yield return CheckDevices(FindAnyObjectByType<EcoSpherePrototype>());
            }
            Debug.Log("ECOSPHERE_RESPONSIVE_PASSED: 9 renders, safe areas, fixed gameplay proportions and pointer projection.");
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
            #endif
        }
        // Gameplay on representative devices, with their safe areas (notch, home bar) and input: the walls stay on screen and,
        // on tall phones, sit at the screen edges; the cannon row stays in the playfield, clear of the meters; the status line
        // stays above the top wall; touch screens show no hint line.
        static IEnumerator CheckDevices(EcoSpherePrototype game)
        {
            var devices=new (string name,int width,int height,Rect safe,bool touch,bool fillsWidth)[]
            {
                ("iPhone15",1179,2556,new Rect(0,102,1179,2277),true,true),
                ("Android20x9",1080,2400,new Rect(0,48,1080,2280),true,true),
                ("iPhoneSE",750,1334,new Rect(0,0,750,1334),true,false),
                ("iPadPortrait",1640,2360,new Rect(0,40,1640,2300),true,false),
                ("Desktop9x16",900,1600,new Rect(0,0,900,1600),false,false),
            };
            void Expect(bool value,string device,string message){if(!value)throw new System.Exception("Responsive "+device+": "+message);}
            // The border: one violet line on the walls, and the wall smoke only on their outer side.
            var line=game.PlayAreaLine;var points=new Vector3[line.positionCount];line.GetPositions(points);
            Expect(points.Length==4 && points[0]==new Vector3(GameplayGeometry.Left,GameplayGeometry.Bottom,1) && points[1]==new Vector3(GameplayGeometry.Left,GameplayGeometry.Top,1) &&
                points[2]==new Vector3(GameplayGeometry.Right,GameplayGeometry.Top,1) && points[3]==new Vector3(GameplayGeometry.Right,GameplayGeometry.Bottom,1),"border","the crisp line must run along the left, top and right walls");
            Expect(line.startColor.b>line.startColor.g && line.startColor.r>line.startColor.g,"border","the line must be violet");
            Expect(game.PlayAreaSmoke.Count==5,"border","two corners and three walls of smoke");
            foreach(var smoke in game.PlayAreaSmoke)
            {
                var b=smoke.bounds;string name=smoke.name;
                if(name.StartsWith("Wall smoke left"))Expect(b.max.x<=GameplayGeometry.Left+.001f,"border","left smoke must stay outside the wall");
                if(name.StartsWith("Wall smoke right"))Expect(b.min.x>=GameplayGeometry.Right-.001f,"border","right smoke must stay outside the wall");
                if(name.StartsWith("Top wall smoke"))Expect(b.min.y>=GameplayGeometry.Top-.001f,"border","top smoke must stay above the wall");
                Expect(smoke.sharedMaterial.shader.name=="EcoSphere/Play Area Smoke" && smoke.sharedMaterial.GetTexture("_NoiseTex"),"border","smoke must waver through the noise shader");
            }
            try
            {
                foreach(var device in devices)
                {
                    ScreenLayout.PreviewSafeArea=device.safe; InputModes.Override=device.touch;
                    var target=new RenderTexture(device.width,device.height,24);target.Create();
                    game.SetPreviewTarget(target);var camera=game.GameplayView;
                    yield return null;yield return null;
                    Canvas.ForceUpdateCanvases();
                    Vector2 left=camera.WorldToScreenPoint(new Vector3(GameplayGeometry.Left,0,0)),right=camera.WorldToScreenPoint(new Vector3(GameplayGeometry.Right,0,0));
                    Expect(left.x>=device.safe.xMin-.5f && right.x<=device.safe.xMax+.5f,device.name,"the walls must stay inside the safe area ("+left.x+".."+right.x+")");
                    float margin=(device.safe.width-(right.x-left.x))*.5f;
                    if(device.fillsWidth)Expect(margin<=1,device.name,"the walls must sit at the screen edges (margin "+margin.ToString("0.#")+" px)");
                    var field=game.PlayableScreenRect;
                    Expect(field.yMin>=device.safe.yMin-.5f && field.yMax<=device.safe.yMax+.5f,device.name,"the playfield must stay inside the safe area");
                    Expect(game.CannonRowBottom>=GameplayGeometry.FieldBottom-.001f,device.name,"the cannon row must stay inside the playfield (bottom "+game.CannonRowBottom.ToString("0.00")+")");
                    var corners=new Vector3[4];game.MetersPanel.GetWorldCorners(corners);
                    float metersTop=RectTransformUtility.WorldToScreenPoint(camera,corners[1]).y;
                    Expect(metersTop<=field.yMin+.5f,device.name,"the meters must stay below the playfield ("+metersTop+" vs "+field.yMin+")");
                    game.StatusLine.rectTransform.GetWorldCorners(corners);
                    float statusBottom=RectTransformUtility.WorldToScreenPoint(camera,corners[0]).y;
                    float topWall=camera.WorldToScreenPoint(new Vector3(0,GameplayGeometry.Top,0)).y;
                    Expect(statusBottom>=topWall-.5f,device.name,"the status line must stay above the top wall");
                    game.TemperatureLine.rectTransform.GetWorldCorners(corners);
                    float temperatureTop=RectTransformUtility.WorldToScreenPoint(camera,corners[1]).y;
                    Expect(temperatureTop<=topWall-.5f,device.name,"the temperature line must sit inside the playfield, clear of the top wall ("+temperatureTop+" vs "+topWall+")");
                    game.TitleLine.rectTransform.GetWorldCorners(corners);
                    Expect(RectTransformUtility.WorldToScreenPoint(camera,corners[1]).y<=device.safe.yMax+.5f,device.name,"the title must stay inside the safe area");
                    Expect(game.HintLine.gameObject.activeSelf!=device.touch,device.name,device.touch ? "touch screens show no hint line" : "mouse screens show the hint line");
                    if(!device.touch)
                    {
                        game.HintLine.rectTransform.GetWorldCorners(corners);
                        float hintTop=RectTransformUtility.WorldToScreenPoint(camera,corners[1]).y,hintBottom=RectTransformUtility.WorldToScreenPoint(camera,corners[0]).y;
                        Expect(hintTop<=field.yMin+.5f && hintBottom>=metersTop-.5f,device.name,"the hint line must sit between the playfield and the meters");
                    }
                    game.RenderPresentation();
                    RenderTexture.active=target;
                    var image=new Texture2D(device.width,device.height,TextureFormat.RGB24,false);
                    image.ReadPixels(new Rect(0,0,device.width,device.height),0,0);image.Apply();
                    Directory.CreateDirectory("Logs/Responsive");
                    File.WriteAllBytes("Logs/Responsive/Gameplay-"+device.name+".png",image.EncodeToPNG());
                    RenderTexture.active=null;game.SetPreviewTarget(null);target.Release();Destroy(target);Destroy(image);
                    Debug.Log($"ECOSPHERE_DEVICE_FIT {device.name}: wall margin {margin:0.#} px, cannon row bottom {game.CannonRowBottom:0.00} (field bottom {GameplayGeometry.FieldBottom})");
                }
            }
            finally{ScreenLayout.PreviewSafeArea=null;InputModes.Override=null;}
        }

        static void CheckWorldBadges(SystemView system)
        {
            for(int i=0;i<system.VisiblePlanets;i++)   // systems have 4-6 planets; unused slots are hidden
            {
                var world=WorldLevels.Get(system.systemNumber,i);
                var requirement=(RectTransform)system.planets[i].transform.Find("Sphere Requirement");
                var number=requirement.Find("Sphere Count").GetComponent<TMP_Text>();
                var circle=(RectTransform)requirement.Find("Sphere Icon");
                if(number.text!=world.RequiredSpheres.ToString() || number.rectTransform.anchoredPosition!=circle.anchoredPosition)throw new System.Exception("Requirement number must stay inside its circle");
                int active=0;var ids=new System.Collections.Generic.HashSet<string>();
                foreach(Transform badge in requirement.Find("World Modifiers"))
                {
                    if(!badge.gameObject.activeSelf)continue;
                    active++;var image=badge.GetComponent<UnityEngine.UI.Image>();
                    if(!ids.Add(badge.name) || !world.modifiers.Contains(badge.name) || image.sprite!=WorldCatalog.Current.Modifier(badge.name).icon || image.raycastTarget)
                        throw new System.Exception("World modifier badge must use current world data and leave planet clicks unblocked");
                }
                if(active!=world.modifiers.Count)throw new System.Exception("Missing or stale world modifier badges");
            }
            Debug.Log("ECOSPHERE_WORLD_BADGES_PASSED system="+system.systemNumber);
        }
    }
}
