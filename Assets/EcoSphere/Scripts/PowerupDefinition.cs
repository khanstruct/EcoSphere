using System;
using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // How a power-up works, and the setup tab it is listed under.
    // Ammo loads a sphere into the cannon (the Laser); Gear changes the cannon or its shots; Events change the level.
    public enum PowerupCategory { Ammo = 0, Gear = 1, Events = 2 }

    // A power-up the player can hold and spend: clicking an Ammo power-up loads its sphere into the cannon (e.g. the Laser). A Gear
    // power-up without a sphere of its own may instead ride on the cannon's ammo (RidesAmmo), loading onto it without changing its
    // type: as more copies of it (CopiesAmmo: the Mirror Shot) or growing roots where it lands (GrowsRoots: the Seed). An Event
    // happens when clicked (after confirmPrompt, if it has one): RewindsShot (Time Warp) undoes the last shot; one that Lasts stays
    // in its slot for activeTurns turns, counting down on its activeIcon, and while it lasts FreezesLevel (Stasis) holds the level still;
    // the others happen at once: RerollsAmmo draws new ammo for the cannon and chambers and RestoresShots gives shots on a level
    // with limited shots (Resupply), and PassesRound moves the level on a round without a shot (Orbit). While one that OpensPortals
    // lasts (the Wormhole) two linked portals stand in the play area; one that lights the level (Illuminate) lifts the world's
    // targeting penalty (RestoresTargeting), keeps the eclipse light (HoldsOffEclipse) and shows spheres under smog (RevealsSmog).
    // Other Gear happens when clicked rather than loading (ActsWhenUsed): a lasting Gear that RaisesTargeting (Scope) lifts the
    // level's targeting a step while it lasts, and stacks: another used while it lasts adds its own step; one that ShrinksShot (the
    // Needle Shot) makes the shot smaller while it lasts; one that TransmutesTarget (Transmute) melts the shot into the spheres it would settle
    // against, turning them into its type without a match. An icon may carry watch hands (Time Warp) or a body orbiting
    // it (Orbit), both turning a step each round. A power-up doesn't work on a world with any of its unsuitedModifiers.
    [CreateAssetMenu(menuName = "EcoSphere/Powerup")]
    public sealed class PowerupDefinition : ScriptableObject
    {
        public string id, displayName;
        [TextArea, Tooltip("What it does, for the player. A power-up that loads a sphere uses that sphere's description and leaves this empty.")]
        public string description;
        public PowerupCategory category = PowerupCategory.Ammo;
        // The player-facing description: its own, or its ammo sphere's (one authoritative place for that text).
        public string Description => ammo ? ammo.description : description;
        [Tooltip("The sphere this power-up loads into the cannon when used (Ammo power-ups).")] public SphereDefinition ammo;
        [Tooltip("Shown in setup and in its level slot for power-ups without an ammo sphere. 256 px at most.")] public Sprite icon;
        // A flat picture of it: its icon, or its ammo sphere's (Results' power-up bin).
        public Sprite Picture => icon ? icon : ammo ? ammo.icon : null;
        [Tooltip("World modifier ids it can't work with: on such a world its slot is dimmed and it can't be used (the Wormhole: starfall).")]
        public List<string> unsuitedModifiers = new List<string>();
        public bool SuitsWorld(IEnumerable<WorldModifierDefinition> modifiers)
        {
            if (modifiers != null) foreach (var modifier in modifiers) if (modifier && unsuitedModifiers.Contains(modifier.id)) return false;
            return true;
        }
        [Header("Copying the cannon's ammo (Gear riding on it: the Mirror Shot)")]
        [Min(1), Tooltip("Conjoined copies of the loaded ammo the shot fires, side by side (the Mirror Shot: 2). On limited-ammo worlds they are one shot.")]
        public int shotCopies = 1;
        [Range(.2f, 1), Tooltip("Each copy's size in the cannon, so they fit side by side; they fire at full size.")] public float cannonCopyScale = .5f;
        [Header("Growing roots (Gear riding on the cannon's ammo: the Seed)")]
        [Min(0), Tooltip("Spheres the shot's roots turn into its own type where it lands, growing toward the core (the Seed: 3). 0: none.")]
        public int rootConversions;
        [Range(0, 3), Tooltip("Steps away a sphere of the shot's type draws the roots toward it, off their way to the core.")] public int rootAttraction = 2;
        [Min(.1f), Tooltip("Seconds the roots take for each sphere they cross or convert.")] public float rootSecondsPerStep = 1;
        [Tooltip("Drawn over the cannon's seeded ammo and over each sphere the roots reach. 256 px at most.")] public Sprite rootsOverlay;
        [Min(.1f), Tooltip("The roots overlay's width, in sphere diameters.")] public float rootsOverlayDiameters = 2;
        [Tooltip("Looped while the roots grow, stopped the moment they stop.")] public AudioClip rootsLoop;
        public bool GrowsRoots => rootConversions > 0;
        // Rides on the cannon's ammo instead of loading a sphere of its own (Gear: it leaves the ammo's type as it is).
        public bool RidesAmmo => !ammo && (shotCopies > 1 || GrowsRoots);
        // Loads beside the cannon's ammo as more copies of it.
        public bool CopiesAmmo => RidesAmmo && shotCopies > 1;
        [Header("Using it (Events)")]
        [Tooltip("Asked with Cancel and Confirm before the Event happens (Time Warp: \"Activate Time Warp?\"). Empty: it happens at once.")]
        public string confirmPrompt;
        [Tooltip("Played as the Event happens.")] public AudioClip useSound;
        [Tooltip("Looped while its confirmation is on screen (Time Warp: a clock ticking).")] public AudioClip promptLoop;
        [Header("Rewinding the last shot (an Event: Time Warp)")]
        [Tooltip("Undoes the last shot: the level goes back to how it was as that shot was fired, the shot playing out in reverse.")]
        public bool rewindsShot;
        [Min(0), Tooltip("After one is used, the shots to take before another can be used (1: no rewinding twice in a row; the next shot can be undone).")] public int cooldownShots = 1;
        [Min(.2f), Tooltip("How long the last shot takes to play out in reverse (it is sped up to fit).")] public float rewindSeconds = 1.6f;
        [Header("A watch face in its slot (Time Warp)")]
        [Tooltip("Turned over the icon about handsCenter; drawn pointing at 12 with the hub at the sprite's pivot. 256 px at most.")]
        public Sprite hourHand, minuteHand;
        [Tooltip("The dial's centre, from the icon's centre, as a share of the icon's width and height.")] public Vector2 handsCenter;
        [Tooltip("Degrees the hour hand moves forward per shot fired while it is in a slot.")] public float hourDegreesPerShot = 30;
        [Tooltip("Turns the minute hand makes, backwards, as it is used.")] public float rewindMinuteTurns = 1;
        public bool HasDial => hourHand || minuteHand;
        [Header("Lasting turns (an Event: Stasis)")]
        [Min(0), Tooltip("Turns the Event lasts once used, counted down in its slot; it is spent when they run out (Stasis: 3). 0: spent at once.")]
        public int activeTurns;
        [Tooltip("Its slot's icon while it lasts, with the turns left drawn over it. 256 px at most.")] public Sprite activeIcon;
        [Tooltip("Where the turns left are drawn, from the icon's centre, as a share of the icon's width and height.")] public Vector2 turnsCenter;
        [Min(.1f), Tooltip("The turns left's font size, in the icon's own units (a 256 px icon is 2.56 across).")] public float turnsSize = 12;
        [Tooltip("The turns left's color.")] public Color turnsColor = Color.white;
        [Tooltip("Played when its turns run out.")] public AudioClip endSound;
        [Tooltip("While it lasts the level holds still: no rotation or descent, no hatching, frost, smog spreading, erosion, shuffling or " +
            "blooming, the eclipse stays as it is, countdown spheres don't count and drones stop. Shots, matches and breakaways work as usual.")]
        public bool freezesLevel;
        public bool Lasts => activeTurns > 0;
        [Header("Resupplying (an Event: Resupply)")]
        [Tooltip("Draws new ammo for the cannon (unless a power-up sphere is loaded there) and every chamber, as the line would.")]
        public bool rerollsAmmo;
        [Min(0), Tooltip("Shots given on a level with limited shots (Depletion; Resupply: 5). Nothing elsewhere.")] public int restoresShots;
        [Header("Passing a round (an Event: Orbit)")]
        [Tooltip("The level moves on a round as if a shot had been taken, without one (and with no match): the cluster turns (Starfall " +
            "descends at once; Continuous Rotation speeds up for a moment, per each modifier's settings), countdown " +
            "spheres tick, aliens hatch, smog spreads, frost forms, Starfall, Chaos and Bloom count on, the eclipse moves on its cycle.")]
        public bool passesRound;
        [Header("Opening portals while it lasts (a lasting Event: the Wormhole)")]
        [Tooltip("A shot entering either portal from below leaves the other from below, heading down: one a little above the cannon, " +
            "the other at the top of the play area, both facing down. Drawn tilted away, spinning. 256 px at most. None: no portals.")]
        public Sprite portal;
        [Min(.5f), Tooltip("Each portal's drawn width, in sphere diameters.")] public float portalDiameters = 4;
        [Range(.2f, 1), Tooltip("The share of its width a shot's centre passes through; beside that, shots go around it.")] public float portalOpening = .7f;
        [Range(0, 85), Tooltip("Degrees each portal is tilted away about its width, so it is seen at a slant facing down.")] public float portalTiltDegrees = 70;
        [Tooltip("Degrees a second each portal spins about its own face, clockwise.")] public float portalSpinDegrees = 120;
        [Tooltip("The lower portal spins the other way.")] public bool lowerPortalCounterSpins = true;
        [Min(.1f), Tooltip("Seconds each portal takes to grow out of a point into its full size as it opens.")] public float portalFormSeconds = 1;
        [Tooltip("Extra degrees each portal swirls in as it forms, slowing into its usual spin.")] public float portalFormSwirlDegrees = 540;
        [Min(0), Tooltip("The lower portal's height above the cannon's sphere, in sphere diameters.")] public float lowerPortalLift = 2.8f;
        [Min(0), Tooltip("The upper portal's depth below the play area's top, in sphere diameters.")] public float upperPortalDrop = .7f;
        [Tooltip("Played as a shot passes through a portal.")] public AudioClip passSound;
        public bool OpensPortals => portal;
        [Header("Lighting the level while it lasts (a lasting Event: Illuminate)")]
        [Tooltip("The world's targeting penalty (Dark Matter) is lifted: the targeting line is back to normal. It is never raised past normal.")]
        public bool restoresTargeting;
        [Tooltip("The eclipse never darkens the screen (its cycle still counts on underneath).")] public bool holdsOffEclipse;
        [Tooltip("Spheres under smog show; the smog stays, drawn behind them.")] public bool revealsSmog;
        public bool LightsLevel => restoresTargeting || holdsOffEclipse || revealsSmog;
        public bool HasEventEffect => rewindsShot || freezesLevel || rerollsAmmo || restoresShots > 0 || passesRound || OpensPortals || LightsLevel;
        [Header("Aiming help while it lasts (lasting Gear: Scope)")]
        [Range(0, 2), Tooltip("Steps it adds to the level's targeting while it lasts (0 none, 1 normal, 2 the full line with a landing outline; " +
            "Scope: 1). Each one lasting adds its own, so on a Dark Matter world one Scope brings the normal line back and a second the full one.")]
        public int targetingSteps;
        [Tooltip("Can be used again while an earlier one still lasts, each adding its effect (Scope).")] public bool stacks;
        public bool RaisesTargeting => targetingSteps > 0;
        [Header("A smaller shot while it lasts (lasting Gear: the Needle Shot)")]
        [Range(.2f, 1), Tooltip("The shot's size while it lasts, as a share of a sphere's (1: unchanged; the Needle Shot: .5). The loaded sphere " +
            "shows at this size; it flies at it, so it slips between spheres a full-size shot would catch on, and settles back at full size.")]
        public float shotScale = 1;
        [Tooltip("Played instead of the cannon's firing sound for each shot while it lasts (the Needle Shot: needle-shoot).")] public AudioClip shootSound;
        public bool ShrinksShot => shotScale < 1;
        [Tooltip("Drawn over the loaded sphere while it lasts, and over the shot in flight (the Needle Shot: a needle on a ring around the " +
            "sphere; Transmute: a ring with three glowing channels). Its sprite's pivot is the sphere's centre. 256 px at most.")] public Sprite shotOverlay;
        [Tooltip("Draws the overlay (empty: as a plain sprite). Transmute: EcoSphere/Channel Gradient, its cyan-to-violet gradient turning " +
            "through the ring's channels.")] public Material shotOverlayMaterial;
        [Min(.1f), Tooltip("The overlay's width, in sphere diameters (the ring fits around the sphere).")] public float shotOverlayDiameters = 1.26f;
        [Tooltip("The overlay points along the aim, and in flight turns to face the way the shot moves (the Needle Shot's needle). " +
            "Off: it stays upright (Transmute's ring).")] public bool overlayFacesHeading = true;
        [Min(1), Tooltip("Degrees a second the overlay turns to face the shot's new heading after a bounce.")] public float overlayTurnDegrees = 1080;
        [Header("Melting the shot into what it touches while it lasts (lasting Gear: Transmute)")]
        [Tooltip("Where a shot would settle, it melts into every sphere it touches instead, turning them into its type, and stays nowhere: " +
            "it never matches. Only ordinary ammo melts (a power-up shot acts as usual). Every sphere but the core changes, natural and " +
            "power-up spheres too; aliens, smog and frost stay on the spheres they cover.")]
        public bool transmutesTarget;
        [Tooltip("Played as the shot melts into the spheres it touches.")] public AudioClip transmuteSound;
        [Range(.2f, 2), Tooltip("Seconds the shot takes to melt into the spheres it touches, each overtaken by its type from the side it flows in.")]
        public float meltSeconds = .7f;
        public bool TransmutesTarget => transmutesTarget;
        [Header("The elements the shot earns while it lasts (lasting Gear: Amplify, Suppress, Siphon)")]
        [Range(-1, 4), Tooltip("Times the elements the shot's matches and breakaways earn (1: unchanged; Amplify 2, Suppress 0; Siphon -1 " +
            "takes them away instead, each element's total stopping at zero). Points and awards stay as they are.")]
        public float elementFactor = 1;
        [Tooltip("Played in place of the match and breakaway sounds when the shot makes a match while it lasts (Amplify: amplify, " +
            "Suppress: suppress, Siphon: siphon). None: the usual sounds.")] public AudioClip resolveSound;
        public bool ChangesElements => !Mathf.Approximately(elementFactor, 1);
        [Tooltip("The loaded sphere's glow while it lasts, and the shot's in flight, in place of the sphere's own (Amplify green, " +
            "Suppress yellow, Siphon purple). Clear (alpha 0): none.")] public Color ammoGlowColor = Color.clear;
        [Range(0, 1), Tooltip("How strongly it glows.")] public float ammoGlowStrength = .9f;
        [Range(1, 3), Tooltip("How far the glow spreads beyond the sphere (1 = the standard thin rim).")] public float ammoGlowWidth = 1.8f;
        public bool GlowsAmmo => ammoGlowColor.a > 0 && ammoGlowStrength > 0;
        [Header("Pulling the shot toward its own type while it lasts (lasting Gear: the Magnetic Shot)")]
        [Range(0, 1), Tooltip("Each sphere of the shot's own type on the board pulls the shot as a Gravity sphere does (SphereDefinition." +
            "fieldStrength: the turn rate at its surface; the Magnetic Shot: Gravity's 0.25). 0: no pull. The aim and targeting lines bend with it.")]
        public float ownTypePull;
        [Min(0), Tooltip("How far the pull reaches, in sphere diameters (as fieldRange).")] public float ownTypePullRange = 3.5f;
        [Min(0), Tooltip("Extra pull per sphere for each other sphere in its connected group (as fieldGroupBonus).")] public float ownTypePullGroupBonus = .5f;
        public bool PullsToOwnType => ownTypePull > 0 && ownTypePullRange > 0;
        [Tooltip("Pale dots that keep appearing around the loaded sphere (and the shot in flight) and are drawn into its centre, " +
            "vanishing there (the Magnetic Shot). Clear (alpha 0): none.")] public Color moteColor = Color.clear;
        [Min(1), Tooltip("Dots appearing a second.")] public float motesPerSecond = 24;
        [Min(.1f), Tooltip("Seconds each dot takes to reach the centre.")] public float moteSeconds = .55f;
        [Min(.5f), Tooltip("Where the dots appear, in sphere radii from the centre.")] public float moteStartRadii = 1.45f;
        [Min(.01f), Tooltip("Each dot's size, in sphere diameters.")] public float moteDiameters = .12f;
        public bool GathersMotes => moteColor.a > 0;
        [Tooltip("Loops while it lasts (the Magnetic Shot: powerup-hum).")] public AudioClip activeLoop;
        public bool HasGearEffect => RaisesTargeting || ShrinksShot || TransmutesTarget || ChangesElements || PullsToOwnType || RidesAmmo;
        // Gear and Events happen when clicked in a level; Ammo loads into the cannon, and so does Gear that rides on the cannon's ammo.
        public bool ActsWhenUsed => category != PowerupCategory.Ammo && !RidesAmmo;
        [Header("A body orbiting its icon (Orbit)")]
        [Tooltip("Drawn behind the icon, turning about orbiterCenter a step each round (the sun and moon behind Orbit's planet). 256 px at most.")]
        public Sprite orbiter;
        [Tooltip("The point it turns about, from the icon's centre, as a share of the icon's width and height.")] public Vector2 orbiterCenter;
        [Min(.05f), Tooltip("Its size, as a share of the icon's.")] public float orbiterScale = 1;
        [Tooltip("Its turn before any round, in degrees clockwise from how it is drawn.")] public float orbiterStartDegrees;
        [Tooltip("Degrees it turns clockwise each round.")] public float orbiterDegreesPerRound = 180;
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(displayName) || !Enum.IsDefined(typeof(PowerupCategory), category))
                throw new InvalidOperationException("Invalid power-up: " + name);
            if (ammo && !string.IsNullOrWhiteSpace(description)) throw new InvalidOperationException("Power-up " + id + " loads a sphere: its description is the sphere's, so leave its own empty");
            if (string.IsNullOrWhiteSpace(Description) || Description.Length > SphereDefinition.MaximumDescriptionLength)
                throw new InvalidOperationException("Power-up " + id + ": a description of 1 to " + SphereDefinition.MaximumDescriptionLength + " characters is required");
            if (category == PowerupCategory.Ammo ? !ammo && !RidesAmmo : !ammo && !icon)
                throw new InvalidOperationException("Power-up " + id + (category == PowerupCategory.Ammo ? " needs an ammo sphere, shot copies or roots" : " needs an icon or an ammo sphere"));
            if (GrowsRoots && (!RidesAmmo || shotCopies != 1)) throw new InvalidOperationException("Only a power-up without a sphere of its own, firing one sphere, grows roots: " + id);
            if (RidesAmmo && category != PowerupCategory.Gear) throw new InvalidOperationException("A power-up riding on the cannon's ammo leaves its type as it is, so it is Gear: " + id);
            if (RidesAmmo && Lasts) throw new InvalidOperationException("A power-up riding on the cannon's ammo is spent with its shot, not over turns: " + id);
            if (rootsOverlay && Mathf.Max(rootsOverlay.texture.width, rootsOverlay.texture.height) > 256) throw new InvalidOperationException("Power-up roots overlay exceeds 256 px: " + id);
            if (!ammo && !icon) throw new InvalidOperationException("Power-up " + id + " needs an icon (it has no sphere to show)");
            if (shotCopies != 1 && !CopiesAmmo) throw new InvalidOperationException("Only a power-up without a sphere of its own copies shots: " + id);
            if (icon && Mathf.Max(icon.texture.width, icon.texture.height) > 256) throw new InvalidOperationException("Power-up icon exceeds 256 px: " + id);
            if (category == PowerupCategory.Events && !HasEventEffect) throw new InvalidOperationException("Event power-up " + id + " has no effect");
            if (rewindsShot && category != PowerupCategory.Events) throw new InvalidOperationException("Only an Event rewinds a shot: " + id);
            if (category == PowerupCategory.Gear && !HasGearEffect) throw new InvalidOperationException("Gear power-up " + id + " has no effect");
            if (Lasts && !ActsWhenUsed) throw new InvalidOperationException("Only an Event or Gear lasts turns: " + id);
            if (freezesLevel && category != PowerupCategory.Events) throw new InvalidOperationException("Only an Event freezes the level: " + id);
            if ((RaisesTargeting || stacks) && (!Lasts || category != PowerupCategory.Gear)) throw new InvalidOperationException("Only a lasting Gear raises the targeting or stacks: " + id);
            if ((ShrinksShot || shootSound || resolveSound || shotOverlay || TransmutesTarget || ChangesElements || GlowsAmmo || PullsToOwnType || GathersMotes) && (!Lasts || category != PowerupCategory.Gear)) throw new InvalidOperationException("Only a lasting Gear changes the shot's size, sound, look or what it meets: " + id);
            if (TransmutesTarget && !transmuteSound) throw new InvalidOperationException("A power-up that transmutes needs its transmute sound: " + id);
            if (activeLoop && !Lasts) throw new InvalidOperationException("Only a lasting power-up loops a sound while it lasts: " + id);
            if (shotOverlayMaterial && !shotOverlay) throw new InvalidOperationException("An overlay material needs the overlay sprite: " + id);
            if (shotOverlay && Mathf.Max(shotOverlay.texture.width, shotOverlay.texture.height) > 256) throw new InvalidOperationException("Power-up shot overlay exceeds 256 px: " + id);
            if ((rerollsAmmo || restoresShots > 0 || passesRound) && category != PowerupCategory.Events) throw new InvalidOperationException("Only an Event resupplies or passes a round: " + id);
            if (orbiter && !icon) throw new InvalidOperationException("Power-up " + id + " needs an icon for its orbiting body");
            if (orbiter && Mathf.Max(orbiter.texture.width, orbiter.texture.height) > 256) throw new InvalidOperationException("Power-up orbiting body exceeds 256 px: " + id);
            if (freezesLevel && !Lasts) throw new InvalidOperationException("Power-up " + id + " freezes the level for no turns");
            if (OpensPortals && (!Lasts || category != PowerupCategory.Events)) throw new InvalidOperationException("Only a lasting Event opens portals: " + id);
            if (LightsLevel && (!Lasts || category != PowerupCategory.Events)) throw new InvalidOperationException("Only a lasting Event lights the level: " + id);
            if (portal && Mathf.Max(portal.texture.width, portal.texture.height) > 256) throw new InvalidOperationException("Power-up portal exceeds 256 px: " + id);
            if (activeIcon && Mathf.Max(activeIcon.texture.width, activeIcon.texture.height) > 256) throw new InvalidOperationException("Power-up active icon exceeds 256 px: " + id);
            if (HasDial && !icon) throw new InvalidOperationException("Power-up " + id + " needs an icon for its watch hands");
            foreach (var hand in new[] { hourHand, minuteHand })
                if (hand && Mathf.Max(hand.texture.width, hand.texture.height) > 256) throw new InvalidOperationException("Power-up watch hand exceeds 256 px: " + id);
        }
    }
}
