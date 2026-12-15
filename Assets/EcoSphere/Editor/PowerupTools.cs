using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // The power-up catalog (1 starting slot; Tools + Tools and Technology + Technology each unlock another, up to 3) and the ammo
    // power-ups: the Laser, awarded by the alien breakaway (Xenosphere), the Bomb (Volcano, Meteor), the Prismatic Shot (Rainbow,
    // Crystal), the Morph (Mud, Spirit), the Landmine (Swamp, Reptile), the Time Bomb (Oil, Coal), the Plasma Beam (Plasma) and
    // the Arc Beam (Lightning, Storm, Spark), each awarded by its spheres' SphereDefinition.powerup; and the Ammo
    // power-ups that copy the cannon's ammo instead of loading a sphere: the Mirror Shot (Glass, Water); and the Events: Time Warp (Time, Fossil), undoing the last shot,
    // Stasis (Ice, Glacier, Blizzard), holding the level still for three turns, Resupply (Farm, Livestock), new ammo and shots, and
    // Orbit (Gravity, Moon), a round without a shot.
    // New assets are seeded once; later Inspector edits stay.
    public static class PowerupTools
    {
        const string CatalogPath = "Assets/EcoSphere/Resources/PowerupCatalog.asset";
        const string Folder = "Assets/EcoSphere/Data/Powerups/";
        const string EmptySlot = "Assets/EcoSphere/Art/Cannon/powerup-slot-v1.png", FullSlot = "Assets/EcoSphere/Art/Cannon/powerup-slot-green-v1.png";
        const string UpgradeFolder = "Assets/EcoSphere/Data/Upgrades/";
        // id, the element pair (a self-pair: that element must hold a clear majority), discovered on Results as an upgrade.
        const string SlotUpgradeImage = "Assets/EcoSphere/Art/Anomalies/powerup-chamber-discovery-v1.png", SlotUpgradeText = "Additional Powerup Slot Added";
        static readonly (string id, ElementId element)[] SlotUpgrades = { ("powerup-slot-tools", ElementId.Tools), ("powerup-slot-technology", ElementId.Technology) };
        // Each adds one ammo chamber beside the cannon, shown on Results with the chamber's own frame (AmmoChamberStyle.frame).
        const string ChamberUpgradeText = "Additional Ammo Chamber Added";
        static readonly (string id, ElementId first, ElementId second)[] ChamberUpgrades =
            { ("ammo-chamber-civilization", ElementId.Civilization, ElementId.Civilization), ("ammo-chamber-industry", ElementId.Industry, ElementId.Tools) };
        static System.Collections.Generic.List<UpgradeDefinition> SlotUpgradesIn(PowerupCatalog catalog) => catalog.upgrades.FindAll(u => u && u.powerupSlots > 0);
        static System.Collections.Generic.List<UpgradeDefinition> ChamberUpgradesIn(PowerupCatalog catalog) => catalog.upgrades.FindAll(u => u && u.ammoChambers > 0);
        // Ammo power-ups: id, name, the sphere loaded into the cannon, and the spheres whose voiced match or breakaway awards it
        // (the catalog blueprint). The Laser's award is the alien breakaway's (InfestationModifierDefinition.breakawayPowerup).
        static readonly (string id, string name, int sphere, int[] awardedBy)[] AmmoPowerups =
        {
            ("laser", "Laser", SphereIds.Laser, new int[0]),
            ("bomb", "Bomb", SphereIds.Bomb, new[] { SphereIds.Volcano, SphereIds.Meteor }),
            ("prismatic-shot", "Prismatic Shot", SphereIds.Prismatic, new[] { SphereIds.Rainbow, SphereIds.Crystal }),
            ("morph", "Morph", SphereIds.Morph, new[] { SphereIds.Mud, SphereIds.Spirit }),
            ("landmine", "Landmine", SphereIds.Landmine, new[] { SphereIds.Swamp, SphereIds.Reptile }),
            ("time-bomb", "Time Bomb", SphereIds.TimeBomb, new[] { SphereIds.Oil, SphereIds.Coal }),
            ("plasma-beam", "Plasma Beam", SphereIds.PlasmaBeam, new[] { SphereIds.Plasma }),
            ("arc-beam", "Arc Beam", SphereIds.ArcBeam, new[] { SphereIds.Lightning, SphereIds.Storm, SphereIds.Spark }),
        };
        // Copying Ammo power-ups: id, name, the icon in its slot, the conjoined copies of the cannon's ammo its shot fires, and the
        // spheres that award it (the catalog blueprint).
        static readonly (string id, string name, string icon, int copies, int[] awardedBy)[] CopyingPowerups =
        {
            ("mirror-shot", "Mirror Shot", "Assets/EcoSphere/Art/Powerups/mirror-shot-gear-v1.png", 2, new[] { SphereIds.Glass, SphereIds.Water }),
        };

        // Time Warp: an Event that undoes the last shot, asked first, shown as a pocket watch whose hour hand moves per shot.
        const string TimeWarpArt = "Assets/EcoSphere/Art/Powerups/time-warp-";
        const string TimeWarpPrompt = "Activate Time Warp?";
        static readonly Vector2 TimeWarpDialCentre = new Vector2(-.004f, -.084f);   // the dial's centre on the watch art, below its middle (the crown sits on top)
        static readonly int[] TimeWarpAwardedBy = { SphereIds.Time, SphereIds.Fossil };

        // Stasis: an Event that holds the level still for three turns, asked first, its pause sign turning into the turns left.
        const string StasisArt = "Assets/EcoSphere/Art/Powerups/stasis-event-";
        const string StasisPrompt = "Activate Stasis?";
        const int StasisTurns = 3;
        static readonly Vector2 StasisTurnsCentre = new Vector2(.01f, .016f);   // the glass sphere's centre on the art, a little above the middle
        static readonly Color StasisTurnsColor = new Color32(232, 251, 251, 255);   // the pause bars' glow on stasis-event-v1
        static readonly int[] StasisAwardedBy = { SphereIds.Ice, SphereIds.Glacier, SphereIds.Blizzard };

        // Resupply: an Event that happens at once, new ammo in the cannon and chambers and 5 shots on a level with limited shots.
        const string ResupplyIcon = "Assets/EcoSphere/Art/Powerups/resupply-event-v1.png";
        const int ResupplyShots = 5;
        static readonly int[] ResupplyAwardedBy = { SphereIds.Farm, SphereIds.Livestock };

        // Orbit: an Event that passes a round without a shot, its planet with the sun and moon behind it swapping places each round.
        const string OrbitArt = "Assets/EcoSphere/Art/Powerups/orbit-";
        // The sun-moon art lies on its side (sun left, moon right); turned a quarter clockwise the sun is on top. Its pivot sits above the
        // planet's centre by the bodies' reach, so the lower body is hidden behind the planet and the upper one clears its top.
        const float OrbitScale = .7f, OrbitStartDegrees = 90, OrbitDegreesPerRound = 180;
        static readonly Vector2 OrbitCentre = new Vector2(-.004f, 70 * OrbitScale / 256);   // the bodies are 70 px from the art's centre
        static readonly int[] OrbitAwardedBy = { SphereIds.Gravity, SphereIds.Moon };

        // Seed: Ammo riding on the cannon's ammo, its roots converting up to three spheres to the shot's type, one a second.
        const string SeedIcon = "Assets/EcoSphere/Art/Powerups/seed-event-v1.png";
        const string SeedRoots = "Assets/EcoSphere/Art/Effects/sphere-roots-overlay-v1.png";
        const string SeedLoop = "Assets/EcoSphere/Audio/seed-roots.mp3";
        const int SeedConversions = 3, SeedAttraction = 2;
        const float SeedSecondsPerStep = 1, SeedRootsDiameters = 2;   // the ring wraps the sphere's edge, its roots reaching about half a sphere out
        static readonly int[] SeedAwardedBy = { SphereIds.Flower, SphereIds.Forest, SphereIds.Algae };

        // Wormhole: an Event lasting three rounds, two portals linking the cannon's end of the play area to the top. Not for Starfall.
        const string WormholeIcon = "Assets/EcoSphere/Art/Powerups/wormhole-event-v1.png";
        const string WormholePortal = "Assets/EcoSphere/Art/Effects/wormhole-circular-v2.png";
        const int WormholeRounds = 3;
        static readonly Vector2 WormholeTurnsCenter = new Vector2(-.035f, -.06f);   // the dark throat of the icon, below and left of its middle
        static readonly Color WormholeTurnsColor = new Color32(214, 255, 255, 255);   // the icon's brightest cyan swirl
        static readonly string[] WormholeUnsuited = { "starfall" };
        static readonly int[] WormholeAwardedBy = { SphereIds.Portal };

        // Illuminate: an Event lasting three rounds that lights the level: the targeting line back, no eclipse, spheres under smog shown.
        const string IlluminateArt = "Assets/EcoSphere/Art/Powerups/illuminate-";
        const int IlluminateRounds = 3;
        static readonly Vector2 IlluminateTurnsCenter = new Vector2(0, -.31f);   // the middle of the bulb's metal base
        const float IlluminateTurnsSize = 9;   // small enough to sit on the base
        static readonly Color IlluminateTurnsColor = new Color32(46, 52, 64, 255);   // the base's darkest seams
        static readonly int[] IlluminateAwardedBy = { SphereIds.Firefly, SphereIds.Starlight };
        // Scope: Gear lasting three rounds that lifts the targeting a step (Dark Matter's none to normal, normal to the full line
        // with its landing outline); a second used while one lasts adds another step.
        const string ScopeIcon = "Assets/EcoSphere/Art/Powerups/scope-gear-v1.png", ScopeSound = "Assets/EcoSphere/Audio/scope.mp3";
        const string ScopeText = "Extends the targeting line for three rounds.";
        const int ScopeRounds = 3;
        static readonly Vector2 ScopeTurnsCenter = new Vector2(.16f, -.16f);   // the lens's lower-right quarter, clear of the crosshair
        static readonly Color ScopeTurnsColor = new Color32(196, 250, 255, 255);   // the crosshair's glow
        static readonly int[] ScopeAwardedBy = { SphereIds.Bird, SphereIds.Navigation };
        // The Needle Shot: Gear lasting three rounds that shrinks the shot in flight (and in the cannon) so it slips into openings in
        // the cluster, firing to its own needle-shoot sound.
        const string NeedleIcon = "Assets/EcoSphere/Art/Powerups/needle-shot-gear-v1.png", NeedleSound = "Assets/EcoSphere/Audio/needle-shoot.mp3";
        // A needle on a ring around the sphere (102 x 256 px): the ring's centre, the sphere's, is its pivot, and its 81 px hole fits the sphere.
        const string NeedleOverlay = "Assets/EcoSphere/Art/Effects/sphere-needle-overlay-v1.png";
        static readonly Vector2 NeedleOverlayPivot = new Vector2(50.5f / 102, 1 - 138f / 256);
        const float NeedleOverlayDiameters = 102f / 81;
        const string NeedleText = "Shrinks your shots for three rounds, so they slip into gaps in the cluster.";
        const int NeedleRounds = 3;
        const float NeedleShotScale = .5f;   // half a sphere across: through a one-cell gap at a slant, where a full-size shot catches
        static readonly Vector2 NeedleTurnsCenter = new Vector2(.2f, -.2f);   // the disc's lower right, clear of the needle
        static readonly Color NeedleTurnsColor = new Color32(150, 240, 255, 255);   // the needle's trail
        static readonly int[] NeedleAwardedBy = { SphereIds.Cactus, SphereIds.Insect };
        // Transmute: Gear lasting one shot; the settling shot melts into the spheres it touches instead, turning them to its type.
        // Over the shot, a silver ring whose three channels glow with a cyan-to-violet gradient turning clockwise (EcoSphere/Channel
        // Gradient over sphere-transmute-neutral, its channels from sphere-transmute-channel-mask, lined up by TransmuteMaskScale and
        // TransmuteMaskOffset: fitted against sphere-transmute-overlay, the look it aims for).
        const string TransmuteIcon = "Assets/EcoSphere/Art/Powerups/transmute-gear-v2.png", TransmuteSound = "Assets/EcoSphere/Audio/transmute.mp3";
        const string TransmuteRing = "Assets/EcoSphere/Art/Effects/sphere-transmute-neutral-v1.png", TransmuteMask = "Assets/EcoSphere/Art/Effects/sphere-transmute-channel-mask-v1.png";
        const string TransmuteMaterialPath = "Assets/EcoSphere/Art/Effects/transmute-ring.mat";
        static readonly Vector2 TransmuteRingCentre = new Vector2(130.5f / 256, 1 - 129.5f / 256);   // the middle of the ring's hole
        const float TransmuteRingDiameters = 256f / 176;   // the hole (about 177 px) fits around the sphere
        const float TransmuteMaskScale = 1.015f;
        static readonly Vector2 TransmuteMaskOffset = new Vector2(.5f, -.5f);   // texels, right and up
        static readonly Color TransmuteCyan = new Color32(51, 242, 255, 255), TransmuteViolet = new Color32(140, 38, 242, 255);
        const float TransmuteTurnsPerSecond = .25f, TransmuteCycles = 3;   // one gradient per channel
        const string TransmuteText = "Your next shot melts into the spheres it lands against, turning them into its type.";
        const int TransmuteRounds = 1;
        static readonly Vector2 TransmuteTurnsCenter = new Vector2(.02f, -.2f);   // on the large sphere's blue side
        static readonly Color TransmuteTurnsColor = new Color32(225, 245, 255, 255);
        static readonly int[] TransmuteAwardedBy = { SphereIds.Magic };
        // Amplify, Suppress and Siphon: Gear lasting one shot, changing the elements it earns (elementFactor) while the loaded
        // sphere glows in the power-up's colour. Awarded as the sphere catalog's Powerups sheet lists.
        // `sound`: played in place of the match and breakaway sounds when its shot matches.
        static readonly (string id, string name, string icon, float factor, Color glow, string text, int[] awardedBy, string sound)[] ElementPowerups =
        {
            ("amplify", "Amplify", "Assets/EcoSphere/Art/Powerups/amplify-gear-v1.png", 2, new Color32(70, 255, 110, 255),
                "Your next shot earns twice the elements from its matches and breakaways.", new[] { SphereIds.Mining, SphereIds.LeyLines }, "Assets/EcoSphere/Audio/amplify.mp3"),
            ("suppress", "Suppress", "Assets/EcoSphere/Art/Powerups/suppress-gear-v1.png", 0, new Color32(255, 225, 40, 255),
                "Your next shot earns no elements from its matches or breakaways.", new[] { SphereIds.Void, SphereIds.Obsidian }, "Assets/EcoSphere/Audio/suppress.mp3"),
            ("siphon", "Siphon", "Assets/EcoSphere/Art/Powerups/siphon-gear-v1.png", -1, new Color32(175, 70, 255, 255),
                "Your next shot takes away the elements its matches and breakaways would earn.", new[] { SphereIds.UFO, SphereIds.Beast }, "Assets/EcoSphere/Audio/siphon.mp3"),
        };
        const int ElementShotRounds = 1;
        // The Magnetic Shot: Gear lasting one shot; spheres of the shot's type pull it as Gravity does, while pale dots are drawn
        // into the loaded sphere and the power-up hum loops.
        const string MagneticIcon = "Assets/EcoSphere/Art/Powerups/magnetic-shot-gear-v1.png", MagneticHum = "Assets/EcoSphere/Audio/powerup-hum.mp3";
        const string MagneticText = "Your next shot is pulled toward spheres of its own type.";
        const int MagneticRounds = 1;
        const float MagneticPull = .25f, MagneticPullRange = 3.5f, MagneticPullGroupBonus = .5f;   // Gravity's field
        static readonly Color MagneticMoteColor = new Color32(225, 235, 255, 235);
        static readonly int[] MagneticAwardedBy = { SphereIds.Magnet, SphereIds.Metal };

        static void SeedTimeWarp(PowerupCatalog catalog)
        {
            foreach (var part in new[] { "watch", "hour-hand", "minute-hand" }) AnomalyTools.ImportImage(TimeWarpArt + part + "-v1.png");   // 256 px transparent sprites
            var powerup = AssetDatabase.LoadAssetAtPath<PowerupDefinition>(Folder + "time-warp.asset");
            if (!powerup)
            {
                powerup = ScriptableObject.CreateInstance<PowerupDefinition>();
                powerup.id = "time-warp"; powerup.displayName = "Time Warp"; powerup.category = PowerupCategory.Events; powerup.rewindsShot = true;
                powerup.confirmPrompt = TimeWarpPrompt; powerup.handsCenter = TimeWarpDialCentre;
                AssetDatabase.CreateAsset(powerup, Folder + "time-warp.asset");
            }
            if (!powerup.icon || !powerup.hourHand || !powerup.minuteHand || !powerup.useSound || !powerup.promptLoop)
            {
                powerup.icon = AssetDatabase.LoadAssetAtPath<Sprite>(TimeWarpArt + "watch-v1.png");
                powerup.hourHand = AssetDatabase.LoadAssetAtPath<Sprite>(TimeWarpArt + "hour-hand-v1.png");
                powerup.minuteHand = AssetDatabase.LoadAssetAtPath<Sprite>(TimeWarpArt + "minute-hand-v1.png");
                powerup.useSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EcoSphere/Audio/time-warp.mp3");
                powerup.promptLoop = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EcoSphere/Audio/clock-ticking.mp3");
                EditorUtility.SetDirty(powerup);
            }
            Register(catalog, powerup, TimeWarpAwardedBy);
        }

        static void SeedStasis(PowerupCatalog catalog)
        {
            foreach (var part in new[] { "v1", "v2" }) AnomalyTools.ImportImage(StasisArt + part + ".png");   // 256 px transparent sprites
            var powerup = AssetDatabase.LoadAssetAtPath<PowerupDefinition>(Folder + "stasis.asset");
            if (!powerup)
            {
                powerup = ScriptableObject.CreateInstance<PowerupDefinition>();
                powerup.id = "stasis"; powerup.displayName = "Stasis"; powerup.category = PowerupCategory.Events; powerup.freezesLevel = true;
                powerup.activeTurns = StasisTurns; powerup.confirmPrompt = StasisPrompt;
                powerup.turnsCenter = StasisTurnsCentre; powerup.turnsColor = StasisTurnsColor;
                AssetDatabase.CreateAsset(powerup, Folder + "stasis.asset");
            }
            if (!powerup.icon || !powerup.activeIcon || !powerup.useSound || !powerup.endSound)
            {
                powerup.icon = AssetDatabase.LoadAssetAtPath<Sprite>(StasisArt + "v1.png");
                powerup.activeIcon = AssetDatabase.LoadAssetAtPath<Sprite>(StasisArt + "v2.png");
                powerup.useSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EcoSphere/Audio/stasis.mp3");
                powerup.endSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EcoSphere/Audio/stasis-end.mp3");
                EditorUtility.SetDirty(powerup);
            }
            Register(catalog, powerup, StasisAwardedBy);
        }

        static void SeedResupply(PowerupCatalog catalog)
        {
            AnomalyTools.ImportImage(ResupplyIcon);   // a 256 px transparent sprite
            var powerup = AssetDatabase.LoadAssetAtPath<PowerupDefinition>(Folder + "resupply.asset");
            if (!powerup)
            {
                powerup = ScriptableObject.CreateInstance<PowerupDefinition>();
                powerup.id = "resupply"; powerup.displayName = "Resupply"; powerup.category = PowerupCategory.Events;
                powerup.rerollsAmmo = true; powerup.restoresShots = ResupplyShots;
                AssetDatabase.CreateAsset(powerup, Folder + "resupply.asset");
            }
            if (!powerup.icon || !powerup.useSound)
            {
                powerup.icon = AssetDatabase.LoadAssetAtPath<Sprite>(ResupplyIcon);
                powerup.useSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EcoSphere/Audio/resupply.mp3");
                EditorUtility.SetDirty(powerup);
            }
            Register(catalog, powerup, ResupplyAwardedBy);
        }

        static void SeedOrbit(PowerupCatalog catalog)
        {
            foreach (var part in new[] { "planet", "sun-moon" }) AnomalyTools.ImportImage(OrbitArt + part + "-v1.png");   // 256 px transparent sprites
            var powerup = AssetDatabase.LoadAssetAtPath<PowerupDefinition>(Folder + "orbit.asset");
            if (!powerup)
            {
                powerup = ScriptableObject.CreateInstance<PowerupDefinition>();
                powerup.id = "orbit"; powerup.displayName = "Orbit"; powerup.category = PowerupCategory.Events; powerup.passesRound = true;
                powerup.orbiterCenter = OrbitCentre; powerup.orbiterScale = OrbitScale;
                powerup.orbiterStartDegrees = OrbitStartDegrees; powerup.orbiterDegreesPerRound = OrbitDegreesPerRound;
                AssetDatabase.CreateAsset(powerup, Folder + "orbit.asset");
            }
            if (!powerup.icon || !powerup.orbiter || !powerup.useSound)
            {
                powerup.icon = AssetDatabase.LoadAssetAtPath<Sprite>(OrbitArt + "planet-v1.png");
                powerup.orbiter = AssetDatabase.LoadAssetAtPath<Sprite>(OrbitArt + "sun-moon-v1.png");
                powerup.useSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EcoSphere/Audio/orbit.mp3");
                EditorUtility.SetDirty(powerup);
            }
            Register(catalog, powerup, OrbitAwardedBy);
        }

        static void SeedSeed(PowerupCatalog catalog)
        {
            AnomalyTools.ImportImage(SeedIcon); AnomalyTools.ImportImage(SeedRoots);   // 256 px transparent sprites
            var powerup = AssetDatabase.LoadAssetAtPath<PowerupDefinition>(Folder + "seed.asset");
            if (!powerup)
            {
                powerup = ScriptableObject.CreateInstance<PowerupDefinition>();
                powerup.id = "seed"; powerup.displayName = "Seed"; powerup.category = PowerupCategory.Gear;
                powerup.rootConversions = SeedConversions; powerup.rootAttraction = SeedAttraction;
                powerup.rootSecondsPerStep = SeedSecondsPerStep; powerup.rootsOverlayDiameters = SeedRootsDiameters;
                AssetDatabase.CreateAsset(powerup, Folder + "seed.asset");
            }
            var loop = AssetDatabase.LoadAssetAtPath<AudioClip>(SeedLoop);   // added by hand; the roots grow silently until it is there
            if (!powerup.icon || !powerup.rootsOverlay || powerup.rootsLoop != loop && loop || powerup.category != PowerupCategory.Gear)
            {
                powerup.category = PowerupCategory.Gear;   // it rides on the ammo, leaving its type as it is
                powerup.icon = AssetDatabase.LoadAssetAtPath<Sprite>(SeedIcon);
                powerup.rootsOverlay = AssetDatabase.LoadAssetAtPath<Sprite>(SeedRoots);
                powerup.rootsLoop = loop;
                EditorUtility.SetDirty(powerup);
            }
            Register(catalog, powerup, SeedAwardedBy);
        }

        static void SeedWormhole(PowerupCatalog catalog)
        {
            AnomalyTools.ImportImage(WormholeIcon); AnomalyTools.ImportImage(WormholePortal);   // 256 px transparent sprites
            var powerup = AssetDatabase.LoadAssetAtPath<PowerupDefinition>(Folder + "wormhole.asset");
            if (!powerup)
            {
                powerup = ScriptableObject.CreateInstance<PowerupDefinition>();
                powerup.id = "wormhole"; powerup.displayName = "Wormhole"; powerup.category = PowerupCategory.Events;
                powerup.activeTurns = WormholeRounds; powerup.turnsCenter = WormholeTurnsCenter; powerup.turnsColor = WormholeTurnsColor;
                powerup.unsuitedModifiers = new System.Collections.Generic.List<string>(WormholeUnsuited);
                AssetDatabase.CreateAsset(powerup, Folder + "wormhole.asset");
            }
            if (!powerup.icon || !powerup.portal || !powerup.useSound || !powerup.passSound)
            {
                powerup.icon = AssetDatabase.LoadAssetAtPath<Sprite>(WormholeIcon);
                powerup.portal = AssetDatabase.LoadAssetAtPath<Sprite>(WormholePortal);
                powerup.useSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EcoSphere/Audio/wormhole.mp3");
                powerup.passSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EcoSphere/Audio/pass-through-wormhole.mp3");
                EditorUtility.SetDirty(powerup);
            }
            Register(catalog, powerup, WormholeAwardedBy);
        }

        static void SeedIlluminate(PowerupCatalog catalog)
        {
            foreach (var part in new[] { "off", "on" }) AnomalyTools.ImportImage(IlluminateArt + part + "-v1.png");   // 256 px transparent sprites
            var powerup = AssetDatabase.LoadAssetAtPath<PowerupDefinition>(Folder + "illuminate.asset");
            if (!powerup)
            {
                powerup = ScriptableObject.CreateInstance<PowerupDefinition>();
                powerup.id = "illuminate"; powerup.displayName = "Illuminate"; powerup.category = PowerupCategory.Events;
                powerup.activeTurns = IlluminateRounds; powerup.turnsCenter = IlluminateTurnsCenter; powerup.turnsColor = IlluminateTurnsColor;
                powerup.turnsSize = IlluminateTurnsSize; powerup.restoresTargeting = powerup.holdsOffEclipse = powerup.revealsSmog = true;
                AssetDatabase.CreateAsset(powerup, Folder + "illuminate.asset");
            }
            if (!powerup.icon || !powerup.activeIcon || !powerup.useSound || !powerup.endSound)
            {
                powerup.icon = AssetDatabase.LoadAssetAtPath<Sprite>(IlluminateArt + "off-v1.png");
                powerup.activeIcon = AssetDatabase.LoadAssetAtPath<Sprite>(IlluminateArt + "on-v1.png");
                powerup.useSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EcoSphere/Audio/illuminate.mp3");
                powerup.endSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EcoSphere/Audio/deluminate.mp3");
                EditorUtility.SetDirty(powerup);
            }
            Register(catalog, powerup, IlluminateAwardedBy);
        }

        static void SeedScope(PowerupCatalog catalog)
        {
            AnomalyTools.ImportImage(ScopeIcon);   // a 256 px transparent sprite
            var powerup = AssetDatabase.LoadAssetAtPath<PowerupDefinition>(Folder + "scope.asset");
            if (!powerup)
            {
                powerup = ScriptableObject.CreateInstance<PowerupDefinition>();
                powerup.id = "scope"; powerup.displayName = "Scope"; powerup.category = PowerupCategory.Gear; powerup.description = ScopeText;
                powerup.activeTurns = ScopeRounds; powerup.targetingSteps = 1; powerup.stacks = true;
                powerup.turnsCenter = ScopeTurnsCenter; powerup.turnsColor = ScopeTurnsColor; powerup.turnsSize = 10;
                AssetDatabase.CreateAsset(powerup, Folder + "scope.asset");
            }
            if (!powerup.icon || !powerup.useSound)
            {
                powerup.icon = AssetDatabase.LoadAssetAtPath<Sprite>(ScopeIcon);
                powerup.useSound = AssetDatabase.LoadAssetAtPath<AudioClip>(ScopeSound);
                EditorUtility.SetDirty(powerup);
            }
            Register(catalog, powerup, ScopeAwardedBy);
        }

        static void SeedNeedleShot(PowerupCatalog catalog)
        {
            AnomalyTools.ImportImage(NeedleIcon);   // a 256 px transparent sprite
            ImportPivoted(NeedleOverlay, NeedleOverlayPivot);
            var powerup = AssetDatabase.LoadAssetAtPath<PowerupDefinition>(Folder + "needle-shot.asset");
            if (!powerup)
            {
                powerup = ScriptableObject.CreateInstance<PowerupDefinition>();
                powerup.id = "needle-shot"; powerup.displayName = "Needle Shot"; powerup.category = PowerupCategory.Gear; powerup.description = NeedleText;
                powerup.activeTurns = NeedleRounds; powerup.shotScale = NeedleShotScale;
                powerup.turnsCenter = NeedleTurnsCenter; powerup.turnsColor = NeedleTurnsColor; powerup.turnsSize = 10;
                AssetDatabase.CreateAsset(powerup, Folder + "needle-shot.asset");
            }
            if (!powerup.icon || !powerup.shootSound || !powerup.shotOverlay)
            {
                powerup.shotOverlay = AssetDatabase.LoadAssetAtPath<Sprite>(NeedleOverlay); powerup.shotOverlayDiameters = NeedleOverlayDiameters;
                powerup.icon = AssetDatabase.LoadAssetAtPath<Sprite>(NeedleIcon);
                powerup.shootSound = AssetDatabase.LoadAssetAtPath<AudioClip>(NeedleSound);
                EditorUtility.SetDirty(powerup);
            }
            Register(catalog, powerup, NeedleAwardedBy);
        }

        static void SeedTransmute(PowerupCatalog catalog)
        {
            AnomalyTools.ImportImage(TransmuteIcon);   // a 256 px transparent sprite
            ImportPivoted(TransmuteRing, TransmuteRingCentre);
            var maskImporter = (TextureImporter)AssetImporter.GetAtPath(TransmuteMask) ?? throw new Exception("Missing image " + TransmuteMask);
            if (maskImporter.textureType != TextureImporterType.Default || maskImporter.sRGBTexture || maskImporter.wrapMode != TextureWrapMode.Clamp || maskImporter.maxTextureSize > 256)
            {
                maskImporter.textureType = TextureImporterType.Default; maskImporter.textureShape = TextureImporterShape.Texture2D; maskImporter.sRGBTexture = false;
                maskImporter.wrapMode = TextureWrapMode.Clamp; maskImporter.mipmapEnabled = false; maskImporter.maxTextureSize = 256;
                maskImporter.textureCompression = TextureImporterCompression.Uncompressed; maskImporter.SaveAndReimport();
            }
            var shader = Shader.Find("EcoSphere/Channel Gradient");
            if (!shader || ShaderUtil.ShaderHasError(shader)) throw new Exception("Channel gradient shader failed");
            var ring = AssetDatabase.LoadAssetAtPath<Material>(TransmuteMaterialPath);
            if (!ring)
            {
                ring = new Material(shader) { name = "Transmute ring" };
                ring.SetTexture("_ChannelMask", AssetDatabase.LoadAssetAtPath<Texture2D>(TransmuteMask));
                ring.SetFloat("_MaskScale", TransmuteMaskScale); ring.SetVector("_MaskOffset", TransmuteMaskOffset);
                ring.SetVector("_Center", TransmuteRingCentre);
                ring.SetColor("_ColorA", TransmuteCyan); ring.SetColor("_ColorB", TransmuteViolet);
                ring.SetFloat("_TurnsPerSecond", TransmuteTurnsPerSecond); ring.SetFloat("_Cycles", TransmuteCycles);
                AssetDatabase.CreateAsset(ring, TransmuteMaterialPath);
            }
            var powerup = AssetDatabase.LoadAssetAtPath<PowerupDefinition>(Folder + "transmute.asset");
            if (!powerup)
            {
                powerup = ScriptableObject.CreateInstance<PowerupDefinition>();
                powerup.id = "transmute"; powerup.displayName = "Transmute"; powerup.category = PowerupCategory.Gear; powerup.description = TransmuteText;
                powerup.activeTurns = TransmuteRounds; powerup.transmutesTarget = true; powerup.overlayFacesHeading = false;
                powerup.turnsCenter = TransmuteTurnsCenter; powerup.turnsColor = TransmuteTurnsColor; powerup.turnsSize = 10;
                AssetDatabase.CreateAsset(powerup, Folder + "transmute.asset");
            }
            if (!powerup.icon || !powerup.transmuteSound || !powerup.shotOverlay || !powerup.shotOverlayMaterial)
            {
                powerup.icon = AssetDatabase.LoadAssetAtPath<Sprite>(TransmuteIcon);
                powerup.transmuteSound = AssetDatabase.LoadAssetAtPath<AudioClip>(TransmuteSound);
                powerup.shotOverlay = AssetDatabase.LoadAssetAtPath<Sprite>(TransmuteRing); powerup.shotOverlayDiameters = TransmuteRingDiameters;
                powerup.shotOverlayMaterial = ring;
                EditorUtility.SetDirty(powerup);
            }
            Register(catalog, powerup, TransmuteAwardedBy);
        }

        static void SeedMagneticShot(PowerupCatalog catalog)
        {
            AnomalyTools.ImportImage(MagneticIcon);   // a 256 px transparent sprite
            var powerup = AssetDatabase.LoadAssetAtPath<PowerupDefinition>(Folder + "magnetic-shot.asset");
            if (!powerup)
            {
                powerup = ScriptableObject.CreateInstance<PowerupDefinition>();
                powerup.id = "magnetic-shot"; powerup.displayName = "Magnetic Shot"; powerup.category = PowerupCategory.Gear; powerup.description = MagneticText;
                powerup.activeTurns = MagneticRounds; powerup.ownTypePull = MagneticPull; powerup.ownTypePullRange = MagneticPullRange;
                powerup.ownTypePullGroupBonus = MagneticPullGroupBonus; powerup.moteColor = MagneticMoteColor;
                AssetDatabase.CreateAsset(powerup, Folder + "magnetic-shot.asset");
            }
            if (!powerup.icon || !powerup.activeLoop)
            {
                powerup.icon = AssetDatabase.LoadAssetAtPath<Sprite>(MagneticIcon);
                powerup.activeLoop = AssetDatabase.LoadAssetAtPath<AudioClip>(MagneticHum);
                EditorUtility.SetDirty(powerup);
            }
            Register(catalog, powerup, MagneticAwardedBy);
        }

        static void SeedElementShots(PowerupCatalog catalog)
        {
            foreach (var (id, name, icon, factor, glow, text, awardedBy, sound) in ElementPowerups)
            {
                AnomalyTools.ImportImage(icon);   // a 256 px transparent sprite
                var powerup = AssetDatabase.LoadAssetAtPath<PowerupDefinition>(Folder + id + ".asset");
                if (!powerup)
                {
                    powerup = ScriptableObject.CreateInstance<PowerupDefinition>();
                    powerup.id = id; powerup.displayName = name; powerup.category = PowerupCategory.Gear; powerup.description = text;
                    powerup.activeTurns = ElementShotRounds; powerup.elementFactor = factor; powerup.ammoGlowColor = glow;
                    AssetDatabase.CreateAsset(powerup, Folder + id + ".asset");
                }
                if (!powerup.icon) { powerup.icon = AssetDatabase.LoadAssetAtPath<Sprite>(icon); EditorUtility.SetDirty(powerup); }
                if (!powerup.resolveSound) { powerup.resolveSound = AssetDatabase.LoadAssetAtPath<AudioClip>(sound); EditorUtility.SetDirty(powerup); }
                Register(catalog, powerup, awardedBy);
            }
        }

        // A transparent sprite of at most 256 px whose pivot isn't its middle (an overlay centred on the sphere it surrounds).
        static void ImportPivoted(string path, Vector2 pivot)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path) ?? throw new Exception("Missing image " + path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single; importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false; importer.maxTextureSize = 256; importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom; settings.spritePivot = pivot; importer.SetTextureSettings(settings);
            importer.textureShape = TextureImporterShape.Texture2D;   // a fresh import's settings may carry another shape
            importer.SaveAndReimport();
        }

        public static void Seed(InfestationModifierDefinition aliens)
        {
            System.IO.Directory.CreateDirectory(Folder);
            var catalog = AssetDatabase.LoadAssetAtPath<PowerupCatalog>(CatalogPath);
            if (!catalog) { catalog = ScriptableObject.CreateInstance<PowerupCatalog>(); AssetDatabase.CreateAsset(catalog, CatalogPath); }
            foreach (var (id, name, sphere, awardedBy) in AmmoPowerups)
            {
                var powerup = AssetDatabase.LoadAssetAtPath<PowerupDefinition>(Folder + id + ".asset");
                if (!powerup)
                {
                    powerup = ScriptableObject.CreateInstance<PowerupDefinition>();
                    powerup.id = id; powerup.displayName = name; powerup.category = PowerupCategory.Ammo; powerup.ammo = SphereCatalog.Current.Get(sphere);
                    AssetDatabase.CreateAsset(powerup, Folder + id + ".asset");
                }
                Register(catalog, powerup, awardedBy);
            }
            foreach (var (id, name, icon, copies, awardedBy) in CopyingPowerups)
            {
                AnomalyTools.ImportImage(icon);   // a 256 px transparent sprite
                var powerup = AssetDatabase.LoadAssetAtPath<PowerupDefinition>(Folder + id + ".asset");
                if (!powerup)
                {
                    powerup = ScriptableObject.CreateInstance<PowerupDefinition>();
                    powerup.id = id; powerup.displayName = name; powerup.shotCopies = copies;
                    AssetDatabase.CreateAsset(powerup, Folder + id + ".asset");
                }
                if (!powerup.icon || powerup.category != PowerupCategory.Gear)   // Gear: it copies the ammo, leaving its type as it is
                {
                    powerup.icon = AssetDatabase.LoadAssetAtPath<Sprite>(icon); powerup.category = PowerupCategory.Gear;
                    EditorUtility.SetDirty(powerup);
                }
                Register(catalog, powerup, awardedBy);
            }
            SeedTimeWarp(catalog);
            SeedStasis(catalog);
            SeedResupply(catalog);
            SeedOrbit(catalog);
            SeedSeed(catalog);
            SeedWormhole(catalog);
            SeedIlluminate(catalog);
            SeedScope(catalog);
            SeedNeedleShot(catalog);
            SeedTransmute(catalog);
            SeedElementShots(catalog);
            SeedMagneticShot(catalog);
            var laser = catalog.Get("laser");
            AnomalyTools.ImportImage(EmptySlot); AnomalyTools.ImportImage(FullSlot);   // 256px transparent sprites
            if (!catalog.emptySlot || !catalog.fullSlot)
            {
                catalog.emptySlot = AssetDatabase.LoadAssetAtPath<Sprite>(EmptySlot); catalog.fullSlot = AssetDatabase.LoadAssetAtPath<Sprite>(FullSlot);
                EditorUtility.SetDirty(catalog);
            }
            if (aliens && !aliens.breakawayPowerup) { aliens.breakawayPowerup = laser; EditorUtility.SetDirty(aliens); }
            // One starting slot; each slot upgrade adds one (any order), up to three.
            if (catalog.upgrades.Count == 0) { catalog.startingSlots = 1; catalog.maximumSlots = 3; EditorUtility.SetDirty(catalog); }
            System.IO.Directory.CreateDirectory(UpgradeFolder);
            AnomalyTools.ImportImage(SlotUpgradeImage); var chamber = AssetDatabase.LoadAssetAtPath<Sprite>(SlotUpgradeImage);
            foreach (var (id, element) in SlotUpgrades)
            {
                string path = UpgradeFolder + id + ".asset";
                var upgrade = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(path);
                if (!upgrade)
                {
                    upgrade = ScriptableObject.CreateInstance<UpgradeDefinition>();
                    upgrade.id = id; upgrade.displayName = "Power-up Slot"; upgrade.first = upgrade.second = element; upgrade.powerupSlots = 1;
                    AssetDatabase.CreateAsset(upgrade, path);
                }
                if (upgrade.discoveryText != SlotUpgradeText || upgrade.image != chamber)
                { upgrade.discoveryText = SlotUpgradeText; upgrade.image = chamber; EditorUtility.SetDirty(upgrade); }
                if (!catalog.upgrades.Contains(upgrade)) { catalog.upgrades.Add(upgrade); EditorUtility.SetDirty(catalog); }
            }
            var chamberFrame = AmmoChamberStyle.Current.frame;
            foreach (var (id, first, second) in ChamberUpgrades)
            {
                string path = UpgradeFolder + id + ".asset";
                var upgrade = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(path);
                if (!upgrade)
                {
                    upgrade = ScriptableObject.CreateInstance<UpgradeDefinition>();
                    upgrade.id = id; upgrade.displayName = "Ammo Chamber"; upgrade.first = first; upgrade.second = second;
                    upgrade.powerupSlots = 0; upgrade.ammoChambers = 1; upgrade.discoveryText = ChamberUpgradeText; upgrade.image = chamberFrame;
                    AssetDatabase.CreateAsset(upgrade, path);
                }
                if (!catalog.upgrades.Contains(upgrade)) { catalog.upgrades.Add(upgrade); EditorUtility.SetDirty(catalog); }
            }
            var audio = GameAudioSettings.Current;
            if (!audio.upgrade) { audio.upgrade = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EcoSphere/Audio/Voice/upgrade.mp3"); EditorUtility.SetDirty(audio); }
            if (!audio.newRecipe) { audio.newRecipe = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EcoSphere/Audio/Voice/new-recipe.mp3"); EditorUtility.SetDirty(audio); }
            AssetDatabase.SaveAssets();
        }

        // In the catalog, and awarded by these spheres (unless they already award another).
        static void Register(PowerupCatalog catalog, PowerupDefinition powerup, int[] awardedBy)
        {
            if (!catalog.powerups.Contains(powerup)) { catalog.powerups.Add(powerup); EditorUtility.SetDirty(catalog); }
            foreach (int source in awardedBy)
            {
                var awarder = SphereCatalog.Current.Get(source);
                if (!awarder.powerup) { awarder.powerup = powerup; EditorUtility.SetDirty(awarder); }
            }
            // The award tables are the one list of who awards what: a sphere no longer listed (Technology and Robot, once the
            // Plasma Beam moved to Plasma) loses this award.
            foreach (var sphere in SphereCatalog.Current.spheres)
                if (sphere && sphere.powerup == powerup && Array.IndexOf(awardedBy, sphere.id) < 0) { sphere.powerup = null; EditorUtility.SetDirty(sphere); }
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Power-ups: " + message); }
            var catalog = PowerupCatalog.Current; catalog.Validate();
            Expect(catalog.startingSlots == 1 && catalog.maximumSlots == 3, "players start with one power-up slot and can reach three");
            var slotUpgrades = SlotUpgradesIn(catalog); var chamberUpgrades = ChamberUpgradesIn(catalog);
            Expect(slotUpgrades.Count == 2 && slotUpgrades.Exists(u => u.first == ElementId.Tools && u.second == ElementId.Tools) &&
                slotUpgrades.Exists(u => u.first == ElementId.Technology && u.second == ElementId.Technology) && slotUpgrades.TrueForAll(u => u.powerupSlots == 1 && u.ammoChambers == 0),
                "Tools + Tools and Technology + Technology each add one slot");
            Expect(chamberUpgrades.Count == 2 && chamberUpgrades.Exists(u => u.first == ElementId.Civilization && u.second == ElementId.Civilization) &&
                chamberUpgrades.Exists(u => u.first == ElementId.Industry && u.second == ElementId.Tools) && chamberUpgrades.TrueForAll(u => u.ammoChambers == 1 && u.powerupSlots == 0),
                "Civilization + Civilization and Industry + Tools each add one ammo chamber");
            Expect(chamberUpgrades.TrueForAll(u => u.displayName == "Ammo Chamber" && u.discoveryText == ChamberUpgradeText && u.image && u.image == AmmoChamberStyle.Current.frame &&
                u.image.texture.width <= 256 && u.image.texture.height <= 256 && u.DiscoveryTitle == "Upgrade"),
                "chamber upgrades show the chamber's frame, headed Upgrade, with Additional Ammo Chamber Added beneath");
            Expect(AmmoChamberStyle.Current.rowLength >= 3, "the original chamber and both added ones sit in one row to the right of the cannon");
            PairUnlocks.Validate();
            Expect(catalog.Get("laser") && catalog.Get("laser").category == PowerupCategory.Ammo, "the Laser is an Ammo power-up");
            Expect(GameAudioSettings.Current.upgrade && GameAudioSettings.Current.upgrade.name == "upgrade", "upgrades play the upgrade voice");
            Expect(slotUpgrades.TrueForAll(u => u.image && u.image.name == "powerup-chamber-discovery-v1" && u.discoveryText == SlotUpgradeText && u.DiscoveryTitle == "Upgrade" && u.DiscoveryName == null),
                "slot upgrades show the power-up chamber image, headed Upgrade, with Additional Powerup Slot Added beneath");
            Expect(GameAudioSettings.Current.newRecipe && GameAudioSettings.Current.newRecipe.name == "new-recipe", "New Recipe Found plays the new-recipe voice");
            // Slots follow owned upgrades, in any order (outside DEV); DEV owns every upgrade.
            var settings = Resources.Load<DevelopmentSettings>("DevelopmentSettings"); bool dev = settings.devModeEnabled;
            try
            {
                settings.devModeEnabled = false;
                var player = new PlayerProfile();
                Expect(ProfileService.PowerupSlots(player) == 1, "a new player has one slot");
                player.unlockedUpgrades.Add(slotUpgrades[1].id);
                Expect(ProfileService.PowerupSlots(player) == 2, "either slot upgrade alone gives a second slot");
                player.unlockedUpgrades.Add(slotUpgrades[0].id);
                Expect(ProfileService.PowerupSlots(player) == 3, "both give three");
                // Chambers: the world's own, plus one per owned chamber upgrade, only on worlds that have chambers.
                var withChamber = new WorldRules { ammoChambers = 1 }; var withNone = new WorldRules { ammoChambers = 0 };
                var builder = new PlayerProfile();
                Expect(ProfileService.AmmoChambers(builder, withChamber) == 1 && ProfileService.AmmoChambers(player, withChamber) == 1, "no chamber upgrade: the world's one chamber (slot upgrades add none)");
                builder.unlockedUpgrades.Add(chamberUpgrades[1].id);
                Expect(ProfileService.AmmoChambers(builder, withChamber) == 2 && ProfileService.PowerupSlots(builder) == 1, "either chamber upgrade alone adds a chamber, and no slot");
                builder.unlockedUpgrades.Add(chamberUpgrades[0].id);
                Expect(ProfileService.AmmoChambers(builder, withChamber) == 3, "both add two");
                Expect(ProfileService.AmmoChambers(builder, withNone) == 0, "a world authored with no chambers (a tutorial) stays without");
                settings.devModeEnabled = true;
                // Recipe circles and storage (outside DEV): a starting sphere no recipe makes (Void) starts complete; one that a
                // recipe makes (Fire, from Spark + Oil) starts with that circle empty. So a new player stores 1 until Fire's recipe is found.
                settings.devModeEnabled = false;
                var spheres = SphereCatalog.Current; var fire = spheres.Get(SphereIds.Fire); var sunlight = spheres.Get(SphereIds.Sunlight);
                var fresh = new PlayerProfile();
                int starting = 0; foreach (var sphere in spheres.spheres) if (sphere && sphere.AmmoEligible && sphere.availableAtStart && RecipeProgress.RecipesFor(sphere).Count == 0) starting++;
                Expect(RecipeProgress.StorageSlots(fresh) == starting && starting == 1 && RecipeProgress.GoldFilled(fresh, spheres.Get(SphereIds.Void)) == 1, "Void starts complete: 1 storage slot");
                Expect(RecipeProgress.GoldCircles(fire) == RecipeProgress.RecipesFor(fire).Count && RecipeProgress.GoldCircles(fire) > 0 && RecipeProgress.GoldFilled(fresh, fire) == 0,
                    "Fire, made by a recipe, starts with its circles empty");
                Expect(RecipeProgress.GoldFilled(fresh, sunlight) == 0 && !RecipeProgress.GreenFilled(fresh, fire), "nothing else is filled to start; Fire still feeds undiscovered recipes");
                fresh.unlockedSpheres.Add(SphereIds.Sunlight);
                Expect(RecipeProgress.StorageSlots(fresh) == starting, "owning Sunlight through nature fills no circle");
                foreach (var recipe in RecipeProgress.RecipesFor(sunlight)) fresh.foundRecipes.Add(RecipeProgress.Key(recipe));
                Expect(RecipeProgress.AllRecipesFound(fresh, sunlight) && RecipeProgress.StorageSlots(fresh) == starting + 1, "finding all of Sunlight's recipes adds a storage slot");
                foreach (var recipe in RecipeProgress.RecipesFor(fire)) fresh.foundRecipes.Add(RecipeProgress.Key(recipe));
                Expect(RecipeProgress.AllRecipesFound(fresh, fire) && RecipeProgress.StorageSlots(fresh) == starting + 2, "finding Fire's recipe completes it and adds a storage slot");
                Expect(RecipeProgress.GreenFilled(fresh, spheres.Get(SphereIds.Blizzard)), "a booster (no element of its own) has its green circle filled");
                // -noDevMode forces DEV off whatever the setting says; only check DEV's slots when DEV is really on.
                if (DevelopmentMode.Enabled)
                {
                    Expect(ProfileService.PowerupSlots(new PlayerProfile()) == 3 && ProfileService.AmmoChambers(new PlayerProfile(), new WorldRules { ammoChambers = 1 }) == 3, "DEV owns every upgrade");
                    int all = 0; foreach (var sphere in SphereCatalog.Current.spheres) if (sphere && sphere.AmmoEligible) all++;
                    Expect(RecipeProgress.StorageSlots(new PlayerProfile()) == all && RecipeProgress.GreenFilled(new PlayerProfile(), fire), "DEV fills every circle (one storage slot per sphere)");
                }
            }
            finally { settings.devModeEnabled = dev; }
            Expect(catalog.emptySlot.texture.name == "powerup-slot-v1" && catalog.fullSlot.texture.name == "powerup-slot-green-v1" &&
                catalog.emptySlot.texture.width <= 256 && catalog.fullSlot.texture.width <= 256, "slots use the red (empty) and green (held) frames");
            foreach (var (id, name, sphere, awardedBy) in AmmoPowerups)
            {
                var powerup = catalog.Get(id);
                Expect(powerup && powerup.category == PowerupCategory.Ammo && powerup.ammo && powerup.ammo.id == sphere, "the " + name + " power-up loads the " + name + " sphere");
                foreach (int source in awardedBy) Expect(SphereCatalog.Current.Get(source).powerup == powerup, SphereCatalog.Current.Get(source).displayName + " awards the " + name);
            }
            foreach (var (id, name, icon, copies, awardedBy) in CopyingPowerups)
            {
                var powerup = catalog.Get(id);
                Expect(powerup && powerup.category == PowerupCategory.Gear && !powerup.ActsWhenUsed && powerup.CopiesAmmo && !powerup.ammo && powerup.shotCopies == copies,
                    "the " + name + " is Gear with no sphere of its own, loading onto the cannon's ammo to fire " + copies + " conjoined copies of it");
                Expect(powerup.icon && AssetDatabase.GetAssetPath(powerup.icon) == icon && Mathf.Max(powerup.icon.texture.width, powerup.icon.texture.height) <= 256, "the " + name + " shows its 256 px icon");
                Expect(powerup.cannonCopyScale * copies <= 1.1f, "the " + name + "'s copies fit side by side in the cannon");
                foreach (int source in awardedBy) Expect(SphereCatalog.Current.Get(source).powerup == powerup, SphereCatalog.Current.Get(source).displayName + " awards the " + name);
            }
            foreach (var powerup in catalog.powerups) Expect(powerup.CopiesAmmo == (powerup.shotCopies > 1), powerup.displayName + ": only a power-up without a sphere of its own copies shots");
            var timeWarp = catalog.Get("time-warp");
            Expect(timeWarp && timeWarp.category == PowerupCategory.Events && timeWarp.rewindsShot && !timeWarp.ammo && timeWarp.cooldownShots == 1,
                "Time Warp is an Event that undoes the last shot; after one, a shot must be taken before another");
            Expect(timeWarp.confirmPrompt == TimeWarpPrompt && timeWarp.useSound && timeWarp.useSound.name == "time-warp" && timeWarp.promptLoop && timeWarp.promptLoop.name == "clock-ticking",
                "Time Warp asks \"" + TimeWarpPrompt + "\" (the clock ticking meanwhile) and plays its sound when used");
            Expect(timeWarp.icon && timeWarp.icon.texture.name == "time-warp-watch-v1" && timeWarp.hourHand && timeWarp.hourHand.texture.name == "time-warp-hour-hand-v1" &&
                timeWarp.minuteHand && timeWarp.minuteHand.texture.name == "time-warp-minute-hand-v1" && Mathf.Approximately(timeWarp.hourDegreesPerShot, 30) && Mathf.Approximately(timeWarp.rewindMinuteTurns, 1),
                "Time Warp shows the pocket watch, its hour hand an hour on per shot and its minute hand turning back once as it is used");
            foreach (int source in TimeWarpAwardedBy) Expect(SphereCatalog.Current.Get(source).powerup == timeWarp, SphereCatalog.Current.Get(source).displayName + " awards Time Warp");
            var stasis = catalog.Get("stasis");
            Expect(stasis && stasis.category == PowerupCategory.Events && stasis.freezesLevel && stasis.activeTurns == StasisTurns && !stasis.rewindsShot && !stasis.promptLoop,
                "Stasis is an Event that holds the level still for " + StasisTurns + " turns, asked in silence");
            Expect(stasis.confirmPrompt == StasisPrompt && stasis.useSound && stasis.useSound.name == "stasis" && stasis.endSound && stasis.endSound.name == "stasis-end",
                "Stasis asks \"" + StasisPrompt + "\", plays its sound when used and another as it ends");
            Expect(stasis.icon && stasis.icon.texture.name == "stasis-event-v1" && stasis.activeIcon && stasis.activeIcon.texture.name == "stasis-event-v2",
                "Stasis shows the pause sign, then the empty sphere with the turns left while it lasts");
            foreach (int source in StasisAwardedBy) Expect(SphereCatalog.Current.Get(source).powerup == stasis, SphereCatalog.Current.Get(source).displayName + " awards Stasis");
            var resupply = catalog.Get("resupply");
            Expect(resupply && resupply.category == PowerupCategory.Events && resupply.rerollsAmmo && resupply.restoresShots == ResupplyShots && !resupply.Lasts && !resupply.rewindsShot,
                "Resupply is an Event that rerolls the ammo and gives " + ResupplyShots + " shots, at once");
            Expect(string.IsNullOrEmpty(resupply.confirmPrompt) && resupply.useSound && resupply.useSound.name == "resupply" && resupply.icon && resupply.icon.texture.name == "resupply-event-v1",
                "Resupply happens when clicked, to its sound, shown as the ammo crate");
            foreach (int source in ResupplyAwardedBy) Expect(SphereCatalog.Current.Get(source).powerup == resupply, SphereCatalog.Current.Get(source).displayName + " awards Resupply");
            var orbit = catalog.Get("orbit");
            Expect(orbit && orbit.category == PowerupCategory.Events && orbit.passesRound && !orbit.Lasts && !orbit.rewindsShot && !orbit.rerollsAmmo && string.IsNullOrEmpty(orbit.confirmPrompt),
                "Orbit is an Event that passes a round when clicked");
            Expect(orbit.useSound && orbit.useSound.name == "orbit" && orbit.icon && orbit.icon.texture.name == "orbit-planet-v1" && orbit.orbiter && orbit.orbiter.texture.name == "orbit-sun-moon-v1",
                "Orbit plays its sound and shows its planet with the sun and moon behind it");
            Expect(Mathf.Approximately(orbit.orbiterStartDegrees, OrbitStartDegrees) && Mathf.Approximately(orbit.orbiterDegreesPerRound, OrbitDegreesPerRound),
                "the sun starts on top and the sun and moon swap places each round");
            foreach (int source in OrbitAwardedBy) Expect(SphereCatalog.Current.Get(source).powerup == orbit, SphereCatalog.Current.Get(source).displayName + " awards Orbit");
            var seed = catalog.Get("seed");
            Expect(seed && seed.category == PowerupCategory.Gear && !seed.ActsWhenUsed && !seed.ammo && seed.RidesAmmo && seed.GrowsRoots && !seed.CopiesAmmo &&
                seed.rootConversions == SeedConversions && seed.rootAttraction == SeedAttraction && Mathf.Approximately(seed.rootSecondsPerStep, SeedSecondsPerStep),
                "the Seed is Gear riding on the cannon's ammo, its roots converting " + SeedConversions + " spheres, one a second, drawn to its type " + SeedAttraction + " spheres away");
            Expect(seed.icon && seed.icon.texture.name == "seed-event-v1" && seed.rootsOverlay && seed.rootsOverlay.texture.name == "sphere-roots-overlay-v1" &&
                Mathf.Max(seed.rootsOverlay.texture.width, seed.rootsOverlay.texture.height) <= 256, "the Seed shows its seedling and wraps its sphere in the 256 px roots overlay");
            Expect(seed.rootsLoop == AssetDatabase.LoadAssetAtPath<AudioClip>(SeedLoop), "the Seed's roots play seed-roots while they grow (once it is in Audio)");
            foreach (int source in SeedAwardedBy) Expect(SphereCatalog.Current.Get(source).powerup == seed, SphereCatalog.Current.Get(source).displayName + " awards the Seed");
            var wormhole = catalog.Get("wormhole");
            Expect(wormhole && wormhole.category == PowerupCategory.Events && wormhole.OpensPortals && wormhole.activeTurns == WormholeRounds && !wormhole.freezesLevel && string.IsNullOrEmpty(wormhole.confirmPrompt),
                "the Wormhole is an Event that opens its portals for " + WormholeRounds + " rounds when clicked");
            Expect(wormhole.useSound && wormhole.useSound.name == "wormhole" && wormhole.passSound && wormhole.passSound.name == "pass-through-wormhole",
                "the Wormhole plays wormhole as it opens and pass-through-wormhole as a shot goes through");
            Expect(wormhole.icon && wormhole.icon.texture.name == "wormhole-event-v1" && wormhole.portal && wormhole.portal.texture.name == "wormhole-circular-v2" &&
                Mathf.Max(wormhole.portal.texture.width, wormhole.portal.texture.height) <= 256, "the Wormhole shows its icon and draws its portals from the 256 px wormhole-circular-v2");
            var starfallWorld = AssetDatabase.LoadAssetAtPath<WorldModifierDefinition>("Assets/EcoSphere/Data/Worlds/Modifiers/starfall.asset");
            Expect(starfallWorld && !wormhole.SuitsWorld(new[] { starfallWorld }) && wormhole.SuitsWorld(new WorldModifierDefinition[0]), "the Wormhole doesn't work on Starfall worlds");
            var illuminate = catalog.Get("illuminate");
            Expect(illuminate && illuminate.category == PowerupCategory.Events && illuminate.activeTurns == IlluminateRounds && illuminate.restoresTargeting &&
                illuminate.holdsOffEclipse && illuminate.revealsSmog && !illuminate.freezesLevel && !illuminate.OpensPortals && string.IsNullOrEmpty(illuminate.confirmPrompt),
                "Illuminate is an Event that lights the level for " + IlluminateRounds + " rounds when clicked: the targeting line back, no eclipse, spheres under smog shown");
            Expect(illuminate.useSound && illuminate.useSound.name == "illuminate" && illuminate.endSound && illuminate.endSound.name == "deluminate",
                "Illuminate plays illuminate as it starts and deluminate as it ends");
            Expect(illuminate.icon && illuminate.icon.texture.name == "illuminate-off-v1" && illuminate.activeIcon && illuminate.activeIcon.texture.name == "illuminate-on-v1",
                "Illuminate shows the bulb off, then lit while it lasts");
            foreach (int source in IlluminateAwardedBy) Expect(SphereCatalog.Current.Get(source).powerup == illuminate, SphereCatalog.Current.Get(source).displayName + " awards Illuminate");
            var scope = catalog.Get("scope");
            Expect(scope && scope.category == PowerupCategory.Gear && scope.ActsWhenUsed && scope.activeTurns == ScopeRounds && scope.targetingSteps == 1 && scope.stacks &&
                !scope.HasEventEffect && !scope.ammo && string.IsNullOrEmpty(scope.confirmPrompt), "Scope is Gear lasting " + ScopeRounds + " rounds when clicked, raising the targeting a step, stacking");
            Expect(scope.icon && scope.icon.texture.name == "scope-gear-v1" && Mathf.Max(scope.icon.texture.width, scope.icon.texture.height) <= 256 && scope.useSound && scope.useSound.name == "scope",
                "Scope shows its 256 px gear icon and plays scope when used");
            foreach (int source in ScopeAwardedBy) Expect(SphereCatalog.Current.Get(source).powerup == scope, SphereCatalog.Current.Get(source).displayName + " awards Scope");
            Expect(TargetingLevel.HighestBuilt == TargetingLevel.Full, "the full targeting line is built");
            var needle = catalog.Get("needle-shot");
            Expect(needle && needle.category == PowerupCategory.Gear && needle.ActsWhenUsed && needle.activeTurns == NeedleRounds && Mathf.Approximately(needle.shotScale, NeedleShotScale) &&
                !needle.stacks && !needle.RaisesTargeting && !needle.HasEventEffect && !needle.ammo && string.IsNullOrEmpty(needle.confirmPrompt),
                "the Needle Shot is Gear lasting " + NeedleRounds + " rounds when clicked, shrinking the shot to " + NeedleShotScale + " of a sphere");
            Expect(needle.icon && needle.icon.texture.name == "needle-shot-gear-v1" && Mathf.Max(needle.icon.texture.width, needle.icon.texture.height) <= 256 &&
                needle.shootSound && needle.shootSound.name == "needle-shoot", "the Needle Shot shows its 256 px gear icon and fires to needle-shoot");
            Expect(needle.shotOverlay && needle.shotOverlay.texture.name == "sphere-needle-overlay-v1" && Mathf.Max(needle.shotOverlay.texture.width, needle.shotOverlay.texture.height) <= 256 &&
                Vector2.Distance(needle.shotOverlay.pivot / needle.shotOverlay.rect.size, NeedleOverlayPivot) < .01f, "the Needle Shot draws its needle on a ring, centred on the sphere");
            foreach (int source in NeedleAwardedBy) Expect(SphereCatalog.Current.Get(source).powerup == needle, SphereCatalog.Current.Get(source).displayName + " awards the Needle Shot");
            var transmute = catalog.Get("transmute");
            Expect(transmute && transmute.category == PowerupCategory.Gear && transmute.ActsWhenUsed && transmute.activeTurns == TransmuteRounds && transmute.TransmutesTarget &&
                !transmute.stacks && !transmute.ShrinksShot && !transmute.RaisesTargeting && !transmute.HasEventEffect && !transmute.ammo && string.IsNullOrEmpty(transmute.confirmPrompt),
                "Transmute is Gear lasting " + TransmuteRounds + " rounds when clicked, melting the shot into what it touches");
            Expect(transmute.icon && transmute.icon.texture.name == "transmute-gear-v2" && Mathf.Max(transmute.icon.texture.width, transmute.icon.texture.height) <= 256 &&
                transmute.transmuteSound && transmute.transmuteSound.name == "transmute" && !transmute.shootSound, "Transmute shows its 256 px gear icon and plays the transmute sound");
            Expect(transmute.shotOverlay && transmute.shotOverlay.texture.name == "sphere-transmute-neutral-v1" && Mathf.Max(transmute.shotOverlay.texture.width, transmute.shotOverlay.texture.height) <= 256 &&
                Vector2.Distance(transmute.shotOverlay.pivot / transmute.shotOverlay.rect.size, TransmuteRingCentre) < .01f && !transmute.overlayFacesHeading,
                "Transmute draws its ring upright, centred on the sphere");
            var ringMaterial = transmute.shotOverlayMaterial;
            Expect(ringMaterial && ringMaterial.shader.name == "EcoSphere/Channel Gradient" && ringMaterial.GetTexture("_ChannelMask") is Texture2D channels && channels.name == "sphere-transmute-channel-mask-v1" &&
                Mathf.Max(channels.width, channels.height) <= 256 && ringMaterial.GetFloat("_TurnsPerSecond") > 0, "its ring's channels carry the gradient, turning clockwise");
            foreach (int source in TransmuteAwardedBy) Expect(SphereCatalog.Current.Get(source).powerup == transmute, SphereCatalog.Current.Get(source).displayName + " awards Transmute");
            var magnetic = catalog.Get("magnetic-shot");
            Expect(magnetic && magnetic.category == PowerupCategory.Gear && magnetic.ActsWhenUsed && magnetic.activeTurns == MagneticRounds && magnetic.PullsToOwnType &&
                Mathf.Approximately(magnetic.ownTypePull, MagneticPull) && Mathf.Approximately(magnetic.ownTypePullRange, MagneticPullRange) &&
                !magnetic.stacks && !magnetic.ShrinksShot && !magnetic.TransmutesTarget && !magnetic.ChangesElements && !magnetic.HasEventEffect && !magnetic.ammo &&
                string.IsNullOrEmpty(magnetic.confirmPrompt), "the Magnetic Shot is Gear lasting one shot when clicked, pulled toward its own type as Gravity pulls");
            Expect(magnetic.icon && magnetic.icon.texture.name == "magnetic-shot-gear-v1" && Mathf.Max(magnetic.icon.texture.width, magnetic.icon.texture.height) <= 256 &&
                magnetic.activeLoop && magnetic.activeLoop.name == "powerup-hum" && magnetic.GathersMotes, "the Magnetic Shot shows its 256 px gear icon, gathers its dots and hums");
            foreach (int source in MagneticAwardedBy) Expect(SphereCatalog.Current.Get(source).powerup == magnetic, SphereCatalog.Current.Get(source).displayName + " awards the Magnetic Shot");
            foreach (var (id, name, icon, factor, glow, _, awardedBy, sound) in ElementPowerups)
            {
                var shot = catalog.Get(id);
                Expect(shot && shot.resolveSound && AssetDatabase.GetAssetPath(shot.resolveSound) == sound, name + " plays " + sound + " in place of the match sound");
                Expect(shot && shot.category == PowerupCategory.Gear && shot.ActsWhenUsed && shot.activeTurns == ElementShotRounds && Mathf.Approximately(shot.elementFactor, factor) &&
                    !shot.stacks && !shot.ShrinksShot && !shot.TransmutesTarget && !shot.RaisesTargeting && !shot.HasEventEffect && !shot.ammo && string.IsNullOrEmpty(shot.confirmPrompt),
                    name + " is Gear lasting one shot when clicked, its elements times " + factor);
                Expect(shot.icon && shot.icon.texture.name == System.IO.Path.GetFileNameWithoutExtension(icon) && Mathf.Max(shot.icon.texture.width, shot.icon.texture.height) <= 256,
                    name + " shows its 256 px gear icon");
                Expect(shot.GlowsAmmo && ((Vector4)(shot.ammoGlowColor - glow)).magnitude < .01f && !shot.shotOverlay, name + " glows the loaded sphere in its colour");
                foreach (int source in awardedBy) Expect(SphereCatalog.Current.Get(source).powerup == shot, SphereCatalog.Current.Get(source).displayName + " awards " + name);
            }
            foreach (int source in WormholeAwardedBy) Expect(SphereCatalog.Current.Get(source).powerup == wormhole, SphereCatalog.Current.Get(source).displayName + " awards the Wormhole");
            var laser = catalog.Get("laser");
            var aliens = WorldCatalog.Current.Modifier("alien-infestation") as InfestationModifierDefinition;
            Expect(aliens && aliens.breakawayPowerup == laser && aliens.breakawayVoice && aliens.breakawayVoice.name == "xenosphere", "the alien breakaway (Xenosphere) awards the Laser");
            foreach (var sphere in SphereCatalog.Current.spheres)
                Expect(!sphere.powerup || catalog.powerups.Contains(sphere.powerup), sphere.displayName + "'s power-up must be in the catalog");
            // A power-up's displaced sphere goes back into the ammo line (AmmoRing.Push): chamber 0, the rest one place back.
            int drawn = 0; bool Draw(out int type) { type = 100 + drawn++; return true; }
            var ring = new AmmoRing(2); ring.Fill(Draw);   // chambers 100, 101
            ring.Push(7);
            Expect(ring.Chambers.Count == 2 && ring.Chambers[0] == 7 && ring.Chambers[1] == 100 && ring.Line.Count == 3 && ring.Line[2] == 101, "a pushed sphere takes chamber 0 and the rest move back");
            Expect(ring.TryAdvance(Draw, out int next) && next == 7 && drawn == 2 && ring.Chambers[0] == 100 && ring.Chambers[1] == 101, "it loads next, and the waiting sphere comes forward without drawing new ammo");
            Expect(ring.TryAdvance(Draw, out next) && next == 100 && drawn == 3, "then the line draws again");
            ring.Push(8);
            Expect(ring.Rotate(5) == 8 && ring.Line[0] == 101 && ring.Line[1] == 5 && ring.Line[2] == 102, "a ring turn puts the cannon's sphere in the last chamber, ahead of the one waiting");
            var bare = new AmmoRing(0); drawn = 0; bare.Push(9);
            Expect(bare.TryAdvance(Draw, out next) && next == 9 && drawn == 0 && bare.TryAdvance(Draw, out next) && next == 100, "without chambers the displaced sphere still loads next");
            // The award follows the voiced sphere that scored most; nothing below the voice minimum.
            int minimum = LevelAudio.SphereVoiceMinimumPoints;
            Expect(LevelAudio.TopVoicedSphere(new Dictionary<int, int> { { SphereIds.Fire, minimum * 2 }, { SphereIds.Water, minimum } }) == SphereIds.Fire, "the top voiced sphere decides the power-up");
            Expect(LevelAudio.TopVoicedSphere(new Dictionary<int, int> { { SphereIds.Fire, minimum - 1 } }) == -1, "below the voice minimum, no power-up");
            Debug.Log("ECOSPHERE_POWERUP_DATA_PASSED: 1 starting slot, +1 each from Tools + Tools and Technology + Technology (any order, up to 3); +1 ammo chamber each from Civilization + Civilization and Industry + Tools; Laser from the alien breakaway; top voiced sphere decides");
        }
        // Run with -powerupSmoke (DEV mode).
        public static void Smoke() { WorldCatalogTools.Configure(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SystemSceneTools.ScenePath); EditorApplication.isPlaying = true; }
    }
}
