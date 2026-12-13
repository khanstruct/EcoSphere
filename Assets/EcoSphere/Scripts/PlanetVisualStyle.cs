using UnityEngine;
namespace EcoSphere
{
    // One possible moon: it orbits once the planet's Moons stat reaches its threshold. Distance is in planet radii; size is a share of the planet's diameter.
    [System.Serializable] public sealed class MoonOrbit
    {
        [Range(0,1)] public float threshold;
        [Min(1.1f)] public float distance=1.6f;
        [Range(.02f,.6f)] public float size=.2f;
        [Min(1),Tooltip("Seconds per orbit.")] public float period=45;
        [Range(-89,89),Tooltip("Tilt of the orbit toward the viewer (0 = edge-on, so it passes in front of and behind the planet).")] public float inclination=12;
        [Range(-45,45)] public float roll;
        [Range(0,360)] public float startAngle;
    }
    [System.Serializable] public sealed class PlanetTerrainStyle
    {
        public string id;
        public Material material;
        [Min(0),Tooltip("Relative chance that a newly generated world uses this terrain. 0 keeps it for existing saves only.")]
        public float weight=1;
    }
    // Rendering assets only. Element-to-planet mappings live in PlanetStatCatalog.
    [CreateAssetMenu(menuName="EcoSphere/Planet Visual Style")]
    public sealed class PlanetVisualStyle : ScriptableObject
    {
        static PlanetVisualStyle current;
        public static PlanetVisualStyle Current
        {
            get{if(!current)current=Resources.Load<PlanetVisualStyle>("PlanetVisualStyle");return current;}
        }
        public Material atmosphereMaterial;
        public Material previewMaterial;
        public Material cloudMaterial;
        [Range(1.001f,1.05f)] public float cloudShellScale=1.012f;
        public float cloudDriftSpeed=.008f;
        [Header("Lightning in the clouds (driven by PlanetStats.CloudLightning)")]
        [Range(0,1),Tooltip("Storm strength (cloud cover x weather x electrical activity) below which no flashes appear.")]
        public float lightningMinimumStorm=.01f;
        [Min(.05f),Tooltip("Average seconds between flashes in the weakest storm.")] public float lightningMaximumInterval=4f;
        [Min(.05f),Tooltip("Average seconds between flashes in the strongest storm.")] public float lightningMinimumInterval=.6f;
        [Range(0,4),Tooltip("Peak flash brightness in the strongest storm (weaker storms flash a little dimmer).")] public float lightningBrightness=3f;
        [Range(.01f,.6f),Tooltip("Flash size on the cloud shell (larger spreads the glow wider).")] public float lightningRadius=.15f;
        [Min(.005f)] public float lightningRise=.03f;
        [Min(.02f)] public float lightningFade=.22f;
        [Range(0,1),Tooltip("Chance a flash flickers a second time.")] public float lightningFlickerChance=.35f;
        [Min(0)] public float lightningFlickerDelay=.11f;
        [Header("Moons (driven by the Moons stat)")]
        [Tooltip("Lit material for orbiting moons; uses the Moon sphere's surface texture.")] public Material moonMaterial;
        [Tooltip("In order of threshold: the first is easy to reach, later ones need more Moon.")]
        public System.Collections.Generic.List<MoonOrbit> moonOrbits=DefaultMoonOrbits();
        [Min(.01f),Tooltip("Seconds for a moon to grow in or shrink away when the count changes.")] public float moonAppearSeconds=.8f;
        public static System.Collections.Generic.List<MoonOrbit> DefaultMoonOrbits()=>new System.Collections.Generic.List<MoonOrbit>
        {
            new MoonOrbit{threshold=.1f,distance=1.55f,size=.22f,period=40,inclination=14,roll=6,startAngle=30},
            new MoonOrbit{threshold=.55f,distance=1.85f,size=.16f,period=62,inclination=-22,roll=-10,startAngle=160},
            new MoonOrbit{threshold=.9f,distance=2.15f,size=.12f,period=90,inclination=30,roll=16,startAngle=260},
        };
        public int MoonCount(float moons){int count=0;foreach(var orbit in moonOrbits)if(moons>=orbit.threshold && orbit.threshold>0)count++;return count;}
        [Header("Aurora (driven by the Aurora stat)")]
        [Tooltip("Additive aurora material (EcoSphere/Planet Aurora). Oval size, tilt, curtain height, motion and colors live on the material.")]
        public Material auroraMaterial;
        [Range(1.001f,1.1f),Tooltip("The lower curtain shell.")] public float auroraShellScale=1.025f;
        [Range(1.001f,1.15f),Tooltip("A fainter, taller shell above it for depth; at or below the lower scale it is left out.")] public float auroraUpperShellScale=1.055f;
        [Range(0,2),Tooltip("Ring brightness at full Aurora.")] public float auroraBrightness=1.2f;
        [Header("Rainbows (driven by RainbowPotential: Sunlight with water)")]
        [Tooltip("Additive rainbow material (EcoSphere/Planet Rainbow). Band width, glow and softness live on the material.")]
        public Material rainbowMaterial;
        [Range(1.001f,1.05f),Tooltip("The rainbow shell, just above the clouds.")] public float rainbowShellScale=1.016f;
        [Tooltip("Each rainbow's start on RainbowPotential (at most three): the next begins as the one before it nears full.")]
        public float[] rainbowStarts={0,.3f,.6f};
        [Range(.05f,1),Tooltip("How much more RainbowPotential takes a rainbow from its start to full.")] public float rainbowRamp=.33f;
        [Tooltip("Rainbow sizes: angular radius in degrees (x smallest, y largest).")] public Vector2 rainbowRadiusDegrees=new Vector2(6,13);
        [Range(0,80),Tooltip("Rainbows stay within this latitude (degrees), away from the poles.")] public float rainbowMaxLatitude=45;
        [Range(0,30),Tooltip("The least space between two rainbows, in degrees.")] public float rainbowGapDegrees=8;
        [Range(0,2),Tooltip("Rainbow brightness at full intensity.")] public float rainbowBrightness=.4f;
        [Header("Ring (driven by the Ring stat, tinted by the Ring color trait)")]
        [Tooltip("Transparent ring material (EcoSphere/Planet Ring) wearing the grayscale ring texture; tinted per planet.")]
        public Material ringMaterial;
        [Min(1),Tooltip("The ring texture's width, in globe diameters (the drawn band sits between ringInnerFraction and ringOuterFraction of it).")]
        public float ringSize=3f;
        [Range(0,1),Tooltip("Where the drawn band starts and ends, as a share of the texture's half-width (measured from the art by PlanetRingTools).")]
        public float ringInnerFraction=.386f,ringOuterFraction=.673f;
        [Min(.01f),Tooltip("Ring stat at which the ring is fully shown; less shows it fainter.")] public float ringFullAt=.5f;
        [Range(0,1),Tooltip("Ring opacity when fully shown.")] public float ringOpacity=.9f;
        [Min(0),Tooltip("How much the RingVisibility stat (Gravity) strengthens a ring the Ring stat already draws: at full RingVisibility it shows as if it had this much more Ring (1 = twice as much).")]
        public float ringVisibilityBoost=1;
        [Min(.01f),Tooltip("Seconds for the ring to fade fully in or out as the Ring stat changes.")] public float ringAppearSeconds=6;
        [Tooltip("Ring tilt away from facing the camera, in degrees (x least, y most). Below 90, so the ring is never seen edge-on.")]
        public Vector2 ringTiltDegrees=new Vector2(62,76);
        [Tooltip("Ring roll around the view direction, in degrees (x least, y most).")] public Vector2 ringRollDegrees=new Vector2(-60,60);
        [Header("Day/night view (Results)")]
        [Range(0,1),Tooltip("Sunlight at night, as a share of daylight. Kept above zero so the planet never goes fully dark.")]
        public float nightLightScale=.25f;
        [Range(0,1),Tooltip("Ambient light on the surface and clouds at night, as a share of daylight.")]
        public float nightAmbientScale=.4f;
        [Range(0,1),Tooltip("Atmosphere glow at night, as a share of daylight.")]
        public float nightAtmosphereScale=.5f;
        [Min(.01f)] public float dayNightTransitionSeconds=.6f;
        public System.Collections.Generic.List<PlanetTerrainStyle> terrains=new System.Collections.Generic.List<PlanetTerrainStyle>();
        public Material Terrain(string id,Material fallback)
        {
            foreach(var terrain in terrains)if(terrain.id==id)return terrain.material;
            return fallback;
        }
        // The terrain a new world gets, chosen by weight from its own seed (so it never shifts the rest of generation) and saved
        // in its record. Adding terrains changes only worlds generated afterward. Fallback when no terrain has weight.
        public string TerrainFor(int seed,string fallback)
        {
            float total=0;foreach(var terrain in terrains)if(terrain.material)total+=Mathf.Max(0,terrain.weight);
            if(total<=0)return fallback;
            uint hash=unchecked((uint)seed*2654435761u);hash^=hash>>16;hash*=2246822519u;hash^=hash>>13;
            float pick=(hash/(float)uint.MaxValue)*total;
            foreach(var terrain in terrains)
            {
                if(!terrain.material || terrain.weight<=0)continue;
                pick-=terrain.weight;if(pick<0)return terrain.id;
            }
            for(int i=terrains.Count-1;i>=0;i--)if(terrains[i].material && terrains[i].weight>0)return terrains[i].id;
            return fallback;
        }
    }
}
