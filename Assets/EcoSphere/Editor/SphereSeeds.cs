using System;
using UnityEditor;
using UnityEngine;

namespace EcoSphere.Editor
{
    // The authored starting data for each sphere asset. SphereCatalogTools seeds a new asset from its entry; existing
    // assets keep their Inspector edits except where a migration (ReseedSphere, ReapplyArt, SeedNaturalWeight) re-applies one.
    // Art paths are not here: AssignArt uses the default folder files or SphereCatalogTools.ArtOverrides.
    sealed class SphereSeed
    {
        public int id;
        public string label;               // asset name and Art/Spheres/<label> folder
        public string displayName;         // defaults to label
        public ElementId element;
        public Color32 color;
        public SphereRole role = SphereRole.Element;
        public bool starter;
        public SphereCategory category;    // sorts the setup list; Laser and Core never appear there
        public string voice;               // Audio/Voice/<voice>.mp3
        public string description;
        public ElementContribution[] contributions;   // null: one unit of the namesake element
        public int unallocated;
        public float naturalWeight;               // relative pick weight for natural occurrence; 0 = never
        public Action<SphereDefinition> extra;        // anything beyond the common fields (shape, deflection, erosion, glow)

        public void ApplyContributions(SphereDefinition sphere)
        {
            sphere.contributions.Clear();
            if (contributions == null) { sphere.contributions.Add(new ElementContribution(element, 1)); return; }
            sphere.contributions.AddRange(contributions); sphere.unallocatedWeight = unallocated;
        }
    }

    static class SphereSeeds
    {
        static ElementContribution C(ElementId element, int amount) => new ElementContribution(element, amount);
        // A contribution capped by the planet's amount of another element (ratio 1).
        static AudioClip Clip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EcoSphere/Audio/" + path);

