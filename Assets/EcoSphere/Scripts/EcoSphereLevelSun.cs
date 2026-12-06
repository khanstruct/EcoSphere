using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // The level's system sun, half-risen from the bottom edge of the screen as a reminder of the sun type.
    // It sits in front of the starfield but behind the cannon; the HUD visualizer draws over it.
    public sealed partial class EcoSpherePrototype
    {
        const float LevelSunDepth = 15;
        const int LevelSunSortingOrder = -50;
        SpriteRenderer levelSun;
        float levelSunScale = 1;

        void BuildLevelSun()
        {
            var catalog = WorldCatalog.Current;
            var system = GameServices.Progress.GetSystem(GameServices.Session.SystemNumber);
            var sun = catalog.Sun(system != null ? system.sunTypeId : null) ?? catalog.Sun(catalog.defaultSunTypeId);
            if (sun == null || !sun.sprite) return;
            levelSun = new GameObject("Level sun (" + sun.id + ")").AddComponent<SpriteRenderer>();
            levelSun.sprite = sun.sprite;
            levelSun.sortingOrder = LevelSunSortingOrder;
            var template = catalog.SunMaterial(sun);
            if (template)
            {
                var material = new Material(template) { name = template.name + " (level)" };
                sun.appearance.Apply(material);
                // Shorten the corona so it reaches the cannon base rather than scaling with this very large sun.
                material.SetFloat("_CoronaExtent", Mathf.Clamp(catalog.levelSunTopBelowCannon /
                    (catalog.levelSunRadius * catalog.levelSunCoronaReach), .1f, 1));
                materials.Add(material);
                levelSun.sharedMaterial = material;
            }
            levelSunScale = sun.displayScale;
            PositionLevelSun();
            // A structure around the star: its bands circle the level sun, and its yield rules apply to this level.
            var structure = catalog.Structure(system);
            if (structure != null) { Elements.SetYieldScale(structure.YieldScale); BuildLevelSunBands(structure, sun); }
        }

        void PositionLevelSun()
        {
            if (!levelSun || !view) return;
            var catalog = WorldCatalog.Current;
            // Anchored to the cannon rather than the screen edge, so every screen shape shows the same low arch:
            // the disc top sits below the cannon and the corona (shortened in BuildLevelSun) reaches up to it.
            float top = GameplayGeometry.CannonBase.y - catalog.levelSunTopBelowCannon;
            float radius = catalog.levelSunRadius;
            // _DiscRadius is the disc radius as a fraction of the image's half-width, so the image is
            // radius / _DiscRadius wide on each side. Other types match it through their display scale.
            float discFraction = catalog.animatedSunMaterial ? catalog.animatedSunMaterial.GetFloat("_DiscRadius") : 1;
            float width = radius * 2 / discFraction * levelSunScale;
            levelSun.transform.localScale = Vector3.one * width / levelSun.sprite.bounds.size.x;
            levelSun.transform.position = new Vector3(GameplayGeometry.ClusterCenter.x, top - radius, LevelSunZ);
        }

        // The structure's bands around the level sun: meshes under the sun (so they follow its size and place), back halves just
        // behind it and front halves just in front, both behind the playfield.
        internal readonly List<MeshRenderer> LevelSunBands = new List<MeshRenderer>();
        void BuildLevelSunBands(SunStructureDefinition structure, SunTypeDefinition sun)
        {
            var style = structure.bands;
            float disc = levelSun.sprite.bounds.extents.x * SunBandStyle.DiscFraction;
            foreach (var orbit in style.orbits)
            {
                var material = style.CreateMaterial(orbit, sun, structure.id + " band (level)"); materials.Add(material);
                foreach (bool front in new[] { false, true })
                {
                    var positions = new List<Vector3>(); var uvs = new List<Vector2>(); var triangles = new List<int>();
                    SunBandGeometry.Build(orbit, front, style.segments, style.TextureAspect, positions, uvs, triangles);
                    // Scaled toward the disc around this very large sun, so the belts hug it instead of sweeping across the screen.
                    for (int i = 0; i < positions.Count; i++) positions[i] *= disc * style.levelRadiusScale;
                    float shade = front ? 1 : style.backShade; var colors = new List<Color>();
                    foreach (var _ in positions) colors.Add(new Color(shade, shade, shade, 1));
                    var mesh = new Mesh { name = structure.id + (front ? " band front" : " band back") };
                    mesh.SetVertices(positions); mesh.SetUVs(0, uvs); mesh.SetColors(colors); mesh.SetTriangles(triangles, 0); mesh.RecalculateBounds();
                    generatedMeshes.Add(mesh);
                    var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
                    go.transform.SetParent(levelSun.transform, false);
                    go.GetComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = go.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material;
                    renderer.sortingOrder = LevelSunSortingOrder + (front ? 1 : -1);
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; renderer.receiveShadows = false;
                    LevelSunBands.Add(renderer);
                }
            }
        }
    }
}
