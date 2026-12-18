using System;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // Sphere IDs remain stable so existing boards and discovery saves keep their meaning.
    public static class SphereIds
    {
        public const int Core = -1, Ice = 0, Sunlight = 1, Laser = 2, Stone = 3, Fire = 4, Void = 5, Water = 6, Plant = 7, Life = 8, Mud = 9, Air = 10, Crystal = 11, Civilization = 12, Magic = 13, Technology = 14, Spirit = 15, Forest = 16, Fish = 17, Sand = 18, Bird = 19, Metal = 20, Wind = 21, Lava = 22, Mountain = 23, Obsidian = 24, Volcano = 25, Lightning = 26, Tools = 27, Moon = 28, Reptile = 29, Mammal = 30, Human = 31, Gravity = 32, Magnet = 33, Beast = 34, Livestock = 35, Storm = 36, Rainbow = 37,
            Glass = 38, Blizzard = 39, Algae = 40, Oil = 41, Brick = 42, Flower = 43, Ocean = 44, Swamp = 45, Farm = 46, Industry = 47, LeyLines = 48, Glacier = 49, Firefly = 50, Portal = 51, Robot = 52, Plankton = 53, Insect = 54, Time = 55, Steam = 56, Meteor = 57, Island = 58, Cactus = 59, Fossil = 60, Starlight = 61, Constellation = 62, Coal = 63, Mining = 64, Navigation = 65, UFO = 66, Bomb = 67, Prismatic = 68, Morph = 69, Landmine = 70, TimeBomb = 71, PlasmaBeam = 72, ArcBeam = 73, Spark = 74, Plasma = 75, Diamond = 76, Dust = 77;
    }

    // Append new IDs only: existing sphere assets and saves serialize these numeric values.
    // To drop an element, retire it with [Obsolete] instead of deleting it, so later IDs keep their numbers.
    // Retired elements are hidden from inspector dropdowns, get no planet profile and are rejected by sphere/recipe validation.
    public enum ElementId { Ice, Sunlight, Stone, Fire, Void, Water,
        [Obsolete("Retired: the Laser is a power-up sphere with no element, like the Bomb. The slot keeps later element IDs stable.")] RetiredLaser, Core,
        Air, Soil, Sand, Life, Steam, Cloud, Rain, Snow, Wind, Lightning, Lava, Smoke,
        Ash, Dust, Poison, Clay, Salt, Metal, Crystal, Glass, Coal, Oil, Wood, Gravity,
        Plant, Algae, Moss, Fungus, Flower,
        [Obsolete("Retired: unused (Forest covers it). The slot keeps later element IDs stable.")] RetiredTree,
        Bacteria, Insect, Fish, Bird, Reptile,
        Mammal, Human, Ocean, Swamp, Energy, Magic, Technology, Sound, City, Mud, Civilization, Spirit, Forest, Mountain, Volcano, Tools, Moon, Magnet, Beast, Livestock, Storm, Rainbow,
        Brick, Farm, Industry, LeyLines, Glacier, Firefly, Portal, Robot, Plankton, Time, Meteor, Island, Cactus, Fossil, Starlight, Constellation, Mining, Navigation, UFO, Spark, Plasma, Diamond, Obsidian }
    public static class ElementIds
    {
        static readonly HashSet<ElementId> retired = Retired();
        static HashSet<ElementId> Retired()
        {
            var result = new HashSet<ElementId>();
            foreach (var field in typeof(ElementId).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
                if (Attribute.IsDefined(field, typeof(ObsoleteAttribute))) result.Add((ElementId)field.GetValue(null));
            return result;
        }
        // Retired elements keep their numeric slot but take no part in spheres, recipes or planet profiles.
        public static bool IsRetired(ElementId element) => retired.Contains(element);
        public static bool IsActive(ElementId element) => Enum.IsDefined(typeof(ElementId), element) && !IsRetired(element);
    }
    // Append roles only: sphere definitions serialize these values. Laser, Bomb, Wildcard and Morph are power-up spheres. A Wildcard
    // (the Prismatic Shot) counts as every type in matches (MatchesAnyType) but has no type of its own: it is never ammo and gives
    // nothing. A Morph shot becomes the type of the sphere it attaches to (TakesTargetType), then plays on as that sphere. A Beam
    // (the Plasma Beam) never leaves the cannon: firing it sends a straight beam across the play area instead (FiresBeam). An Arc
    // (the Arc Beam) settles as the type it was heading at, matches only that type, is destroyed, then arcs strike every isolated sphere of that type (StrikesIsolated).
    public enum SphereRole { Element, Laser, Core, Bomb, Wildcard, Morph, Beam, Arc }
    // What sets a Bomb-role sphere off (append only: definitions serialize these values). OnAttach: the moment it attaches (the
    // Bomb). WhenTouched: it waits on the board until a later shot lands touching it or an alien lands on it (the Landmine).
    // AfterTurns: it counts down its countdownTurns after attaching, then explodes (the Time Bomb).
    public enum BlastTrigger { OnAttach, WhenTouched, AfterTurns }
    // Append categories only: sphere definitions serialize these values. All is a UI filter, not a category.
    public enum SphereCategory { Basic = 0, Forces = 1, Weather = 2, Life = 3, Technology = 4, Beyond = 5 }

    [Serializable]
    public struct ElementContribution
    {
        public ElementId element;
        [Range(1,4)] public int amount;
        public ElementContribution(ElementId element, int amount) { this.element = element; this.amount = amount; }
    }

    [CreateAssetMenu(menuName = "EcoSphere/Sphere Definition")]
    public sealed class SphereDefinition : ScriptableObject
    {
        internal static int IdentityRevision {get;private set;}
        void OnEnable()=>IdentityRevision++;
        void OnValidate()=>IdentityRevision++;
        public int id;
        [Tooltip("The element this sphere represents, if any (None for spheres like Forest that only add other elements). Independent of the elements it contributes.")]
        public const ElementId NoNamesake=(ElementId)(-1);
        public ElementId namesakeElement=NoNamesake;
        // A sphere without a namesake (e.g. Forest, which adds Plant) never supplies an element's color, art or voice.
        public bool HasNamesake => namesakeElement!=NoNamesake;
        public string displayName;
        [TextArea(2,4), Tooltip("Short player-facing text explaining how this sphere behaves in play. Don't list element yields here: ContributionSummary builds them from Contributions.")]
        public string description;
        public const int MaximumDescriptionLength=160;
        public SphereCategory category;
        public Texture2D surface;
        [Tooltip("Multiplied over the surface texture wherever the sphere is drawn (board, ammo, previews). White leaves it unchanged; " +
            "lets a sphere reuse another's texture in its own color, e.g. Mountain on Stone's.")]
        public Color surfaceTint = Color.white;
        public Sprite icon;
        public Color color = Color.white;
        [Tooltip("Optional multicolor version of the color (e.g. Rainbow), drawn along the visualizer bar and the aiming line. Empty or single-colored: the plain color everywhere.")]
        public Gradient colorGradient;
        // Unity always stores a Gradient (two white keys by default), so only keys of different colors count as multicolor.
        public bool HasGradient
        {
            get
            {
                if (colorGradient == null) return false;
                var keys = colorGradient.colorKeys;
                for (int i = 1; i < keys.Length; i++) if (keys[i].color != keys[0].color) return true;
                return false;
            }
        }
        // The color at t (0..1) along a strip: the gradient when there is one, else the plain color.
        public Color ColorAt(float t) => HasGradient ? colorGradient.Evaluate(Mathf.Clamp01(t)) : color;
        [Tooltip("Visual body only. Collision, matching and scoring always use the round sphere footprint.")]
        public SphereShape shape;
        [Tooltip("Drawn as its icon, a flat badge the size of the sphere, instead of a spinning ball with a small icon (e.g. the Laser). " +
            "Only the look changes: the board, collisions and scoring are the same.")]
        public bool flatBadge;
        [Min(.1f), Tooltip("A flat badge's width as a multiple of the sphere's diameter (more than 1 when the art has a transparent margin).")]
        public float badgeScale = 1;
        // The icon's width on a sphere of this diameter: the whole sphere for a flat badge, else the small icon size given.
        public float IconWidth(float diameter, float smallIcon) => flatBadge ? diameter * badgeScale : smallIcon;
        [Tooltip("Turns the icon in place, in degrees per second: positive is clockwise, 0 keeps it upright (e.g. the Prismatic Shot's gem).")]
        public float badgeSpin;
        // The icon's turn after `seconds`, as a rotation about the view axis (clockwise for a positive spin).
        public Quaternion BadgeRotation(float seconds) => Quaternion.Euler(0, 0, -badgeSpin * seconds);
        [Tooltip("Draws a second copy of the icon over the first, turning the other way at the same speed (e.g. the Plasma Beam's swirl).")]
        public bool twinBadge;
        // The second copy's turn: the same speed the other way.
        public Quaternion TwinBadgeRotation(float seconds) => Quaternion.Euler(0, 0, badgeSpin * seconds);
        [Tooltip("Pictures the badge flickers between at random, the icon among them (e.g. the Arc Beam's sparks). Empty: the icon stays.")]
        public Sprite[] badgeFrames;
        [Tooltip("How long each flickered picture shows, in seconds (picked at random in this range).")]
        public Vector2 badgeFrameSeconds = new Vector2(.08f, .18f);
        [Tooltip("Each flickered picture appears turned to a random angle.")] public bool badgeFrameRandomAngle;
        [UnityEngine.Serialization.FormerlySerializedAs("badgeFrameSound"), Tooltip("Played once as the sphere is loaded into the cannon (e.g. the Arc Beam's crackle).")]
        public AudioClip loadSound;
        public bool FlickersBadge => badgeFrames != null && badgeFrames.Length > 1;
        [Header("Turn countdown (Laser; Time Bomb)")]
        [Min(1), UnityEngine.Serialization.FormerlySerializedAs("laserTurns"),
         Tooltip("Turns an attached sphere counts down before it acts (a Laser fires, a Time Bomb explodes); the turn it attaches on doesn't count.")]
        public int countdownTurns = 3;
        [Min(.1f), Tooltip("Size of the countdown digits.")] public float countdownSize = 1.6f;
        public Color countdownColor = new Color(1, .65f, .75f);
        [Header("Bomb (role Bomb)")]
        [Tooltip("The explosion a Bomb-role sphere sets off the moment it attaches: its animation and sound.")] public BlastEffect blast;
        [Min(1), Tooltip("How far the blast reaches, in rings of cells around the bomb (1 = the six spheres touching it). The core is never destroyed.")]
        public int blastRange = 1;
        [Tooltip("What sets it off: attaching (the Bomb), or a later shot or alien touching it (the Landmine).")] public BlastTrigger blastTrigger;
        [Tooltip("Played as it is set off, before it explodes; the explosion follows when it ends (e.g. the Landmine's click). Empty: it explodes at once.")]
        public AudioClip fuseSound;
        [Tooltip("Drawn over the badge in flashes while the fuse sound plays (e.g. the Landmine's lit gold face); the same framing as the icon.")]
        public Sprite fuseFlash;
        [Min(0), Tooltip("How many times the fuse flash shows while the fuse sound plays.")] public int fuseFlashes = 4;
        [Header("Morph (role Morph)")]
        [Tooltip("Played when a Morph shot becomes the type of the sphere it attached to.")] public AudioClip morphSound;
        [Tooltip("Played when a Morph shot touches no sphere it can become (only the core or power-ups) and disappears.")] public AudioClip morphFailSound;
        [Header("Beam (role Beam)")]
        [Tooltip("Played as the beam fires; the beam's whole life (growing, then fading) lasts as long as this sound.")] public AudioClip beamSound;
        public Color beamColor = new Color(.5f, .95f, 1, 1);
        [Min(.01f), Tooltip("The beam's widest, in sphere diameters. It starts as a thin line.")] public float beamWidth = .35f;
        [Min(0), Tooltip("Seconds the beam spends growing to its widest; it then shrinks away for the rest of the sound.")] public float beamGrowSeconds = .5f;
        [Header("Arc (role Arc)")]
        [Tooltip("Played once as the shot hits, then again for each sphere an arc strikes.")] public AudioClip arcSound;
        [Tooltip("The arcs' outer glow.")] public Color arcColor = new Color(.25f, .55f, 1, 1);
        [Tooltip("The arcs' bright core.")] public Color arcCoreColor = Color.white;
        [Min(.01f), Tooltip("An arc's width, in sphere diameters (its core is a third of it).")] public float arcWidth = .12f;
        [Min(.05f), Tooltip("Seconds each arc crackles before the sphere it strikes is destroyed.")] public float arcSeconds = .35f;
        [Min(0), Tooltip("Seconds between one arc leaping and the next.")] public float arcStagger = .08f;
        [Min(0), Tooltip("How far an arc's kinks stray from a straight line, in sphere diameters.")] public float arcJitter = .35f;
        [Header("Optional sphere halo")]
        public Color glowColor=Color.white;
        [Range(0,1)] public float glowStrength;
        [Tooltip("Voice clip for a large match of this sphere (also used for single-element resource callouts).")]
        public AudioClip resourceVoice;
        public SphereRole role;
        public bool availableAtStart, selectable, unlit;
        [Tooltip("Contribution units: one bar per real unit. Real plus unallocated units must total at most four. Earned points are divided proportionally.")]
        public List<ElementContribution> contributions = new List<ElementContribution>();
        [InspectorName("Unallocated Units"), Range(0,3), Tooltip("Unused units consume part of the four-unit budget, reducing elemental yield without reducing earned score.")]
        public int unallocatedWeight;
        public int ContributionUnits { get { int sum=0; foreach(var entry in contributions) sum+=entry.amount; return sum; } }
        [Header("Shot deflection")]
        [Range(0,10), Tooltip("Hits from other sphere types this sphere bounces off like a wall (counting as ricochets). 0 = shots attach normally. " +
            "The hit after these breaks it: it is lost without points or elements and the shot takes its cell. Same-type shots always attach.")]
        public int deflectedHits;
        [Tooltip("Played when this sphere deflects a shot.")] public AudioClip deflectSound;
        [Tooltip("Played when a shot breaks this sphere.")] public AudioClip breakSound;
        [Tooltip("Drawn over the sphere once it has taken a hit and not yet broken (e.g. Crystal's cracks).")] public Sprite damagedOverlay;
        [Header("Smashing")]
        [Tooltip("A shot of this sphere smashes the first sphere it hits and takes its cell (e.g. Brick). The smashed sphere is lost without " +
            "points or elements and counts as neither a match nor a breakaway. Spheres that resist smashing, the core and infested spheres " +
            "are hit normally (an alien is knocked off as usual).")]
        public bool smashesOnImpact;
        [Tooltip("Played when this sphere's shot smashes a sphere that has no smashed sound of its own.")] public AudioClip smashSound;
        [Tooltip("Particles for a smashed sphere that has no lost-sphere burst of its own.")] public SphereBurst smashBurst=SphereBurst.Crumble;
        [Tooltip("Never smashed by a smashing shot (e.g. Brick, Metal); the shot attaches beside it as usual.")] public bool resistsSmash;
        [Tooltip("Played when this sphere is smashed, in place of the smashing shot's sound (e.g. Crystal and Glass shatter, Sand slips away).")]
        public AudioClip smashedSound;
        [Header("Crumbling shot")]
        [Tooltip("A shot of this sphere that touches any sphere of another type (the core included) crumbles away before attaching (e.g. Dust): " +
            "it bursts into its lost-sphere particles (Crumble if it has none), plays its crumble sound, and the turn goes on like a missed shot. " +
            "It attaches only beside its own type (a wildcard counts).")]
        public bool crumblesOnOtherContact;
        [Tooltip("Played when this sphere's shot crumbles away.")] public AudioClip crumbleSound;
        [Header("Erosion")]
        [Tooltip("After a shot that makes no match, the eroding sphere farthest from the core disappears (no points or elements). " +
            "Hazarded spheres (e.g. infested) don't count. Anything it was holding falls away as a normal breakaway.")]
        public bool erodesOnMiss;
        [Tooltip("Played when this sphere erodes.")] public AudioClip erodeSound;
        [Header("Eruption")]
        [Tooltip("After a shot that makes no match, one sphere of this kind appears beside a random one of these spheres (Volcano: " +
            "Lava), in a random cell next to it: empty, or holding another sphere, which it replaces; never a cell touching the core. " +
            "It is natural: never ammo, and releasing it discovers it. Each kind erupts once per missed shot. None: no eruption.")]
        public SphereDefinition missEruption;
        [Tooltip("Played as it erupts.")] public AudioClip eruptSound;
        [Range(.1f, 3), Tooltip("Seconds the erupted sphere takes to swell out of this one into its cell.")] public float eruptSeconds = 1.1f;
        [Range(0, .3f), Tooltip("How far this sphere vibrates while it erupts, in sphere diameters (0: it stays still).")] public float eruptShake = .05f;
        [Range(1, 60), Tooltip("How fast it vibrates, in shakes per second.")] public float eruptShakeRate = 30;
        public bool EruptsOnMiss => missEruption;
        [Header("Shot field")]
        [Range(-1,1),Tooltip("Bends passing shots: positive pulls them toward this sphere (Gravity), negative pushes them away (Magnet). " +
            "The value is how sharply a shot turns right at the sphere's surface (1 = a curve one sphere across); it fades to 0 at the range. " +
            "Every sphere adds its own pull, so groups bend harder. 0 = no field.")]
        public float fieldStrength;
        [Min(0),Tooltip("How far the field reaches, in sphere diameters from this sphere's center.")] public float fieldRange=3;
        [Min(0),Tooltip("Extra strength for each other sphere in its connected same-type group (0.5: each sphere of a group of three pulls twice as hard), so gathered fields grow faster than their count.")]
        public float fieldGroupBonus;
        [Tooltip("Shots of spheres that contribute any of these elements pass unaffected (e.g. Magnet ignores Metal).")]
        public List<ElementId> fieldIgnoresShotsContributing=new List<ElementId>();
        public bool HasField=>fieldStrength!=0 && fieldRange>0;
        // Whether this sphere's field acts on a shot of `shot` (it ignores shots contributing its exempt elements).
        public bool FieldActsOn(SphereDefinition shot)
        {
            if(!HasField || !shot)return false;
            foreach(var element in fieldIgnoresShotsContributing)
                foreach(var entry in shot.contributions)if(entry.element==element)return false;
            return true;
        }
        [Header("Freed from the cluster")]
        [Tooltip("When a breakaway cuts this sphere off from the core it keeps its cell instead of falling (no points or elements), " +
            "unless it is hazarded (e.g. infested). It can still be matched or reconnected by later shots.")]
        public bool staysWhenFreed;
        [Tooltip("Glow shown only while this sphere is on the board and cut off from the core; never on ammo or connected spheres.")]
        public Color freedGlowColor=Color.white;
        [Range(0,1)] public float freedGlowStrength;
        [Range(1,3),Tooltip("How far the freed glow spreads beyond the sphere (1 = the standard thin rim).")] public float freedGlowWidth=1;
        [Tooltip("Awarded when this sphere's voice plays for a big match or breakaway (the top-scoring sphere if several qualify). Empty: none.")]
        public PowerupDefinition powerup;
        [Header("Natural occurrence")]
        [Min(0), UnityEngine.Serialization.FormerlySerializedAs("naturalChance"),
         Tooltip("Relative weight of this sphere when a system's natural occurrence picks one of the spheres the player doesn't own yet " +
            "(the per-world chance is WorldCatalog.naturalOccurrenceChance). Releasing it in a breakaway discovers it. 0 = never occurs naturally.")]
        public float naturalWeight;
        public bool OccursNaturally => naturalWeight > 0 && AmmoEligible;
        [Header("Lost without points (eroded, broken)")]
        [Tooltip("Particle burst where the sphere was: Crumble falls away, Shatter scatters. Profiles live in SphereShapeStyle.")]
        public SphereBurst lostBurst;
        [Tooltip("Burst color; leave fully transparent to use the sphere color.")] public Color lostBurstColor = Color.clear;
        public Color LostBurstColor => lostBurstColor.a > 0 ? lostBurstColor : color;
        public int TotalContributionUnits => ContributionUnits+unallocatedWeight;
        public bool Matchable => role == SphereRole.Element;
        // Counts as every type in matches and deflection (SphereCatalog.SameType); its own traits (field, power-up, hazards) stay its own.
        public bool MatchesAnyType => role == SphereRole.Wildcard;
        // Whether removing this sphere in a match or breakaway scores points: element spheres only.
        public bool Scores => role == SphereRole.Element;
        public bool AmmoEligible => selectable && Matchable;
        // A shot that becomes the sphere it attaches to (MorphRules picks which); deflectors let it attach, as it takes their type.
        public bool TakesTargetType => role == SphereRole.Morph;
        // Fired as a straight beam from the cannon (role Beam); it never travels or attaches.
        public bool FiresBeam => role == SphereRole.Beam;
        // Never attaches: the sphere it hits sends arcs to every isolated sphere of its type (ArcRules), destroying them.
        public bool StrikesIsolated => role == SphereRole.Arc;
        // Counts down its countdownTurns once attached (TurnCountdown), showing the digits on its face.
        public bool HasCountdown => role == SphereRole.Laser || (role == SphereRole.Bomb && blastTrigger == BlastTrigger.AfterTurns);

        public void Validate()
        {
            if(!Enum.IsDefined(typeof(SphereCategory),category))throw new InvalidOperationException(name+": invalid sphere category");
            if(!Enum.IsDefined(typeof(SphereShape),shape))throw new InvalidOperationException(name+": invalid sphere shape");
            if(HasNamesake && !ElementIds.IsActive(namesakeElement))throw new InvalidOperationException(name+": namesake must be an active element or none");
            if (string.IsNullOrWhiteSpace(displayName) || !surface || !icon)
                throw new InvalidOperationException(name + ": name, texture and icon are required");
            if (contributions == null || contributions.Count < 1 || contributions.Count > 4)
                throw new InvalidOperationException(name + ": assign 1 to 4 element contributions");
            if (unallocatedWeight < 0 || unallocatedWeight > 3) throw new InvalidOperationException(name + ": unallocated weight must be between zero and three");
            var seen = new HashSet<ElementId>();
            foreach (var entry in contributions)
                if (!ElementIds.IsActive(entry.element) || entry.amount < 0 || entry.amount > 4 || !seen.Add(entry.element))
                    throw new InvalidOperationException(name + ": contributions must be 0 to 4 units and use distinct elements");
            // A 0-unit line adds nothing but puts its element on the visualizer whenever the sphere is in the loadout (Volcano's
            // Lava: the Lava it erupts gives Lava when it breaks away, so its bar must show).
            if (ContributionUnits < 1) throw new InvalidOperationException(name + ": at least one contribution must give units");
            if (ContributionUnits + unallocatedWeight > 4) throw new InvalidOperationException(name + ": at most four contribution units including unallocated units");
            if (deflectedHits < 0 || deflectedHits > 10 || (deflectedHits > 0 && (!Matchable || !deflectSound || !breakSound)))
                throw new InvalidOperationException(name + ": deflecting spheres must be elements with deflect and break sounds (0 to 10 hits)");
            if (!Enum.IsDefined(typeof(SphereBurst), lostBurst)) throw new InvalidOperationException(name + ": invalid lost-sphere burst");
            if (smashesOnImpact && (!Matchable || !smashSound || !Enum.IsDefined(typeof(SphereBurst), smashBurst)))
                throw new InvalidOperationException(name + ": smashing spheres must be elements with a smash sound");
            if (erodesOnMiss && (!Matchable || !erodeSound))
                throw new InvalidOperationException(name + ": eroding spheres must be elements with an erode sound");
            if (missEruption && (missEruption == this || !missEruption.AmmoEligible || missEruption.missEruption || !eruptSound))
                throw new InvalidOperationException(name + ": an eruption must be another ordinary sphere that doesn't erupt itself, with an erupt sound");
            if (color.a <= 0) throw new InvalidOperationException(name + ": the streak/visualizer color must be visible");
            if (role == SphereRole.Bomb && (!blast || blastRange < 1)) throw new InvalidOperationException(name + ": a bomb needs a blast effect and a range of at least 1");
            if (role == SphereRole.Bomb && !Enum.IsDefined(typeof(BlastTrigger), blastTrigger)) throw new InvalidOperationException(name + ": invalid blast trigger");
            if (fuseFlash && fuseFlashes > 0 && !fuseSound) throw new InvalidOperationException(name + ": a fuse flash needs a fuse sound to time it");
            if (blast) blast.Validate();
            if (FiresBeam && (!beamSound || beamGrowSeconds >= beamSound.length)) throw new InvalidOperationException(name + ": a beam needs its sound, longer than its growing time");
            if (StrikesIsolated && !arcSound) throw new InvalidOperationException(name + ": an arc needs its strike sound");
            if (badgeFrames != null && badgeFrames.Length > 0)
            {
                if (Array.IndexOf(badgeFrames, icon) < 0 || Array.Exists(badgeFrames, frame => !frame || frame.rect.size != icon.rect.size))
                    throw new InvalidOperationException(name + ": badge frames must include the icon and share its size");
                if (badgeFrameSeconds.x <= 0 || badgeFrameSeconds.y < badgeFrameSeconds.x) throw new InvalidOperationException(name + ": invalid badge frame timing");
            }
            if (TakesTargetType && (!morphSound || !morphFailSound)) throw new InvalidOperationException(name + ": a morph needs its morph and fail sounds");
            if (crumblesOnOtherContact && !crumbleSound) throw new InvalidOperationException(name + ": a crumbling shot needs its crumble sound");
            if (string.IsNullOrWhiteSpace(description) || description.Length > MaximumDescriptionLength)
                throw new InvalidOperationException(name + ": a description of 1 to " + MaximumDescriptionLength + " characters is required");
        }

        // Share of each earned point that reaches an element (0-1). Unallocated units take their share without reaching any element.
        public float ContributionShare(ElementContribution entry) => TotalContributionUnits > 0 ? entry.amount / (float)TotalContributionUnits : 0;
        // Yield of one contribution line for `rate` earned points.
        public double ContributionYield(ElementContribution entry, double rate) => TotalContributionUnits > 0 ? rate * (entry.amount / (double)TotalContributionUnits) : 0;
        // Core is structural, a wildcard only completes matches and a morph gives only as the sphere it becomes; Laser is collected
        // when consumed but still never forms matches.
        public bool Contributes => role != SphereRole.Core && role != SphereRole.Wildcard && role != SphereRole.Morph && role != SphereRole.Beam && role != SphereRole.Arc;

        // Readable element yield, built from Contributions so the text can never disagree with scoring,
        // e.g. "Ice 50% · Water 25%". Largest share first; ties keep authored order. Core contributes nothing.
        public string ContributionSummary()
        {
            if (role == SphereRole.Core) return "";
            var ordered = new List<ElementContribution>(contributions);
            for (int i = 1; i < ordered.Count; i++)
                for (int j = i; j > 0 && ordered[j].amount > ordered[j - 1].amount; j--)
                    (ordered[j], ordered[j - 1]) = (ordered[j - 1], ordered[j]);
            var parts = new List<string>();
            foreach (var entry in ordered)
                if (entry.amount > 0) parts.Add(SphereCatalog.Current.ElementName(entry.element) + " " + Mathf.RoundToInt(ContributionShare(entry) * 100) + "%");
            return string.Join(" · ", parts);
        }

        // Yield of every line for `rate` earned points (gameplay adds through ElementLedger; this is for previews and expectations).
        public void AddContributions(double[] totals, int rate)
        {
            if (!Contributes) return;
            foreach (var entry in contributions)
                totals[(int)entry.element] += ContributionYield(entry, rate);
        }
    }
}