        // Catalog order: new spheres are appended, so existing list positions stay put.
        public static readonly SphereSeed[] All =
        {
            new SphereSeed { id = SphereIds.Ice, label = "Ice", element = ElementId.Ice, color = new Color32(55,198,255,255), voice = "cryosphere",
                contributions = new[] { C(ElementId.Water,1), C(ElementId.Ice,2) }, unallocated = 1 },
            new SphereSeed { id = SphereIds.Sunlight, label = "Sunlight", element = ElementId.Sunlight, color = new Color32(255,194,40,255), voice = "heliosphere",
                contributions = new[] { C(ElementId.Fire,1), C(ElementId.Sunlight,2) }, unallocated = 1 },
            new SphereSeed { id = SphereIds.Laser, label = "Laser", element = SphereDefinition.NoNamesake, color = new Color32(255,0,0,255), role = SphereRole.Laser,
                category = SphereCategory.Technology, contributions = new[] { C(ElementId.Fire,1) } },   // like the other power-up spheres: no element of its own
            new SphereSeed { id = SphereIds.Stone, label = "Stone", element = ElementId.Stone, color = new Color32(208,211,216,255), voice = "lithosphere",
                contributions = new[] { C(ElementId.Stone,3) }, unallocated = 1 },
            new SphereSeed { id = SphereIds.Fire, label = "Fire", element = ElementId.Fire, color = new Color32(255,86,24,255), starter = true, voice = "pyrosphere",
                contributions = new[] { C(ElementId.Fire,3) }, unallocated = 1 },
            new SphereSeed { id = SphereIds.Void, label = "Void", element = ElementId.Void, color = new Color32(232,238,255,255), starter = true, category = SphereCategory.Forces, voice = "shadowsphere",
                contributions = new[] { C(ElementId.Void,2) }, unallocated = 2,
                extra = d => { d.unlit = true; d.glowColor = Color.white; d.glowStrength = .42f; } },
            new SphereSeed { id = SphereIds.Water, label = "Water", element = ElementId.Water, color = new Color32(20,100,225,255), voice = "hydrosphere",
                contributions = new[] { C(ElementId.Water,3) }, unallocated = 1 },
            new SphereSeed { id = SphereIds.Plant, label = "Plant", displayName = "Plant Life", element = ElementId.Plant, color = new Color32(62,160,74,255), category = SphereCategory.Life, voice = "florasphere",
                contributions = new[] { C(ElementId.Life,1), C(ElementId.Plant,2) }, unallocated = 1 },
            new SphereSeed { id = SphereIds.Life, label = "Life", element = ElementId.Life, color = new Color32(246,183,205,255), category = SphereCategory.Life, voice = "biosphere",
                contributions = new[] { C(ElementId.Life,3) }, unallocated = 1 },
            new SphereSeed { id = SphereIds.Mud, label = "Mud", element = ElementId.Mud, color = new Color32(202,156,107,255), voice = "pelitosphere",
                contributions = new[] { C(ElementId.Water,1), C(ElementId.Stone,1), C(ElementId.Mud,2) } },
            new SphereSeed { id = SphereIds.Air, label = "Air", element = ElementId.Air, color = new Color32(232,245,250,255), voice = "atmosphere",
                contributions = new[] { C(ElementId.Air,3) }, unallocated = 1 },
            new SphereSeed { id = SphereIds.Crystal, label = "Crystal", element = ElementId.Crystal, color = new Color32(227,108,242,255), voice = "latisphere",
                description = "Adds a bit of magic to the world, while reflecting other elements.",
                contributions = new[] { C(ElementId.Stone,1), C(ElementId.Magic,1), C(ElementId.Crystal,2) },
                extra = d => { d.shape = SphereShape.Crystal; d.deflectedHits = 1; d.damagedOverlay = AssetDatabase.LoadAssetAtPath<Sprite>(SphereCatalogTools.CrystalCracksArt);
                    d.deflectSound = Clip("crystal-hit.mp3"); d.breakSound = Clip("crystal-breaking.mp3"); } },
            new SphereSeed { id = SphereIds.Civilization, label = "Civilization", element = ElementId.Civilization, color = new Color32(232,183,114,255), category = SphereCategory.Technology, voice = "politosphere",
                description = "Spreads settlements across the land. Their lights glow brighter as technology advances.",
                contributions = new[] { C(ElementId.Civilization,2), C(ElementId.Human,1) }, unallocated = 1 },
            new SphereSeed { id = SphereIds.Magic, label = "Magic", element = ElementId.Magic, color = new Color32(53,203,182,255), category = SphereCategory.Beyond, voice = "arcanosphere",
                description = "Fills the world with wonder, tinting its plant life and city lights in strange colors.",
                contributions = new[] { C(ElementId.Magic,3), C(ElementId.Void,1) } },
            new SphereSeed { id = SphereIds.Technology, label = "Technology", element = ElementId.Technology, color = new Color32(13,152,237,255), category = SphereCategory.Technology, voice = "technosphere",
                description = "Powers civilization, making its city lights shine brighter.",
                contributions = new[] { C(ElementId.Civilization,1), C(ElementId.Technology,2) }, unallocated = 1 },
            new SphereSeed { id = SphereIds.Spirit, label = "Spirit", element = ElementId.Spirit, color = new Color32(168,230,194,255), category = SphereCategory.Beyond, voice = "ectosphere",
                description = "Fills the world with an unseen presence, a quiet bridge between life and magic.",
                contributions = new[] { C(ElementId.Magic,1), C(ElementId.Spirit,2), C(ElementId.Void,1) }, naturalWeight = 1 },
            new SphereSeed { id = SphereIds.Forest, label = "Forest", element = ElementId.Forest, color = new Color32(31,107,42,255), category = SphereCategory.Life, voice = "florasphere",
                description = "Blankets the land in dense woodland, adding a wealth of plant life.",
                contributions = new[] { C(ElementId.Forest,2), C(ElementId.Plant,1), C(ElementId.Water,1) } },
            new SphereSeed { id = SphereIds.Fish, label = "Fish", element = ElementId.Fish, color = new Color32(247,107,13,255), category = SphereCategory.Life, voice = "biosphere",
                description = "Fills the seas with fish, bringing life to the planet's waters.",
                contributions = new[] { C(ElementId.Fish,2), C(ElementId.Life,1), C(ElementId.Water,1) } },   // Fish leads its own sphere
            new SphereSeed { id = SphereIds.Sand, label = "Sand", element = ElementId.Sand, color = new Color32(250,222,155,255), voice = "lithosphere",
                description = "Shifting and restless: whenever a shot makes no match, the outermost sand slips away.",
                contributions = new[] { C(ElementId.Sunlight,1), C(ElementId.Sand,2) }, unallocated = 1,
                extra = d => { d.erodesOnMiss = true; d.erodeSound = Clip("sandfall.mp3"); } },
            new SphereSeed { id = SphereIds.Bird, label = "Bird", element = ElementId.Bird, color = new Color32(120,190,245,255), category = SphereCategory.Life, voice = "biosphere",
                description = "Fills the skies with birdsong, bringing life to the planet's air.",
                contributions = new[] { C(ElementId.Bird,2), C(ElementId.Life,1), C(ElementId.Air,1) } },
            new SphereSeed { id = SphereIds.Metal, label = "Metal", element = ElementId.Metal, color = new Color32(90,97,112,255), voice = "ferrosphere",
                description = "Veins of ore run through the world, the raw strength that tools and industry are built from.",
                contributions = new[] { C(ElementId.Metal,2) }, unallocated = 2, naturalWeight = 1 },
            new SphereSeed { id = SphereIds.Wind, label = "Wind", element = ElementId.Wind, color = new Color32(220,214,245,255), category = SphereCategory.Weather, voice = "atmosphere",
                description = "Sets the skies in motion, stirring up the planet's weather.",
                contributions = new[] { C(ElementId.Wind,2), C(ElementId.Air,1) }, unallocated = 1 },   // Wind leads its own sphere
            new SphereSeed { id = SphereIds.Lava, label = "Lava", element = ElementId.Lava, color = new Color32(204,42,20,255), voice = "pyrosphere",
                description = "Molten rock wells up from below, heating the world and shaking its ground awake.",
                contributions = new[] { C(ElementId.Lava,2), C(ElementId.Fire,1) }, unallocated = 1,
                extra = d => { d.unlit = true; d.glowColor = new Color32(255,120,30,255); d.glowStrength = .35f; } },   // molten: lights itself
            new SphereSeed { id = SphereIds.Mountain, label = "Mountain", element = ElementId.Mountain, color = new Color32(168,147,214,255), voice = "lithosphere",
                description = "Thrusts the land up into towering peaks.",
                contributions = new[] { C(ElementId.Mountain,2), C(ElementId.Stone,1) }, unallocated = 1,   // Mountain leads its own sphere
                extra = d => d.surfaceTint = new Color32(255,222,255,255) },   // Stone's surface in pale purple
            // No Obsidian element: it adds Stone and Void, so it has no namesake.
            new SphereSeed { id = SphereIds.Obsidian, label = "Obsidian", element = SphereDefinition.NoNamesake, color = new Color32(35,28,46,255), voice = "lithosphere",
                description = "Volcanic glass, born where lava meets water, glinting with a dark violet light.",
                contributions = new[] { C(ElementId.Stone,2), C(ElementId.Void,2) },
                extra = d => { d.glowColor = new Color32(150,80,255,255); d.glowStrength = .4f; } },   // purple glow in gameplay
            new SphereSeed { id = SphereIds.Volcano, label = "Volcano", element = ElementId.Volcano, color = new Color32(245,150,40,255), voice = "lithosphere",
                description = "Erupts with fire and ash, shaking the world and building new land from molten rock.",
                contributions = new[] { C(ElementId.Volcano,1), C(ElementId.Mountain,1), C(ElementId.Lava,2) },
                extra = d => { d.glowColor = new Color32(255,110,30,255); d.glowStrength = .25f;   // its lava cracks glow
                    // A miss makes it erupt Lava beside it (EcoSphereEruption).
                    d.missEruption = AssetDatabase.LoadAssetAtPath<SphereDefinition>("Assets/EcoSphere/Data/Spheres/Lava.asset"); d.eruptSound = Clip("magma.mp3"); } },
            new SphereSeed { id = SphereIds.Lightning, label = "Lightning", element = ElementId.Lightning, color = new Color32(176,200,255,255), category = SphereCategory.Weather, voice = "electrosphere",
                description = "Charges the skies with electricity, splitting storm clouds with flashes of light.",
                contributions = new[] { C(ElementId.Lightning,2), C(ElementId.Air,1) }, unallocated = 1,
                extra = d => { d.glowColor = new Color32(140,180,255,255); d.glowStrength = .3f; } },   // crackling blue-white
            new SphereSeed { id = SphereIds.Tools, label = "Tools", element = ElementId.Tools, color = new Color32(170,175,184,255), category = SphereCategory.Technology, voice = "technosphere",
                description = "Puts metal to work in the hands of builders, raising settlements as it goes.",
                contributions = new[] { C(ElementId.Tools,2), C(ElementId.Civilization,1), C(ElementId.Metal,1) } },
            new SphereSeed { id = SphereIds.Moon, label = "Moon", element = ElementId.Moon, color = new Color32(230,224,138,255), category = SphereCategory.Forces, voice = "stellarsphere",
                description = "Hangs in place when cut loose from the cluster, glowing softly until it is matched or reconnected.",
                contributions = new[] { C(ElementId.Gravity,1), C(ElementId.Moon,3) },
                extra = d => { d.staysWhenFreed = true; d.freedGlowColor = new Color32(170,210,255,255); d.freedGlowStrength = 1f; d.freedGlowWidth = 2.5f; } },   // a strong pale blue, only while freed
            new SphereSeed { id = SphereIds.Reptile, label = "Reptile", element = ElementId.Reptile, color = new Color32(141,184,58,255), category = SphereCategory.Life, voice = "biosphere",
                description = "Brings scaled life up out of the water to bask on the land.",
                contributions = new[] { C(ElementId.Reptile,2), C(ElementId.Life,1) }, unallocated = 1 },
            new SphereSeed { id = SphereIds.Mammal, label = "Mammal", element = ElementId.Mammal, color = new Color32(165,90,42,255), category = SphereCategory.Life, voice = "biosphere",
                description = "Fills the land with warm-blooded creatures of every size.",
                contributions = new[] { C(ElementId.Life,1), C(ElementId.Mammal,2) }, unallocated = 1 },
            new SphereSeed { id = SphereIds.Human, label = "Human", element = ElementId.Human, color = new Color32(247,196,165,255), category = SphereCategory.Life, voice = "politosphere",
                description = "Gives rise to people, who will one day build settlements, tools and wonders.",
                contributions = new[] { C(ElementId.Life,1), C(ElementId.Mammal,1), C(ElementId.Human,2) } },
            new SphereSeed { id = SphereIds.Gravity, label = "Gravity", element = ElementId.Gravity, color = new Color32(123,63,228,255), category = SphereCategory.Forces, voice = "stellarsphere",
                description = "Bends the paths of passing shots toward itself, pulling harder the more gravity is gathered together.",
                contributions = new[] { C(ElementId.Gravity,3), C(ElementId.Void,1) },
                extra = d => { d.fieldStrength = .25f; d.fieldRange = 3.5f; d.fieldGroupBonus = .5f; } },   // pulls every shot, harder in groups
            new SphereSeed { id = SphereIds.Magnet, label = "Magnet", element = ElementId.Magnet, color = new Color32(58,79,208,255), category = SphereCategory.Forces, voice = "magnetosphere",
                description = "Pushes away anything without metal in it, and lights the planet's poles with shimmering auroras.",
                contributions = new[] { C(ElementId.Magnet,2), C(ElementId.Metal,1) }, unallocated = 1,
                // A mild push (a straight shot at a lone magnet still connects) that grows quickly in groups; Metal shots pass freely.
                extra = d => { d.fieldStrength = -.15f; d.fieldRange = 3f; d.fieldGroupBonus = 1f; d.fieldIgnoresShotsContributing.Add(ElementId.Metal); } },
            new SphereSeed { id = SphereIds.Beast, label = "Beast", element = ElementId.Beast, color = new Color32(126,122,120,255), category = SphereCategory.Life, voice = "biosphere",
                description = "Sets wild predators roaming the forests.",
                contributions = new[] { C(ElementId.Life,1), C(ElementId.Mammal,1), C(ElementId.Beast,2) } },
            new SphereSeed { id = SphereIds.Livestock, label = "Livestock", element = ElementId.Livestock, color = new Color32(244,239,228,255), category = SphereCategory.Life, voice = "biosphere",
                description = "Brings herds of tame animals to graze beside the settlements.",
                contributions = new[] { C(ElementId.Mammal,1), C(ElementId.Livestock,2) }, unallocated = 1 },
            new SphereSeed { id = SphereIds.Storm, label = "Storm", element = ElementId.Storm, color = new Color32(112,118,130,255), category = SphereCategory.Weather, voice = "atmosphere",
                description = "Gathers heavy, dark clouds full of rain, and sets them flickering with lightning.",
                contributions = new[] { C(ElementId.Storm,2), C(ElementId.Wind,1), C(ElementId.Water,1) } },   // Storm leads (the catalog blueprint), so Blizzard and Rainbow can use it
            new SphereSeed { id = SphereIds.Rainbow, label = "Rainbow", element = ElementId.Rainbow, color = new Color32(214,150,236,255), category = SphereCategory.Weather, voice = "chromasphere",
                description = "Bends sunlight into color, ringing the planet's skies with rainbows.",
                contributions = new[] { C(ElementId.Magic,1), C(ElementId.Sunlight,1), C(ElementId.Rainbow,2) },
                extra = d => d.colorGradient = Spectrum() },   // shown as a full spectrum on the visualizer bar and aiming line
            // From the sphere catalog blueprint (Docs/EcoSphere Sphere Catalog.xlsx). Blizzard and Algae are boosters with no namesake element.
            new SphereSeed { id = SphereIds.Glass, label = "Glass", element = ElementId.Glass, color = new Color32(158,217,232,255), voice = "latisphere",
                description = "Sand fused by heat into gleaming glass, scattering glittering plains across the land.",
                contributions = new[] { C(ElementId.Glass,2), C(ElementId.Sand,1) }, unallocated = 1 },
            new SphereSeed { id = SphereIds.Blizzard, label = "Blizzard", element = SphereDefinition.NoNamesake, color = new Color32(169,196,216,255), category = SphereCategory.Weather, voice = "cryosphere",
                description = "Whips frozen winds across the world, burying its lands beneath snow and ice.",
                contributions = new[] { C(ElementId.Storm,2), C(ElementId.Ice,2) } },
            new SphereSeed { id = SphereIds.Algae, label = "Algae", element = SphereDefinition.NoNamesake, color = new Color32(62,140,122,255), category = SphereCategory.Life, voice = "florasphere",
                description = "Green blooms drift through the shallows, soaking up sunlight and breathing out fresh air.",
                contributions = new[] { C(ElementId.Plant,2), C(ElementId.Sunlight,1), C(ElementId.Air,1) } },
            new SphereSeed { id = SphereIds.Oil, label = "Oil", element = ElementId.Oil, color = new Color32(59,47,30,255), category = SphereCategory.Technology, voice = "chronosphere",
                description = "Ancient sea life, pressed deep underground over the ages, waiting to fuel the engines of industry.",
                contributions = new[] { C(ElementId.Oil,2) }, unallocated = 2, naturalWeight = 1 },   // occurs naturally (blueprint chance 0.15, as Spirit)
            new SphereSeed { id = SphereIds.Brick, label = "Brick", element = ElementId.Brick, color = new Color32(180,82,58,255), category = SphereCategory.Technology, voice = "politosphere",
                description = SphereCatalogTools.BrickDescription,
                contributions = new[] { C(ElementId.Brick,2), C(ElementId.Mud,1) }, unallocated = 1 },
            new SphereSeed { id = SphereIds.Flower, label = "Flower", element = ElementId.Flower, color = new Color32(255,127,158,255), category = SphereCategory.Life, voice = "florasphere",
                description = "Paints the land in bursts of color, scattering blooms across every meadow and hillside.",
                contributions = new[] { C(ElementId.Flower,2), C(ElementId.Plant,1) }, unallocated = 1 },
            new SphereSeed { id = SphereIds.Ocean, label = "Ocean", element = ElementId.Ocean, color = new Color32(11,61,145,255), voice = "hydrosphere",
                description = "Floods the low lands into vast, deep seas that cover much of the world.",
                contributions = new[] { C(ElementId.Ocean,3), C(ElementId.Water,1) } },
            new SphereSeed { id = SphereIds.Swamp, label = "Swamp", element = ElementId.Swamp, color = new Color32(91,107,58,255), voice = "pelitosphere",
                description = "Turns low ground into murky wetlands, thick with mud, reeds and still water.",
                contributions = new[] { C(ElementId.Swamp,2), C(ElementId.Mud,1), C(ElementId.Plant,1) } },
            new SphereSeed { id = SphereIds.Farm, label = "Farm", element = ElementId.Farm, color = new Color32(201,164,59,255), category = SphereCategory.Technology, voice = "politosphere",
                description = "Tames the land into fields and pastures, feeding the people who will build civilization.",
                contributions = new[] { C(ElementId.Farm,2), C(ElementId.Civilization,1), C(ElementId.Human,1) } },
            new SphereSeed { id = SphereIds.Industry, label = "Industry", element = ElementId.Industry, color = new Color32(110,98,89,255), category = SphereCategory.Technology, voice = "ferrosphere",
                description = "Factories and furnaces roar to life, powering progress and filling the skies with smoke.",
                contributions = new[] { C(ElementId.Industry,2), C(ElementId.Tools,1) }, unallocated = 1 },
            new SphereSeed { id = SphereIds.LeyLines, label = "LeyLines", displayName = "Ley Lines", element = ElementId.LeyLines, color = new Color32(201,160,255,255), category = SphereCategory.Beyond, voice = "arcanosphere",
                description = "Rivers of raw magic carve glowing veins across the land, binding the world's wonders together.",
                contributions = new[] { C(ElementId.LeyLines,2), C(ElementId.Magic,1), C(ElementId.Crystal,1) } },
            new SphereSeed { id = SphereIds.Glacier, label = "Glacier", element = ElementId.Glacier, color = new Color32(135,185,214,255), voice = "cryosphere",
                description = "Rivers of ice grind slowly down the mountains, carving valleys and locking water away.",
                contributions = new[] { C(ElementId.Glacier,2), C(ElementId.Ice,1), C(ElementId.Mountain,1) } },
            new SphereSeed { id = SphereIds.Firefly, label = "Firefly", element = ElementId.Firefly, color = new Color32(232,255,90,255), category = SphereCategory.Life, voice = "biosphere",
                description = "Swarms of glowing insects drift through the night, scattering tiny lights across the dark.",
                contributions = new[] { C(ElementId.Firefly,2), C(ElementId.Insect,1) }, unallocated = 1 },
            new SphereSeed { id = SphereIds.Portal, label = "Portal", element = ElementId.Portal, color = new Color32(255,79,216,255), category = SphereCategory.Beyond, voice = "arcanosphere",
                description = "Rifts open in the fabric of the world, linking it to places far beyond the stars.",
                contributions = new[] { C(ElementId.Portal,2), C(ElementId.Magic,1), C(ElementId.Void,1) } },
            new SphereSeed { id = SphereIds.Robot, label = "Robot", element = ElementId.Robot, color = new Color32(143,163,184,255), category = SphereCategory.Technology, voice = "technosphere",
                description = "Thinking machines take up the work of their makers, building and tending the world beside them.",
                contributions = new[] { C(ElementId.Robot,2), C(ElementId.Technology,1) }, unallocated = 1 },
            new SphereSeed { id = SphereIds.Plankton, label = "Plankton", element = ElementId.Plankton, color = new Color32(217,242,126,255), category = SphereCategory.Life, voice = "biosphere",
                description = "Fills the seas with drifting specks of life, the tiny foundation every ocean food chain is built on.",
                contributions = new[] { C(ElementId.Plankton,3), C(ElementId.Life,1) } },
            new SphereSeed { id = SphereIds.Insect, label = "Insect", element = ElementId.Insect, color = new Color32(156,122,46,255), category = SphereCategory.Life, voice = "biosphere",
                description = "Fills the world with buzzing, crawling life that pollinates plants and spreads seeds.",
                contributions = new[] { C(ElementId.Insect,2), C(ElementId.Life,1) }, unallocated = 1 },
            new SphereSeed { id = SphereIds.Time, label = "Time", element = ElementId.Time, color = new Color32(140,110,74,255), category = SphereCategory.Forces, voice = "chronosphere",
                description = "Lets the ages slip by, wearing the land down and giving life the time it needs to grow.",
                contributions = new[] { C(ElementId.Time,3) }, unallocated = 1 },
            new SphereSeed { id = SphereIds.Steam, label = "Steam", element = ElementId.Steam, color = new Color32(207,216,227,255), category = SphereCategory.Weather, voice = "atmosphere",
                description = "Hot vapor rises from the water, thickening the air and dampening the skies.",
                contributions = new[] { C(ElementId.Steam,2), C(ElementId.Water,1), C(ElementId.Air,1) } },
            new SphereSeed { id = SphereIds.Meteor, label = "Meteor", element = ElementId.Meteor, color = new Color32(107,74,58,255), category = SphereCategory.Forces, voice = "stellarsphere",
                description = "Rock falling from the sky, scarring the land with craters on impact.",
                contributions = new[] { C(ElementId.Meteor,2), C(ElementId.Stone,1), C(ElementId.Ice,1) }, naturalWeight = 2.7f,   // blueprint natural chance 0.4 (Spirit's 0.15 = weight 1)
                extra = d => { d.glowColor = new Color32(255,70,40,255); d.glowStrength = .4f; } },   // burning red as it falls
            new SphereSeed { id = SphereIds.Island, label = "Island", element = ElementId.Island, color = new Color32(143,203,122,255), voice = "lithosphere",
                description = "New land born from fire and sea, rising as islands across the open ocean.",
                contributions = new[] { C(ElementId.Island,2), C(ElementId.Stone,1), C(ElementId.Ocean,1) } },
            new SphereSeed { id = SphereIds.Cactus, label = "Cactus", element = ElementId.Cactus, color = new Color32(127,166,107,255), category = SphereCategory.Life, voice = "florasphere",
                description = "Hardy plants that root in dry sand, bringing a touch of green to desert worlds.",
                contributions = new[] { C(ElementId.Cactus,2), C(ElementId.Sand,1), C(ElementId.Sunlight,1) } },
            new SphereSeed { id = SphereIds.Fossil, label = "Fossil", element = ElementId.Fossil, color = new Color32(194,181,155,255), voice = "lithosphere",
                description = "The bones of ancient creatures turn to stone, preserving the world's history in its rocks.",
                contributions = new[] { C(ElementId.Fossil,2), C(ElementId.Stone,1) }, unallocated = 1, naturalWeight = 1.7f },   // blueprint natural chance 0.25 (Spirit's 0.15 = weight 1)
            new SphereSeed { id = SphereIds.Starlight, label = "Starlight", element = ElementId.Starlight, color = new Color32(255,244,194,255), category = SphereCategory.Forces, voice = "heliosphere",
                description = "The light of distant stars fills the night sky, glittering above the world.",
                contributions = new[] { C(ElementId.Starlight,2), C(ElementId.Sunlight,1), C(ElementId.Void,1) },
                extra = d => { d.glowColor = new Color32(190,215,255,255); d.glowStrength = .45f; } },   // Void's night sky with a blue-white starglow
            new SphereSeed { id = SphereIds.Constellation, label = "Constellation", element = ElementId.Constellation, color = new Color32(28,42,94,255), category = SphereCategory.Beyond, voice = "stellarsphere",
                description = "Patterns in the stars carry the world's legends, mapped across the night sky for all to see.",
                contributions = new[] { C(ElementId.Constellation,2), C(ElementId.Starlight,1) }, unallocated = 1,
                extra = d => { d.glowColor = new Color32(255,200,80,255); d.glowStrength = .45f; } },   // Void's night sky with a gold glow
            new SphereSeed { id = SphereIds.Coal, label = "Coal", element = ElementId.Coal, color = new Color32(42,42,42,255), category = SphereCategory.Technology, voice = "lithosphere",
                description = "Ancient forests, buried and pressed by the ages into black, burnable stone.",
                contributions = new[] { C(ElementId.Coal,2) }, unallocated = 2, naturalWeight = 1.3f },   // blueprint natural chance 0.2 (Spirit's 0.15 = weight 1)
            new SphereSeed { id = SphereIds.Mining, label = "Mining", element = ElementId.Mining, color = new Color32(154,107,63,255), category = SphereCategory.Technology, voice = "ferrosphere",
                description = "Picks and shovels bite into the land, carving out quarries and pulling riches from deep below.",
                contributions = new[] { C(ElementId.Mining,2), C(ElementId.Stone,1), C(ElementId.Metal,1) } },
            new SphereSeed { id = SphereIds.Navigation, label = "Navigation", element = ElementId.Navigation, color = new Color32(60,141,147,255), category = SphereCategory.Technology, voice = "stellarsphere",
                description = "Explorers learn to read the stars and seas, carrying their people to every corner of the world.",
                contributions = new[] { C(ElementId.Navigation,2), C(ElementId.Human,1), C(ElementId.Water,1) } },
            new SphereSeed { id = SphereIds.UFO, label = "UFO", element = ElementId.UFO, color = new Color32(107,255,142,255), category = SphereCategory.Beyond, voice = "stellarsphere",
                description = "Strange lights streak across the skies as visitors from beyond take an interest in the world.",
                contributions = new[] { C(ElementId.UFO,2), C(ElementId.Civilization,1), C(ElementId.Void,1) }, naturalWeight = .13f,   // blueprint natural chance 0.02 (Spirit's 0.15 = weight 1)
                extra = d => { d.glowColor = new Color32(90,255,120,255); d.glowStrength = .55f; } },   // Void's night sky with a bright green glow
            // A power-up sphere: explodes as it attaches (role Bomb). It has no element of its own; it never gives any.
            new SphereSeed { id = SphereIds.Bomb, label = "Bomb", element = SphereDefinition.NoNamesake, color = new Color32(235,70,40,255), role = SphereRole.Bomb, category = SphereCategory.Technology,
                description = "A powerup that explodes as soon as it attaches, destroying itself and every sphere touching it except the core. Nothing it destroys gives elements.",
                contributions = new[] { C(ElementId.Fire,1) },
                extra = d => { d.flatBadge = true; d.badgeScale = 256f / 230; d.blast = BombTools.Explosion(); } },   // the art's disc spans 230 of its 256 px
            // A power-up sphere that waits on the board (role Bomb, trigger WhenTouched): a later shot landing beside it or an alien landing
            // on it sets it off, its face flashing through the click, then it explodes like the Bomb.
            new SphereSeed { id = SphereIds.Landmine, label = "Landmine", element = SphereDefinition.NoNamesake, color = new Color32(150,170,60,255), role = SphereRole.Bomb, category = SphereCategory.Technology,
                description = "A powerup that waits where it lands. When another shot lands beside it or an alien lands on it, it explodes like a Bomb.",
                contributions = new[] { C(ElementId.Fire,1) },
                extra = d => { d.flatBadge = true; d.badgeScale = 256f / 228; d.blast = BombTools.Explosion(); d.blastTrigger = BlastTrigger.WhenTouched;   // the art's disc spans 228 of its 256 px
                    d.fuseSound = Clip("landmine.mp3"); d.fuseFlash = BombTools.FuseFlash(); d.fuseFlashes = 4; d.resistsSmash = true; } },   // a Brick shot sets it off rather than smashing it
            // A power-up sphere that counts down three turns on the board (role Bomb, trigger AfterTurns), then explodes like the Bomb but
            // two rings wide: a late-game power-up that makes up for the wait with reach.
            new SphereSeed { id = SphereIds.TimeBomb, label = "TimeBomb", displayName = "Time Bomb", element = SphereDefinition.NoNamesake, color = new Color32(255,140,30,255), role = SphereRole.Bomb, category = SphereCategory.Technology,
                description = "A powerup that counts down three turns after it attaches, then explodes, destroying every sphere within two rings except the core.",
                contributions = new[] { C(ElementId.Fire,1) },
                extra = d => { d.flatBadge = true; d.badgeScale = 256f / 251; d.blast = BombTools.Explosion(); d.blastTrigger = BlastTrigger.AfterTurns; d.blastRange = 2;   // the art's disc spans 251 of its 256 px
                    d.countdownTurns = 3; d.countdownSize = 3.4f; d.countdownColor = new Color32(255,140,30,255); } },   // orange digits on its dark face
            // A power-up that never leaves the cannon (role Beam): firing it sends a straight beam to the core, a wall or the ceiling,
            // destroying every sphere in its line. Two copies of its swirl turn opposite ways in the cannon.
            new SphereSeed { id = SphereIds.PlasmaBeam, label = "PlasmaBeam", displayName = "Plasma Beam", element = SphereDefinition.NoNamesake, color = new Color32(120,230,255,255), role = SphereRole.Beam, category = SphereCategory.Technology,
                description = "A powerup that fires a straight beam from the cannon, destroying every sphere in its line until it reaches the core, a wall or the ceiling.",
                contributions = new[] { C(ElementId.Technology,1) },
                extra = d => { d.flatBadge = true; d.badgeScale = 256f / 218; d.badgeSpin = 120; d.twinBadge = true;   // the art's swirl spans 218 of its 256 px
                    d.beamSound = Clip("plasma-beam.mp3"); d.beamColor = new Color32(150,235,255,255); d.beamWidth = .35f; d.beamGrowSeconds = .5f; } },
            // A power-up shot that never attaches (role Arc): the sphere it hits sends arcs to every isolated sphere of its type,
            // destroying them. Its badge flickers through three spark pictures, each at a random angle; it crackles once as it's loaded.
            new SphereSeed { id = SphereIds.ArcBeam, label = "ArcBeam", displayName = "Arc Beam", element = SphereDefinition.NoNamesake, color = new Color32(90,160,255,255), role = SphereRole.Arc, category = SphereCategory.Weather,
                description = "A powerup that never attaches: the sphere it hits sends arcs of electricity to every isolated sphere of its type, destroying them.",
                contributions = new[] { C(ElementId.Lightning,1) },
                extra = d => { d.flatBadge = true; d.badgeScale = 256f / 190;   // the art's ball of sparks spans about 190 of its 256 px
                    d.badgeFrameSeconds = new Vector2(.08f, .18f); d.badgeFrameRandomAngle = true; d.loadSound = Clip("electricity.mp3");
                    d.arcSound = Clip("electricity.mp3"); d.arcColor = new Color32(40,110,255,255); d.arcCoreColor = new Color32(235,245,255,255);   // the art's blue and white
                    d.arcWidth = .12f; d.arcSeconds = .35f; d.arcStagger = .08f; d.arcJitter = .35f; } },
            // A power-up sphere that every sphere treats as its own type (role Wildcard). It only completes matches; it gives nothing itself.
            new SphereSeed { id = SphereIds.Prismatic, label = "Prismatic", displayName = "Prismatic Shot", element = SphereDefinition.NoNamesake, color = new Color32(200,140,255,255),
                role = SphereRole.Wildcard, category = SphereCategory.Technology,
                description = "A powerup every sphere treats as its own type. It matches with whatever it touches; if it makes no match, it stays as a wild card.",
                contributions = new[] { C(ElementId.Rainbow,1) },
                extra = d => { d.flatBadge = true; d.badgeScale = 256f / 227; d.badgeSpin = 45; d.colorGradient = Spectrum(); } },   // the art's gem spans 227 of its 256 px; it turns clockwise; a spectrum aiming line
            // A power-up sphere that becomes the type of the sphere it attaches to (role Morph, MorphRules); it gives nothing as itself.
            new SphereSeed { id = SphereIds.Morph, label = "Morph", element = SphereDefinition.NoNamesake, color = new Color32(120,220,200,255),
                role = SphereRole.Morph, category = SphereCategory.Technology,
                description = "A powerup that becomes the sphere it hits. With only the core or powerups to touch, it crumbles away.",
                contributions = new[] { C(ElementId.Spirit,1) },
                extra = d => { d.flatBadge = true; d.badgeScale = 256f / 215; d.badgeSpin = 45; d.lostBurst = SphereBurst.Crumble;   // the art's disc spans 215 of its 256 px; it turns clockwise
                    d.morphSound = Clip("morph.mp3"); d.morphFailSound = Clip("sandfall.mp3"); } },
            // A lesser Lightning: 2 Spark, 1 Lightning, 1 Null (Metal + Stone). Its planet profile echoes Lightning's, scaled down
            // (PlanetStatCatalog.ScaledProfiles); its large matches and breaks award the Arc Beam (PowerupTools.AmmoPowerups).
            new SphereSeed { id = SphereIds.Spark, label = "Spark", element = ElementId.Spark, color = new Color32(214,226,255,255), category = SphereCategory.Weather, voice = "electrosphere",
                description = "A crackle of static struck from metal and stone, charging the air with faint electricity.",
                contributions = new[] { C(ElementId.Spark,2), C(ElementId.Lightning,1) }, unallocated = 1,
                extra = d => { d.glowColor = new Color32(180,205,255,255); d.glowStrength = .2f; } },   // a fainter blue-white crackle than Lightning's
            // Plasma: 2 Plasma, 1 Fire, 1 Null (Fire + Lightning, Fire + Fire or Sunlight + Sunlight). Its large matches and breaks
            // award the Plasma Beam (PowerupTools.AmmoPowerups).
            new SphereSeed { id = SphereIds.Plasma, label = "Plasma", element = ElementId.Plasma, color = new Color32(186,72,230,255), category = SphereCategory.Forces, voice = "pyrosphere",
                description = "Matter heated past fire into a glowing, charged gas, the stuff that stars are made of.",
                contributions = new[] { C(ElementId.Plasma,2), C(ElementId.Fire,1) }, unallocated = 1 },
            // Diamond: 2 Diamond, 2 Null (Coal + Gravity or Ice + Magic). Its element scatters sparkles over the planet's land
            // (PlanetStat.Sparkle).
            new SphereSeed { id = SphereIds.Diamond, label = "Diamond", element = ElementId.Diamond, color = new Color32(242,246,252,255), category = SphereCategory.Basic, voice = "lithosphere",
                description = "Carbon crushed into flawless crystal, scattering tiny glints of light across the land.",
                contributions = new[] { C(ElementId.Diamond,2) }, unallocated = 2 },
            // Dust: 2 Dust, 1 Air, 1 Null (Stone + Air or Sand + Air). Its shot crumbles away against anything but Dust, and its
            // element draws the planet's ring (PlanetStat.Ring) and dims the clouds.
            new SphereSeed { id = SphereIds.Dust, label = "Dust", element = ElementId.Dust, color = new Color32(196,184,206,255), category = SphereCategory.Weather, voice = "atmosphere",
                description = "Fine grit worn from stone and lifted by the wind. It drifts into rings and greys the clouds, and falls apart against anything but more dust.",
                contributions = new[] { C(ElementId.Dust,2), C(ElementId.Air,1) }, unallocated = 1,
                extra = d => { d.crumblesOnOtherContact = true; d.crumbleSound = Clip("dust.mp3"); d.lostBurst = SphereBurst.Crumble; } },
            new SphereSeed { id = SphereIds.Core, label = "Core", element = ElementId.Core, color = new Color32(163,64,255,255), role = SphereRole.Core, extra = d => d.unlit = true },
        };

        // Red, orange, yellow, green, blue, violet.
        static Gradient Spectrum()
        {
            var gradient = new Gradient();
            Color32[] colors = { new Color32(240,70,70,255), new Color32(250,155,50,255), new Color32(250,225,70,255), new Color32(90,210,110,255), new Color32(70,140,240,255), new Color32(160,90,230,255) };
            var keys = new GradientColorKey[colors.Length];
            for (int i = 0; i < colors.Length; i++) keys[i] = new GradientColorKey(colors[i], i / (colors.Length - 1f));
            gradient.SetKeys(keys, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
            return gradient;
        }

        public static SphereSeed Get(int id) => Array.Find(All, seed => seed.id == id) ?? throw new ArgumentException("No seed for sphere " + id);
    }
}
