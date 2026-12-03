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
        static ElementContribution Capped(ElementId element, int amount, ElementId limitedBy, float ratio = 1) => new ElementContribution(element, amount, limitedBy, ratio);
        static AudioClip Clip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EcoSphere/Audio/" + path);

        // Catalog order: new spheres are appended, so existing list positions stay put.
        public static readonly SphereSeed[] All =
        {
            new SphereSeed { id = SphereIds.Ice, label = "Ice", element = ElementId.Ice, color = new Color32(55,198,255,255), voice = "cryosphere",
                contributions = new[] { C(ElementId.Water,1), C(ElementId.Ice,2) }, unallocated = 1 },
            new SphereSeed { id = SphereIds.Sunlight, label = "Sunlight", element = ElementId.Sunlight, color = new Color32(255,194,40,255), voice = "heliosphere",
                contributions = new[] { C(ElementId.Fire,1), C(ElementId.Sunlight,2) }, unallocated = 1 },
            new SphereSeed { id = SphereIds.Laser, label = "Laser", element = ElementId.Laser, color = new Color32(255,0,0,255), role = SphereRole.Laser },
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
                description = "Spreads settlements across the land. Their lights glow brighter as technology advances. Requires humans to flourish.",
                // Like Fish: Civilization capped at 2x the world's Human, its own Human covering 2 of the 3.
                contributions = new[] { Capped(ElementId.Civilization,3,ElementId.Human,2), C(ElementId.Human,1) } },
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
                description = "Fills the seas with fish, though they can only thrive as far as the planet's water allows. Requires water to flourish.",
                // Its Fish is capped at 2x the world's Water. Its own Water always covers 2 of the 3 Fish (so it still leads and can
                // self-match); Water from other spheres lets the full 3 through.
                contributions = new[] { Capped(ElementId.Fish,3,ElementId.Water,2), C(ElementId.Water,1) } },
            new SphereSeed { id = SphereIds.Sand, label = "Sand", element = ElementId.Sand, color = new Color32(250,222,155,255), voice = "lithosphere",
                description = "Shifting and restless: whenever a shot makes no match, the outermost sand slips away.",
                contributions = new[] { C(ElementId.Sunlight,1), C(ElementId.Sand,2) }, unallocated = 1,
                extra = d => { d.erodesOnMiss = true; d.erodeSound = Clip("sandfall.mp3"); } },
            new SphereSeed { id = SphereIds.Bird, label = "Bird", element = ElementId.Bird, color = new Color32(120,190,245,255), category = SphereCategory.Life, voice = "biosphere",
                description = "Fills the skies with birdsong, though birds can only thrive as far as the planet's air allows. Requires air to flourish.",
                // Like Fish: Bird capped at 2x the world's Air, its own Air covering 2 of the 3.
                contributions = new[] { Capped(ElementId.Bird,3,ElementId.Air,2), C(ElementId.Air,1) } },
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
                extra = d => { d.glowColor = new Color32(255,110,30,255); d.glowStrength = .25f; } },   // its lava cracks glow
            new SphereSeed { id = SphereIds.Lightning, label = "Lightning", element = ElementId.Lightning, color = new Color32(176,200,255,255), category = SphereCategory.Weather, voice = "atmosphere",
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
                contributions = new[] { C(ElementId.Water,1), C(ElementId.Wind,2), C(ElementId.Storm,1) } },
            new SphereSeed { id = SphereIds.Rainbow, label = "Rainbow", element = ElementId.Rainbow, color = new Color32(214,150,236,255), category = SphereCategory.Weather, voice = "chromasphere",
                description = "Bends sunlight into color, ringing the planet's skies with rainbows.",
                contributions = new[] { C(ElementId.Magic,1), C(ElementId.Sunlight,1), C(ElementId.Rainbow,2) },
                extra = d => d.colorGradient = Spectrum() },   // shown as a full spectrum on the visualizer bar and aiming line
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
