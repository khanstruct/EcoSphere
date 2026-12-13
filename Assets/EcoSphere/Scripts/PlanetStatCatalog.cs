using System;
using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    [Serializable] public struct PlanetStatEffect
    {
        public PlanetStat stat;[Range(-1,1)] public float amount;
        public PlanetStatEffect(PlanetStat stat,float amount){this.stat=stat;this.amount=amount;}
    }
    // An element's pull on one planet color. Strength weights both the color blend and how strongly the trait shows.
    [Serializable] public struct PlanetColorEffect
    {
        public PlanetColorTrait trait;public Color color;[Range(0,1)] public float strength;
        public PlanetColorEffect(PlanetColorTrait trait,Color color,float strength){this.trait=trait;this.color=color;this.strength=strength;}
    }
    [Serializable] public sealed class PlanetColorResponse
    {
        public PlanetColorTrait trait;
        [Min(.001f),Tooltip("Combined weighted color strength that reaches Maximum Amount.")]
        public float contributionForFullEffect=.3f;
        [Range(0,1),Tooltip("Largest share of the base color the tint may replace.")]
        public float maximumAmount=.85f;
        public float Evaluate(float contribution)=>Mathf.Clamp01(contribution/Mathf.Max(.001f,contributionForFullEffect))*maximumAmount;
    }
    [Serializable] public sealed class ElementPlanetProfile
    {
        public ElementId element;
        public List<PlanetStatEffect> effects=new List<PlanetStatEffect>();
        [Tooltip("Planet colors this element tints (water, vegetation, land). Blended by weighted contribution like the atmosphere.")]
        public List<PlanetColorEffect> colors=new List<PlanetColorEffect>();
        public Color atmosphereColor=Color.white;
        [Range(0,1)] public float atmosphereStrength;
    }
    [Serializable] public sealed class PlanetStatResponse
    {
        public PlanetStat stat;
        [Min(.001f),Tooltip("Combined weighted contribution that produces full visual strength. Temperature and atmosphere expansion also support negative values.")]
        public float contributionForFullEffect=.5f;
        [Min(.001f)] public float negativeContributionForFullEffect=.5f;
        public float Evaluate(float contribution)
        {
            float full=contribution<0 ? negativeContributionForFullEffect : contributionForFullEffect;
            return Mathf.Clamp(contribution/Mathf.Max(.001f,full),-1,1);
        }
    }
    [CreateAssetMenu(menuName="EcoSphere/Planet Stat Catalog")]
    public sealed class PlanetStatCatalog : ScriptableObject
    {
        public const string ResourceName="PlanetStatCatalog";
        static PlanetStatCatalog current;
        public static PlanetStatCatalog Current
        {
            get
            {
                if(!current)current=Resources.Load<PlanetStatCatalog>(ResourceName);
                return current ? current : throw new InvalidOperationException("Missing PlanetStatCatalog resource");
            }
        }
        public int Revision {get;private set;}
        void OnEnable()=>NotifyChanged();
        void OnValidate()=>NotifyChanged();
        void OnDisable(){if(current==this)current=null;}
        // Runtime tools that edit nested profile lists should notify once after their batch of edits.
        public void NotifyChanged()=>Revision++;
        [Min(1)] public float pointsForFullInfluence=250;
        [Min(1), Tooltip("Temperature buildup uses the whole planet total, not each element separately.")]
        public float temperaturePointsForFullInfluence=100;
        public float neutralTemperatureFahrenheit=59;
        public float coldTemperatureFahrenheit=-60;
        public float hotTemperatureFahrenheit=250;
        [Tooltip("Vegetation temperature: cold limit, cool comfort, warm comfort, hot limit (F).")]
        public Vector4 vegetationTemperatureRangeFahrenheit=new Vector4(-25,45,85,180);
        [Range(0,1)] public float dryVegetationGrowth=.55f;
        [Range(0,1),Tooltip("How much Sunlight with water adds to rainbows: a subtle source next to the Rainbow stat (the Rainbow element).")]
        public float rainbowFromLightAndWater=.2f;
        [Range(0,.5f)] public float dominanceBonus=.25f;
        [Range(-1,0)] public float freezingStartsAt=-.02f;
        [Range(-1,0)] public float fullyFrozenAt=-.45f;
        [Range(.01f,.12f)] public float minimumAtmosphereWidth=.02f;
        [Range(.01f,.12f)] public float baseAtmosphereWidth=.05f;
        [Range(.01f,.12f)] public float maximumAtmosphereWidth=.12f;
        public float ClampAtmosphereWidth(float width)=>Mathf.Clamp(width,minimumAtmosphereWidth,maximumAtmosphereWidth);
        public List<ElementPlanetProfile> elements=new List<ElementPlanetProfile>();
        public List<PlanetStatResponse> responses=DefaultResponses();
        public static List<PlanetStatResponse> DefaultResponses()
        {
            var result=new List<PlanetStatResponse>();
            foreach(PlanetStat stat in Enum.GetValues(typeof(PlanetStat)))
            {
                // Temperature and SurfaceWater saturate early so many small secondary nudges (SeedSecondaryEffects) add up to
                // real climate and water variety in ordinary mixed loadouts; a dominant main element saturates either way.
                float full=stat==PlanetStat.Temperature ? .6f : stat==PlanetStat.SurfaceWater ? .35f : stat==PlanetStat.CloudCover ? .45f :
                    stat==PlanetStat.BiologicalCoverage ? .3f : stat==PlanetStat.AtmosphereDensity ? .3f : stat==PlanetStat.CloudThickness ? .35f :
                    stat==PlanetStat.AtmosphereExpansion ? .6f : .45f;
                result.Add(new PlanetStatResponse{stat=stat,contributionForFullEffect=full,negativeContributionForFullEffect=full});
            }
            return result;
        }
        public float Respond(PlanetStat stat,float contribution)
        {
            if(responses!=null)foreach(var response in responses)if(response.stat==stat)return response.Evaluate(contribution);
            return Mathf.Clamp(contribution,-1,1);
        }
        public List<PlanetColorResponse> colorResponses=DefaultColorResponses();
        public static List<PlanetColorResponse> DefaultColorResponses()
        {
            var result=new List<PlanetColorResponse>();
            foreach(PlanetColorTrait trait in Enum.GetValues(typeof(PlanetColorTrait)))result.Add(new PlanetColorResponse{trait=trait});
            return result;
        }
        public float RespondColor(PlanetColorTrait trait,float contribution)
        {
            if(colorResponses!=null)foreach(var response in colorResponses)if(response.trait==trait)return response.Evaluate(contribution);
            return Mathf.Clamp01(contribution);
        }
        public void Validate()
        {
            foreach(PlanetColorTrait trait in Enum.GetValues(typeof(PlanetColorTrait)))
                if(colorResponses==null || colorResponses.FindAll(x=>x.trait==trait).Count!=1)throw new InvalidOperationException("Planet color trait "+trait+" needs exactly one response");
            foreach(var profile in elements)
            {
                var seen=new HashSet<PlanetColorTrait>();
                foreach(var tint in profile.colors)
                    if(!Enum.IsDefined(typeof(PlanetColorTrait),tint.trait) || !seen.Add(tint.trait) || tint.strength<=0 || tint.strength>1)
                        throw new InvalidOperationException(profile.element+": color traits must be distinct with strength in (0, 1]");
            }
        }
        // Default element tints. The one authored list: PopulateDefaults and PlanetColorTools.Configure both apply it.
        public void SeedColorTraits()
        {
            foreach(var profile in elements)profile.colors.Clear();
            // The planetary ring (Dust draws it): Dust tints it faintly purple, Ice blue-white, Fire and Plasma red, Sunlight orange.
            Tint(ElementId.Dust,PlanetColorTrait.Ring,new Color(.88f,.82f,.94f),.5f);
            Tint(ElementId.Ice,PlanetColorTrait.Ring,new Color(.82f,.92f,1f),.6f);
            Tint(ElementId.Fire,PlanetColorTrait.Ring,new Color(1f,.42f,.36f),.7f);
            Tint(ElementId.Plasma,PlanetColorTrait.Ring,new Color(1f,.36f,.4f),.7f);
            Tint(ElementId.Sunlight,PlanetColorTrait.Ring,new Color(1f,.64f,.3f),.7f);
            Tint(ElementId.Plant,PlanetColorTrait.Water,new Color(.04f,.23f,.25f).gamma,.026f);     // same hue as the former WaterGreenness, kept equally faint
            Tint(ElementId.Algae,PlanetColorTrait.Water,new Color(.05f,.3f,.2f),.8f);
            Tint(ElementId.Algae,PlanetColorTrait.Vegetation,new Color(.1f,.45f,.4f),.6f);
            Tint(ElementId.Forest,PlanetColorTrait.Vegetation,new Color(.04f,.24f,.07f),.9f);   // deep, dense green
            Tint(ElementId.Mud,PlanetColorTrait.Water,new Color(.2f,.14f,.07f),.45f);
            Tint(ElementId.Swamp,PlanetColorTrait.Water,new Color(.12f,.15f,.06f),.6f);
            Tint(ElementId.Poison,PlanetColorTrait.Water,new Color(.25f,.32f,.05f),.7f);
            Tint(ElementId.Poison,PlanetColorTrait.Vegetation,new Color(.55f,.55f,.12f),.6f);
            Tint(ElementId.Oil,PlanetColorTrait.Water,new Color(.06f,.05f,.04f),.7f);
            Tint(ElementId.Smoke,PlanetColorTrait.Water,new Color(.18f,.17f,.14f),.35f);
            Tint(ElementId.Magic,PlanetColorTrait.Vegetation,new Color(.5f,.2f,.75f),.8f);
            Tint(ElementId.Crystal,PlanetColorTrait.Land,new Color(.89f,.42f,.95f),.7f);
            Tint(ElementId.Crystal,PlanetColorTrait.Vegetation,new Color(.75f,.45f,.85f),.25f);
            Tint(ElementId.Fungus,PlanetColorTrait.Vegetation,new Color(.55f,.42f,.5f),.6f);
            Tint(ElementId.Flower,PlanetColorTrait.Vegetation,new Color(.75f,.45f,.3f),.3f);
            Tint(ElementId.Salt,PlanetColorTrait.Land,new Color(.92f,.9f,.86f),.6f);
            Tint(ElementId.Clay,PlanetColorTrait.Land,new Color(.8f,.38f,.2f),.6f);
            Tint(ElementId.Coal,PlanetColorTrait.Land,new Color(.12f,.11f,.11f),.6f);
            Tint(ElementId.Ash,PlanetColorTrait.Land,new Color(.3f,.29f,.28f),.4f);
            Tint(ElementId.Metal,PlanetColorTrait.Land,new Color(.55f,.6f,.66f),.4f);
            Tint(ElementId.Glass,PlanetColorTrait.Land,new Color(.6f,.78f,.8f),.35f);
            // City lights default to the warm color on the planet material; these shift it.
            Tint(ElementId.Technology,PlanetColorTrait.CityLights,new Color(.8f,.9f,1f),.5f);
            Tint(ElementId.Magic,PlanetColorTrait.CityLights,new Color(.85f,.6f,1f),.8f);
            // Secondary tints (see SeedSecondaryEffects): faint hues from elements whose main effect lies elsewhere.
            Tint(ElementId.Lava,PlanetColorTrait.Land,new Color(.18f,.13f,.12f),.25f);           // basalt
            Tint(ElementId.Volcano,PlanetColorTrait.Land,new Color(.2f,.17f,.16f),.3f);
            Tint(ElementId.Magnet,PlanetColorTrait.Land,new Color(.45f,.42f,.5f),.15f);          // iron gray
            Tint(ElementId.Meteor,PlanetColorTrait.Land,new Color(.25f,.22f,.2f),.2f);           // charred
            Tint(ElementId.Fossil,PlanetColorTrait.Land,new Color(.85f,.8f,.68f),.2f);           // bone
            Tint(ElementId.Brick,PlanetColorTrait.Land,new Color(.7f,.35f,.22f),.35f);           // red clay
            Tint(ElementId.Industry,PlanetColorTrait.Land,new Color(.4f,.38f,.36f),.15f);
            Tint(ElementId.Industry,PlanetColorTrait.Water,new Color(.3f,.3f,.26f),.3f);         // murky
            Tint(ElementId.Mining,PlanetColorTrait.Land,new Color(.55f,.35f,.25f),.25f);         // rust
            Tint(ElementId.Mining,PlanetColorTrait.Water,new Color(.45f,.3f,.2f),.15f);
            Tint(ElementId.LeyLines,PlanetColorTrait.Land,new Color(.4f,.55f,.6f),.2f);
            Tint(ElementId.LeyLines,PlanetColorTrait.Vegetation,new Color(.25f,.75f,.7f),.3f);
            Tint(ElementId.Portal,PlanetColorTrait.Land,new Color(.45f,.25f,.55f),.2f);
            Tint(ElementId.Portal,PlanetColorTrait.Vegetation,new Color(.7f,.3f,.65f),.2f);
            Tint(ElementId.Fish,PlanetColorTrait.Water,new Color(.1f,.35f,.55f),.15f);           // deep blue
            Tint(ElementId.Plankton,PlanetColorTrait.Water,new Color(.1f,.5f,.5f),.35f);         // teal
            Tint(ElementId.Glacier,PlanetColorTrait.Water,new Color(.55f,.85f,.9f),.3f);         // icy cyan
            Tint(ElementId.Island,PlanetColorTrait.Water,new Color(.15f,.75f,.75f),.4f);         // turquoise lagoon
            Tint(ElementId.Firefly,PlanetColorTrait.Vegetation,new Color(.55f,.7f,.2f),.25f);
            Tint(ElementId.Cactus,PlanetColorTrait.Vegetation,new Color(.45f,.58f,.35f),.35f);   // sage
            Tint(ElementId.Spirit,PlanetColorTrait.Vegetation,new Color(.6f,.78f,.75f),.3f);
            Tint(ElementId.Farm,PlanetColorTrait.Vegetation,new Color(.72f,.65f,.3f),.35f);      // wheat
            Tint(ElementId.Time,PlanetColorTrait.Vegetation,new Color(.75f,.5f,.25f),.35f);      // autumn
            Tint(ElementId.UFO,PlanetColorTrait.CityLights,new Color(.55f,1f,.55f),.6f);
            NotifyChanged();
        }
        // City lights: Civilization (population sprawl) spreads them; Technology, City and Energy brighten them.
        // Without brightness they stay dim (the material's base brightness). The one authored list:
        // PopulateDefaults and CityLightTools.Configure both apply it without touching other effects.
        // Every element except Core and Laser needs a profile, even one with no planet effect (it still counts in the totals).
        // New elements appended to ElementId get an empty profile here until their effects are authored.
        public void EnsureProfiles()
        {
            // Retired elements have no profile: drop any left over from before they were retired.
            elements.RemoveAll(x=>ElementIds.IsRetired(x.element));
            foreach(ElementId element in Enum.GetValues(typeof(ElementId)))
                if(element!=ElementId.Core && !ElementIds.IsRetired(element) && !elements.Exists(x=>x.element==element))
                    elements.Add(new ElementPlanetProfile{element=element});
            // An appended PlanetStat (e.g. Magma) gets its default response curve, like a new element gets its profile.
            responses??=new List<PlanetStatResponse>();
            foreach(var response in DefaultResponses())
                if(!responses.Exists(x=>x.stat==response.stat))responses.Add(response);
            NotifyChanged();
        }
        public void SeedCityLights()
        {
            SetEffect(ElementId.Civilization,PlanetStat.Civilization,1);
            SetEffect(ElementId.Human,PlanetStat.CityLightIntensity,0);
            SetEffect(ElementId.City,PlanetStat.CityLightIntensity,.6f);
            SetEffect(ElementId.Technology,PlanetStat.CityLightIntensity,1);
            SetEffect(ElementId.Energy,PlanetStat.CityLightIntensity,.4f);
            NotifyChanged();
        }
        // Forest: denser vegetation than Plant (1 vs 0.8 coverage), some soil, moisture and cloud, and a stronger
        // blue-green atmosphere. Its deep green vegetation tint lives in SeedColorTraits. PopulateDefaults and
        // SphereIntroTools.Configure both apply it without touching other profiles.
        public void SeedForest()
        {
            SetEffect(ElementId.Forest,PlanetStat.BiologicalCoverage,1);
            SetEffect(ElementId.Forest,PlanetStat.Soil,.2f);
            SetEffect(ElementId.Forest,PlanetStat.Moisture,.35f);
            SetEffect(ElementId.Forest,PlanetStat.CloudCover,.15f);
            SetEffect(ElementId.Forest,PlanetStat.AtmosphereExpansion,.18f);
            var forest=elements.Find(x=>x.element==ElementId.Forest);
            forest.atmosphereColor=new Color(.5f,.82f,.78f,1);forest.atmosphereStrength=.12f;
            NotifyChanged();
        }
        // Secondary effects: minor nudges so ordinary mixed loadouts vary in climate, water, sky and color without the player
        // bringing the main element for each (Fire/Sunlight for heat, Water for oceans). Each stays well below the stat's main
        // source (heat Sunlight 1 / Fire .8 / Ice -1, water Water/Ocean 1). The one authored list: PopulateDefaults and
        // PlanetVarietyTools.Configure apply it; their tints live in SeedColorTraits. Docs: Planet-stats.md, Secondary effects.
        public void SeedSecondaryEffects()
        {
            const PlanetStat Heat=PlanetStat.Temperature, Water=PlanetStat.SurfaceWater, Moist=PlanetStat.Moisture, Relief=PlanetStat.TerrainRuggedness,
                Sand=PlanetStat.Sediment, Soil=PlanetStat.Soil, Life=PlanetStat.BiologicalCoverage, Clouds=PlanetStat.CloudCover, DarkClouds=PlanetStat.CloudDarkness,
                Aurora=PlanetStat.Aurora, Rainbow=PlanetStat.Rainbow, Moons=PlanetStat.Moons, Air=PlanetStat.AtmosphereExpansion, Cities=PlanetStat.Civilization,
                Lights=PlanetStat.CityLightIntensity;
            SeedEffects(ElementId.Fire,(Moist,-.2f),(Water,-.1f));
            SeedEffects(ElementId.Sunlight,(Moist,-.1f),(Sand,.1f));
            SeedEffects(ElementId.Ice,(Rainbow,.05f));
            SeedEffects(ElementId.Water,(Heat,-.05f),(Life,.1f));
            SeedEffects(ElementId.Stone,(Heat,-.05f),(Sand,.1f));
            SeedEffects(ElementId.Void,(Heat,-.15f),(Air,-.3f),(Moons,0));   // no moons: Void is common filler, and a moon should need Moon or Gravity
            SeedEffects(ElementId.Air,(Heat,-.05f),(Moist,.1f));
            SeedEffects(ElementId.Sand,(Heat,.15f),(Moist,-.2f),(Relief,-.15f));
            SeedEffects(ElementId.Life,(Water,.1f),(Moist,.1f));
            SeedEffects(ElementId.Steam,(Water,.2f),(Rainbow,.1f));
            SeedEffects(ElementId.Wind,(Heat,-.1f),(Sand,.2f),(Clouds,.25f));
            SeedEffects(ElementId.Lightning,(Heat,.1f),(Aurora,.25f),(Clouds,0));   // clouds come from Air: lightning alone never storms
            SeedEffects(ElementId.Lava,(Water,-.15f),(DarkClouds,.3f));
            SeedEffects(ElementId.Metal,(Heat,-.05f),(Aurora,.3f));
            SeedEffects(ElementId.Crystal,(Heat,-.1f),(Rainbow,.15f));
            SeedEffects(ElementId.Glass,(Heat,.05f),(Sand,.25f),(Rainbow,.2f));
            SeedEffects(ElementId.Coal,(Heat,.15f),(DarkClouds,.2f));
            SeedEffects(ElementId.Oil,(Heat,.1f),(Water,.1f));
            SeedEffects(ElementId.Gravity,(Relief,-.1f),(Moons,.4f),(Air,.3f));
            SeedEffects(ElementId.Moon,(Water,.1f));   // tides
            SeedEffects(ElementId.Magnet,(Heat,-.05f));
            SeedEffects(ElementId.Plasma,(Heat,.15f),(Aurora,.15f));   // a little warmth (its Fire unit adds more) and a faint aurora
            SeedEffects(ElementId.Plant,(Water,.1f),(Moist,.15f));
            SeedEffects(ElementId.Flower,(Moist,.1f),(Soil,.15f),(Rainbow,.05f));
            SeedEffects(ElementId.Forest,(Heat,-.05f),(Water,.1f));
            SeedEffects(ElementId.Insect,(Heat,.1f),(Soil,.15f),(Life,.2f));
            SeedEffects(ElementId.Firefly,(Heat,.05f),(Moist,.15f),(Life,.15f),(Rainbow,.1f));
            SeedEffects(ElementId.Fish,(Heat,-.05f),(Water,.35f),(Moist,.2f));
            SeedEffects(ElementId.Bird,(Heat,-.05f),(Clouds,.15f),(Life,.15f));
            SeedEffects(ElementId.Reptile,(Heat,.2f),(Sand,.15f),(Life,.15f));
            SeedEffects(ElementId.Mammal,(Heat,-.1f),(Soil,.1f),(Life,.2f));
            SeedEffects(ElementId.Beast,(Heat,-.05f),(Life,.15f));
            SeedEffects(ElementId.Livestock,(Heat,.05f),(Soil,.2f),(Life,.15f));
            SeedEffects(ElementId.Human,(Heat,.05f),(Soil,.1f));
            SeedEffects(ElementId.Plankton,(Heat,-.05f),(Water,.4f),(Moist,.25f),(Clouds,.15f));
            SeedEffects(ElementId.Cactus,(Heat,.25f),(Moist,-.25f),(Sand,.35f),(Life,.3f));
            SeedEffects(ElementId.Spirit,(Heat,-.15f),(Aurora,.3f),(Rainbow,.1f),(Clouds,.15f));
            SeedEffects(ElementId.Ocean,(Heat,-.1f),(Sand,.1f),(Clouds,.25f));
            SeedEffects(ElementId.Swamp,(Heat,.15f),(Clouds,.15f));
            SeedEffects(ElementId.Mud,(Water,.15f),(Moist,.3f));
            SeedEffects(ElementId.Mountain,(Heat,-.2f),(Clouds,.1f));
            SeedEffects(ElementId.Glacier,(Heat,-.5f),(Water,.35f),(Relief,.3f));
            SeedEffects(ElementId.Island,(Heat,.15f),(Water,.5f),(Sand,.3f),(Life,.15f));
            SeedEffects(ElementId.Meteor,(Heat,.1f),(Water,.15f),(Relief,.35f),(Moons,.15f),(Aurora,.1f));
            SeedEffects(ElementId.Fossil,(Heat,.05f),(Sand,.25f),(Relief,.2f));
            SeedEffects(ElementId.Storm,(Heat,-.1f),(Water,.2f),(Rainbow,.05f));
            SeedEffects(ElementId.Civilization,(Heat,.05f),(Soil,.1f));
            SeedEffects(ElementId.Technology,(Heat,.1f),(Aurora,.1f));
            SeedEffects(ElementId.Farm,(Moist,.1f),(Soil,.5f),(Life,.3f),(Cities,.3f));
            SeedEffects(ElementId.Brick,(Heat,.1f),(Soil,.2f),(Cities,.3f));
            SeedEffects(ElementId.Industry,(Heat,.3f),(Cities,.5f),(Lights,.4f),(Clouds,.15f),(DarkClouds,.4f));
            SeedEffects(ElementId.Tools,(Heat,.05f),(Cities,.25f));
            SeedEffects(ElementId.Robot,(Heat,.05f),(Cities,.35f),(Lights,.5f),(Aurora,.1f));
            SeedEffects(ElementId.Mining,(Relief,.3f),(Sand,.15f),(Cities,.2f),(Aurora,.15f));
            SeedEffects(ElementId.Navigation,(Water,.35f),(Cities,.3f),(Aurora,.25f));
            SeedEffects(ElementId.UFO,(Aurora,.2f),(Cities,.2f),(Lights,.3f));
            SeedEffects(ElementId.Magic,(Rainbow,.1f),(Aurora,.15f));
            SeedEffects(ElementId.Rainbow,(Moist,.2f),(Clouds,.1f));
            SeedEffects(ElementId.LeyLines,(Aurora,.3f),(Rainbow,.1f),(Life,.15f));
            SeedEffects(ElementId.Portal,(Heat,-.1f),(Aurora,.2f),(Rainbow,.15f));
            SeedEffects(ElementId.Time,(Relief,-.15f),(Sand,.25f),(Moons,.1f));
            SeedEffects(ElementId.Starlight,(Heat,.05f),(Aurora,.25f),(Rainbow,.1f));
            SeedEffects(ElementId.Constellation,(Heat,-.15f),(Aurora,.2f),(Moons,.15f));
            Atmosphere(ElementId.Void,new Color(.25f,.2f,.45f,1),.06f);
            Atmosphere(ElementId.Sand,new Color(.85f,.72f,.52f,1),.08f);
            Atmosphere(ElementId.Lightning,new Color(.65f,.75f,1,1),.08f);
            Atmosphere(ElementId.Spirit,new Color(.7f,.95f,.95f,1),.1f);
            Atmosphere(ElementId.Ocean,new Color(.4f,.6f,1,1),.1f);
            Atmosphere(ElementId.Volcano,new Color(.55f,.45f,.38f,1),.12f);
            Atmosphere(ElementId.Glacier,new Color(.85f,.95f,1,1),.1f);
            Atmosphere(ElementId.Storm,new Color(.45f,.5f,.6f,1),.1f);
            Atmosphere(ElementId.Industry,new Color(.55f,.5f,.42f,1),.15f);
            Atmosphere(ElementId.UFO,new Color(.6f,1,.65f,1),.06f);
            Atmosphere(ElementId.Magic,new Color(.7f,.5f,1,1),.08f);
            Atmosphere(ElementId.LeyLines,new Color(.5f,.9f,.85f,1),.08f);
            Atmosphere(ElementId.Portal,new Color(.75f,.45f,1,1),.1f);
            Atmosphere(ElementId.Time,new Color(1,.82f,.55f,1),.06f);
            Atmosphere(ElementId.Starlight,new Color(.8f,.8f,1,1),.08f);
            Atmosphere(ElementId.Constellation,new Color(.35f,.4f,.75f,1),.08f);
            SeedScaledProfiles();
            NotifyChanged();
        }
        // Elements whose planet profile is another element's, scaled down: (element, the element it echoes, scale). Spark is a
        // lesser Lightning. The one authored list: SeedSecondaryEffects (so PopulateDefaults and PlanetVarietyTools.Configure) and
        // SphereIntroTools.Configure apply it after the source's own effects are seeded.
        public static readonly (ElementId element,ElementId echoes,float scale)[] ScaledProfiles={(ElementId.Spark,ElementId.Lightning,.35f)};
        // Replaces each echoing element's effects, colors and atmosphere with its source's, scaled.
        public void SeedScaledProfiles()
        {
            foreach(var (element,echoes,scale) in ScaledProfiles)
            {
                var source=elements.Find(x=>x.element==echoes);
                if(source==null)throw new InvalidOperationException(element+" echoes "+echoes+", which has no planet profile");
                var profile=elements.Find(x=>x.element==element);
                if(profile==null){profile=new ElementPlanetProfile{element=element};elements.Add(profile);}
                profile.effects.Clear();foreach(var effect in source.effects)profile.effects.Add(new PlanetStatEffect(effect.stat,effect.amount*scale));
                profile.colors.Clear();foreach(var tint in source.colors)profile.colors.Add(new PlanetColorEffect(tint.trait,tint.color,tint.strength*scale));
                profile.atmosphereColor=source.atmosphereColor;profile.atmosphereStrength=source.atmosphereStrength*scale;
            }
            NotifyChanged();
        }
        // Sets authored effects on one element's profile (creating it if needed); other effects on that profile stay.
        public void SeedEffects(ElementId element,params (PlanetStat stat,float amount)[] effects)
        {
            foreach(var (stat,amount) in effects)SetEffect(element,stat,amount);
            NotifyChanged();
        }
        void SetEffect(ElementId element,PlanetStat stat,float amount)
        {
            var profile=elements.Find(x=>x.element==element);
            // Amount 0 removes the effect. A new element (appended to ElementId) gets its profile here.
            if(profile==null){profile=new ElementPlanetProfile{element=element};elements.Add(profile);}
            profile.effects.RemoveAll(effect=>effect.stat==stat);if(amount!=0)profile.effects.Add(new PlanetStatEffect(stat,amount));
        }
        void Tint(ElementId element,PlanetColorTrait trait,Color color,float strength)
        {
            var profile=elements.Find(x=>x.element==element);
            if(profile==null){profile=new ElementPlanetProfile{element=element};elements.Add(profile);}
            profile.colors.Add(new PlanetColorEffect(trait,color,strength));
        }
        public void PopulateDefaults()
        {
            elements.Clear();
            Add(ElementId.Fire,(PlanetStat.Temperature,.8f),(PlanetStat.GeologicalActivity,.7f),(PlanetStat.AtmosphereExpansion,.2f),(PlanetStat.CloudDarkness,.6f));
            Add(ElementId.Ice,(PlanetStat.Temperature,-1),(PlanetStat.SurfaceWater,.8f),(PlanetStat.Moisture,.3f),(PlanetStat.AtmosphereExpansion,-.5f));
            Add(ElementId.Water,(PlanetStat.SurfaceWater,1),(PlanetStat.Moisture,.8f),(PlanetStat.AtmosphereExpansion,.85f),(PlanetStat.CloudThickness,.6f),(PlanetStat.CloudCover,.2f));
            Add(ElementId.Stone,(PlanetStat.TerrainRuggedness,1),(PlanetStat.Mineralization,.25f));
            Add(ElementId.Sunlight,(PlanetStat.Temperature,1));
            Add(ElementId.Void);
            Add(ElementId.Air,(PlanetStat.WeatherActivity,.2f),(PlanetStat.AtmosphereExpansion,.6f),(PlanetStat.CloudCover,.75f));
            Add(ElementId.Soil,(PlanetStat.Soil,1),(PlanetStat.Moisture,.15f));
            Add(ElementId.Sand,(PlanetStat.Sediment,1),(PlanetStat.Soil,.1f));
            Add(ElementId.Life,(PlanetStat.BiologicalCoverage,.5f),(PlanetStat.Soil,.2f));
            Add(ElementId.Steam,(PlanetStat.Temperature,.25f),(PlanetStat.Moisture,.8f),(PlanetStat.CloudCover,.6f),(PlanetStat.CloudThickness,.5f),(PlanetStat.AtmosphereExpansion,.4f));
            Add(ElementId.Cloud,(PlanetStat.CloudCover,1),(PlanetStat.CloudThickness,.8f),(PlanetStat.Moisture,.4f));
            Add(ElementId.Rain,(PlanetStat.Temperature,-.15f),(PlanetStat.Moisture,1),(PlanetStat.SurfaceWater,.25f),(PlanetStat.CloudCover,.6f),(PlanetStat.WeatherActivity,.6f));
            Add(ElementId.Snow,(PlanetStat.Temperature,-.8f),(PlanetStat.SurfaceWater,.6f),(PlanetStat.Moisture,.4f));
            Add(ElementId.Wind,(PlanetStat.WeatherActivity,1));
            Add(ElementId.Lightning,(PlanetStat.ElectricalActivity,1),(PlanetStat.WeatherActivity,.5f));
            Add(ElementId.Lava,(PlanetStat.Magma,1),(PlanetStat.Temperature,.3f),(PlanetStat.GeologicalActivity,1),(PlanetStat.TerrainRuggedness,.4f));
            Add(ElementId.Smoke,(PlanetStat.Pollution,.8f),(PlanetStat.CloudThickness,.3f),(PlanetStat.AtmosphereExpansion,.3f));
            Add(ElementId.Ash,(PlanetStat.Sediment,.6f),(PlanetStat.Soil,.35f),(PlanetStat.Pollution,.25f));
            Add(ElementId.Dust,(PlanetStat.Sediment,.8f),(PlanetStat.Pollution,.3f));
            Add(ElementId.Poison,(PlanetStat.Pollution,1),(PlanetStat.BiologicalCoverage,-.35f));
            Add(ElementId.Clay,(PlanetStat.Soil,.7f),(PlanetStat.Sediment,.4f),(PlanetStat.Moisture,.3f));
            Add(ElementId.Salt,(PlanetStat.Mineralization,.6f),(PlanetStat.Sediment,.35f));
            Add(ElementId.Metal,(PlanetStat.Mineralization,.8f));
            Add(ElementId.Crystal,(PlanetStat.Mineralization,1),(PlanetStat.TerrainRuggedness,.2f));
            Add(ElementId.Glass,(PlanetStat.Mineralization,.6f));
            Add(ElementId.Coal,(PlanetStat.Mineralization,.4f));Add(ElementId.Oil,(PlanetStat.Pollution,.3f));
            Add(ElementId.Wood,(PlanetStat.BiologicalCoverage,.4f));Add(ElementId.Gravity);
            Add(ElementId.Plant,(PlanetStat.BiologicalCoverage,.8f),(PlanetStat.Soil,.25f),(PlanetStat.AtmosphereExpansion,.12f));
            Add(ElementId.Algae,(PlanetStat.BiologicalCoverage,.6f),(PlanetStat.Moisture,.4f));
            Add(ElementId.Moss,(PlanetStat.BiologicalCoverage,.5f),(PlanetStat.Moisture,.35f));
            Add(ElementId.Fungus,(PlanetStat.BiologicalCoverage,.5f),(PlanetStat.Moisture,.3f));
            Add(ElementId.Flower,(PlanetStat.BiologicalCoverage,.6f));
            Add(ElementId.Bacteria,(PlanetStat.BiologicalCoverage,.2f));
            foreach(var id in new[]{ElementId.Insect,ElementId.Fish,ElementId.Bird,ElementId.Reptile,ElementId.Mammal})Add(id);
            Add(ElementId.Human,(PlanetStat.Civilization,.25f));
            Add(ElementId.Ocean,(PlanetStat.SurfaceWater,1),(PlanetStat.Moisture,1));
            Add(ElementId.Swamp,(PlanetStat.SurfaceWater,.4f),(PlanetStat.Moisture,1),(PlanetStat.Soil,.8f),(PlanetStat.BiologicalCoverage,.6f));
            Add(ElementId.Energy,(PlanetStat.GeologicalActivity,.25f),(PlanetStat.ElectricalActivity,.5f));
            Add(ElementId.Magic,(PlanetStat.ExoticActivity,1));
            Add(ElementId.Technology,(PlanetStat.Civilization,.7f),(PlanetStat.ElectricalActivity,.3f),(PlanetStat.Pollution,.15f));
            Add(ElementId.Sound);
            Add(ElementId.City,(PlanetStat.Civilization,1),(PlanetStat.Pollution,.3f));
            Add(ElementId.Mud,(PlanetStat.Soil,1));
            Atmosphere(ElementId.Fire,new Color(1,.25f,.035f,1),.12f);
            Atmosphere(ElementId.Ice,new Color(.88f,.95f,1,1),.18f);
            Atmosphere(ElementId.Water,new Color(.72f,.87f,1,1),.14f);
            Atmosphere(ElementId.Plant,new Color(.56f,.85f,.85f,1),.08f);
            Atmosphere(ElementId.Air,new Color(.45f,.72f,1,1),.5f);
            Atmosphere(ElementId.Steam,new Color(.9f,.94f,1,1),.3f);
            Atmosphere(ElementId.Smoke,new Color(.38f,.34f,.3f,1),.35f);
            Atmosphere(ElementId.Dust,new Color(.78f,.64f,.45f,1),.2f);
            Atmosphere(ElementId.Poison,new Color(.65f,.8f,.4f,1),.25f);
            SeedColorTraits();
            SeedCityLights();
            SeedForest();
            SeedSecondaryEffects();
            EnsureProfiles();
            NotifyChanged();
        }
        void Add(ElementId element,params (PlanetStat stat,float amount)[] effects)
        {
            var profile=new ElementPlanetProfile{element=element};
            foreach(var effect in effects)profile.effects.Add(new PlanetStatEffect(effect.stat,effect.amount));
            elements.Add(profile);
        }
        void Atmosphere(ElementId element,Color color,float strength)
        {
            var profile=elements.Find(x=>x.element==element);
            if(profile==null){profile=new ElementPlanetProfile{element=element};elements.Add(profile);}
            profile.atmosphereColor=color;profile.atmosphereStrength=strength;
        }
    }
}
