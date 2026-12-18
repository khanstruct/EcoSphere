using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EcoSphere.Editor
{
    // Islands on the planet's own terrain shader (BarrenPlanet's _Islands and _IceIslands, from the Island and Glacier elements),
    // rendered without a level: a globe like the game's (a primitive sphere with the world's terrain material) whose stats come
    // from an element mix through PlanetStats.Apply, and whose sea level comes from the terrain's own elevation spread, as
    // PlanetSurface sets it. Each terrain style is rendered with islands on and off from the same views:
    // 1. Island raises islands out of the sea (sea turned to land), never the whole sea, and greenery grows on them;
    // 2. Glacier floats ice islands on open water.
    // Run with -executeMethod EcoSphere.Editor.PlanetIslandTools.Check; renders: Logs/islands-<terrain>-*.png.
    public static class PlanetIslandTools
    {
        const int Size = 384;

        public static void Check()
        {
            try { Run(); EditorApplication.Exit(0); }
            catch (Exception exception) { Debug.LogException(exception); EditorApplication.Exit(1); }
        }

        static void Expect(bool value, string message) { if (!value) throw new Exception("Islands: " + message); }

        static void Run()
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var camera = Camera.main; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
            camera.transform.SetPositionAndRotation(new Vector3(0, 0, -5.4f), Quaternion.identity); camera.fieldOfView = 30;
            var light = UnityEngine.Object.FindAnyObjectByType<Light>(); light.transform.rotation = Quaternion.Euler(20, -25, 0);
            var target = new RenderTexture(Size, Size, 24); target.Create(); camera.targetTexture = target;
            var globe = GameObject.CreatePrimitive(PrimitiveType.Sphere); globe.transform.localScale = Vector3.one * 2.6f;
            var renderer = globe.GetComponent<Renderer>();

            // A temperate world with greenery and Island at a minority share; and the same with Glacier in Island's place.
            // Two thirds sea (the share the sea level floods), so islands show among real coastlines.
            const float SeaShare = .65f;
            var input = new double[Enum.GetValues(typeof(ElementId)).Length];
            input[(int)ElementId.Water] = 1500; input[(int)ElementId.Plant] = 600; input[(int)ElementId.Stone] = 300; input[(int)ElementId.Island] = 350;
            var stats = PlanetStatCalculator.Evaluate(input);
            Expect(stats.Islands > .15f, "the Island element gives the Islands stat (" + stats.Islands + ")");
            Expect(stats.VegetationPotential > .1f, "the world has greenery to spread (" + stats.VegetationPotential + ")");
            Expect(stats.IceIslands == 0, "no ice islands without Glacier");
            input[(int)ElementId.Island] = 0; input[(int)ElementId.Glacier] = 350;
            var glacier = PlanetStatCalculator.Evaluate(input);
            Expect(glacier.IceIslands > .15f && glacier.Islands == 0, "the Glacier element gives ice islands, not islands (" + glacier.IceIslands + ")");

            var style = PlanetVisualStyle.Current;
            string report = "";
            foreach (var terrain in style.terrains)
            {
                var material = style.Terrain(terrain.id, null);
                if (!material) continue;
                renderer.sharedMaterial = material;
                float seaLevel = PlanetSurface.SeaLevelFor(material, SeaShare);
                int sea = 0, raised = 0, greened = 0, open = 0, frozen = 0;
                for (int view = 0; view < 4; view++)
                {
                    globe.transform.rotation = Quaternion.Euler(0, view * 90, 0);
                    Texture2D Render(PlanetStats world, float islands, float ice)
                    {
                        var block = new MaterialPropertyBlock(); world.Apply(block);
                        block.SetFloat("_SeaLevel", seaLevel); block.SetVector("_TerrainBounds", PlanetSurface.TerrainBounds(material));
                        block.SetFloat("_Islands", islands); block.SetFloat("_IceIslands", ice);
                        renderer.SetPropertyBlock(block);
                        camera.Render(); var previous = RenderTexture.active; RenderTexture.active = target;
                        var image = new Texture2D(Size, Size, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, Size, Size), 0, 0); image.Apply();
                        RenderTexture.active = previous; return image;
                    }
                    var on = Render(stats, stats.Islands, 0); var off = Render(stats, 0, 0);
                    var iced = Render(glacier, 0, glacier.IceIslands); var unfrozen = Render(glacier, 0, 0);
                    if (view == 0)
                        foreach (var (name, image) in new[] { ("on", on), ("off", off), ("ice", iced), ("ice-off", unfrozen) })
                            File.WriteAllBytes(Path.GetFullPath("Logs/islands-" + terrain.id + "-" + name + ".png"), image.EncodeToPNG());
                    for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++)
                    {
                        if ((x - Size / 2) * (x - Size / 2) + (y - Size / 2) * (y - Size / 2) > (Size * .42f) * (Size * .42f)) continue;
                        var without = off.GetPixel(x, y);
                        if (Water(without))
                        {
                            sea++; var with = on.GetPixel(x, y);
                            if (!Water(with)) { raised++; if (Green(with)) greened++; }
                        }
                        // Open water on the Glacier world (not already its sea ice) that the ice islands turn bright.
                        var plain = unfrozen.GetPixel(x, y);
                        if (Water(plain)) { open++; if (Bright(iced.GetPixel(x, y))) frozen++; }
                    }
                    foreach (var image in new[] { on, off, iced, unfrozen }) UnityEngine.Object.DestroyImmediate(image);
                }
                string line = $"{terrain.id}: sea {sea}, islands {raised} ({100f * raised / Mathf.Max(1, sea):0.0}%), green on them {greened} ({100f * greened / Mathf.Max(1, raised):0}%), ice islands {frozen} ({100f * frozen / Mathf.Max(1, open):0.0}%)";
                Debug.Log("ECOSPHERE_ISLANDS " + line); report += line + "; ";
                Expect(sea > 20000, terrain.id + ": the check world has sea for islands (" + sea + ")");
                Expect(raised > sea * .03f && raised < sea * .5f, terrain.id + ": islands rise from the sea without swallowing it (" + raised + " of " + sea + ")");
                Expect(greened > raised * .1f, terrain.id + ": greenery grows on the islands (" + greened + " of " + raised + ")");
                Expect(frozen > open * .03f && frozen < open * .5f, terrain.id + ": ice islands float on open water (" + frozen + " of " + open + ")");
            }
            Expect(report.Length > 0, "a terrain style to render");
            Debug.Log("ECOSPHERE_ISLANDS_PASSED: " + report);
        }

        static bool Water(Color c) => c.b > c.r * 1.6f && c.b > c.g * .85f && c.b > .06f;
        static bool Green(Color c) => c.g > c.r * 1.2f && c.g > c.b * 1.15f && c.g > .12f;
        static bool Bright(Color c) => c.r > .5f && c.g > .55f && c.b > .6f;
    }
}
