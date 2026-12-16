using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        internal Material LevelSunMaterial => levelSun ? levelSun.sharedMaterial : null;
    }

    // Run with NeutronStarTools.Smoke and -neutronSmoke (DEV mode; DEV is switched off where ownership matters).
    // Gravity + Starlight and Plasma + Gravity each discover the Neutron Star, announced on Results with its image (a real click
    // dismisses it), which unlocks neutron star systems. The System screen then draws one through SunView and the shared sun
    // material path; frame by frame its star (with the halo) jumps larger now and then at random and its beams sweep around.
    // A level in that system draws the same neutron star as its sun.
    public sealed class NeutronStarSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch() { if (LaunchFlags.Has("-neutronSmoke")) new GameObject("Neutron star checks").AddComponent<NeutronStarSmoke>(); }
        static void Expect(bool value, string message) { if (!value) throw new Exception("Neutron Star: " + message); }
        const string Id = "neutron-star";

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject); yield return null; yield return null;
            var catalog = WorldCatalog.Current; var sun = catalog.Sun(Id); var anomaly = catalog.Anomaly(Id);
            Expect(sun != null && anomaly && sun.unlockedBy == anomaly, "the catalog has the Neutron Star sun and anomaly");
            var settings = Resources.Load<DevelopmentSettings>("DevelopmentSettings"); bool previousDev = settings.devModeEnabled;
            double[] World(ElementId a, ElementId b) { var totals = new double[ElementComposition.Capacity]; totals[(int)a] = 620; totals[(int)b] = 610; return totals; }
            try
            {
                settings.devModeEnabled = false;
                var profile = GameServices.Profile.Active; profile.unlockedAnomalies.Remove(Id);
                Expect(!sun.IsAvailableTo(profile, 5), "neutron star systems stay locked before the discovery");
                var plasma = GameServices.Progress.Complete(3, 2, -.02f, 0, null, World(ElementId.Plasma, ElementId.Gravity));
                Expect(plasma.anomalies.Contains(Id), "a Plasma + Gravity world discovers the Neutron Star");
                profile.unlockedAnomalies.Remove(Id); GameServices.Progress.ClearPending();
                var starlight = GameServices.Progress.Complete(3, 1, -.02f, 0, null, World(ElementId.Gravity, ElementId.Starlight));
                Expect(starlight.anomalies.Contains(Id) && GameServices.Profile.OwnsAnomaly(Id) && sun.IsAvailableTo(profile, 5),
                    "a Gravity + Starlight world discovers it too, unlocking neutron star systems");
                Debug.Log("Neutron Star: the Gravity + Starlight world discovered spheres [" + string.Join(",", starlight.discoveries) + "] and anomalies [" + string.Join(",", starlight.anomalies) + "]");
            }
            finally { settings.devModeEnabled = previousDev; }

            SceneManager.LoadScene("Results"); yield return new WaitForSecondsRealtime(.6f);
            var results = FindAnyObjectByType<ResultsView>();
            float deadline = Time.realtimeSinceStartup + 40;
            while (results.ShownAnomaly != anomaly && Time.realtimeSinceStartup < deadline)
            {
                // Sphere discoveries come first; any other anomaly ahead of it is passed by its own button.
                if (results.OkButton && results.OkButton.interactable && results.OkButton.gameObject.activeInHierarchy) results.OkButton.onClick.Invoke();
                if (results.ShownAnomaly && results.AnomalyButton.interactable) results.AnomalyButton.onClick.Invoke();
                yield return null;
            }
            Expect(results.ShownAnomaly == anomaly, "Results announces the Neutron Star (showing " + (results.ShownAnomaly ? results.ShownAnomaly.id : "none") + ", settled " + results.Settled + ")");
            var image = GameObject.Find("Anomaly image").GetComponent<UnityEngine.UI.Image>();
            Expect(image.sprite == anomaly.image && image.sprite.texture.name == "neutron-star-discovery-v1", "the panel shows the neutron star discovery image");
            yield return new WaitForSecondsRealtime(.4f);
            CaptureResults(results, "Results-neutron-star.png");
            yield return Click(results.View, results.AnomalyButton);
            yield return new WaitForSecondsRealtime(.5f);
            Expect(!GameObject.Find("Anomaly overlay"), "a real click dismisses the Neutron Star panel");

            SceneManager.LoadScene("System"); yield return null; yield return null;
            var system = GameServices.Progress.GetSystem(2); system.sunTypeId = Id; system.structureId = null;
            var view = FindAnyObjectByType<SystemView>(); view.DismissIntroductionForSmoke(); view.SetSystemNumber(2);
            yield return null; yield return null;
            SunView shown = null; foreach (var candidate in FindObjectsByType<SunView>(FindObjectsSortMode.None)) if (candidate.Current == sun) shown = candidate;
            Expect(shown, "the System screen shows the neutron star");
            var material = shown.GetComponent<UnityEngine.UI.Image>().material;
            Expect(material.shader.name == "EcoSphere/UI/Neutron Star" && material.GetTexture("_HaloTex") && material.GetTexture("_BeamTex"), "drawn by the neutron star shader");
            yield return Measure(shown, material);

            view.OpenPlanet(0); yield return null; yield return null;
            var prep = FindAnyObjectByType<LevelPrepView>(); prep.DismissSetupTutorialForSmoke();
            prep.ChooseForTest(SphereIds.Fire, SphereIds.Water, SphereIds.Ice, SphereIds.Void, SphereIds.Stone, SphereIds.Sunlight);
            Expect(prep.Begin.interactable, "setup cannot begin");
            prep.Begin.onClick.Invoke();
            for (float t = 0; t < 2f; t += Time.deltaTime) yield return null;
            var game = FindAnyObjectByType<EcoSpherePrototype>();
            Expect(game.LevelSunMaterial && game.LevelSunMaterial.shader.name == "EcoSphere/UI/Neutron Star", "the level's sun is the neutron star");
            float discTop = game.LevelSunDiscTop, wanted = GameplayGeometry.CannonBase.y - catalog.levelSunTopBelowCannon;
            Expect(Mathf.Abs(discTop - wanted) < .01f, $"the small star still rises to the usual line below the cannon ({discTop:0.00} against {wanted:0.00})");
            game.CaptureGameplay("Neutron-level.png");
            // The beams sweep across the cluster over the next few seconds; their reach is never cut off at the sprite's outline
            // (sun sprites are full quads; WorldCatalog.Validate checks it). Reviewed by eye.
            for (int frame = 1; frame <= 12; frame++)
            {
                for (float t = 0; t < .5f; t += Time.deltaTime) yield return null;
                game.CaptureGameplay("Neutron-level-sweep-" + frame + ".png");
            }
            Debug.Log("ECOSPHERE_NEUTRON_STAR_PASSED: Plasma + Gravity and Gravity + Starlight discover it (Results panel, real click), unlocking neutron star systems; " +
                summary + "; the level's sun is the neutron star");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }

        string summary; int frames;

        // Renders the System screen frame by frame and reads the sun's square. Inside 0.5 of its half-width sit the star, its halo
        // and the beams' roots; the beams turn rigidly, so a jump in that light is the star and halo growing (a pulse). Further
        // out only the beams reach, and their axis gives the sweep angle.
        IEnumerator Measure(SunView shown, Material material)
        {
            var camera = Camera.main; var canvas = FindAnyObjectByType<SystemView>().GetComponent<Canvas>();
            var mode = canvas.renderMode; var previousCamera = canvas.worldCamera; float distance = canvas.planeDistance;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
            const int Width = 450, Height = 800;
            var target = new RenderTexture(Width, Height, 24); var previous = camera.targetTexture; camera.targetTexture = target;
            foreach (var layout in FindObjectsByType<SystemResponsiveLayout>(FindObjectsSortMode.None)) layout.Apply(camera);
            var read = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            var light = new List<float>(); var times = new List<float>(); var angles = new List<float>();
            Texture2D pulseShot = null, restShot = null; float start = Time.time; RectInt square = default;
            while (Time.time - start < 8)
            {
                Canvas.ForceUpdateCanvases(); camera.Render();
                var corners = new Vector3[4]; ((RectTransform)shown.transform).GetWorldCorners(corners);
                Vector2 a = camera.WorldToScreenPoint(corners[0]), b = camera.WorldToScreenPoint(corners[2]);
                square = new RectInt(Mathf.RoundToInt(a.x), Mathf.RoundToInt(a.y), Mathf.RoundToInt(b.x - a.x), Mathf.RoundToInt(b.y - a.y));
                var old = RenderTexture.active; RenderTexture.active = target; read.ReadPixels(new Rect(0, 0, Width, Height), 0, 0); read.Apply(); RenderTexture.active = old;
                var pixels = read.GetPixels32();
                float half = square.width * .5f, cx = square.x + half, cy = square.y + half, inner = 0, sxx = 0, syy = 0, sxy = 0;
                for (int y = Mathf.Max(0, square.y); y < Mathf.Min(Height, square.yMax); y++)
                    for (int x = Mathf.Max(0, square.x); x < Mathf.Min(Width, square.xMax); x++)
                    {
                        float dx = (x - cx) / half, dy = (y - cy) / half, r = Mathf.Sqrt(dx * dx + dy * dy);
                        var c = pixels[y * Width + x]; float lum = (c.r + c.g + c.b) / 765f;
                        if (r < .5f) inner += lum;
                        else if (r > .55f && r < .9f && c.b > 140 && c.b > c.r + 20) { sxx += lum * dx * dx; syy += lum * dy * dy; sxy += lum * dx * dy; }
                    }
                frames++; light.Add(inner); times.Add(Time.time - start); angles.Add(.5f * Mathf.Atan2(2 * sxy, sxx - syy) * Mathf.Rad2Deg);
                yield return null;
                // Keep a frame of each kind for the logs.
                if (light.Count > 5)
                {
                    float rest = Percentile(light, .2f);
                    if (inner > rest * 1.25f && !pulseShot) pulseShot = Instantiate(read);
                    if (inner < rest * 1.05f && !restShot) restShot = Instantiate(read);
                }
            }
            camera.targetTexture = previous; canvas.renderMode = mode; canvas.worldCamera = previousCamera; canvas.planeDistance = distance;
            foreach (var layout in FindObjectsByType<SystemResponsiveLayout>(FindObjectsSortMode.None)) layout.Apply();
            target.Release(); Destroy(target); Destroy(read);

            Expect(square.width > 20, "the sun's square is on screen (" + square + ")");
            float baseline = Percentile(light, .2f);
            var pulses = new List<float>(); bool inPulse = false;
            for (int i = 0; i < light.Count; i++)
            {
                bool high = light[i] > baseline * 1.25f;
                if (high && !inPulse) pulses.Add(times[i]);
                inPulse = high;
            }
            float slot = material.GetFloat("_PulseSlot"), slots = 8 / slot;
            Expect(pulses.Count >= 1, $"the star pulses at least once in 8 s ({light.Count} frames, peak {Max(light) / baseline:0.00}x)");
            Expect(pulses.Count < slots * .8f, $"pulses come at random, not every slot ({pulses.Count} in {slots:0} slots)");
            int quiet = 0; for (int i = 1; i < pulses.Count; i++) if (pulses[i] - pulses[i - 1] > slot * 1.5f) quiet++;
            Expect(pulses.Count < 2 || quiet > 0 || pulses[0] > slot * 1.5f, "some pulses are further apart than one slot");
            // The beams' axis turns: compare a second apart, modulo half a turn.
            int later = times.FindIndex(t => t > 1); float turned = Mathf.Abs(Mathf.DeltaAngle(angles[0] * 2, angles[later] * 2)) / 2;
            float expected = WorldCatalog.Current.Sun(Id).appearance.coronaSpeed * 360 * times[later];
            Expect(turned > expected * .4f && turned < expected * 1.8f + 5, $"the beams sweep around the star (turned {turned:0}° in {times[later]:0.00} s, expected about {expected:0}°)");
            Save(restShot, "Neutron-system.png"); Save(pulseShot, "Neutron-system-pulse.png");
            float peak = Max(light) / baseline;
            summary = $"System screen: {pulses.Count} random pulses in 8 s ({frames} frames) (star and halo up to {peak:0.00}x their light), beams turned {turned:0}° in {times[later]:0.0} s";
            Debug.Log("ECOSPHERE_NEUTRON_STAR_MEASURE: " + summary + " at " + string.Join(", ", pulses.ConvertAll(t => t.ToString("0.00"))));
        }

        static float Percentile(List<float> values, float at) { var sorted = new List<float>(values); sorted.Sort(); return sorted[Mathf.Clamp((int)(sorted.Count * at), 0, sorted.Count - 1)]; }
        static float Max(List<float> values) { float most = 0; foreach (float value in values) most = Mathf.Max(most, value); return most; }
        static void Save(Texture2D image, string file)
        {
            if (!image) return;
            File.WriteAllBytes(Path.Combine(Application.dataPath, "../Logs/" + file), image.EncodeToPNG()); Destroy(image);
        }

        static IEnumerator Click(Camera view, UnityEngine.UI.Button button)
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            Canvas.ForceUpdateCanvases();
            Vector2 point = RectTransformUtility.WorldToScreenPoint(view, button.transform.position);
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            Expect(hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(button.transform), "the anomaly's Continue button is blocked from pointer input");
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = 1 }); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return null; yield return null;
        }
        static void CaptureResults(ResultsView results, string file)
        {
            var camera = results.View; var target = new RenderTexture(900, 1600, 24); var previous = camera.targetTexture; camera.targetTexture = target; results.Reflow();
            Canvas.ForceUpdateCanvases(); camera.Render(); var old = RenderTexture.active; RenderTexture.active = target;
            var pixels = new Texture2D(900, 1600, TextureFormat.RGB24, false); pixels.ReadPixels(new Rect(0, 0, 900, 1600), 0, 0); pixels.Apply(); RenderTexture.active = old;
            File.WriteAllBytes(Path.Combine(Application.dataPath, "../Logs/" + file), pixels.EncodeToPNG());
            camera.targetTexture = previous; results.Reflow(); target.Release(); Destroy(target); Destroy(pixels);
        }
    }
}
