using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace EcoSphere
{
    public sealed class SpherePreview : MonoBehaviour
    {
        // The globe's diameter in a 2-unit-tall view (orthographic size 1): the sphere fills this share of the preview image.
        public const float GlobeScale = 1.65f;
        public static float SphereFraction => GlobeScale / 2;
        public SphereDefinition definition;
        public Texture2D surface;
        public Sprite icon;
        [Tooltip("The body's colour when there is no definition (a sphere drawn from a surface and icon alone, such as a profile sphere).")] public Color surfaceColor = Color.white;
        public Material surfaceMaterial;
        public float rotationSpeed = 12, initialRotation, seaLevel = -.02f;
        public float stoneRuggedness;
        public float iceCoverage;
        public float fireHeat, atmosphereStrength, atmosphereWidth;
        public Color atmosphereColor;
        public PlanetStats planetStats;
        [Tooltip("Seeds world features such as rainbows (the world's seed), matching its gameplay planet.")] public int featureSeed;
        // Each live preview renders its own offscreen stage, StageSpacing apart in a row. A slot is free again only once its preview
        // is destroyed, so two live previews never share a stage (a shared one shows both spheres' icons in each preview).
        public const float StageSpacing = 10;
        static readonly HashSet<int> occupiedStages = new HashSet<int>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStages() { occupiedStages.Clear(); Created = 0; }
        int stageSlot = -1;
        // For the checks: previews made this session and where this one's stage sits.
        internal static int Created { get; private set; }
        internal Vector3? StagePosition => stage ? stage.transform.position : (Vector3?)null;
        GameObject stage;
        Transform globe, badge, twin;
        BadgeFlicker flicker;   // a flickering badge's pictures (no sound on setup)
        SphereShape shape;
        float elapsed;
        RenderTexture target;
        Material material;
        public Camera PreviewCamera { get; private set; }
        PlanetMoons moons;
        PlanetAurora aurora;
        internal PlanetAurora Aurora => aurora;
        PlanetRing ring;
        internal PlanetRing Ring => ring;
        PlanetRainbows rainbows;
        internal PlanetRainbows Rainbows => rainbows;
        internal PlanetMoons Moons => moons;
        public Renderer BodyRenderer { get; private set; }
        public Quaternion SurfaceRotation => globe ? globe.localRotation : Quaternion.identity;
        public void ConfigurePlanet(CompletedWorld world,Material planetMaterial,float spin=2)
        {
            var style=PlanetVisualStyle.Current;
            surfaceMaterial=style ? style.Terrain(world.terrainStyleId,planetMaterial) : planetMaterial;planetStats=world.AppearanceStats;featureSeed=world.terrainSeed;
            seaLevel=world.seaLevel;initialRotation=world.rotation;rotationSpeed=spin;
            stoneRuggedness=world.stoneRuggedness;iceCoverage=world.iceCoverage;fireHeat=world.fireHeat;
            atmosphereColor=world.atmosphereColor;atmosphereStrength=world.atmosphereStrength;atmosphereWidth=world.atmosphereWidth;
        }
        void Start()
        {
            if (definition) { surface = definition.surface; icon = definition.icon; }
            int layer = 30;
            stage = new GameObject("Sphere preview stage");
            stageSlot = 0; while (!occupiedStages.Add(stageSlot)) stageSlot++;
            Created++;
            stage.transform.position = new Vector3(stageSlot * StageSpacing, -1000, 0);
            shape = definition ? definition.shape : SphereShape.Sphere;
            var sphere = SphereShapes.CreateBody(shape, "Preview body");
            BodyRenderer = sphere.GetComponent<Renderer>();
            sphere.transform.SetParent(stage.transform, false); sphere.layer = layer;
            globe = sphere.transform; globe.localScale = Vector3.one * GlobeScale;
            globe.localRotation = SphereShapes.Orientation(shape, 0, rotationSpeed, initialRotation);
            material = surfaceMaterial ? new Material(surfaceMaterial) : new Material(Shader.Find(definition && definition.unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit"));
            if (surfaceMaterial) { material.SetFloat("_SeaLevel", seaLevel); material.SetFloat("_StoneRuggedness",stoneRuggedness); material.SetFloat("_IceCoverage",iceCoverage); }
            else
            {
                material.SetTexture("_BaseMap", surface); material.SetColor("_BaseColor", definition ? definition.surfaceTint : surfaceColor);
                material.SetFloat("_Smoothness", .35f);
                SphereShapes.ApplyFinish(material, shape);
            }
            sphere.GetComponent<Renderer>().sharedMaterial = material;
            if(surfaceMaterial)
            {
                material.SetFloat("_FireHeat",fireHeat);
                var stats=planetStats ?? PlanetStats.Legacy(stoneRuggedness,iceCoverage,fireHeat,atmosphereColor,atmosphereStrength,atmosphereWidth);
                var block=new MaterialPropertyBlock();stats.Apply(block);block.SetVector("_TerrainBounds",PlanetSurface.TerrainBounds(material));sphere.GetComponent<Renderer>().SetPropertyBlock(block);
                var atmosphere=PlanetAtmosphere.Create(globe);
                if(atmosphere)atmosphere.SetAppearance(stats.atmosphereColor,stats.AtmosphereDensity,stats.atmosphereWidth);
                var clouds=PlanetClouds.Create(globe);if(clouds)clouds.SetAppearance(stats);
                rainbows=PlanetRainbows.Create(globe,clouds);if(rainbows)rainbows.SetAppearance(stats,featureSeed);
                moons=PlanetMoons.Create(globe);if(moons){moons.SetAppearance(stats);moons.Settle();}
                aurora=PlanetAurora.Create(globe);if(aurora)aurora.SetAppearance(stats);
                ring=PlanetRing.Create(globe);if(ring){ring.SetAppearance(stats,featureSeed);ring.Settle();}
            }
            SphereGlow.Create(stage.transform,definition,1.65f,layer);
            var symbol = new GameObject("Sphere icon"); symbol.layer = layer;
            symbol.transform.SetParent(stage.transform, false); symbol.transform.localPosition = new Vector3(0, 0, -.85f);
            symbol.AddComponent<SpriteRenderer>(); badge = symbol.transform; FitBadge();
            if (definition && definition.flatBadge) BodyRenderer.enabled = false;
            if (icon) flicker = BadgeFlicker.For(definition);
            if (definition && definition.twinBadge && icon)   // a second copy over the first, turning the other way
            {
                var second = new GameObject("Sphere twin icon"); second.layer = layer;
                second.transform.SetParent(stage.transform, false); second.transform.localPosition = new Vector3(0, 0, -.86f);
                second.AddComponent<SpriteRenderer>().sprite = icon; second.GetComponent<SpriteRenderer>().sortingOrder = 1;
                second.transform.localScale = symbol.transform.localScale; twin = second.transform;
            }
            var cameraObject = new GameObject("Sphere preview camera");
            cameraObject.transform.SetParent(stage.transform, false); cameraObject.transform.localPosition = new Vector3(0,0,-4);
            PreviewCamera = cameraObject.AddComponent<Camera>(); PreviewCamera.orthographic = true; PreviewCamera.orthographicSize = 1;
            PreviewCamera.nearClipPlane = .1f; PreviewCamera.farClipPlane = 7;
            PreviewCamera.clearFlags = CameraClearFlags.SolidColor; PreviewCamera.backgroundColor = Color.clear;
            PreviewCamera.cullingMask = 1 << layer;
            target = new RenderTexture(256,256,24,RenderTextureFormat.ARGB32); target.Create();
            PreviewCamera.targetTexture = target;
            PreviewCamera.aspect = 1;
            // A planet with moons or a ring zooms out just enough to keep its outermost visible orbit, or its ring, in frame.
            float extent=Mathf.Max(moons ? moons.Extent : 0,ring ? ring.Extent : 0);
            if(extent>0)PreviewCamera.orthographicSize=Mathf.Max(1,extent*globe.localScale.x*1.04f);
            var image=GetComponent<RawImage>();image.texture = target;
            if(surfaceMaterial)
            {
                var style=PlanetVisualStyle.Current;
                if(style && style.previewMaterial)image.material=style.previewMaterial;
            }
        }
        // A flat badge is its icon alone, the size of the globe; other spheres show a small icon over their ball.
        void FitBadge()
        {
            var renderer = badge.GetComponent<SpriteRenderer>(); renderer.sprite = icon;
            float iconWidth = definition ? definition.IconWidth(GlobeScale, 1.05f) : 1.05f;
            if (icon) badge.localScale = Vector3.one * iconWidth / icon.bounds.size.x;
        }
        // Changes what a definition-less preview shows while it runs (a profile sphere as the player picks its look): the
        // surface it turns, the body's colour and the icon over it. Before Start, Start reads the same fields.
        public void SetLook(Texture2D surface, Sprite icon, Color color)
        {
            if (definition) throw new System.InvalidOperationException("A sphere definition sets its own look");
            this.surface = surface; this.icon = icon; surfaceColor = color;
            if (!material) return;
            material.SetTexture("_BaseMap", surface); material.SetColor("_BaseColor", color);
            FitBadge();
        }
        void Update()
        {
            if (!globe) return;
            elapsed += Time.deltaTime;
            globe.localRotation = SphereShapes.Orientation(shape, elapsed, rotationSpeed, initialRotation);
            if (badge && flicker != null)
            {
                if (flicker.Step(Time.deltaTime)) badge.GetComponent<SpriteRenderer>().sprite = flicker.Sprite;
                badge.localRotation = flicker.Rotation;
            }
            else if (badge && definition) badge.localRotation = definition.BadgeRotation(elapsed);   // badgeSpin: the icon turns in place
            if (twin && definition) twin.localRotation = definition.TwinBadgeRotation(elapsed);
        }
        void OnEnable(){if(stage)stage.SetActive(true);}
        void OnDisable(){if(stage)stage.SetActive(false);}
        void OnDestroy()
        {
            if (stage) Destroy(stage);
            if (stageSlot >= 0) occupiedStages.Remove(stageSlot);
            if (target) { target.Release(); Destroy(target); }
            if (material) Destroy(material);
        }
    }
}
