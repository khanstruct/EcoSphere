using TMPro;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EcoSphere
{
    [RequireComponent(typeof(LevelAudio))]
    public sealed partial class EcoSpherePrototype : MonoBehaviour
    {
        public enum LevelLayout { StoneTutorial, FirstTutorial, Procedural }
        [Header("Level layout")]
        public LevelLayout levelLayout = LevelLayout.StoneTutorial;
        bool ProceduralLayout => levelLayout==LevelLayout.Procedural;
        bool StoneTutorial => levelLayout == LevelLayout.StoneTutorial;
        [Header("Approved artwork")]
        public Material receivingPlanetMaterial;
        const int StoneType = 3;
        public TMP_FontAsset uiFont;
        public Sprite leftArm, rightArm, foreground;
        [Header("Space backdrop")]
        public Sprite starfield, twinkleStar;
        [Header("Turn settings")]
        public float shotSpeed = 13;
        public float rotationDegrees = 24;
        public float rotationDuration = .65f;
        [Header("Level resource target")]
        [Min(1)] public int abundanceGoal = ElementScoring.Abundance;
        // Whether this world can award recipe discoveries (its flares and threshold guides follow the same rule).
        public bool RecipesEnabled => preparedWorld == null || preparedWorld.rules.recipeDiscoveries;
        // Whether this level can self-match (and so shows the self-match line): recipes on, and self-matches unlocked (ScoringSettings).
        public bool SelfMatchesShown => RecipesEnabled && composition.SelfMatchesEnabled;
        // The world this level plays (null for a level without one).
        internal WorldRecord PreparedWorld => preparedWorld;
        int score;
        readonly HashSet<int> releasedNaturalSpheres=new HashSet<int>();
        bool stoneReleased=>releasedNaturalSpheres.Contains(StoneType);
        public const float VisualScale = GameplayGeometry.SphereScale;
        public const float Radius = GameplayGeometry.SphereRadius;
        int InitialRings => preparedWorld?.rules.clusterRings ?? GameplayGeometry.DefaultClusterRings;
        const float Left = GameplayGeometry.Left, Right = GameplayGeometry.Right, Top = GameplayGeometry.Top, Bottom = GameplayGeometry.Bottom;
        readonly Vector2 center = GameplayGeometry.ClusterCenter;
        readonly BoardRules board = new BoardRules();
        readonly ShotSelector shotSelector = new ShotSelector();
        readonly Dictionary<Vector2Int, GameObject> visuals = new Dictionary<Vector2Int, GameObject>();
        readonly BoardCollisionSnapshot collisionSnapshot = new BoardCollisionSnapshot();
        readonly List<Vector2> aimPoints = new List<Vector2>(13);
        // The aim line's stretch out of the far portal (the Wormhole), drawn as a second line.
        readonly List<Vector2> aimBeyondPoints = new List<Vector2>(13);
        LineRenderer aimBeyond;
        void SyncAimBeyond() { if (aimBeyond) aimBeyond.enabled = aim.enabled && aimBeyondPoints.Count > 1; }
        readonly double[] totals = new double[Enum.GetValues(typeof(ElementId)).Length];
        ElementLedger elementLedger;
        // Every gameplay element gain goes through this ledger.
        internal ElementLedger Elements => elementLedger ??= new ElementLedger(totals);
        readonly float[] shown = new float[Enum.GetValues(typeof(ElementId)).Length];
        readonly List<Material> materials = new List<Material>();
        readonly List<Sprite> generatedSprites = new List<Sprite>();
        readonly List<Mesh> generatedMeshes = new List<Mesh>();
        Transform cluster, gun, gunArtwork, leftHinge, rightHinge, halo, planet;
        Camera view;
        SpaceBackground spaceBackground;
        LevelAudio levelAudio;
        GameObject loaded, projectile;
        Material lineMaterial;
        LineRenderer aim;
        LineRenderer cannonBacking;
        Vector2 direction = Vector2.up, projectileDirection;
        int loadedType, matchedCount, shots, lost, lastMatch, lastRelease, ricochets;
        bool ready, complete, failed, armBusy;
        int shotRicochets;
        bool shotHasElementCallout;
        sealed class CannonContactPart
        {
            public Transform transform;
            public Vector2[] vertices;
            public ushort[] triangles;
        }
        readonly List<CannonContactPart> cannonContacts = new List<CannonContactPart>();
        float spinAngle;
        TMP_Text status;
        TMP_FontAsset font;
        bool smoke;
        public int CellCount => board.Cells.Count;

        void Start()
        {
            bool planetTesting = LaunchFlags.Has("-planetSmoke");
            smoke = LaunchFlags.Has("-ecosphereSmoke") || LaserTesting || TutorialTesting || planetTesting || FirstTutorialTesting || SphereDataTesting || CompositionTesting;
            InitializeSphereData();
            BuildWorld();
            levelAudio = GetComponent<LevelAudio>();
            if (!levelAudio) levelAudio = gameObject.AddComponent<LevelAudio>();
            levelAudio.Initialize();
            BuildInterface();
            BuildBoard();
            CaptureCompositionBaseline();
            ApplyInfestation();
            if (planet) planet.GetComponent<PlanetSurface>().SetClimate(PlanetClimate.For(preparedWorld));   // Close to / Far From the Sun
            if (planet && preparedWorld != null) planet.GetComponent<PlanetSurface>().SetFeatureSeed(preparedWorld.seed);   // rainbows, as in its previews
            ApplyEclipse();
            ApplyHive();
            ApplySmog();
            ApplyChaos();
            ApplySingularity();
            ApplyFrozenCluster();
            ApplyContinuousRotation();
            ApplyIceAge();
            ApplyDefenseGrid();
            ApplyBloom();
            ApplyDepletion();   // after the chambers: the shot counter sits on the cannon
            ApplySupernova();
            worldTargeting = TargetingLevel.For(preparedWorld);   // Dark Matter hides the targeting line
            LoadNext();
            // A level holding a natural sphere first shows it (EcoSphereNaturalIntro); its tutorial follows.
            Action openingTutorial = null;
            if (levelLayout==LevelLayout.FirstTutorial && (!smoke || FirstTutorialTesting)) openingTutorial = () => ShowTutorial(AimLesson);
            else if (StoneTutorial && (!smoke || TutorialTesting)) openingTutorial = () => ShowTutorial(NaturalLesson);
            else if (DueOnceLesson() is int once && once >= 0) openingTutorial = () => ShowTutorial(once);
            StartLevel(openingTutorial);
            if (CompositionTesting) StartCoroutine(CompositionSmokeRun());
            else if (SphereDataTesting) StartCoroutine(SphereDataSmokeRun());
            else if (FirstTutorialTesting) StartCoroutine(FirstTutorialSmokeRun());
            else if (planetTesting) StartCoroutine(PlanetSmokeRun());
            else if (TutorialTesting) StartCoroutine(TutorialSmokeRun());
            else if (LaserTesting) StartCoroutine(LaserSmokeRun());
            else if (smoke) StartCoroutine(SmokeRun());
        }

        Material Surface(Texture2D texture, bool unlit = false)
        {
            var material = new Material(Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit"));
            material.name = texture ? texture.name + " material" : "Planet material";
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            if (!unlit) { material.SetFloat("_Smoothness", .35f); material.SetFloat("_Metallic", .05f); }
            materials.Add(material); return material;
        }

        LineRenderer Line(string name, Transform parent, Color color, float width, int order = 0)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = lineMaterial; line.useWorldSpace = false;
            line.startColor = line.endColor = color; line.startWidth = line.endWidth = width;
            line.numCapVertices = 6; line.sortingOrder = order;
            return line;
        }

        void ApplySurface(Renderer renderer, Material material, Texture2D texture, Color color)
        {
            renderer.sharedMaterial = material;
            // Explicit per-renderer data also keeps dynamic texture selection independent of SRP batching.
            var properties = new MaterialPropertyBlock();
            properties.SetTexture("_BaseMap", texture ? texture : Texture2D.whiteTexture);
            properties.SetColor("_BaseColor", color);
            renderer.SetPropertyBlock(properties);
        }

        SpriteRenderer SpritePart(string name, Sprite sprite, Transform parent, Vector3 position,
            float width, int order)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var renderer = go.AddComponent<SpriteRenderer>(); renderer.sprite = sprite;
            renderer.sortingOrder = order;
            if (sprite) go.transform.localScale = Vector3.one * width / sprite.bounds.size.x;
            return renderer;
        }

        void BuildWorld()
        {
            view = new GameObject("Portrait Camera").AddComponent<Camera>();
            view.tag = "MainCamera"; view.orthographic = true;
            view.gameObject.AddComponent<AudioListener>();
            view.transform.position = new Vector3(0, 0, -25);
            view.backgroundColor = new Color(.018f, .028f, .065f); view.clearFlags = CameraClearFlags.SolidColor;
            view.nearClipPlane = .1f; view.farClipPlane = 60;
            FitCamera();
            spaceBackground = new GameObject("Space backdrop").AddComponent<SpaceBackground>();
            spaceBackground.gameObject.layer = 29;
            spaceBackground.Initialize(view, starfield, twinkleStar);
            BuildLevelSun();
            var light = new GameObject("Upper-left soft light").AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = 1.35f;
            light.transform.rotation = Quaternion.Euler(35, -30, 0);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.48f, .5f, .6f);
            lineMaterial = new Material(Shader.Find("Sprites/Default")); materials.Add(lineMaterial);
            foreach (var definition in Catalog.spheres)
            {
                var material = Surface(definition.surface, definition.unlit);
                SphereShapes.ApplyFinish(material, definition.shape);
                sphereMaterials.Add(definition.id, material);
            }
            cluster = new GameObject("Rotating hex cluster").transform; cluster.position = center;
            coreSphere = MakeSphere("Black hole core", -1, cluster, Vector3.zero);
            halo = SpritePart("Pulsing core halo", coreHalo, cluster, new Vector3(0, 0, .6f), 1.8f * VisualScale, -1).transform;
            // The receiving world hangs from the top wall behind the cluster, placed by the catalog; its surface rotates independently.
            var globe = GameObject.CreatePrimitive(PrimitiveType.Sphere); globe.name = "Receiving planet";
            var worldCatalog = WorldCatalog.Current;
            globe.transform.position = worldCatalog.LevelPlanetCenter;
            globe.transform.localScale = Vector3.one * worldCatalog.levelPlanetRadius * 2;
            Destroy(globe.GetComponent<Collider>()); planet = globe.transform;
            var planetStyle=PlanetVisualStyle.Current;
            if(planetStyle)receivingPlanetMaterial=planetStyle.Terrain(preparedWorld.terrainStyleId,receivingPlanetMaterial);
            var pm = receivingPlanetMaterial ? new Material(receivingPlanetMaterial) : Surface(null);
            if (receivingPlanetMaterial) materials.Add(pm);
            globe.GetComponent<Renderer>().sharedMaterial = pm;
            globe.AddComponent<PlanetSurface>();
            // A boss in the planet's place (BuildLevelSun draws it there): the planet keeps working but is not drawn.
            if (LevelSunAtPlanet) globe.AddComponent<ConcealedPlanet>();
            BuildPlayAreaBorder();
            BuildGun();
        }

        void FitCamera()
        {
            // Keep a 9 x 16 playfield completely visible, including in a landscape editor Game view.
            FitPresentation();
        }

        // The cannon's foreground covers the loaded sphere and the hinges; anything drawn on the cannon (Depletion's counter) sits above it.
        const int CannonForegroundOrder = 7;
        void BuildGun()
        {
            // The aiming transform sits at the authored pivot; the artwork origin stays at the cannon base when straight.
            var cannonStyle = AmmoChamberStyle.Current;
            gun = new GameObject("Aiming cannon").transform; gun.position = (Vector3)cannonStyle.Pivot + new Vector3(0, 0, -1);
            gunArtwork = new GameObject("Scaled cannon artwork").transform;
            gunArtwork.SetParent(gun, false); gunArtwork.localScale = Vector3.one * VisualScale * cannonStyle.cannonScale;
            gunArtwork.localPosition = new Vector3(0, -cannonStyle.pivotHeight, 0);
            var backing = Line("Rigid interior backing", gunArtwork, new Color(.035f, .045f, .06f), .29f * VisualScale, 2);
            cannonBacking = backing;
            backing.positionCount = 33;
            for (int i = 0; i < 33; i++)
            {
                float a = (190 + i * 160f / 32) * Mathf.Deg2Rad;
                backing.SetPosition(i, new Vector3(Mathf.Cos(a) * .87f, .55f + Mathf.Sin(a) * .78f, .3f));
            }
            leftHinge = MakeArm("Left arm hinge", leftArm, new Vector3(-.82f, .05f, -.2f), new Vector2(.31f, .074f));
            rightHinge = MakeArm("Right arm hinge", rightArm, new Vector3(.82f, .05f, -.2f), new Vector2(.69f, .074f));
            SpritePart("Foreground covers hinges and sphere", foreground, gunArtwork, new Vector3(0, -.27f, -.7f), 2.38f, CannonForegroundOrder);
            foreach (var part in gunArtwork.GetComponentsInChildren<SpriteRenderer>())
                if (part.sprite) cannonContacts.Add(new CannonContactPart {
                    transform = part.transform, vertices = part.sprite.vertices, triangles = part.sprite.triangles });
            aim = Line("Loaded element aiming line", transform, ColorFor(activeSphereTypes[0]), .03f, 9);
            aim.positionCount = 2;
            aimBeyond = Line("Aiming line beyond a portal", transform, ColorFor(activeSphereTypes[0]), .03f, 9);
            aimBeyond.positionCount = 0;
            BuildChambers();
            BuildPowerupSlots();
        }

        Transform MakeArm(string name, Sprite source, Vector3 position, Vector2 pivot)
        {
            var hinge = new GameObject(name).transform; hinge.SetParent(gunArtwork, false); hinge.localPosition = position;
            if (source)
            {
                var adjusted = Sprite.Create(source.texture, source.rect, pivot, source.pixelsPerUnit);
                generatedSprites.Add(adjusted);
                var arm = SpritePart(name + " artwork", adjusted, hinge, Vector3.zero, .84f, 5);
                // Arms pivot about the circular joint; sprite remains behind front shell.
                arm.transform.localScale = Vector3.one * 1.72f / adjusted.bounds.size.y;
            }
            return hinge;
        }

        GameObject MakeSphere(string name, int type, Transform parent, Vector3 local)
        {
            var definition = Definition(type);
            var root = MakeSphereModel(name, parent, local, definition.shape, sphereMaterials[type], definition.surface, definition.surfaceTint, type < 0 ? 8 : 12);
            var appearance = root.GetComponent<SphereAppearance>();
            appearance.glow=SphereGlow.Create(root.transform,definition,Radius*2,root.layer);
            appearance.definition=definition;   // the icon's spin (badgeSpin)
            // A flat badge is its icon alone: the ball under it stays hidden.
            if (type >= 0 && definition.flatBadge) appearance.surface.GetComponent<Renderer>().enabled = false;
            if (IsLaser(type)) MakeLaserDisplay(root, definition);
            else if (type >= 0)
            {
                appearance.icon = SpritePart("Camera-facing type icon", definition.icon,
                    root.transform, new Vector3(0, 0, -.47f * VisualScale), definition.IconWidth(Radius * 2, .5f * VisualScale), 4).transform;
                if (definition.HasCountdown) MakeCountdown(root, definition);   // e.g. the Time Bomb's digits on its face
                appearance.flicker = BadgeFlicker.For(definition);   // e.g. the Arc Beam's sparks
                if (definition.twinBadge)   // a second copy over the first, turning the other way (the Plasma Beam)
                    appearance.twin = SpritePart("Camera-facing twin icon", definition.icon,
                        root.transform, new Vector3(0, 0, -.48f * VisualScale), definition.IconWidth(Radius * 2, .5f * VisualScale), 5).transform;
            }
            return root;
        }

        // A sphere's spinning body alone (no glow or icon): every board sphere, and Ice Age's typeless snowballs.
        GameObject MakeSphereModel(string name, Transform parent, Vector3 local, SphereShape shape, Material material, Texture2D surface, Color tint, float spin)
        {
            var root = new GameObject(name); root.transform.SetParent(parent, false); root.transform.localPosition = local;
            var mesh = SphereShapes.CreateBody(shape, "Rotating surface");
            mesh.transform.SetParent(root.transform, false); mesh.transform.localScale = Vector3.one * Radius * 2;
            ApplySurface(mesh.GetComponent<Renderer>(), material, surface, tint);
            var appearance = root.AddComponent<SphereAppearance>(); appearance.surface = mesh.transform; appearance.shape = shape;
            appearance.spin = spin;
            return root;
        }

        void BuildBoard()
        {
            releasedNaturalSpheres.Clear();
            if(BuildStarfallBoard()){}   // Starfall's rows replace the cluster
            else if(ProceduralLayout)ProceduralCluster.Populate(board,activeSphereTypes,InitialRings,preparedWorld.seed,preparedWorld.rules.clustering,WorldCatalog.Current.clusterGroups);
            else if(StoneTutorial)StoneTutorialLayout.Populate(board,activeSphereTypes,InitialRings);
            else
            {
                // Authored opening topology; element identities come from the selected loadout.
                for(int q=-InitialRings;q<=InitialRings;q++)for(int r=-InitialRings;r<=InitialRings;r++)
                {
                    if(Mathf.Abs(q+r)>InitialRings || (q==0 && r==0))continue;
                    var cell=new Vector2Int(q,r);Vector2 point=BoardRules.Position(cell);
                    board.Cells.Add(cell,point.x<-.0001f || (Mathf.Abs(point.x)<=.0001f && point.y<0) ? activeSphereTypes[0] : activeSphereTypes[1]);
                }
            }
            ApplyNaturalPlacements();
            foreach(var cell in board.Cells)visuals.Add(cell.Key,MakeBoardSphere(cell.Key,cell.Value));
        }
        GameObject MakeBoardSphere(Vector2Int cell,int type)=>MakeSphere(Definition(type).displayName+" "+cell,type,cluster,BoardRules.Position(cell));
        void ApplyNaturalPlacements()
        {
            foreach(var natural in preparedWorld.naturalSpheres)
            {
                var cell=NaturalCell(natural);
                if(!board.Cells.ContainsKey(cell) || (!starfall && !NaturalOccurrence.IsAllowedCell(cell,InitialRings)))throw new System.InvalidOperationException("Natural sphere placement lies outside the cluster or touches the core");
                board.Cells[cell]=natural.sphereId;
            }
        }
        // Whether this cell still holds the natural sphere the world placed there (authored or rolled; see NaturalOccurrence).
        // Where each natural sphere is now, when not its world cell: Starfall lays them out in its rows, and Chaos shuffles them.
        Dictionary<NaturalSpherePlacement,Vector2Int> naturalCells=new Dictionary<NaturalSpherePlacement,Vector2Int>();
        Vector2Int NaturalCell(NaturalSpherePlacement natural)=>naturalCells.TryGetValue(natural,out var cell) ? cell : natural.cell;
        // Or a sphere nature put there during play (BoardRules.Natural: a Volcano's Lava).
        bool IsNaturalPlacement(Vector2Int cell,int type)=>(preparedWorld!=null && preparedWorld.naturalSpheres.Exists(natural=>NaturalCell(natural)==cell && natural.sphereId==type)) ||
            (board.Natural.Contains(cell) && board.Cells.TryGetValue(cell,out int placed) && placed==type);
        void LoadNext()
        {
            if (complete || failed) return;
            bool advanced = !(shots == 0 && LaserTesting);
            // A sphere displaced by a power-up waits at the front of the ring's line (AmmoRing.Push), so it comes back first.
            if (!advanced) loadedType = LaserType;
            else if (!TryLoadFromRing(out loadedType)) return;
            loaded = MakeSphere("Loaded " + Definition(loadedType).displayName, loadedType, gun, LoadedLocal);
            AfterLoad(advanced);
            ready = true; status.text = AimStatus;
            FinishShotRecording();   // Time Warp: the shot has played out
            QueueThresholdLessons();
            if (((StoneTutorial && (!smoke || TutorialTesting)) || (levelLayout==LevelLayout.FirstTutorial && (!smoke || FirstTutorialTesting)) ||
                (pendingTutorial == SelfLineLesson && !smoke)) && pendingTutorial >= 0)
                ShowTutorial(pendingTutorial);
        }

        void Update()
        {
            FitCamera();
            if (tutorialPaused || Time.frameCount <= tutorialResumeFrame) return;
            if (halo) halo.localScale = Vector3.one * (1.8f * VisualScale / coreHalo.bounds.size.x) * (1 + .035f * Mathf.Sin(Time.time * 2));
            SpinContinuously();   // Continuous Rotation: the cluster's steady turn
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame && !smoke)
                GameServices.UI.Retry();
            if (ready && !smoke && !LevelPopupOpen) HandleShooterInput();
            // Only show the guide once the cannon sphere has settled, not while the ring is turning.
            // No line at all when the level's targeting is None (Dark Matter).
            aim.enabled = ready && loaded && !touchCancelled && ringTurn == null && Targeting > TargetingLevel.None;
            if (aim.enabled)
            {
                Vector2 muzzle = (Vector2)loaded.transform.position + direction * (.55f * VisualScale);
                collisionSnapshot.Refresh(board.Cells.Keys,cluster.localToWorldMatrix,CoreCenter);
                var path=Definition(loadedType).FiresBeam ? BeamPath(muzzle,direction)   // a beam goes straight, through spheres and drones
                    : Targeting>=TargetingLevel.Full ? TraceFullAim(muzzle,direction)   // Scope: the shot's whole way, to where it lands or leaves
                    : ProjectileSimulation.Trace(muzzle,direction,(Right-Left)*.75f,
                    PlayBounds,collisionSnapshot.Centers,ShotReach,aimPoints,FieldFor(loadedType),DroneBlockers(ShotRadius),Portals,aimBeyondPoints);
                aim.positionCount = path.Count;
                for (int i = 0; i < path.Count; i++) aim.SetPosition(i, new Vector3(path[i].x, path[i].y, -2));
                // A multicolor sphere (Rainbow) runs its gradient along the line; others use their color.
                var loadedDefinition = Definition(loadedType);
                if (loadedDefinition.HasGradient) aim.colorGradient = loadedDefinition.colorGradient;
                else
                {
                    var c = loadedDefinition.color;
                    aimSolid.SetKeys(new[] { new GradientColorKey(c, 0), new GradientColorKey(c, 1) }, new[] { new GradientAlphaKey(c.a, 0), new GradientAlphaKey(c.a, 1) });
                    aim.colorGradient = aimSolid;
                }
                if (Definition(loadedType).FiresBeam) aimBeyondPoints.Clear();
                aimBeyond.positionCount = aimBeyondPoints.Count;
                for (int i = 0; i < aimBeyondPoints.Count; i++) aimBeyond.SetPosition(i, new Vector3(aimBeyondPoints[i].x, aimBeyondPoints[i].y, -2));
                aimBeyond.colorGradient = aim.colorGradient;
            }
            ShowLandingOutline();   // Scope: where the shot will settle
            FitLoadedToShot();   // the Needle Shot: the loaded sphere at the shot's size
            if (projectile) AdvanceProjectile(Mathf.Min(Time.deltaTime, .1f) * shotSpeed);
            SyncShotOverlays();   // the Needle Shot: its needle over the loaded sphere and the shot in flight
            SyncAmmoGlows();   // Amplify, Suppress, Siphon: the loaded sphere's glow
            SyncMagnetism();   // the Magnetic Shot: its dots and hum
            UpdateEclipse();
            UpdateDefenseGrid();
            UpdateStarfall();
            UpdateVisualizer();
            SyncCannonCopies();   // e.g. the Mirror Shot: the cannon's ammo shown as two copies
            SyncSeedRoots();   // the Seed: roots around the loaded sphere
            SyncPortals();   // the Wormhole: its portals open, spinning, while it lasts
            SyncSmogLight();   // Illuminate: spheres under smog show while it lasts
            UpdatePowerupDials();   // e.g. the Time Warp's watch hands
            UpdateTurnsLeft();   // e.g. Stasis's turns left
        }


        readonly Gradient aimSolid = new Gradient();
        // The level's targeting (TargetingLevel): 0 no line, 1 the normal line, 2 the full line with the landing outline. A lasting
        // Event that restoresTargeting (Illuminate) lifts the world's penalty (Dark Matter) while it lasts, without raising it past
        // normal; each lasting power-up that raisesTargeting (Scope, one entry per use) then adds its steps, up to Full.
        int worldTargeting = TargetingLevel.Normal;
        internal int Targeting
        {
            get
            {
                int level = LastingWith(powerup => powerup.restoresTargeting) ? Mathf.Max(worldTargeting, TargetingLevel.Normal) : worldTargeting;
                foreach (var entry in lasting) level += entry.powerup.targetingSteps;
                return Mathf.Clamp(level, TargetingLevel.None, TargetingLevel.HighestBuilt);
            }
        }
        void Fire()
        {
            if (tutorialPaused || !ready || !loaded || armBusy) return;
            FinishRingTurn();
            CaptureShot();   // Time Warp: the level as this shot leaves, to undo it
            ForgetEmptyNatural();   // an erupted sphere's natural mark goes with it, never to what fills its cell
            int copies = ShotCopies; RestoreCannonCopies();   // e.g. the Mirror Shot: two conjoined copies, still one shot
            SowSeed();   // the Seed: its roots leave with the shot
            ready = false; shots++; SpendShot(); MarkSupernovaShot(); ClearLoadedPowerup(); shotEarning = true;
            shotRicochets = 0; shotHasElementCallout = false; struckThisShot.Clear();
            if (Definition(loadedType).FiresBeam) { StartCoroutine(FireBeam()); StartCoroutine(ReleaseArms()); return; }   // the Plasma Beam stays in the cannon
            if (levelAudio) levelAudio.Shoot(ShotSound);   // e.g. the Needle Shot's own sound
            projectile = loaded; loaded = null;
            float cannonScale = projectile.transform.localScale.x;
            projectile.transform.SetParent(transform, true);
            // The Needle Shot: it flies at the shot's size, however far the cannon's easing had got.
            if (cannonScale > 0 && !Mathf.Approximately(cannonScale, ShotScale)) projectile.transform.localScale *= ShotScale / cannonScale;
            projectileDirection = direction.normalized;
            LaunchFormation(copies); TrackShotCopies();
            status.text = "SHOT IN FLIGHT";
            StartCoroutine(ReleaseArms());
        }

        IEnumerator ReleaseArms()
        {
            armBusy = true;
            for (float t = 0; t < .22f; t += Time.deltaTime)
            {
                float open = Mathf.Sin(Mathf.Clamp01(t / .22f) * Mathf.PI) * 11;
                leftHinge.localRotation = Quaternion.Euler(0, 0, open);
                rightHinge.localRotation = Quaternion.Euler(0, 0, -open);
                yield return null;
            }
            leftHinge.localRotation = rightHinge.localRotation = Quaternion.identity; armBusy = false;
        }

        // One straight stretch of flight with its contacts (walls, deflectors, attachment, the bottom).
        void AdvanceStraight(float remaining)
        {
            collisionSnapshot.Refresh(board.Cells.Keys,cluster.localToWorldMatrix,CoreCenter);
            var bounds=PlayBounds;
            for(int iteration=0;iteration<ProjectileSimulation.MaximumContacts && remaining>.00001f && projectile;iteration++)
            {
                Vector2 origin=projectile.transform.position;
                var contact=ProjectileSimulation.Sweep(origin,projectileDirection,remaining,bounds,collisionSnapshot.Centers,ShotReach,DroneBlockers(ShotRadius),Portals);
                contact=LeadFormation(contact,remaining,bounds);origin=projectile.transform.position;   // conjoined copies: the first to meet something leads
                float nearest=contact.Distance;
                bool hit=contact.Kind!=ShotContactKind.None,sphereHit=contact.Kind==ShotContactKind.Sphere,bottomHit=contact.Kind==ShotContactKind.Bottom;
                Vector2 normal=contact.Normal;
                Vector2Int hitCell=sphereHit ? collisionSnapshot.CellAt(contact.SphereIndex) : Vector2Int.zero;
                MoveShot(projectileDirection * nearest);
                remaining -= nearest;
                if (!hit) break;
                if (contact.Kind==ShotContactKind.Portal) { PassThroughPortal(contact.SphereIndex); continue; }   // the Wormhole: out of the other portal, heading down
                if (contact.Kind==ShotContactKind.Ceiling && TryAttachToCeiling()) return;   // Starfall: the shot sticks to the ceiling
                AudioClip bounceSound=null;
                if (contact.Kind==ShotContactKind.Blocker) bounceSound=StrikeBlocker(contact.SphereIndex,projectile.transform.position);   // Defense Grid: bounces off, nudging the drone
                if (sphereHit)
                {
                    // What the sphere does to the shot (ResolveHit, the rule the full targeting line also follows).
                    var outcome=ResolveHit(hitCell,projectile.transform.position,out var landing);
                    if (outcome==ShotHit.Crumbles) { CrumbleShot(); return; }   // Dust: falls apart against anything but its own type
                    if (outcome==ShotHit.Smashes) { Smash(hitCell); Place(hitCell); return; }   // Brick: smashes the sphere and takes its cell
                    if (outcome==ShotHit.PassesThrough)
                    {
                        // Ice Age: the shot shatters the snowball and flies on through its place (and through any snowball behind it).
                        ShatterSnowball(hitCell);
                        collisionSnapshot.Refresh(board.Cells.Keys,cluster.localToWorldMatrix,CoreCenter);
                        MoveShot(projectileDirection * .0001f);
                        remaining = Mathf.Max(0, remaining - .0001f);
                        continue;
                    }
                    if (outcome==ShotHit.Strikes) { StartCoroutine(StrikeArcs(hitCell, projectile.transform.position)); return; }   // Arc Beam: never attaches
                    if (outcome==ShotHit.Attaches) { Attach(hitCell, projectileDirection); return; }
                    if (outcome==ShotHit.Breaks) { BreakDeflector(hitCell); Place(hitCell); return; }
                    // Matches count before reflections: if settling beside the deflector makes a match, the shot stays and
                    // the deflector takes its hit as an attached neighbour instead.
                    if (outcome==ShotHit.Stays) { Place(landing); return; }
                    // A deflecting sphere bounces the shot like a boundary, and it counts as a ricochet.
                    var target=hitCell==Vector2Int.zero ? null : Definition(board.Cells[hitCell]);
                    visuals.TryGetValue(hitCell,out var struck);
                    TryStrikeOnce(struck);SphereDamage.Strike(struck);ShowDamage(struck,target);
                    normal=(origin+projectileDirection*nearest-collisionSnapshot.Centers[contact.SphereIndex]).normalized;
                    bounceSound=target.deflectSound;
                }
                if (bottomHit)
                {
                    if (levelAudio) levelAudio.Miss();
                    Destroy(projectile); projectile = null; lost++; lastMatch = lastRelease = 0;
                    ErodeAfterLostShot(loadedType);
                    StartCoroutine(FinishTurn()); return;
                }
                projectileDirection = BoardRules.Reflect(projectileDirection, normal).normalized;
                ricochets++;
                shotRicochets++;
                if (levelAudio) { if (bounceSound) levelAudio.PlayEffect(bounceSound); else levelAudio.Ricochet(); }
                MoveShot(projectileDirection * .0001f);
                remaining = Mathf.Max(0, remaining - .0001f);
            }
        }

        void Attach(Vector2Int hit, Vector2 incoming)
        {
            if (!TryChooseAttachCell(hit, out var chosen))
            {
                // A completely obstructed contact reflects instead of overlapping or teleporting.
                Vector2 impact = projectile.transform.position;
                Vector2 contact = hit == Vector2Int.zero ? center : (Vector2)cluster.TransformPoint(BoardRules.Position(hit));
                Vector2 n = (impact - contact).normalized;
                projectileDirection = BoardRules.Reflect(incoming, n).normalized;
                MoveShot(n * .003f);
                return;
            }
            Place(chosen);
        }

        // The free cell beside `hit` that the shot would settle into (nearest to the impact, never through another sphere). The
        // struck sphere itself only blocks cells on its far side: the shot slides around its near side into any neighbouring cell
        // within AttachSlideDegrees of the impact (needed where the nearest cell is off the board, e.g. past a Starfall wall).
        // The path is swept with the shot's own size (ShotReach): a smaller shot (the Needle Shot) meets spheres closer in, and a
        // full-size sweep from there would find every path blocked and bounce it off instead.
        const float AttachSlideDegrees = 125;
        bool TryChooseAttachCell(Vector2Int hit, out Vector2Int chosen) => TryChooseAttachCell(hit, projectile.transform.position, out chosen);
        // The same, for a shot meeting the sphere at `impact` (the full targeting line's prediction).
        bool TryChooseAttachCell(Vector2Int hit, Vector2 impact, out Vector2Int chosen)
        {
            Vector2 hitCenter = hit == Vector2Int.zero ? center : (Vector2)cluster.TransformPoint(BoardRules.Position(hit));
            bool found = false; float best = float.PositiveInfinity; chosen = default;
            float clearance = ShotReach - .025f;
            foreach (var offset in BoardRules.Directions)
            {
                var cell = hit + offset;
                if (cell == Vector2Int.zero || board.Cells.ContainsKey(cell) || !CellAllowed(cell)) continue;
                Vector2 point = cluster.TransformPoint(BoardRules.Position(cell));
                // Do not snap through an occupied sphere into a hidden pocket.
                Vector2 segment = point - impact; float length = segment.magnitude;
                var core = CoreCenter;   // none on Starfall: the hidden core's old spot blocks nothing
                bool blocked = length > .0001f && core.HasValue && BoardRules.Sweep(impact + segment.normalized * .002f,
                    segment.normalized, core.Value, clearance, length, out _);
                bool slides = Vector2.Angle(impact - hitCenter, point - hitCenter) <= AttachSlideDegrees;
                foreach (var other in board.Cells)
                {
                    if (blocked) break;
                    if (other.Key == hit && slides) continue;
                    Vector2 otherPos = cluster.TransformPoint(BoardRules.Position(other.Key));
                    if (length > .0001f && BoardRules.Sweep(impact + segment.normalized * .002f,
                        segment.normalized, otherPos, clearance, length, out _)) blocked = true;
                }
                if (blocked) continue;
                float distance = (point - impact).sqrMagnitude;
                if (distance < best) { best = distance; chosen = cell; found = true; }
            }
            return found;
        }

        // A broken deflector is simply lost: no score, no element contributions, no streak.
        void BreakDeflector(Vector2Int cell)
        {
            LoseSphere(cell,Definition(board.Cells[cell]).breakSound);
        }

        // Seats the projectile in a board cell and resolves matches, breakaways and audio for the shot.
        void Place(Vector2Int chosen)
        {
            LastLandingCell = chosen;   // for the checks (the full targeting line's prediction)
            projectile.transform.SetParent(cluster, false);
            projectile.transform.localPosition = BoardRules.Position(chosen); SettleAtFullSize(projectile);   // the Needle Shot grows back
            board.Cells.Add(chosen, loadedType); visuals.Add(chosen, projectile); projectile = null;
            if (IsBomb(loadedType)) { ResolveBlast(chosen); return; }   // a bomb explodes on attaching, before anything else it touches reacts
            if (IsMorph(loadedType) && !ResolveMorph(chosen)) return;   // a morph becomes what it touches, then plays on as that sphere
            var seed = TakeSeed(chosen);   // the Seed riding on this shot, if any: its roots grow before anything matches
            // Conjoined copies (a Mirror Shot) land beside it in the same moment, so they touch things and match together.
            var landed = new List<Vector2Int> { chosen }; SettleFormationBeside(landed);   // adds the copies' cells to landed
            if (TryMelt(landed)) { DropRoots(); return; }   // Transmute: the shot melts into what it touches instead (EcoSphereTransmute)
            var mines = new List<Vector2Int>();
            foreach (var cell in landed) foreach (var mine in LandminesTouching(cell)) if (!mines.Contains(mine)) mines.Add(mine);
            if (mines.Count > 0) { DropRoots(); ready = false; StartCoroutine(ResolveLandmines(mines)); return; }   // the shot sets off the landmines it touches
            HashSet<Vector2Int> cleansedInfestation = null; bool clearedSmog = false; var contacts = new HashSet<Vector2Int>();
            foreach (var cell in landed)
            {
                if (visuals[cell].TryGetComponent<TurnCountdown>(out var countdown)) countdown.placedTurn = shots;   // this turn doesn't count
                if (IsLaser(loadedType))
                {
                    visuals[cell].transform.localRotation = Quaternion.identity;
                    visuals[cell].GetComponent<LaserSphere>().FaceRandomly();
                }
                foreach (var offset in BoardRules.Directions) if (!landed.Contains(cell + offset)) contacts.Add(cell + offset);
                var cleansed = ClearAdjacentInfestations(cell);   // null when none was cleared
                if (cleansed != null) { if (cleansedInfestation == null) cleansedInfestation = cleansed; else cleansedInfestation.UnionWith(cleansed); }
                clearedSmog |= ClearAdjacentSmog(cell);   // a cleared cloud also keeps the smog from spreading this shot
                StrikeAdjacentDeflectors(cell, loadedType);   // crystals beside the landing cell crack (or break) too
                StrikeHiveIfAdjacent(cell);   // beside the core: the hive egg closes and loses a waiting alien
            }
            foreach (var contact in contacts) RotateLaserContact(contact);
            // Even a would-be match loses immediately if its attached position touches an obstacle.
            if (CheckGameOver()) { DropRoots(); return; }
            if (seed && GrowRoots(seed, chosen, cleansedInfestation, clearedSmog)) return;
            DropRoots();
            ResolveAttached(chosen, cleansedInfestation, clearedSmog);
        }

        // The attached shot's matches, breakaways, smog, audio and awards, then the end of the turn. With no `chosen` (a Transmute
        // shot melted into what it touched, staying nowhere) nothing matches and nothing erodes; the rest resolves as usual.
        void ResolveAttached(Vector2Int? chosen, HashSet<Vector2Int> cleansedInfestation, bool clearedSmog)
        {
            resolutionSpherePoints.Clear();
            var matches = chosen.HasValue ? board.MatchFrom(chosen.Value,cleansedInfestation) : new HashSet<Vector2Int>();
            lastMatch = matches.Count; matchedCount += matches.Count;
            HashSet<Vector2Int> released;
            RemoveCells(matches, ElementScoring.MatchRate(matches.Count),matchOrigin:chosen,voicePoints:resolutionSpherePoints);
            // No match: an eroding sphere disappears first, so what it held joins this shot's breakaway.
            int missedType = matches.Count == 0 && chosen.HasValue ? board.Cells[chosen.Value] : -1;
            if (missedType >= 0) ErodeAfterMiss(missedType);
            released = FallingAfterBreak(); lastRelease = released.Count;
            RecordResolution(lastMatch, lastRelease, shotRicochets);
            AdvanceTutorial(released);
            BreakAway(released,resolutionSpherePoints);
            if (missedType >= 0) EruptAfterMiss(missedType);   // a Volcano puts out Lava (EcoSphereEruption)
            SpreadSmog(lastMatch>0,clearedSmog);
            if (levelAudio) levelAudio.Resolve(lastMatch, lastRelease, ShotResolveSound);   // Amplify, Suppress, Siphon: their own sound
            if (levelAudio)shotHasElementCallout=levelAudio.AnnounceResolution(resolutionSpherePoints);
            AwardPowerups(resolutionSpherePoints);   // the voiced sphere's power-up
            RefreshFreedGlows();
            complete = BoardCleared;
            // Resolve the callout in the impact frame, not after the rotation animation.
            if (levelAudio && !complete && !shotHasElementCallout && lastMatch >= 3 && shotRicochets > 0 &&
                !CheckGameOver(true, spinAngle + rotationDegrees))
                levelAudio.TryImpressive(lastMatch, shotRicochets, false);
            StartCoroutine(FinishTurn());
        }

        readonly Dictionary<int,int> resolutionSpherePoints=new Dictionary<int,int>();
        // Spheres cut off from the core fall away: the one path for every breakaway (shots, lost shots, lasers, Bloom's seams),
        // so whatever a breakaway gives (points, elements, Depletion's shots back) applies the same everywhere.
        void BreakAway(HashSet<Vector2Int> released,Dictionary<int,int> voicePoints=null)
        {
            int count=released.Count;
            RemoveCells(released,ElementScoring.Breakaway,true,voicePoints:voicePoints);
            RefillShots(count);
        }

        void RemoveCells(HashSet<Vector2Int> cells, int pointsPerSphere, bool released = false,Vector2Int? matchOrigin=null,Dictionary<int,int> voicePoints=null)
        {
            var delays=!released && matchOrigin.HasValue ? MatchWave.Delays(cells,matchOrigin.Value) : null;
            Vector2Int representative=delays!=null ? MatchWave.LastCell(delays) : default;
            int freedAliens=0;
            foreach (var cell in cells)
            {
                if(!released && board.Infested.Contains(cell))continue;
                if(IsSnowball(cell)){ShatterSnowball(cell);continue;}   // a snowball breaking away (or lasered) shatters: no points or elements
                IceAgeRules.Release(board,cell);   // frost goes with the sphere
                if(board.Infested.Contains(cell)){KnockOffAlien(cell,false);freedAliens++;}
                ReleaseSmog(cell);   // a covered sphere shows itself as it goes
                int type = board.Cells[cell];
                if(released && IsNaturalPlacement(cell,type))releasedNaturalSpheres.Add(type);
                var definition = Definition(type);
                if(voicePoints!=null && definition.Matchable)
                {
                    voicePoints.TryGetValue(type,out int previousPoints);voicePoints[type]=previousPoints+pointsPerSphere;
                }
                bool contributes = definition.Contributes;
                if (contributes)
                {
                    Elements.Add(definition, pointsPerSphere, ShotElementFactor);   // Amplify, Suppress, Siphon (EcoSphereElementShots)
                }
                if (definition.Scores) score += pointsPerSphere;   // power-up spheres (Laser, Prismatic) score nothing
                var visual = visuals[cell]; visuals.Remove(cell); board.Cells.Remove(cell);
                if (released && contributes) StartCoroutine(Ascend(visual, type));
                else StartCoroutine(DissolveMatch(visual,delays!=null && delays.TryGetValue(cell,out var delay) ? delay : 0,
                    delays!=null && cell==representative ? type : (int?)null));
            }
            // Several aliens breaking away together get their own callout.
            if(released && infestation && freedAliens>=infestation.breakawayVoiceMinimum)
            {
                if(levelAudio)levelAudio.Announce(infestation.breakawayVoice);
                GrantPowerup(infestation.breakawayPowerup);   // Xenosphere: the aliens' power-up (the Laser)
            }
        }

        Material matchFlareMaterial;
        IEnumerator DissolveMatch(GameObject visual,float delay=0,int? streakType=null)
        {
            float begins=Time.time+delay;
            while(Time.time<begins)yield return null;
            if(!visual)yield break;
            visual.transform.SetParent(transform, true);
            Vector3 initialScale = visual.transform.localScale;
            var icons = visual.GetComponentsInChildren<SpriteRenderer>();
            var originalAlpha=new float[icons.Length];
            for(int i=0;i<icons.Length;i++)originalAlpha[i]=icons[i].color.a;
            // Shared additive mesh overlay also flashes black/unlit spheres such as Void.
            Renderer flare=null;MaterialPropertyBlock flareProperties=null;
            var mesh=visual.GetComponentInChildren<MeshFilter>();
            if(!matchFlareMaterial)matchFlareMaterial=Resources.Load<Material>("MatchFlare");
            if(mesh && matchFlareMaterial)
            {
                var go=new GameObject("Match flash");go.layer=mesh.gameObject.layer;go.transform.SetParent(mesh.transform,false);
                go.AddComponent<MeshFilter>().sharedMesh=mesh.sharedMesh;
                flare=go.AddComponent<MeshRenderer>();flare.sharedMaterial=matchFlareMaterial;
                flare.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;flare.receiveShadows=false;
                flareProperties=new MaterialPropertyBlock();
            }
            const float duration = MatchWave.DissolveDuration;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float p = Mathf.Clamp01(t / duration);
                // A very short bright pulse precedes the collapse, with no added turn wait.
                float pulse=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.025f,.075f,t));
                if(flare){flareProperties.SetFloat("_Strength",pulse*2);flare.SetPropertyBlock(flareProperties);}
                float collapse=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.025f,duration,t));
                visual.transform.localScale = initialScale * (1-collapse)*(1+.07f*pulse);
                for(int i=0;i<icons.Length;i++)
                {
                    Color color=icons[i].color; color.a=originalAlpha[i]*(1-p); icons[i].color=color;
                }
                yield return null;
            }
            if(streakType.HasValue)StartMatchedStreak(visual.transform.position,streakType.Value);
            Destroy(visual);
        }

        IEnumerator FinishTurn()
        {
            if (failed) { DropFormation(); yield break; }
            if (ContinueFormation()) yield break;   // a conjoined copy still to fly: the turn goes on when it resolves
            status.text = complete ? "PLANET FORMED" : "RESOLVING";
            yield return new WaitForSeconds(.85f);
            if (complete)
            {
                yield return CompleteWorld();
                yield break;
            }
            yield return PassRound(lastMatch > 0);
            if (complete || failed) yield break;
            LoadNext();
        }

        // A round of the level after a shot (or an Orbit, EcoSphereOrbit, with no shot): its own activity, countdown spheres, the
        // Hive, then a lasting Event's turn. It ends early when the level is won or lost.
        IEnumerator PassRound(bool matched)
        {
            shotEarning = false;   // what the round does now is the level's, not the shot's
            bool held = LevelFrozen;   // Stasis: the level's own turn is skipped (EcoSphereLasting)
            yield return SupernovaTurn(matched);   // the shot itself strains the core, even when the level is held
            if (failed) yield break;
            if (!held) yield return LevelTurn(matched);
            while (armBusy) yield return null;
            if (CheckGameOver()) yield break;
            if (!held) yield return ResolveCountdowns();   // Lasers fire, Time Bombs explode
            if (starfall && board.Cells.Count == 0 && !BoardCleared) yield return BringDownWaitingRows();   // the laser cleared the screen
            if (BoardCleared)
            {
                complete = true;
                yield return CompleteWorld();
                yield break;
            }
            if (!held) yield return AdvanceHive();
            if (BoardCleared)   // a landmine an alien set off cleared the board
            {
                complete = true;
                yield return CompleteWorld();
                yield break;
            }
            if (OutOfShots) { FailLevel(DepletedMessage); yield break; }   // Depletion: no shots left and the level not complete
            TickLasting(held);
        }

        // The level's own activity in a round: frost, shuffling, the cluster turning (or Starfall's descent) and Bloom.
        IEnumerator LevelTurn(bool matched)
        {
            yield return IceAgeTurn(matched);   // a round with no match frosts a sphere or freezes one into a snowball
            yield return ChaosTurn();   // Chaos shuffles before the rotation
            yield return SingularityTurn();   // Singularity pulls spheres inward, one at a time
            if (starfall) yield return StarfallTurn();   // rows descend instead of the cluster rotating
            else if (!Mathf.Approximately(rotationDegrees, 0))
            {
                status.text = "CLUSTER ROTATING";
                float previous = spinAngle; spinAngle += rotationDegrees;
                for (float t = 0; t < rotationDuration; t += Time.deltaTime)
                {
                    float p = Mathf.SmoothStep(0, 1, t / rotationDuration);
                    cluster.rotation = Quaternion.Euler(0, 0, Mathf.Lerp(previous, spinAngle, p));
                    yield return null;
                }
                cluster.rotation = Quaternion.Euler(0, 0, spinAngle);
            }
            else if (continuousRotation) { if (roundWithoutShot) yield return PassedRoundSpin(); }   // it turns on its own; Orbit speeds it up
            else yield return AttemptFrozenTurn();   // a world with no turn: Frozen Cluster tries to turn and snaps back
            yield return BloomTurn();   // Bloom: petals push the cluster outward and new spheres grow at the core
        }

        IEnumerator CompleteWorld()
        {
            GameServices.Session.Phase=GamePhase.Completing;
            ready = false;
            status.text = "WORLD COMPLETE";
            if (levelAudio) levelAudio.AnnounceResult(true, null, BossResultVoice(true));
            if (smoke) yield break;
            if (levelAudio) yield return levelAudio.WaitForAnnouncements();
            else yield return new WaitForSecondsRealtime(1);
            yield return new WaitForSecondsRealtime(.15f);
            while(activeStreaks>0 || activeAlienStreaks>0)yield return null;
            var appearance = planet.GetComponent<PlanetSurface>();
            UpdateComposition();
            ReportComposition("completed",true);
            var outcome = GameServices.Progress.Complete(GameServices.Session.SystemNumber, GameServices.Session.PlanetIndex,
                appearance ? appearance.TargetSeaLevel : -.02f, planet.eulerAngles.y, releasedNaturalSpheres, selectedElementTotals, composition.Ranked,
                displayedElements.Count, levelScore.Bonus);
            if (!outcome.revisiting) outcome.powerupAwards.AddRange(powerupAwards);   // Results drops each into its bin
            GameServices.Session.Phase=GamePhase.Rating;
            var rating=new GameObject("Level star rating").AddComponent<StarRatingPresentation>();
            // A completion whose stars paid a catalogue hint (RecipeHints) says so beneath the stars.
            string notice=outcome.revealedHints.Count>0 ? CatalogueSettings.Current.hintUnlockedNotice : null;
            yield return rating.Present(preparedWorld.EarnedStars,WorldCatalog.Current.ratingStar,tutorialButtonPrefab,uiFont,notice);
            Destroy(rating.gameObject);
            GameServices.UI.ShowResults();
        }

        bool CheckGameOver(bool previewOnly = false, float? previewAngle = null)
        {
            foreach (var cell in board.Cells.Keys)
            {
                Vector2 point = previewAngle.HasValue && !starfall
                    ? (Vector2)cluster.position + (Vector2)(Quaternion.Euler(0, 0, previewAngle.Value) * (Vector3)BoardRules.Position(cell))
                    : (Vector2)cluster.TransformPoint(BoardRules.Position(cell));
                // Starfall's rows fill the width and hang from the top, so only its fail line counts there.
                bool touches = starfall ? point.y - Radius < starfall.failLine : BoardRules.TouchesEdge(point, Radius, Left, Right, Top, Bottom);
                for (int i = 1; !touches && i < cannonBacking.positionCount; i++)
                {
                    Vector2 a = cannonBacking.transform.TransformPoint(cannonBacking.GetPosition(i - 1));
                    Vector2 b = cannonBacking.transform.TransformPoint(cannonBacking.GetPosition(i));
                    touches = BoardRules.CircleTouchesTriangle(point, Radius + cannonBacking.startWidth * .5f, a, b, b);
                }
                foreach (var part in cannonContacts)
                {
                    if (touches) break;
                    for (int i = 0; i < part.triangles.Length; i += 3)
                        if (BoardRules.CircleTouchesTriangle(point, Radius,
                            part.transform.TransformPoint(part.vertices[part.triangles[i]]),
                            part.transform.TransformPoint(part.vertices[part.triangles[i + 1]]),
                            part.transform.TransformPoint(part.vertices[part.triangles[i + 2]])))
                        { touches = true; break; }
                }
                if (!touches) continue;
                if (previewOnly) return true;
                FailLevel("CREATION FAILED · NO REWARDS · R TO RESTART");
                return true;
            }
            return false;
        }

        // The level is lost (a sphere reached an edge, or Depletion ran out of shots): no rewards.
        // A boss level's own result voice (BossDefinition), or null for the usual World Complete / Creation Failed.
        internal BossDefinition LevelBoss => preparedWorld != null ? WorldCatalog.Current.Boss(GameServices.Progress.GetSystem(GameServices.Session.SystemNumber)) : null;
        AudioClip BossResultVoice(bool won) { var boss = LevelBoss; return boss ? boss.ResultVoice(won) : null; }
        // `lead`: a sound played before the Creation Failed voice (Supernova's explosion).
        void FailLevel(string message, AudioClip lead = null)
        {
            failed = true; ready = false; complete = false;
            DropFormation();
            GameServices.Session.Phase=GamePhase.Failed;
            ReportComposition("failed",false);
            Elements.Clear(); Array.Clear(shown, 0, shown.Length);
            score = matchedCount = lastMatch = lastRelease = 0;
            ResetScoreTracking();
            if (levelAudio) levelAudio.CancelResolution();
            if (levelAudio) levelAudio.AnnounceResult(false, lead, BossResultVoice(false));
            aim.enabled = false;
            status.text = message;
            StartCoroutine(ShowFailure());
        }

        TMP_Text Label(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, string text, int fontsize)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.layer = 31; go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform; rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position; rect.sizeDelta = size;
            var label = go.AddComponent<TextMeshProUGUI>(); label.font = font; label.fontSize = fontsize;
            label.text = text; label.color = new Color(.85f, .91f, 1);
            label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false;
            return label;
        }

        RectTransform Panel(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.layer = 31; go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform; rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position; rect.sizeDelta = size;
            var image = go.AddComponent<Image>(); image.color = color; image.raycastTarget = false;
            return rect;
        }

        void BuildInterface()
        {
            UIInput.EnsureEventSystem();
            font = uiFont;
            var canvas = new GameObject("Prototype HUD", typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
            gameplayCanvas = canvas;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = view; canvas.planeDistance = 10;
            var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(900, 1600); scaler.matchWidthOrHeight = 1;
            // The HUD adapts independently around the uniformly scaled playable rectangle.
            var hud = Panel("Portrait HUD", canvas.transform, new Vector2(.5f, .5f), Vector2.zero,
                new Vector2(900, 1600), Color.clear);
            gameplayRoot = hud;
            string worldName = preparedWorld != null ? preparedWorld.displayName : WorldLevels.SceneName(SceneManager.GetActiveScene().name);
            gameplayTitle = Label("Title", hud, new Vector2(.5f, 1), new Vector2(0, -45), new Vector2(850, 60), "ECOSPHERE / " + worldName.ToUpperInvariant(), 29);
            status = Label("Turn", hud, new Vector2(.5f, 1), new Vector2(0, -100), new Vector2(850, 45), "", 21);
            TemperatureLabel=Label("Average temperature",hud,new Vector2(.5f,1),new Vector2(0,-185),new Vector2(850,35),PlanetTemperatureDisplay.Average(59),22);
            var strip = Panel("Resource visualizer", hud, new Vector2(.5f, 0), new Vector2(0, 110), new Vector2(860, 210), new Color(.01f, .018f, .035f, .96f));
            resourcePanel = strip;
            BuildResourceVisualizer(strip);
            instructions = Label("Instructions", hud, new Vector2(.5f, 0), new Vector2(0, 485), new Vector2(850, 35),
                ShooterInstructions(), 18);
            instructions.enableAutoSizing = true; instructions.fontSizeMin = 12; instructions.fontSizeMax = 18;
        }

        void OnDestroy()
        {
            GameServices.Pause.Release(this);
            OnEclipseDestroyed();
            if (tutorialBackingTexture) Destroy(tutorialBackingTexture);
            if (tutorialSolidTexture) Destroy(tutorialSolidTexture);
            if (placeholderChamberTexture) Destroy(placeholderChamberTexture);
            foreach (var material in materials) if (material) Destroy(material);
            foreach (var sprite in generatedSprites) if (sprite) Destroy(sprite);
            foreach (var mesh in generatedMeshes) if (mesh) Destroy(mesh);
        }
    }
}
