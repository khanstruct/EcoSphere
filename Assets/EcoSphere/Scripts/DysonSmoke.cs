using System;
using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        internal int LevelSunBandCount => LevelSunBands.Count;
    }

    // Run with DysonSmoke via -dysonSmoke (DEV mode). System 2 becomes a Dyson Sphere around a red star: the System screen's sun
    // shows three bands (back halves behind it, front halves in front) glowing in the star's corona color, the info popup
    // describes the Dyson Sphere, and its level has the bands around the level sun and the Dyson yield rules.
    public sealed class DysonSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch() { if (LaunchFlags.Has("-dysonSmoke")) new GameObject("Dyson checks").AddComponent<DysonSmoke>(); }
        static void Expect(bool value, string message) { if (!value) throw new Exception("Dyson Sphere: " + message); }

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject); yield return null; yield return null;
            var catalog = WorldCatalog.Current; var dyson = catalog.Structure("dyson-sphere"); var red = catalog.Sun("red-star");
            var system = GameServices.Progress.GetSystem(2); system.sunTypeId = red.id; system.structureId = dyson.id;
            var view = FindAnyObjectByType<SystemView>(); view.DismissIntroductionForSmoke(); view.SetSystemNumber(2);
            yield return null; yield return null;
            SunView sun = null; foreach (var candidate in FindObjectsByType<SunView>(FindObjectsSortMode.None)) if (candidate.Structure == dyson) sun = candidate;
            Expect(sun && sun.Current == red, "the System screen's sun shows the Dyson Sphere around its red star");
            var bands = sun.GetComponent<SunBands>();
            Expect(bands && bands.Back.Count == 3 && bands.Front.Count == 3, "three bands, each with a back and a front half");
            foreach (var graphic in bands.Back) Expect(graphic.transform.parent.GetSiblingIndex() == sun.transform.GetSiblingIndex() - 1, "the back halves sit just behind the sun");
            foreach (var graphic in bands.Front) Expect(graphic.transform.IsChildOf(sun.transform) && graphic.material.GetColor("_GlowColor") == red.appearance.coronaColor, "the front halves sit in front, lit in the star's color");
            Capture(Camera.main, "Dyson-system.png");

            var popup = SunInfoPopup.Open(red, dyson); yield return null;
            Expect(popup.Structure == dyson && popup.Flavor == dyson.info.flavor, "the info popup describes the Dyson Sphere");
            Expect(Array.Exists(popup.GetComponentsInChildren<TMP_Text>(), text => text.text == "Dyson Sphere") &&
                Array.Exists(popup.GetComponentsInChildren<TMP_Text>(), text => text.text == "around a " + red.displayName), "the popup is titled Dyson Sphere, around a Red Star");
            SunInfoPopup.CloseCurrent(); yield return null;

            view.OpenPlanet(0); yield return null; yield return null;
            var prep = FindAnyObjectByType<LevelPrepView>(); prep.DismissSetupTutorialForSmoke();
            foreach (int id in new[] { SphereIds.Fire, SphereIds.Water, SphereIds.Ice, SphereIds.Void, SphereIds.Stone, SphereIds.Sunlight }) prep.AddSphere(id);
            Expect(prep.Begin.interactable, "setup cannot begin");
            prep.Begin.onClick.Invoke();
            for (float t = 0; t < 2f; t += Time.deltaTime) yield return null;
            var game = FindAnyObjectByType<EcoSpherePrototype>();
            Expect(game.LevelSunBandCount == 6, "the level sun has three bands' back and front halves (" + game.LevelSunBandCount + ")");
            Expect(game.Elements.YieldScale(ElementId.Civilization) > 1 && game.Elements.YieldScale(ElementId.Sunlight) < 1 && game.Elements.YieldScale(ElementId.Fire) == 1,
                "the level applies the Dyson yield rules");
            game.CaptureGameplay("Dyson-level.png");
            Debug.Log("ECOSPHERE_DYSON_PASSED: System screen sun with three star-lit bands (behind and in front), Dyson info popup, level sun bands and yield rules");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }

        static void Capture(Camera camera, string file)
        {
            var target = new RenderTexture(900, 1600, 24); var previous = camera.targetTexture; camera.targetTexture = target;
            // The System canvas renders through the camera for the capture (as the responsive check does).
            var canvas = FindAnyObjectByType<SystemView>().GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
            foreach (var layout in FindObjectsByType<SystemResponsiveLayout>(FindObjectsSortMode.None)) layout.Apply(camera);
            Canvas.ForceUpdateCanvases(); camera.Render();
            var old = RenderTexture.active; RenderTexture.active = target;
            var image = new Texture2D(900, 1600, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, 900, 1600), 0, 0); image.Apply(); RenderTexture.active = old;
            File.WriteAllBytes(Path.Combine(Application.dataPath, "../Logs/" + file), image.EncodeToPNG());
            camera.targetTexture = previous; foreach (var layout in FindObjectsByType<SystemResponsiveLayout>(FindObjectsSortMode.None)) layout.Apply();
            target.Release(); Destroy(target); Destroy(image);
        }
    }
}
