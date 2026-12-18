using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace EcoSphere
{
    [System.Serializable] public sealed class SunTypeDefinition
    {
        public string id,displayName;
        [Tooltip("Static fallback when no animated sun material is assigned on the catalog.")]
        public Sprite sprite;
        [Tooltip("Optional material for this type (e.g. a black hole). Empty uses the catalog's animated sun material.")]
        public Material material;
        [Tooltip("Display size relative to the System sun slot. Use it to match core sizes across types, e.g. a black hole's horizon to a sun's disc.")]
        [Min(.1f)] public float displayScale=1;
        [Tooltip("A real star of any color. Off for suns that are not stars (a black hole, a Dyson sphere), so star-only modifiers such as Eclipse never appear there.")]
        public bool isStar=true;
        [Tooltip("The anomaly that lets new systems have this sun. Empty: only used as the catalog's default sun.")]
        public AnomalyDefinition unlockedBy;
        [Range(0,1),Tooltip("Once unlocked, the chance that a new system gets this sun instead of the default.")] public float systemChance;
        [Min(1),Tooltip("The first system that can get this sun (System 1 keeps the default).")] public int minimumSystem=2;
        [Min(0),Tooltip("For stars: this color's weight when a new system picks its sun's color (0 never picks it).")] public float colorWeight;
        // Whether a new system with this number may roll this sun for the profile (shared ownership: DEV owns every anomaly).
        public bool IsAvailableTo(PlayerProfile profile,int system)=>unlockedBy && systemChance>0 && system>=minimumSystem && ProfileService.OwnsAnomaly(profile,unlockedBy.id);
        public SunAppearance appearance=new SunAppearance();
        [Tooltip("Raised shapes that turn with the surface (the Brood World's spires and entrance), drawn on every sun slot.")]
        public SunSurfaceFeatures surfaceFeatures=new SunSurfaceFeatures();
        [Tooltip("What the sun info popup says about this type (Galaxy map and System screen), and the modifier rules: Often and Rarely scale a level modifier's chance on its worlds, Never excludes it.")]
        public SunInfo info=new SunInfo();
        [Min(1),Tooltip("Chance multiplier for its Often modifiers (they still need to be unlocked).")] public float oftenChanceScale=2;
        [Range(0,1),Tooltip("Chance multiplier for its Rarely modifiers.")] public float rarelyChanceScale=.5f;
        [Tooltip("Element yield multipliers in this system's levels (1 = unchanged), like a sun structure's. A structure's own yields multiply on top.")]
        public List<ElementYieldScale> yields=new List<ElementYieldScale>();
        public float YieldScale(ElementId element)=>ElementYieldScale.Find(yields,element);
        public bool Allows(WorldModifierDefinition modifier)=>modifier.AllowsSun(this) && info.Allows(modifier);
        public float ChanceScale(WorldModifierDefinition modifier)=>info.ChanceScale(modifier,oftenChanceScale,rarelyChanceScale);
        // Level modifiers worlds around this sun never get: the authored list plus every catalog modifier this sun's own rules
        // exclude (AllowsSun, e.g. star-only modifiers around a black hole). Only modifiers with gameplay are listed.
        public List<WorldModifierDefinition> NeverModifiers(WorldCatalog catalog)
        {
            var never=new List<WorldModifierDefinition>();
            void Add(WorldModifierDefinition modifier){if(modifier && modifier.HasGameplay && !never.Contains(modifier))never.Add(modifier);}
            foreach(var modifier in info.never)Add(modifier);
            foreach(var modifier in catalog.proceduralModifiers)if(modifier && !modifier.AllowsSun(this))Add(modifier);
            return never;
        }
    }

    // The sun info popup's content. Certainties (Always, Never) and tendencies (Often, Rarely) are words, never percentages.
    // The modifier lists are also the rules: new worlds around the sun (or structure) weight Often and Rarely modifiers and never
    // get Never ones (WorldGeneration.SystemAllows / SystemChanceScale). The signature trait (Always) is defined elsewhere.
    [System.Serializable] public sealed class SunInfo
    {
        [Tooltip("One line of flavor under the sun's name.")] public string flavor;
        [Tooltip("The sun's signature trait, shown under Always.")] public string always;
        [Tooltip("Level modifiers that often appear around this sun.")] public List<WorldModifierDefinition> often=new List<WorldModifierDefinition>();
        [Tooltip("Level modifiers that rarely appear around this sun.")] public List<WorldModifierDefinition> rarely=new List<WorldModifierDefinition>();
        [Tooltip("Level modifiers that never appear around this sun, in addition to those the sun's own rules exclude.")] public List<WorldModifierDefinition> never=new List<WorldModifierDefinition>();
        public bool Allows(WorldModifierDefinition modifier)=>!never.Contains(modifier);
        public float ChanceScale(WorldModifierDefinition modifier,float oftenScale,float rarelyScale)=>often.Contains(modifier) ? oftenScale : rarely.Contains(modifier) ? rarelyScale : 1;
    }

    // Per-sun look, applied to the shared animated sun shader or a type's own material (black hole, neutron star).
    [System.Serializable] public sealed class SunAppearance
    {
        public Color coreColor=new Color(1,.97f,.8f),surfaceColor=new Color(1,.72f,.2f),spotColor=new Color(.6f,.18f,.02f),coronaColor=new Color(1,.78f,.35f);
        [Min(0)] public float surfaceSpeed=.025f,coronaSpeed=.032f;
        [Min(0)] public float surfaceContrast=1.6f,coronaStrength=1.2f,glowStrength=.8f;

        public void Apply(Material material)
        {
            material.SetColor("_CoreColor",coreColor);material.SetColor("_SurfaceColor",surfaceColor);
            material.SetColor("_SpotColor",spotColor);material.SetColor("_CoronaColor",coronaColor);
            material.SetFloat("_SurfaceSpeed",surfaceSpeed);material.SetFloat("_CoronaSpeed",coronaSpeed);
            material.SetFloat("_SurfaceContrast",surfaceContrast);material.SetFloat("_CoronaStrength",coronaStrength);
            material.SetFloat("_GlowStrength",glowStrength);
            // Shaders with a per-view seed (the neutron star's random pulses) get their own, so suns on one screen don't move in step.
            if(material.HasProperty("_Seed"))material.SetFloat("_Seed",UnityEngine.Random.Range(0f,100f));
        }
    }
    [CreateAssetMenu(menuName = "EcoSphere/World Catalog")]
    public sealed class WorldCatalog : ScriptableObject
    {
        [Header("Saving")]
        [Tooltip("Builds keep each profile and its progress on disk (ProfileSaveStore).")]
        public bool persistInBuilds=true;
        [FormerlySerializedAs("persistProgressBetweenSessions"),Tooltip("Also keep them when playing in the Editor. Leave off during development: each Play starts fresh and disk saves are ignored.")]
        public bool persistInEditor;
        public List<PredefinedWorld> predefinedWorlds = new List<PredefinedWorld>();
        public List<WorldModifierDefinition> proceduralModifiers = new List<WorldModifierDefinition>();
        [Tooltip("Modifiers with gameplay that procedural worlds never roll, kept for authored worlds such as the planned boss levels " +
            "(the Alien Hive, their first tier). Modifier(id) still finds them, so a world or check that names one still plays it.")]
        public List<WorldModifierDefinition> reservedModifiers = new List<WorldModifierDefinition>();
        [Min(1),Tooltip("The most level modifiers any one world may have. A world that rolls more keeps the ones rolled first " +
            "(WorldModifierRules.Apply); authored worlds must stay within it.")]
        public int maximumModifiersPerWorld = 3;
        [Tooltip("Unlockable discoveries separate from spheres (see AnomalyDefinition). Modifiers name theirs in unlockedBy.")]
        public List<AnomalyDefinition> anomalies = new List<AnomalyDefinition>();
        public AnomalyDefinition Anomaly(string id) => anomalies.Find(anomaly => anomaly && anomaly.id == id);
        public Sprite ratingStar;
        [Min(1),Tooltip("Stars earned (across every world) that pay out one catalogue hint: a hidden part of an undiscovered recipe " +
            "is revealed and the catalogue's star counter starts over (RecipeHints).")]
        public int starsPerRecipeHint = 10;
        public string defaultSunTypeId="yellow-star",defaultTerrainStyleId="barren-v1";
        public List<SunTypeDefinition> sunTypes=new List<SunTypeDefinition>();
        [Tooltip("Structures a new star system may have around its star (a Dyson Sphere), rolled after its color.")]
        public List<SunStructureDefinition> sunStructures=new List<SunStructureDefinition>();
        [Tooltip("Shared animated sun material (EcoSphere/UI/Animated Sun) holding the plasma and corona masks. Each sun type tints its own instance.")]
        public Material animatedSunMaterial;
        [Header("Sun in gameplay levels (a low arch behind the visualizer and cannon)")]
        [Tooltip("How far below the cannon base the top of the sun's disc sits, in world units.")]
        [Min(.1f)] public float levelSunTopBelowCannon=3.2f;
        [Tooltip("Disc radius in world units. Larger makes a flatter arch (the playfield is 9.3 wide).")]
        [Min(1)] public float levelSunRadius=7.5f;
        [Tooltip("How far the full corona visibly extends beyond the disc, as a fraction of the disc radius. Used to shorten the corona so it just reaches the cannon base.")]
        [Range(.1f,2)] public float levelSunCoronaReach=.85f;
        [Header("Receiving planet in gameplay levels (hanging from the top wall, behind the cluster)")]
        [Tooltip("How far below the top wall the planet's center sits, in world units. 0 puts the equator on the wall, so the southern hemisphere hangs into the top of the play area. The camera always fits the whole playfield, so this holds on every screen shape.")]
        public float levelPlanetCenterBelowTopWall=0;
        [Tooltip("Planet radius in world units (the playfield is 9.3 wide).")]
        [Range(1,6)] public float levelPlanetRadius=5;
        [Tooltip("Depth of the planet's nearest point, so the globe never pokes through what is in front: behind the cluster (z 0), the ricochet walls and their smoke (z 1.1); its far side must stay in front of the level sun (z 15).")]
        [Range(1.5f,3)] public float levelPlanetFrontDepth=2;
        // One rule for the gameplay planet's place, read by the scene and its layout checks.
        public Vector3 LevelPlanetCenter=>new Vector3(0,GameplayGeometry.Top-levelPlanetCenterBelowTopWall,levelPlanetFrontDepth+levelPlanetRadius);
        // One rule for every scene: a type's own material, else the shared animated sun material.
        public Material SunMaterial(SunTypeDefinition sun)=>sun!=null && sun.material ? sun.material : animatedSunMaterial;
        // How large a type's star is drawn in a sun slot, relative to an animated sun's disc: 1 for colored suns and the black hole
        // (whose displayScale matches its horizon to a sun's disc); smaller for a type material with its own _DiscRadius (neutron star).
        public float DiscShare(SunTypeDefinition sun)
        {
            var material=SunMaterial(sun);
            if(!animatedSunMaterial || !material || material==animatedSunMaterial || !material.HasProperty("_DiscRadius"))return 1;
            return material.GetFloat("_DiscRadius")*sun.displayScale/animatedSunMaterial.GetFloat("_DiscRadius");
        }
        // A sun type, or a boss's art standing where a sun would (bosses' suns are never rolled).
        public SunTypeDefinition Sun(string id)=>sunTypes.Find(sun=>sun.id==id) ?? bosses.Find(boss=>boss && boss.sun!=null && boss.sun.id==id)?.sun;
        [Header("Bosses")]
        [Min(0),Tooltip("Every this many systems is a boss system (5: systems 5, 10, 15...): the Galaxy offers one path, to the boss, " +
            "and its system holds only the boss level. 0 turns boss systems off.")]
        public int bossSystemInterval=5;
        [Tooltip("The bosses in tier order. A boss system gets the first whose recipe limit the player is under (BossDefinition.maximumRecipesFound), else the last.")]
        public List<BossDefinition> bosses=new List<BossDefinition>();
        public BossDefinition Boss(string id)=>string.IsNullOrEmpty(id) ? null : bosses.Find(boss=>boss && boss.id==id);
        public BossDefinition Boss(SystemRecord system)=>system!=null ? Boss(system.bossId) : null;
        // The boss whose art is this sun, if any.
        public BossDefinition BossWithSun(SunTypeDefinition sun)=>sun==null ? null : bosses.Find(boss=>boss && boss.sun==sun);
        public bool IsBossSystem(int number)=>bossSystemInterval>0 && number>1 && number%bossSystemInterval==0 && bosses.Exists(boss=>boss);
        // The paths the Galaxy offers toward a system: one to a boss, otherwise left, straight and right.
        public int CandidateCount(int number)=>IsBossSystem(number) ? 1 : WorldGeneration.BranchCount;
        // The boss a player meets now, by the Catalogue's Total Recipes count. Locked in when its system is first offered.
        public BossDefinition BossFor(PlayerProfile profile)
        {
            int found=CatalogueRecipe.FoundCount(profile);BossDefinition last=null;
            foreach(var boss in bosses)
            {
                if(!boss)continue;
                if(boss.maximumRecipesFound<=0 || found<boss.maximumRecipesFound)return boss;
                last=boss;
            }
            return last;
        }
        public SunStructureDefinition Structure(string id)=>string.IsNullOrEmpty(id) ? null : sunStructures.Find(structure=>structure.id==id);
        public SunStructureDefinition Structure(SystemRecord system)=>system!=null ? Structure(system.structureId) : null;
        // A system's sun type (the default when it names none or an unknown one).
        public SunTypeDefinition SunOf(SystemRecord system)=>Sun(system!=null ? system.sunTypeId : null) ?? Sun(defaultSunTypeId);
        // The one yield rule for a system's levels: its sun type's multiplier times its structure's (a Dyson Sphere), 1 when neither lists the element.
        public float YieldScale(SystemRecord system,ElementId element)
        {
            var sun=SunOf(system);var structure=Structure(system);
            return (sun!=null ? sun.YieldScale(element) : 1)*(structure!=null ? structure.YieldScale(element) : 1);
        }
        [Min(4)] public int minimumProceduralSpheres = 4, maximumProceduralSpheres = 4;
        public WorldRules proceduralRules = new WorldRules();
        [Range(0,1)] public float minimumClustering=.1f, maximumClustering=.9f;
        [Range(0,1), Tooltip("When a system is created, each procedural world in turn has this chance to hold a naturally occurring sphere. " +
            "The first world that rolls it gets one and no other world in that system does; a system whose authored world already " +
            "holds one (Genesis Beta's Stone) gets no rolled one (see NaturalOccurrence).")]
        public float naturalOccurrenceChance=.1f;
        [Min(0),Tooltip("After a system holding a natural sphere (authored or rolled, the tutorial's included), this many following systems " +
            "roll none, so natural spheres stay spread out (2: none in that system or the next two; after that the chance applies again). " +
            "Two full systems in between keep at least eight levels between natural spheres.")]
        public int naturalOccurrenceRestSystems=2;
        [Tooltip("How a level holding a natural sphere opens: the sphere large in the middle of the screen under a title, then it settles into its cell.")]
        public NaturalElementIntro naturalElementIntro=new NaturalElementIntro();
        [Tooltip("Starting group shapes for procedural clusters. Each world's clustering value tilts these sizes and merge chances.")]
        public ClusterGroupSettings clusterGroups=new ClusterGroupSettings();
        public string proceduralGameplayScene=WorldLevels.ProceduralSceneName;
        [Tooltip("Each new system has between these many planets (both inclusive). Guaranteed slots must fit the minimum.")]
        public int minimumPlanetsPerSystem = 4, maximumPlanetsPerSystem = 6;
        public string[] nameOpenings = { "Av", "El", "Ner", "Or", "Tal", "Vael", "Caer", "Ith", "Ser", "Vel", "Ar", "Mer", "Sol", "Thal", "Esh", "Lir" };
        public string[] nameMiddles = { "a", "e", "i", "o", "ara", "ela", "eri", "ora", "ali", "une", "ira", "eth" };
        public string[] nameEndings = { "ra", "ris", "reth", "on", "ara", "en", "is", "ith", "ora", "une", "avel", "ian", "os", "elle", "an", "iel" };
        // The System screen lays out at most this many planets.
        public const int MaximumSystemSlots = 6;
        static WorldCatalog current;
        public static WorldCatalog Current
        {
            get
            {
                if (!current) current = Resources.Load<WorldCatalog>("WorldCatalog");
                if (!current) throw new InvalidOperationException("Missing WorldCatalog. Run EcoSphere/Configure Worlds.");
                return current;
            }
        }
        public PredefinedWorld Find(string id) => predefinedWorlds.Find(world => world && world.id == id);
        public WorldModifierDefinition Modifier(string id)
        {
            foreach (var modifier in proceduralModifiers) if (modifier && modifier.id == id) return modifier;
            foreach (var modifier in reservedModifiers) if (modifier && modifier.id == id) return modifier;
            foreach (var world in predefinedWorlds)
                foreach (var modifier in world.modifiers) if (modifier && modifier.id == id) return modifier;
            throw new InvalidOperationException("Unknown world modifier: " + id);
        }

        public void Validate()
        {
            if (minimumPlanetsPerSystem < 2 || maximumPlanetsPerSystem < minimumPlanetsPerSystem || maximumPlanetsPerSystem > MaximumSystemSlots || minimumProceduralSpheres < 4 || maximumProceduralSpheres < minimumProceduralSpheres)
                throw new InvalidOperationException("World catalog requires at least two slots and procedural sphere requirements of at least four");
            ValidateRules(proceduralRules);
            if (starsPerRecipeHint < 1) throw new InvalidOperationException("A catalogue hint needs at least one star");
            foreach (var sun in sunTypes)
                if (sun != null) foreach (var entry in sun.yields) if (!ElementIds.IsActive(entry.element) || entry.scale < 0) throw new InvalidOperationException(sun.displayName + " has an invalid yield scale");
            if (nameOpenings == null || nameOpenings.Length == 0 || nameMiddles == null || nameMiddles.Length == 0 || nameEndings == null || nameEndings.Length == 0)
                throw new InvalidOperationException("Planet name fragments are required");
            foreach (var pool in new[] { nameOpenings, nameMiddles, nameEndings })
                foreach (string fragment in pool)
                    if (string.IsNullOrWhiteSpace(fragment)) throw new InvalidOperationException("Empty planet name fragment");
            if(float.IsNaN(minimumClustering) || float.IsNaN(maximumClustering) || minimumClustering<0 || maximumClustering>1 || maximumClustering<minimumClustering)
                throw new InvalidOperationException("Invalid procedural clustering range");
            if(clusterGroups==null)throw new InvalidOperationException("Procedural cluster group settings are required");
            clusterGroups.Validate();
            var ids = new HashSet<string>(); var slots = new HashSet<string>();
            foreach (var world in predefinedWorlds)
            {
                if (!world || string.IsNullOrWhiteSpace(world.id) || !ids.Add(world.id) || string.IsNullOrWhiteSpace(world.displayName) || string.IsNullOrWhiteSpace(world.gameplayScene))
                    throw new InvalidOperationException("Predefined worlds need unique IDs, names and gameplay scenes");
                ValidateRules(world.rules);
                var naturalCells=new HashSet<Vector2Int>();
                foreach(var natural in world.naturalSpheres)
                    if(natural==null || !SphereCatalog.Current.Get(natural.sphereId).AmmoEligible || natural.cell==Vector2Int.zero || !naturalCells.Add(natural.cell))
                        throw new InvalidOperationException("Invalid natural sphere placement on "+world.name);
                    else if(Mathf.Max(Mathf.Abs(natural.cell.x),Mathf.Abs(natural.cell.y),Mathf.Abs(natural.cell.x+natural.cell.y))>world.rules.clusterRings)
                        throw new InvalidOperationException("Natural sphere lies outside the cluster on "+world.name);
                if(world.setupTutorial!=null) foreach(var step in world.setupTutorial)
                    if(step==null || string.IsNullOrWhiteSpace(step.message) || !Enum.IsDefined(typeof(SetupTutorialTarget),step.target))
                        throw new InvalidOperationException("Invalid setup tutorial step: "+world.name);
                if (world.guaranteedSystem < 0 || world.guaranteedSlot < 0 || world.guaranteedSlot >= minimumPlanetsPerSystem ||
                    world.minimumSystem < 1 || (world.maximumSystem > 0 && world.maximumSystem < world.minimumSystem) ||
                    float.IsNaN(world.appearanceChance) || world.appearanceChance < 0 || world.appearanceChance > 1)
                    throw new InvalidOperationException("Invalid placement settings: " + world.name);
                if (world.guaranteedSystem > 0 && !slots.Add(world.guaranteedSystem + ":" + world.guaranteedSlot))
                    throw new InvalidOperationException("Two predefined worlds claim the same guaranteed slot");
                var modifiers = new HashSet<string>();
                foreach (var modifier in world.modifiers)
                    if (!modifier || string.IsNullOrWhiteSpace(modifier.id) || !modifiers.Add(modifier.id)) throw new InvalidOperationException("Invalid modifiers on " + world.name);
                    else modifier.Validate();
                if (modifiers.Count > maximumModifiersPerWorld) throw new InvalidOperationException(world.name + " has more than " + maximumModifiersPerWorld + " modifiers");
                foreach (int sphere in world.requiredUnlockedSpheres) SphereCatalog.Current.Get(sphere);
                foreach (string required in world.requiredCompletedWorlds)
                    if (!predefinedWorlds.Exists(other => other && other.id == required)) throw new InvalidOperationException("Unknown prerequisite world: " + required);
            }
            ids.Clear();
            var anomalyIds=new HashSet<string>();
            foreach(var anomaly in anomalies){if(!anomaly || !anomalyIds.Add(anomaly.id))throw new InvalidOperationException("Invalid or duplicate anomaly");anomaly.Validate();}
            // Sun shaders draw across the whole image (coronas, beams), so a sun sprite must be a full quad: a tight sprite mesh
            // would cut them off at the art's alpha outline.
            foreach(var sun in sunTypes)
                if(sun!=null && sun.sprite && sun.sprite.vertices.Length!=4)throw new InvalidOperationException("Sun sprite "+sun.sprite.name+" ("+sun.id+") must use the Full Rect mesh type");
            var structureIds=new HashSet<string>();
            foreach(var structure in sunStructures){structure.Validate(this);if(!structureIds.Add(structure.id))throw new InvalidOperationException("Duplicate sun structure "+structure.id);}
            foreach (var modifier in proceduralModifiers)
            {
                if (!modifier || string.IsNullOrWhiteSpace(modifier.id) || string.IsNullOrWhiteSpace(modifier.displayName) ||
                    float.IsNaN(modifier.proceduralChance) || modifier.proceduralChance < 0 || modifier.proceduralChance > 1 || !ids.Add(modifier.id))
                    throw new InvalidOperationException("Invalid procedural modifier pool");
                modifier.Validate();
                if(modifier.guaranteedSlot>=minimumPlanetsPerSystem)throw new InvalidOperationException("Modifier guaranteed slot outside system");
                if(modifier.placement!=WorldModifierDefinition.SunDistance.AnySlot && modifier.placementSlots>minimumPlanetsPerSystem)throw new InvalidOperationException(modifier.id+" names more sun-distance slots than a system has");
                if(modifier.unlockedBy && !anomalies.Contains(modifier.unlockedBy))throw new InvalidOperationException(modifier.id+" is unlocked by an anomaly missing from the catalog");
            }
            // Reserved modifiers are never rolled, so they need no unlocking anomaly in the catalog.
            foreach (var modifier in reservedModifiers)
            {
                if (!modifier || string.IsNullOrWhiteSpace(modifier.id) || !ids.Add(modifier.id)) throw new InvalidOperationException("Invalid or duplicate reserved modifier");
                modifier.Validate();
            }
            var bossIds = new HashSet<string>();
            foreach (var boss in bosses)
            {
                if (!boss) throw new InvalidOperationException("Empty boss entry");
                boss.Validate(this);
                if (!bossIds.Add(boss.id) || !bossIds.Add("sun:" + boss.sun.id)) throw new InvalidOperationException("Duplicate boss " + boss.id);
                if (boss.sun.sprite.vertices.Length != 4) throw new InvalidOperationException("Boss art " + boss.sun.sprite.name + " must use the Full Rect mesh type");
            }
        }

        static void ValidateRules(WorldRules rules)
        {
            if(rules!=null && (rules.clusterRings<2 || rules.clusterRings>GameplayGeometry.MaximumSafeRings))throw new InvalidOperationException("Cluster rings exceed the playable geometry");
            if (rules == null || rules.requiredSpheres < 1 || rules.abundanceGoal < 1 || rules.rotationDuration <= 0 || float.IsNaN(rules.clustering) || rules.clustering<0 || rules.clustering>1)
                throw new InvalidOperationException("Invalid world rules");
            if(float.IsNaN(rules.selfPercent) || rules.selfPercent<0 || rules.selfPercent>100)
                throw new InvalidOperationException("A world's own self-match line must be off (0) or a share of at most 100%");
            if(rules.ammoChambers<0 || rules.ammoChambers>AmmoRing.MaximumChambers)
                throw new InvalidOperationException("Ammo chamber count must be between 0 and "+AmmoRing.MaximumChambers);
            ScoringSettings.Current.Validate();   // star thresholds are shared fractions of par
        }
    }
}
