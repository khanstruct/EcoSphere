using System;
using System.Collections;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        internal Transform ReceivingPlanet => planet;
        internal Transform ClusterRoot => cluster;
        internal float LevelSunDepthForChecks => LevelSunZ;
    }

    // Run with GameplayPlanetSmoke via -gameplayPlanetSmoke (DEV mode; launched like the Dyson check). Enters a level through the
    // System screen and Setup, then renders the gameplay view at a phone, a tall phone and a wide shape: the receiving planet
    // must sit where WorldCatalog places it (hanging from the top wall), with its lower part showing across the top half of the
    // play area, behind the cluster and walls, in front of the level sun, and wide on screen.
    public sealed class GameplayPlanetSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch() { if (LaunchFlags.Has("-gameplayPlanetSmoke")) new GameObject("Gameplay planet checks").AddComponent<GameplayPlanetSmoke>(); }
        static void Expect(bool value, string message) { if (!value) throw new Exception("Gameplay planet: " + message); }

        static readonly (string file, int width, int height)[] Shapes = {
            ("GameplayPlanet-phone.png", 900, 1600), ("GameplayPlanet-tall.png", 1080, 2400), ("GameplayPlanet-wide.png", 1920, 1080) };

        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject); yield return null; yield return null;
            var view = FindAnyObjectByType<SystemView>(); view.DismissIntroductionForSmoke(); view.SetSystemNumber(1);
            yield return null; yield return null;
            view.OpenPlanet(0); yield return null; yield return null;
            var prep = FindAnyObjectByType<LevelPrepView>(); prep.DismissSetupTutorialForSmoke();
            prep.ChooseForTest(SphereIds.Fire, SphereIds.Water, SphereIds.Ice, SphereIds.Stone, SphereIds.Sunlight);
            Expect(prep.Begin.interactable, "setup cannot begin");
            prep.Begin.onClick.Invoke();
            for (float t = 0; t < 2f; t += Time.deltaTime) yield return null;
            var game = FindAnyObjectByType<EcoSpherePrototype>(); Expect(game, "the level did not open");

            var catalog = WorldCatalog.Current; var planet = game.ReceivingPlanet;
            float radius = catalog.levelPlanetRadius;
            Expect((planet.position - catalog.LevelPlanetCenter).sqrMagnitude < 1e-4f &&
                Mathf.Abs(planet.lossyScale.x - radius * 2) < 1e-3f, "the planet is placed and sized by the catalog");
            Expect(planet.position.z - radius > game.ClusterRoot.position.z + GameplayGeometry.SphereRadius && planet.position.z - radius > 1.1f &&
                planet.position.z + radius < game.LevelSunDepthForChecks, "the whole globe sits behind the cluster and walls and in front of the level sun");
            float bottom = planet.position.y - radius;
            Expect(bottom < GameplayGeometry.Top - .5f && bottom > (GameplayGeometry.Top + GameplayGeometry.Bottom) * .5f, "the planet's lower part hangs into the top half of the play area");

            foreach (var shape in Shapes)
            {
                game.CaptureGameplay(shape.file, shape.width, shape.height);
                // Measure where the planet lands on that screen through the same fit the capture used.
                var target = new RenderTexture(shape.width, shape.height, 24); game.SetPreviewTarget(target);
                var camera = game.GameplayView; var field = game.PlayableScreenRect;
                Vector2 middle = camera.WorldToScreenPoint(planet.position);
                float onScreen = (camera.WorldToScreenPoint(planet.position + Vector3.right * radius) - camera.WorldToScreenPoint(planet.position)).magnitude;
                float wall = camera.WorldToScreenPoint(new Vector3(0, GameplayGeometry.Top, 0)).y;
                game.SetPreviewTarget(null); target.Release(); Destroy(target);
                Expect(middle.y - onScreen > field.yMin && middle.y - onScreen < wall, shape.file + ": the planet's lower edge is on screen, inside the play area under the top wall");
                Expect(middle.x > field.xMin && middle.x < field.xMax, shape.file + ": the planet is centered over the play area");
                Expect(onScreen * 2 > field.width * .7f, shape.file + ": the planet is wide across the play area (" + onScreen * 2 / field.width + " of its width)");
                Debug.Log("Gameplay planet " + shape.file + ": center " + middle + ", radius " + onScreen + " px, top wall " + wall + ", play area " + field);
            }
            Debug.Log("ECOSPHERE_GAMEPLAY_PLANET_PASSED: the receiving planet's southern half hangs across the top of the play area on phone, tall and wide screens");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
