using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace EcoSphere.Editor
{
    // The recipe Catalogue: creates Resources/CatalogueSettings (art is assigned each run; the rest is seeded once, so Inspector
    // edits stay) and builds the Catalogue scene, which plays the System screen's music track.
    public static class CatalogueTools
    {
        public const string ScenePath = "Assets/EcoSphere/Scenes/" + SceneNavigation.CatalogueScene + ".unity";
        const string SettingsPath = "Assets/EcoSphere/Resources/CatalogueSettings.asset";
        const string CheckmarkPath = "Assets/EcoSphere/Art/UI/gold-checkbox-v1.png", EmptyBoxPath = "Assets/EcoSphere/Art/UI/gold-checkbox-empty-v1.png";
        const string SilhouettePath = "Assets/EcoSphere/Art/UI/Visualizer/discovery-sphere-v1.mat";

        [MenuItem("EcoSphere/Build Catalogue Scene")]
        public static void Configure()
        {
            var settings = AssetDatabase.LoadAssetAtPath<CatalogueSettings>(SettingsPath);
            if (!settings) { settings = ScriptableObject.CreateInstance<CatalogueSettings>(); AssetDatabase.CreateAsset(settings, SettingsPath); }
            settings.checkmark = AssetDatabase.LoadAssetAtPath<Sprite>(CheckmarkPath);
            settings.checkboxEmpty = AssetDatabase.LoadAssetAtPath<Sprite>(EmptyBoxPath);
            var silhouette = AssetDatabase.LoadAssetAtPath<Material>(SilhouettePath);
            if (!silhouette) { RecipeRevealTools.Configure(); silhouette = AssetDatabase.LoadAssetAtPath<Material>(SilhouettePath); }
            settings.silhouetteMaterial = silhouette;
            if (!settings.checkmark) throw new Exception("Missing catalogue checkmark sprite " + CheckmarkPath);
            if (!settings.checkboxEmpty) throw new Exception("Missing catalogue empty checkbox sprite " + EmptyBoxPath);
            EditorUtility.SetDirty(settings); AssetDatabase.SaveAssets();
            settings.Validate();
            BuildScene();
            Debug.Log("ECOSPHERE_CATALOGUE_CONFIGURED: settings and Catalogue scene in the build");
        }

        static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camera.tag = "MainCamera"; camera.transform.position = new Vector3(0, 0, -25);
            var view = camera.GetComponent<Camera>();
            view.orthographic = true; view.orthographicSize = 8; view.nearClipPlane = .1f; view.farClipPlane = 60;
            view.clearFlags = CameraClearFlags.SolidColor; view.backgroundColor = new Color(.018f, .028f, .065f);
            MenuMusicTools.Configure(MenuMusicTools.TrackFor(ScenePath));
            var canvas = new GameObject("Catalogue Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(900, 1600); scaler.matchWidthOrHeight = .5f;
            canvas.AddComponent<CatalogueView>();
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            EditorSceneManager.SaveScene(scene, ScenePath);
            BuildSceneOrder.Register(ScenePath);
            AssetDatabase.SaveAssets();
        }

        // Run with -catalogueSmoke -noDevMode: plays from the System scene (CatalogueSmoke).
        public static void Smoke() { Configure(); EditorSceneManager.OpenScene(SystemSceneTools.ScenePath); EditorApplication.isPlaying = true; }
    }
}
