# World and level modifiers

The design list of every modifier, collected before deciding how each one unlocks, how often it appears and what it does. Names are working names and may change.

The planned order of work:
1. Finish this list (in progress).
2. Decide how each modifier is unlocked and its chance of appearing, including conditions that change those chances.
3. Build each modifier's effects and rules.

## Two kinds

- **System modifiers** apply to a whole system. They can change the chance of level modifiers on that system's levels.
- **Level modifiers** apply to one level (world) and appear on that world's System badge and setup screen.

**At most 3 level modifiers per world** (`WorldCatalog.maximumModifiersPerWorld`). `WorldModifierRules.Apply` enforces it after exclusions and Starfall's drops: a world that rolled more keeps the first ones in roll order, and a guaranteed modifier is placed first so it is never the one dropped. Authored worlds with more are refused by `WorldCatalog.Validate`. Checked in `WorldCatalogTools.Validate` (400 systems with every anomaly unlocked, the rule itself, an over-full authored world).

## The list

| Modifier | Kind | Placement and constraints | Unlock (so far) | Icon | Status |
| --- | --- | --- | --- | --- | --- |
| Black Hole | System | A system with a black hole in place of its sun: 20% of new systems once unlocked (never System 1). Star-only modifiers (Eclipse, Close/Far From the Sun) never appear there. Changing the chances of other level modifiers is still to come. | Black Hole anomaly: Gravity + Gravity (Gravity must hold the majority, the shared self-pair rule) | discovery image `Art/Anomalies/black-hole-sprite-v1.png`; no modifier icon yet | Built (unlock and spawning) |
| Neutron Star | System | A system with a small, spinning neutron star in place of its sun (halo, sweeping beams, random pulses): 15% of new systems once unlocked (never System 1), after the Black Hole's roll. Star-only modifiers never appear there. | Neutron Star anomaly: Gravity + Starlight, or Plasma + Gravity | discovery image `Art/Anomalies/neutron-star-discovery-v1.png` | Built (unlock and spawning) |
| Alien Infestation | Level | Aliens infest some spheres; attaching beside an alien removes it. A 15% chance on each new procedural world once Alien Life is discovered (no fixed slot). | Alien Life anomaly: Life + Void | `alien-infestation-v3` | Built, unlockable |
| Alien Hive | Level | Starts with 3-5 aliens, and an egg replaces the core. Each shot opens it further: closed, open (red eyes blink inside), wide open with an alien on it; the next shot the alien leaps onto a random sphere and the egg closes. A shot that settles beside the core closes the egg and knocks off a waiting alien. 15% per new world once unlocked. | Alien Egg anomaly: Reptile + Void (discovery image `Art/Anomalies/alien-egg-v1.png`) | `alien-hive-v1` | Built |
| Dark Matter | Level | No targeting line on this world (the targeting level drops from 1 to 0). 15% per new world once unlocked. | Dark Matter anomaly: Void + Void (needs a Void majority; discovery image `Art/Anomalies/dark-matter-discovery-v1.png`) | `dark-matter-v1` | Built |
| Eclipse | Level | From the second shot, every other shot is blind: the board and background fade to black, the sun shows only its corona and the planet takes its night look; the cannon, ammo, chamber, aim line and UI stay visible. Light returns once the blind shot resolves. `eclipse.mp3` plays as the screen starts to fade. 15% per new world once unlocked, only in systems whose sun is a star (any color; never a Black Hole or other non-star sun). | Eclipse anomaly: Sunlight + Moon | `eclipse-v4` | Built |
| Close to the Sun | Level | The two levels nearest the sun (slots 0–1, bottom of the System screen), filled from the nearest: 35% on the nearest, and the second only if the nearest has it (about 12%). Heats up 1.5× as easily and cools 0.6× as easily. Star systems only. | Natural (no anomaly, for now) | `close-to-sun-v1` | Built |
| Far From the Sun | Level | The two levels farthest from the sun (the last two slots, top of the System screen), filled from the farthest: 35% on the farthest, and the next only if the farthest has it (about 12%). Cools 1.5× as easily and heats 0.6× as easily. Star systems only. | Natural (no anomaly, for now) | `far-from-sun-v2` | Built |
| Continuous Rotation | Level | The cluster turns slowly and steadily throughout play instead of once per round. Stasis stops it; a Time Warp spins it 3/4 of a turn backwards. 6% per new world once unlocked. Never on the same world as Frozen Cluster (`excludes`); needs the cluster, so never with Starfall. | Continuous Rotation anomaly: Wind + Wind (discovery image `Art/Anomalies/continuous-rotation-discovery-v1.png`) | `continuous-rotation-v1` | Built |
| Depletion (formerly Limited Shots) | Level | A set number of shots, counted on the cannon. Every sphere that breaks away (a snowball too) gives one back, to the reload sound. Running out before the world is complete loses it. Starting shots follow the board's size and the world's other modifiers. 15% per new world once unlocked (×2 in Dyson systems). | Depletion anomaly: Oil + Oil (discovery image `Art/Anomalies/depletion-discovery-v1.png`) | `depletion-v1` | Built |
| Fertile (working name) | Level | A candidate a sun's color could apply; details undecided. | Undecided | none yet | Idea |
| Magic (working name) | Level | A candidate a sun's color could apply; details undecided. | Undecided | none yet | Idea |
| Smog | Level | 6-9 spheres start hidden under churning smog. A shot settling beside a covered sphere clears it; covered spheres still match. A shot that makes no match and clears no smog spreads one cloud to a neighboring sphere. 15% per new world once unlocked. | Smog anomaly: Industry + Industry or Mining + Coal (discovery image `Art/Anomalies/smog-discovery-v1.png`) | `smog-v1` | Built |
| Starfall | Level | Rows of spheres hang from a ceiling in place of the rotating cluster: 5 rows on screen and 4 waiting. Every 5 shots a waiting row falls in at the top and everything moves down a row; with none left the ceiling itself descends. Clearing the screen brings every waiting row down at once. A sphere crossing the fail line above the cannon ends the level. 20% per new world once unlocked. Never with Continuous Rotation or Alien Hive (they need the cluster). | Starfall anomaly: Meteor + Constellation (discovery image `Art/Anomalies/starfall-discovery-v1.png`) | `starfall-v1` | Built |
| Chaos | Level | After every shot resolves, the spheres held by the core (or Starfall's ceiling) shuffle into each other's places: the same types and amounts in the same cells. Aliens and smog ride their spheres; a freed sphere floating alone stays put; a natural sphere never lands touching the core. Spheres the shuffle brings together don't match until a shot joins them. 15% per new world once unlocked. | Chaos anomaly: Magic + Void (discovery image `Art/Anomalies/chaos-discovery-v1.png`) | `chaos-v1` | Built |
| Frozen Cluster (Stationary) | Level | The cluster never turns between shots. Needs the cluster, so Starfall worlds drop it; never on the same world as Continuous Rotation. Plays alongside every other modifier. 15% per new world once unlocked. | Frozen Cluster anomaly: Glacier + Glacier (discovery image `Art/Anomalies/frozen-cluster-discovery-v1.png`) | `static-cluster-v1` | Built |
| Ice Age | Level | After every shot that makes no match, one sphere frosts over or, more likely once there is frost, a frosted sphere freezes into a snowball. Snowballs never match, give no points or elements, and break when shot through or broken away. Never Close to the Sun; ×1.5 Far From the Sun; 15% elsewhere once unlocked. | Ice Age anomaly: Glacier + Time (discovery image `Art/Anomalies/ice-age-discovery-v1.png`) | `ice-age-v1` | Built |
| Defense Grid | Level | An indestructible drone patrols between the cannon and the cluster, moving erratically and now and then spinning. Every shot bounces off it, and it stops beams. In an Eclipse its eye glows red. 15% per new world once unlocked (×2 in Dyson systems). | Defense Grid anomaly: Robot + Robot (discovery image `Art/Anomalies/defense-grid-discovery-v1.png`) | `defense-grid-v1` | Built |
| Dyson Sphere | System | A structure around a random-colored star in 20% of new star systems once unlocked (never System 1, never all three Galaxy paths). Civilization and Technology yield ×1.25 and Sunlight ×0.75 in its levels; Close to the Sun, Far From the Sun and Eclipse never appear; Depletion, Defense Grid and Smog are more likely (×2) once each is unlocked. See Sun.md, Dyson Sphere. | Dyson Sphere anomaly: UFO + Sunlight (discovery image `Art/Anomalies/dyson-sphere-discovery-v1.png`) | none yet | Built |
| Bloom | Level | Every 5 shots the core blooms: six petals grow out of it, pushing each sixth of the cluster one cell outward, and six new spheres of the types in play grow beside the core without matching. Needs the cluster; never with Ice Age or Alien Hive. 15% per new world once unlocked. | Bloom anomaly: Forest + Forest (discovery image `Art/Anomalies/bloom-discovery-v1.png`) | `bloom-v1` | Built |
| Supernova | Level | The core is unstable: every shot with no match shakes it harder, cracks it further and rumbles; the fifth explodes it, flinging the cluster off the screen, and the level is lost. 8% per new world once unlocked; twice as likely around a Neutron Star; never around a Black Hole or a Dyson Sphere; never with Alien Hive or Starfall. | Supernova anomaly: Sunlight + Time (discovery image `Art/Anomalies/supernova-discovery-v1.png`) | `supernova-v1` | Built |
| Singularity | Level | The core pulls the cluster inward: after every shot, each sphere beside an empty cell one ring closer to the core slides into it, nearest first and one at a time, to the singularity sound. Nothing is cut loose and nothing matches by moving. 10% per new world once unlocked; ×2 around a Black Hole or a Neutron Star; ×0.5 around a red or yellow star; never in a Dyson system; never on Starfall. | Singularity anomaly: Gravity + Sunlight (discovery image `Art/Anomalies/singularity-discovery-v1.png`) | `singularity-v1` | Built |

## Rules collected so far

- **Anomalies** are unlocked like sphere recipes, from an element pair (or any of several: `PairUnlockDefinition.alsoUnlockedBy`, used by Smog). A discovery shows on Results after any sphere unlocks, with the anomaly-detected voice and its own text and image. Once unlocked, its modifier has a chance of appearing in future systems.
- **Mutually exclusive:** a modifier lists the ones it never shares a world with (`WorldModifierDefinition.excludes`; listing it on either side is enough). When a world rolls both, the one rolled later is dropped. So far: Frozen Cluster and Continuous Rotation; Bloom with Ice Age and with Alien Hive.
- **Positional:** Close to the Sun is limited to the two levels nearest the sun, and Far From the Sun to the two farthest.
- **Star systems only:** Eclipse, Close to the Sun and Far From the Sun need a sun that is a star (any color). They never appear around a Black Hole or any other sun type with Is Star off.
- **System-level influence:** a sun type's Often, Rarely and Never lists (and a structure's) change the chances of level modifiers on its worlds (`WorldGeneration.SystemAllows` / `SystemChanceScale`). So far: Supernova is Often around a Neutron Star and Never around a Black Hole or a Dyson Sphere; Singularity is Often around a Black Hole or a Neutron Star, Rarely around a red or yellow star, and Never around a Dyson Sphere.
- **Sun color:** some systems get a randomly colored sun, and a sun's color can give its levels a chance of further level modifiers (e.g. Fertile, Magic). Like the Black Hole, the sun acts as a system-level source of modifier chances. The groundwork exists: `WorldCatalog.sunTypes` holds sun types (currently Yellow Star and Black Hole), and each system stores a `sunTypeId`. A sun type can be unlocked by an anomaly (`unlockedBy`) with a chance per new system (`systemChance`) from a first system (`minimumSystem`); `WorldGeneration.ChooseSun` rolls them on the system's own stream before any modifier is placed. The Black Hole uses this; colored suns can too.
- **Layout modifiers:** a modifier that replaces the cluster with its own board (`WorldModifierDefinition.BoardSpheres` > 0, Starfall) drops every modifier marked `requiresCluster` (Continuous Rotation, Alien Hive) from the same world, and sets the world's starting sphere count (`WorldRules.startingSpheres`, used for par). `WorldModifierRules.Apply` does this as each procedural world is generated, after dropping excluded modifiers.
- **Rule changes:** a modifier can change its world's rules (`WorldModifierDefinition.ApplyRules`, also run by `WorldModifierRules.Apply`). Levels read the rules: Frozen Cluster sets the turn (`rotationDegrees`) to 0, and a level with no turn plays Frozen Cluster's attempted turn instead of rotating.
- **Chance depends on other modifiers:** a modifier can scale its chance by modifiers already on the same world (`WorldModifierDefinition.chanceWith`: a modifier and a multiplier; 0 means never together). Such a modifier rolls after all the others (`RollsAfterOthers`), on its own stream (`RollStream`: its id hashed with the world seed), so adding it doesn't reshuffle the rolls of the rest. So far: Ice Age (Close to the Sun ×0, Far From the Sun ×1.5).
- **Shot blockers:** things that aren't on the board but stop shots (a Defense Grid drone) are circles (`ShotBlocker`) passed to the shared shot sweep (`ProjectileSimulation.Sweep` and `Trace`). The live shot bounces off them like a wall, the aim guide bounces off them too, and beams stop at them (`BeamBlockers`, used by the Laser; the Plasma Beam should use it too).
- **Placeholders:** a modifier with no gameplay yet (`WorldModifierDefinition.HasGameplay` false) is never placed or shown (see Worlds.md, Placeholder modifiers).

## Open questions

- Which sun colors exist, how often a system gets one, and which modifiers each color can apply.
- More modifiers are expected; this list is a starting point.

- Which level modifiers a Black Hole system makes more or less likely, and by how much.
- How Close/Far From the Sun are unlocked.
- Depletion's starting shots: tune `shotsPerSphere` and the `shotsWith` scales from play (see Depletion, Tuning).

## Alien Infestation (done)

- **Anomaly:** Alien Life (`Data/Worlds/Anomalies/alien.asset`), discovered when Life and Void lead a completed world.
- **Discovery text** (Results, with `alien-standalone-v1`): "Something has crawled out of the void. Alien life now lurks among the stars, and some worlds you discover may be infested."
- **Setup screen text:** "Aliens have infested some spheres. An infested sphere can't be matched until you knock its alien off by attaching a sphere beside it."
- **Chance:** 15% per new procedural world after the discovery. With four to six worlds per system, roughly every other system has one infested world. Predefined (Genesis) worlds never get it.

## Alien Hive (done, unhooked)

**Unhooked 2026-12-18 (revised catalog):** the Alien Hive will be the first tier of the planned boss levels. Its assets and gameplay are kept, but it sits in `WorldCatalog.reservedModifiers` (never rolled; `Modifier("alien-hive")` still finds it, so a world or check that names it still plays it), and the Alien Egg anomaly is no longer listed, so Reptile + Void unlocks nothing. Its exclusions (Bloom, Supernova) and Depletion's shot scale stay for when it returns.

- **Anomaly:** Alien Egg, discovered when Reptile and Void lead a completed world, shown with `alien-egg-v1`.
- **Discovery text:** "You've discovered an alien egg. These creatures are breeding, and some worlds you discover may contain a hive."
- **Modifier text:** "An alien hive has replaced this world's core. Its egg opens a little with each shot, then hatches an alien onto the cluster. Land a sphere beside the egg to close it and knock off any alien waiting on it."
- **Aliens:** the Alien Infestation species (art, animation, sounds and knock-off rules), 3-5 at the start instead of 8-12. A world with both modifiers uses the infestation's count.
- **Egg cycle (per turn, after the shot resolves):** closed (`alien-egg-top-v1`), open (`alien-egg-top-open-v1`, two red eyes inside that blink every few seconds), wide open (`alien-egg-top-wide-open-v1`, an alien waiting on it), then the alien leaps onto a random uninfested sphere and the egg closes. With no sphere to land on, the alien leaves.
- **Sounds:** `egg-hatch` each time the egg changes stage (including being struck shut); `alien-crawl` when the hatched alien moves onto a sphere beside the egg (it crawls, without a hop); `alien-leap` when it leaps to a sphere farther away.
- **Hitting the core:** a shot that settles beside the core strikes the egg. It closes at once, a waiting alien is knocked off (alien hit sound), and the egg doesn't advance at the end of that turn.
- **Chance:** 15% per new procedural world after the discovery.

## Smog (done)

- **Anomaly:** Smog, discovered when Industry + Industry or Mining + Coal lead a completed world.
- **Modifier text:** "Smog hides some spheres. Land a sphere beside a covered one to clear it; covered spheres still match. A shot that makes no match and clears no smog lets the smog spread to a neighboring sphere."
- **Start:** 6-9 spheres covered (`SmogModifierDefinition.minimumCovered/maximumCovered`), seeded by the world. Never the core, an infested sphere or a natural sphere.
- **Clearing:** a shot that settles beside a covered sphere clears it, the same "beside" rule that knocks off aliens.
- **Matching:** covered spheres match normally (a blind guess). A covered sphere leaving the board for any reason (match, breakaway, erosion, a broken deflector) loses its smog as it goes.
- **Spreading (after the shot resolves):** if the shot made no match **and cleared no smog**, one random cloud that has an uncovered neighbor spreads to one random such neighbor (never the core or an infested sphere). The "cleared no smog" exception is an addition to the blueprint's rule. `SmogRules` holds these rules.
- **Look (`SmogCover`):**
  - each covered sphere carries 4-5 `Art/Effects/smog-cloud-v1.png` clouds over a dense soft disc of smog;
  - each cloud is offset from the centre, randomly turned, and drifts slowly back and forth on its own heading with a slight sway, so the cover churns;
  - the sphere's own surface, icon and glows are hidden while it's covered, so its type can't be seen (an alien on it stays visible);
  - smog that spreads thickens over 0.6s before the sphere disappears;
  - when cleared, the sphere shows again and each cloud bursts outward in its own direction, swelling slightly and fading in 0.35s.
- **Sound:** `Audio/smog.mp3` (`spreadSound`) plays as smog spreads to a neighboring sphere.
- **Dyson Sphere systems** often have Smog (×2 chance), once it's unlocked.
- **Chance:** 15% per new procedural world after the discovery.
- **Tests:**
  - `SmogTools.Validate` checks the data, the 256px art, the Dyson often list and the rules on a small board;
  - `SmogTools.Smoke -smogSmoke` plays a Smog level with real pointer shots: covered spheres hidden under 4-5 drifting clouds, a no-match shot spreading one cloud with the smog sound, a shot beside a cloud bursting it and stopping that shot's spread, and covered spheres matching. Renders: `Logs/Smog-level.png`, `Logs/Smog-burst.png`.

## Starfall (done)

- **Anomaly:** Starfall, discovered when Meteor + Constellation lead a completed world.
- **Modifier text:** "Stars are falling on this world. Rows of spheres hang from the sky and descend every few shots, with more rows waiting above. Clear the screen to bring the rest down at once. Don't let any sphere reach the bottom line."
- **Board (`StarfallLayout`):** 10 columns (as many as fit the playfield) × 9 rows, filled with the world's procedural clustering: 5 rows on screen (`visibleRows`) and 4 waiting above (`waitingRows`). There is no core and no rotation; the ceiling row anchors the board (`BoardRules.Anchor`), so anything cut off from it breaks away. Natural spheres take seeded cells among the visible rows.
- **Ceiling:** a gold line at the top. A shot that reaches it settles in the nearest free cell of the ceiling row. The countdown dots on it show the shots left before the next descent.
- **Descent:** every 5 shots (`shotsPerDescent`, counting shots that are lost), the lowest waiting row streaks in from above as falling stars with short trails, and everything moves down one row. Once no rows wait, the ceiling comes down with the rows. A round passed without a shot (Orbit) descends at once and starts the countdown over (`descendsOnPassedRound`).
- **Sound:** `Audio/starfall.mp3` (`descendSound`) plays each time everything moves down a row: as a waiting row falls in, and as the ceiling itself descends once none are left. Clearing the screen plays it once per row that comes down.
- **Clear screen:** when no spheres are left on screen but rows still wait, every waiting row comes down at once and the countdown starts over. The level is complete only when the screen is clear and nothing waits.
- **Failing:** a sphere whose bottom crosses the fail line (`failLine`, just above the cannon) ends the level.
- **Scoring:** par uses all 90 spheres (`WorldRules.StartingCells`).
- **Wall spheres:** the cell past a wall is off the board, so a shot that strikes a wall sphere on its wall side slides around that sphere into the free cell under it (`AttachSlideDegrees`: the struck sphere only blocks cells on its far side) instead of finding no cell and bouncing back down. `StarfallTools.Smoke` fires straight and banked shots at both wall ends.
- **Exclusions:** Continuous Rotation and Alien Hive need the cluster (`requiresCluster`) and never appear with Starfall. Frozen Cluster and Bloom are also `requiresCluster`.
- **Tuning:** rows, the descent rate, ceiling and fail-line heights, and the arrival timing and colors are fields on `StarfallModifierDefinition` (`Data/Worlds/Modifiers/starfall.asset`).
- **Chance:** 20% per new procedural world after the discovery.
- **Tests:**
  - `StarfallTools.Validate` checks the data, the rows, the anchoring, the `requiresCluster` flags, and that `WorldModifierRules` drops the hive and sets par;
  - `StarfallTools.Smoke -starfallSmoke` plays a Starfall level with real pointer shots: the countdown and a descent with falling-star arrivals and its sound, a real click on an Orbit bringing a row down at once without a shot and resetting the countdown, a shot sticking to the ceiling, a shot attaching to a sphere over the hidden core's spot, a breakaway that clears the screen and brings every waiting row down, and the ceiling descending until a sphere crosses the fail line. Renders: `Logs/Starfall-level.png`, `Logs/Starfall-arrival.png`, `Logs/Starfall-failed.png`.

## Chaos (done)

- **Anomaly:** Chaos, discovered when Magic + Void lead a completed world.
- **Modifier text:** "Chaos grips this world. After every shot, the spheres shuffle into new places. Spheres the shuffle brings together don't match until a shot joins them."
- **Turn order:** the shot resolves (matches, breakaways, smog), then the shuffle, then the cluster's rotation (or Starfall's descent), then Eclipse.
- **The shuffle (`ChaosRules`):** every sphere held by the board's anchor swaps into a random one of the same cells, so the cluster's shape never changes and nothing breaks away. The core stays put, and so does a freed sphere floating alone (e.g. a Moon) with anything hanging on it. Lost shots count too.
- **What travels with a sphere:** its type, its alien, its smog cover and any deflector damage (`BoardRules.MoveSpheres` and `RemapSphereObjects`, shared with Bloom). A natural sphere still in place keeps counting as natural wherever it lands (the shared natural-cell map that Starfall also uses).
- **Natural spheres stay off the core:** a natural sphere never lands touching the core, where it could never break away (`NaturalOccurrence.TouchesCore`, the same rule natural placement uses). If the shuffle would put it there, it trades landing cells with a non-natural sphere bound for a cell clear of the core.
- **No matches:** spheres the shuffle brings together don't match; only a shot settling beside them does.
- **Look:** each sphere flies to its new cell along a slight sideways arc with a short violet trail. Each leaves after its own small delay (up to 0.15s) and they all land together.
- **Sound and timing:** `Audio/chaos.mp3` (`shuffleSound`) plays as the shuffle starts, and the shuffle lasts exactly as long as the sound (`ChaosModifierDefinition.ShuffleDuration`); swapping the sound changes the timing with it. Without a sound it lasts `shuffleSeconds`.
- **Tuning:** `shotsPerShuffle` (1 = every shot), the stagger, arc and trail color are fields on `ChaosModifierDefinition` (`Data/Worlds/Modifiers/chaos.asset`).
- **Works with** every other modifier, Starfall included.
- **Chance:** 15% per new procedural world after the discovery.
- **Tests:**
  - `ChaosTools.Validate` checks the data, the 256px icon, and the shuffle on a small board: the same types and amounts, the alien and smog riding their spheres, a floating Moon left alone, and a natural sphere never landing next to the core over 60 seeds (which it would without the rule) while still moving;
  - `ChaosTools.Smoke -chaosSmoke` fires a real pointer shot on a Chaos level and checks that the board shuffled once to the chaos sound and lasted as long as it, every model moved with its own type and alien, and the floating Moon stayed. Then a natural sphere rides eight shuffles, still tracked as natural, never landing next to the core and still moving. Renders: `Logs/Chaos-shuffle.png`, `Logs/Chaos-after.png`.

## Frozen Cluster (done)

- **Anomaly:** Frozen Cluster, discovered when Glacier + Glacier lead a completed world. The catalog blueprint calls the modifier the Stationary Cluster.
- **Modifier text:** "Ice has locked this world in place. The cluster doesn't turn between shots."
- **Effect:** the world's turn (`rotationDegrees`) is 0 (`FrozenClusterModifierDefinition.ApplyRules`), so the cluster stays where it is all level.
- **Attempted turn:** where the cluster would rotate after a shot, it tries to instead (`EcoSphereFrozenCluster`). It strains about 4° in its usual direction with a growing tremble, then snaps back with a small damped wobble to exactly where it was, and the status reads "CLUSTER FROZEN". This is for mood and as a reminder of the world's condition. `Audio/stationary-rotate.mp3` (`strainSound`) plays during it, and the attempt lasts exactly as long as the sound. The strain, its direction, the strain/snap split and the tremble are fields on `FrozenClusterModifierDefinition` (`Data/Worlds/Modifiers/frozen-cluster.asset`).
- **Compatibility:**
  - Starfall: never together. Frozen Cluster needs the cluster (`requiresCluster`), and Starfall's rows never turn anyway;
  - Continuous Rotation: never together (`excludes`); the one rolled first stays;
  - every other modifier (Alien Infestation, Alien Hive, Dark Matter, Eclipse, Close to / Far From the Sun, Smog, Chaos) plays alongside it. Chaos still shuffles, then the cluster tries to turn.
- **Icon:** `static-cluster-v1`.
- **Chance:** 15% per new procedural world after the discovery.
- **Tests:**
  - `FrozenClusterTools.Validate` checks the data and icon, that a Frozen Cluster world has no turn while others keep theirs, the Continuous Rotation exclusion both ways round, and every other playable modifier: Starfall drops Frozen Cluster, the rest keep it;
  - `FrozenClusterTools.Smoke -frozenSmoke` opens a Frozen Cluster level through setup, checks that it reads no turn from its world's rules, and fires a real pointer shot: the cluster tries to turn (most of its strain, never past it) to the stationary-rotate sound, lasts as long as the sound, and snaps back to exactly where it was. Renders: `Logs/Frozen-cluster-strain.png`, `Logs/Frozen-cluster.png`.

## Continuous Rotation (done)

`ContinuousRotationModifierDefinition` (`Data/Worlds/Modifiers/continuous-rotation.asset`, seeded by `ContinuousRotationTools`) and `EcoSphereContinuousRotation` in play.

- **Anomaly:** Continuous Rotation, discovered when Wind + Wind lead a completed world (no sphere recipe uses the pair). Text: "The winds have risen and will not settle. From now on, some worlds you discover may never stop turning."
- **Modifier text:** "This world's cluster never stops turning. It rotates slowly and steadily, even while you aim."
- **Effect:** the world's per-round turn (`rotationDegrees`) is 0 (`ApplyRules`). In its place the cluster turns every frame at `degreesPerSecond` (8, in the usual turn's direction), while you aim and while shots fly. A sphere the turn swings into an edge or the cannon loses the level, as after a turn (`CheckGameOver`, while the cannon waits for a shot). The spin waits while the game is paused (a confirmation popup), while a natural sphere is being shown, and once the level is over.
- **Stasis:** the cluster stops for as long as Stasis lasts (`LevelFrozen`), and turns on from there when it ends.
- **Orbit:** a round passed without a shot (`roundWithoutShot`, set by `PassRoundWithoutShot`) speeds the spin up in place of the turn it would take (`PassedRoundSpin`): over `passedRoundSeconds` (1) it eases up to `passedRoundSpeedup` (8) times its rate and back down, about 44° in all, then the round checks the edges as usual. Under Stasis the round is held, so nothing speeds up.
- **Time Warp:** while the shot rewinds, the cluster spins backwards `rewindTurns` (3/4) of a turn from where it was, easing in and out over the rewind, and turns on from there (the restored board takes that angle rather than the one it had when the shot was fired). The shot recording also films the cluster, so each of its spheres' filmed poses is turned from the cluster's angle then to its angle in the spin (`SpinRewoundPose`): on screen the spheres sweep the full 270° and end exactly in their cells.
- **Compatibility:** never with Frozen Cluster (`excludes`; the one rolled first stays) or Starfall (`requiresCluster`). Everything else plays alongside it.
- **Placement:** locked until its anomaly is discovered (`unlockedBy`), then 6% per new procedural world. It rolls in the main modifier stream, where its placeholder always took a roll, so becoming playable reshuffles no other world's modifiers.
- **Icon:** `continuous-rotation-v1`.
- **Tests:**
  - `ContinuousRotationTools.Validate` checks the data, art and Wind + Wind anomaly, that its worlds have no per-round turn, and, through real generation outside DEV mode, that no world gets it before the anomaly, a few do after, and none with Frozen Cluster or Starfall;
  - `ContinuousRotationTools.Smoke -continuousRotationSmoke` opens a Continuous Rotation level through setup with a Time Warp and a Stasis. It checks the steady turn at its rate (`Logs/ContinuousRotation.png`); that a real shot lands while it turns, with no per-round turn added; that the cluster waits while the Time Warp asks, then spins 3/4 of a turn backwards over the rewind, the outermost sphere sweeping the full 270° on screen and ending in its cell (`Logs/ContinuousRotation-rewind.png`), and turns on; that Stasis holds it still through the shots it lasts and it turns again after; that a real click on an Orbit speeds the turn up for its second (peak 8×, the extra turn within 25% of expected) and it settles back to its rate; and that a lone sphere the turn swings into an edge loses the level, after which the cluster stops.

## Defense Grid (done)

- **Anomaly:** Defense Grid, discovered when Robot + Robot lead a completed world.
- **Modifier text:** "A defense drone patrols between your cannon and the cluster. It can't be destroyed, and every shot that hits it bounces off. Time your shots."
- **Drone:** `Art/Creatures/defense-drone-v1.png`, drawn 2.4 sphere diameters wide (`DefenseDrone`; settings on `DefenseGridModifierDefinition`, `Data/Worlds/Modifiers/defense-grid.asset`). One drone per level (`drones`).
- **Patrol area:** clear of the side walls, no lower than `lowestY` (above the cannon), and kept `clusterGap` below the cluster's lowest sphere. The area shrinks as the cluster grows down, but never below `lowestY`.
- **Movement:** the drone moves a random distance (`moveDistance`) at a random speed (`moveSpeed`) in a random direction, easing in and out. Each move is shortened to stay in the area, and `Audio/drone-move.mp3` (`moveSound`) plays as it sets off. It then pauses for 0.1 to 2 seconds (`pauseSeconds`) and moves again.
- **Spins:** a pause starts with a rapid spin 25% of the time (`spinChance`): 2 to 4 full turns (`spinTurns`) in 0.45 to 0.85 seconds (`spinSeconds`), either way round, ending upright. `Audio/drone-spin.mp3` (`spinSound`) plays as it starts. The pause lasts at least as long as the spin.
- **Hits:** every shot bounces off the drone. Its body is three circles (the core and the two side pods, `hitCircles`), and they turn with it. A bounce counts as a ricochet and plays `Audio/drone-hit.mp3` (`hitSound`) instead of the ricochet sound. The drone is nudged `nudgeDistance` (0.16) directly away from the impact, then carries on.
- **Indestructible:** nothing removes the drone.
- **Beams:** a Laser beam stops at the drone (`BeamBlockers`). The Plasma Beam doesn't: a drone in its path is knocked well aside, to the hit sound: clear of the beam and `knockExtra` (0.75) sphere diameters farther, sliding over `knockSeconds` (0.5) while it spins `knockTurns` (1) full turn, silently and back to upright (`EcoSphereDefenseGrid.KnockDronesFromBeam`, `DefenseDrone.KnockAside`). The beam runs on. A knock plays out even under Stasis.
- **Aim guide:** the aim guide bounces off the drone, so it shows where a shot would go right now.
- **Eclipse:** the darkness hides the drone, but a soft red glow (`eclipseGlow`, `eclipseGlowSize`) sits on its eye, in front of the darkness, and fades in with it.
- **Chance:** 15% per new procedural world after the discovery. It is one of the Dyson Sphere's Often modifiers (×2 there).
- **Compatibility:** plays alongside every other modifier, Starfall included (the drone stays below the lowest row).
- **Icon:** `defense-grid-v1`.
- **Tests:**
  - `DefenseGridTools.Validate` checks the data, the 256px art, the sounds, the pause and spin ranges, that the hit circles fit the picture, that Dyson systems list it as Often, that every other playable modifier keeps it, and the shared blocker sweep: a straight shot bounces straight back, a shot beside it flies past, one inside but heading out isn't caught again, one heading in is, and the aim guide bounces;
  - `DefenseGridTools.Smoke -defenseSmoke` opens a Defense Grid + Eclipse level through setup. It watches the drone patrol (inside its area, between the cannon and the cluster, 0.1 to 2 second pauses, different speeds and directions, a move sound per move) and makes it spin (several turns in under a second to the spin sound, ending upright). It then fires a real pointer shot at it: the aim guide bounces off it, the shot bounces off to the hit sound and is lost, and the drone is nudged 0.16 away from the impact. It also checks that a laser beam stops at the drone, that in the Eclipse's darkness the red glow sits on its eye in front of the shade while the drone is hidden, and that it carries on patrolling. Last, it fires a real Plasma Beam at the held drone: the aim guide runs on through it, the beam hits it once to the hit sound without stopping, and the drone is knocked well clear of the beam's path, spinning silently with fewer turns than a patrol spin and ending upright (`Logs/Defense-grid-plasma-knock.png` mid-spin). Renders: `Logs/Defense-grid.png`, `Logs/Defense-grid-eclipse.png`, `Logs/Defense-grid-plasma.png`.

## Depletion (done)

- **Anomaly:** Depletion, discovered when Oil + Oil lead a completed world. Discovery text: "The wells are running dry. From now on, some worlds you discover may leave you only so many shots to spare." The modifier was planned as Limited Shots.
- **Modifier text:** "Resources are running low here. You have only so many shots, and every sphere you break away gives one back. Run out before the world is complete and it's lost."
- **Counter:** the shots left show on a display panel (`Art/Cannon/ammo-display-panel-v1.png`, `panel`) at the bottom centre of the cannon, on its stationary mount, so it stays put as the cannon aims. `Art/Cannon/ammo-display-panel-scanlines-v1.png` (`scanlines`) is drawn over the number to make it look digital. The panel, count and scanlines are drawn in that order, above the cannon's foreground. Settings on `DepletionModifierDefinition` (`Data/Worlds/Modifiers/depletion.asset`): `panelWidth`, `panelOffset` (from the cannon's centre line and the cradle's centre), `counterFontSize` and `counterColor`. At `lowShots` (5) or fewer the number turns red (`lowColor`) and pulses. The "+N" for shots given back rises beside the panel.
- **Spending:** every shot fired uses one, lost shots included. A power-up sphere (the Laser) never uses one; the sphere it displaced still does when it is fired.
- **Shots back:** each sphere that breaks away gives `shotsPerBreakaway` (1) back, whatever freed it: a shot, a lost shot's erosion, a laser, or a Bloom seam. Snowballs count. `Audio/reload.mp3` (`reloadSound`) plays once per breakaway, and a green "+N" rises beside the counter and fades. Every breakaway goes through one path (`BreakAway`), so anything a breakaway gives applies everywhere. A Brick's smash isn't a breakaway and gives nothing back. An Orbit power-up's round (see Powerups.md) spends no shot. A Resupply power-up gives 5 through the same counter and "+N" (`GiveShots`), to its own sound (see Powerups.md).
- **Running out:** once a turn has fully resolved (breakaways, rotation, Chaos, Bloom and the rest) with no shots left and the world not complete, the level is lost: "OUT OF SHOTS · NO REWARDS · R TO RESTART", and the Creation Failed popup offers Retry and Continue (see Prototype.md). A last shot whose breakaway gives shots back keeps the level going. Losing shares the edge loss's path (`FailLevel`).
- **Starting shots:** `shotsPerSphere` (0.6) for each sphere the board starts with (`WorldRules.StartingCells`), at least `minimumShots` (10), scaled by the other modifiers on the world (`shotsWith`). That gives 22 on a three-ring cluster and 54 on Starfall's 90 spheres. The first-guess scales: Alien Hive and Bloom ×1.5, Chaos and Ice Age ×1.2, Defense Grid and Alien Infestation ×1.15, Smog and Dark Matter ×1.1.
- **Tuning:** the DEV composition readout on every level, Depletion or not, ends with what Depletion would have given it: "Depletion off: 22 shots to start, 9 given back, 4 left after 27 shots". Playtest ordinary levels of each kind, then set `shotsPerSphere` and the `shotsWith` scales so a good run ends with a few shots to spare.
- **Compatibility:** plays alongside every other modifier, Starfall included. Dyson systems often have it (×2).
- **Icon:** `depletion-v1`.
- **Chance:** 15% per new procedural world after the discovery.
- **Tests:**
  - `DepletionTools.Validate` checks the data, the Oil + Oil anomaly, the 256px icon, display panel and scanlines, the reload sound, one shot back per sphere, that larger boards and slower modifiers start with more shots (plain, Starfall, Alien Hive), that every scale only adds shots, that every other playable modifier keeps it, and that Dyson systems list it as Often;
  - `DepletionTools.Smoke -depletionSmoke` opens a Depletion + Ice Age level through setup and fires real pointer shots. It checks that the counter starts at the world's budget, on its panel at the bottom centre of the cannon, with the count over the panel and the scanlines over the count, and that the panel stays put while the real mouse aims the cannon. A miss spends one shot with nothing back. A match that breaks away a snowball and a Water gives two back, with one reload sound and a rising "+2". A low count turns red. A last shot that breaks spheres away keeps the level going, and a last shot that doesn't loses it with "OUT OF SHOTS". The Creation Failed popup then appears centred with Retry and Continue, without pausing; a real click on Retry plays the level again, and lost again, Continue returns to the System screen. Renders: `Logs/Depletion-counter.png`, `Logs/Depletion-refill.png`, `Logs/Depletion-out.png`.

## Bloom (done)

- **Anomaly:** Bloom, discovered when Forest + Forest lead a completed world.
- **Modifier text:** "Life won't stop growing here. Every few shots the core blooms, pushing the cluster outward and growing new spheres around it."
- **When:** after every 5th shot (`shotsPerBloom`, lost shots included), once the shot has resolved and the cluster has turned (or tried to). The game-over check runs after it.
- **The push (`BloomRules`):** the board splits into six wedges, one per direction from the core. Each wedge moves one cell outward along its own direction, so every sphere goes exactly one ring out, ring 1 empties, and each wedge keeps its shape. Thin seams open between neighbouring wedges. Aliens, smog, frost and natural cells ride their spheres (`BoardRules.MoveSpheres`, `RemapSphereObjects`, shared with Chaos).
- **Petals:** six `Art/Effects/flower-petal-v1.png` petals (`petal`, `petalSize`), one per wedge, start behind the core and slide out to ring 1 while growing. Each petal moves its wedge's spheres with it. The first grows toward the top right (`firstPetalDegrees`), whichever way the cluster has turned, and the rest follow clockwise, one after another.
- **Sound and timing:** `Audio/blossom-grow.mp3` (`growSound`) plays as the first petal starts, and the last petal finishes as the sound ends (`BloomDuration`; without a sound, `bloomSeconds`). `petalGrowShare` sets how much of it one petal takes; the rest is the stagger between them.
- **New spheres:** six new spheres grow in ring 1 beneath the petals, each a random type among the ammo types still on the board (on the world's seeded stream). Growing never makes a match.
- **Seams:** a sphere held to the core only through a neighbour in the next wedge is cut off by the seam. It falls as a breakaway (scored as one, and giving Depletion's shots back), the way a laser frees spheres.
- **Falling petals:** all six then fall together like leaves: drifting down, swaying side to side and rocking with the sway, fading out before they reach the bottom (`fallSeconds`, `fallSpeed`, `swayDistance`, `swayRate`, `rockDegrees`, `fadeFrom`).
- **Losing:** spheres pushed into a wall or down to the cannon end the level, as for any sphere that reaches them.
- **Compatibility:** needs the cluster (`requiresCluster`), so Starfall worlds drop it. Never with Ice Age or Alien Hive (`excludes`). Plays alongside every other modifier.
- **Icon:** `bloom-v1`.
- **Chance:** 15% per new procedural world after the discovery.
- **Tests:**
  - `BloomTools.Validate` checks the data, the 256px art, that the bloom lasts as long as its sound, the compatibility list, the wedge split, a three-ring push (one ring out, no two spheres landing together, marks riding along, ring 1 empty, everything still held after the new ring), and the petal order whichever way the cluster has turned;
  - `BloomTools.Smoke -bloomSmoke` opens a Bloom level through setup with a two-ring cluster that leaves one sphere held only across a seam, then fires five real pointer shots. Nothing happens for four. After the fifth it checks: the sound plays once and the bloom lasts as long as it; the petals start at the top right and go clockwise on the stagger; every sphere moves out along its wedge with its model in place; the seam-held branch falls as a breakaway; ring 1 holds types that were in play; nothing else is loose; nothing matches. It then checks that the petals all fall and fade before the bottom and that the level carries on. Renders: `Logs/Bloom-growing.png`, `Logs/Bloom-falling.png`, `Logs/Bloom-after.png`.

## Supernova (done)

`SupernovaModifierDefinition` (`Data/Worlds/Modifiers/supernova.asset`, seeded by `SupernovaTools`) and `EcoSphereSupernova` in play.

- **Placement:** locked until the Supernova anomaly (Sunlight + Time, `unlockedBy`, the shared `WorldModifierDefinition.IsAvailableTo` rule) is discovered on Results with its `supernova-discovery-v1` image; then `proceduralChance` 0.08 per new world. It rolls on its own random stream once the other modifiers are settled (`ownRollStream`, shared with the `chanceWith` modifiers), so adding it didn't reshuffle any other modifier on new worlds. It needs the cluster's core (`requiresCluster`, so Starfall drops it) and excludes Alien Hive, whose egg replaces the core. The Neutron Star lists it as Often (×2), and the Black Hole and the Dyson Sphere list it as Never. `SupernovaTools` adds it to those lists once, when it is first seeded, and the lists are both the rule and what the sun info popups show.
- **Counting:** `Fire` marks whether the shot counts (`MarkSupernovaShot`; a power-up sphere never does, the same `IsPowerupAmmo` rule as Depletion). At the start of the round after the shot (`PassRound`, before the level's own turn and even under Stasis), a counted shot with no match raises `SupernovaStage`. An Orbit round (no shot) never counts.
- **Each stage (1-4):** the `rumble` clip plays; the core jolts (`shakePerStage` 0.04 radii per stage, easing out over `shakeSeconds` 0.9) and then keeps trembling (`tremblePerStage` 0.008 radii per stage); and `cracksPerStage` (2) new cracks appear.
- **Cracks (code, no art):** each crack starts near the centre or branches off an earlier one (`branchChance` 0.5), then zig-zags outward in `crackSegments` (6) steps turning up to `crackJag` (38°) towards the rim, ending inside the core's face. It is drawn as two tapered line renderers on the core: a dark edge and molten light inside. Every stage widens all cracks (`crackWidth` 0.08 + `crackWidthPerStage` 0.02 radii) and heats their light from orange (`crackGlowColor`) to near white (`crackHotColor`). The cracks come from the world seed and the stage, so Time Warp redraws them for the stage it restores (`CaptureSupernova`).
- **Explosion (stage 5, `unmatchedShotsToExplode`):** the Bomb's blast animation (`Data/Effects/explosion.asset`, without its own sound) at `explosionDiameters` (6) sphere diameters; the `supernova` clip (`explosionSound`) plays, and the Creation Failed voice follows it (`FailLevel` / `LevelAudio.AnnounceResult` take it as the lead clip, queued on the voice source ahead of the result); the core and its halo vanish; the level fails with `failMessage` (the usual Creation Failed notice with Retry and Continue); and every remaining sphere is flung outward from the core at `flingSpeed` (9-16 units/s) with spin, leaving the screen and gone after `flingSeconds` (1.6).

`SupernovaTools.Validate` checks the data and the unlock (outside DEV mode, no world gets it before the anomaly), then generates 500 systems with it unlocked: about 8% of star worlds get it, neutron star worlds clearly more, black hole and Dyson worlds none. The smoke (`SupernovaTools.Smoke -supernovaSmoke`) plays real pointer shots. A match leaves the core whole. Four unmatched shots each raise the stage, rumble, draw that stage's cracks on the core's face with hotter light, and shake it harder. The fifth explodes the core to the supernova sound and then Creation Failed (not the Bomb's own sound), flings every sphere off the screen and opens the failure notice (`Logs/Supernova-stage1.png`, `Supernova-stage4.png`, `Supernova-explosion.png`).

## Singularity (done)

`SingularityModifierDefinition` (`Data/Worlds/Modifiers/singularity.asset`, seeded by `SingularityTools`), `SingularityRules`, and `EcoSphereSingularity` in play.

- **Placement:** locked until the Singularity anomaly (Gravity + Sunlight, `unlockedBy`) is discovered on Results with its `singularity-discovery-v1` image; then `proceduralChance` 0.1 per new world, on its own roll stream (`ownRollStream`), so adding it didn't reshuffle other worlds' modifiers. It needs the cluster's core (`requiresCluster`, so Starfall drops it). The Black Hole and the Neutron Star list it as Often (×2), the red and yellow stars as Rarely (×0.5), and the Dyson Sphere as Never. `SingularityTools` adds it to those lists once, when it is first seeded; the lists are both the rule and what the sun info popups show.
- **The pull (`SingularityRules.Pull`):** after a shot resolves and Chaos shuffles, before the cluster turns, every sphere held by the core goes in turn, nearest ring first. Each moves into an empty neighbouring cell one ring closer to the core when there is one, so a sphere moves at most one cell a turn, and a sphere farther out can follow into a cell just emptied. A sphere never moves when that would cut another loose, a freed sphere floating alone stays put, and a natural sphere never moves next to the core. Aliens, smog, frost and natural cells ride their spheres (`BoardRules.MoveSpheres`, `RemapSphereObjects`, shared with Chaos and Bloom). Moving never makes a match; only a shot does. Stasis holds it, like the level's other activity.
- **Look and sound:** each sphere slides on its own with a short violet trail (`moveSeconds` 0.28, `pauseBetween` 0.04, `trailColor`), and `Audio/singularity.mp3` (`pullSound`) plays as each one starts.
- **Ring distance:** `BoardRules.Ring` is now the one ring rule; Bloom, natural placement and the Stone tutorial read it.
- **Checks:**
  - `SingularityTools.Validate` (part of `WorldCatalogTools.Configure`) checks the data, the 256px images, the sun and Dyson lists, the pull on small boards (one cell inward, nearest first, each sphere once, its alien and smog riding along, a holding sphere staying put, a floating Moon and the core left alone, a natural sphere kept off the core), and the chances through real generation outside DEV mode: none before the anomaly, then about 10% around other stars, about twice that around black holes and neutron stars, about half around red and yellow stars, and none in Dyson systems.
  - `SingularityTools.Smoke -singularitySmoke` fires a real pointer shot on a Singularity level with gaps beside the core and checks that spheres slid one ring inward one at a time, the sound played once per move, each model kept its type, the alien rode its Plant, the floating Moon stayed, and nothing was cut loose. Renders: `Logs/Singularity-before.png`, `Logs/Singularity-pull.png`, `Logs/Singularity-after.png`.

## Ice Age (done)

- **Anomaly:** Ice Age, discovered when Glacier + Time lead a completed world.
- **Modifier text:** "The ages have turned cold. A shot that makes no match lets the frost creep in, and frosted spheres freeze into snowballs that never match. Shoot through them to break them."
- **Effect:** after every shot that makes no match (a lost shot included), exactly one sphere is affected (`IceAgeRules.TryAdvance`, run first in the turn's finish, before Chaos shuffles and the cluster turns):
  - with no frost on the board, a random plain sphere frosts over. Aliens, smog, natural spheres and the core are never picked;
  - with frost on the board, a frosted sphere freezes into a snowball (`snowballChance`, 65%), otherwise a new sphere frosts over. If the chosen kind has nothing to act on, the other is taken.
  - `Audio/sphere-freeze.mp3` (`freezeSound`) plays for both.
- **Frosted sphere (stage 1):** `Art/Effects/sphere-frost-overlay-v1.png` fades in over the sphere (`frostOverlay`, `frostSize`, `frostSeconds`). It behaves normally: it matches, scores and gives its elements.
- **Snowball (stage 2):** the sphere's model is replaced by a white snowball (`Art/Spheres/Snowball/snowball-surface-v1.png`, `snowballSurface`). It has lost its type:
  - it never matches (`BoardRules.Snowballs`, `BoardRules.CanMatch`), so it splits a line of matching spheres;
  - typed behaviour ignores it (`IsHazarded`): shot fields, erosion, deflector cracks and staying when freed;
  - it still holds up the spheres around it.
- **Breaking a snowball:** it shatters in white (`snowballBurst`, `snowballBurstColor`) to `Audio/snowball.mp3` (`snowballSound`), with no points or elements:
  - a shot that hits one breaks it and flies on through its place, through any further snowballs, and settles at the next real sphere (or the core);
  - a snowball breaking away, or struck by a laser, shatters the same way;
  - a Brick shot smashes a snowball (whatever it was before) and takes its cell instead of flying on;
  - spheres a broken snowball leaves hanging break away as usual, even after a lost shot.
- **Frost and snowballs ride their spheres:** both are sphere marks (`BoardRules.SphereMarks`), so Chaos moves them with their spheres.
- **Chance:** 15% per new procedural world after the discovery; never on a world Close to the Sun, ×1.5 on a world Far From the Sun (`chanceWith`, rolled after the others; see Rules collected so far).
- **Compatibility:** plays alongside every other modifier, Starfall included, except Bloom (`excludes`).
- **Icon:** `ice-age-v1`.
- **Tests:**
  - `IceAgeTools.Validate` checks the data, the 256px art, the sounds and white shatter, the chance scaling, that every other playable modifier keeps Ice Age, and the rules on a small board: frost first (never on an infested or smogged sphere), then a snowball, new frost still possible, a snowball splitting a line and a frosted sphere still matching;
  - `IceAgeTools.Smoke -iceAgeSmoke` opens an Ice Age level through setup and fires real pointer shots: a missed match frosts one sphere under the overlay to the freeze sound; the next freezes it into a snowball; Waters joined only through a snowball don't match; a shot at the core ploughs through three snowballs to the snowball sound with no points or elements; and a snowball breaking away from a match shatters in white and adds nothing. Renders: `Logs/Ice-age-frost.png`, `Logs/Ice-age-snowball.png`, `Logs/Ice-age.png`.

## Close to / Far From the Sun (done)

- **Type:** `ClimateModifierDefinition`, with `heating` and `cooling` multipliers. `PlanetClimate.For(world)` multiplies together the climate modifiers a world carries. The shared planet-stat evaluation scales each warming temperature contribution by `heating` and each cooling contribution by `cooling`. It's used by the live gameplay planet (`PlanetSurface.SetClimate`, set at level start) and by the saved completion snapshot, so the two agree.
- **Placement:** a general `WorldModifierDefinition` rule (`placement`: any slot, nearest N or farthest N; `placementSlots`). Slot 0 is nearest the sun. Sun-distance placements fill inward from their edge (`SlotsFromEdge`): each slot still rolls in its usual order, which keeps generation stable, then a pass removes the modifier from any slot whose edge-side neighbour doesn't have it. With five slots, the nearest two and farthest two never overlap, so a world can't carry both. The validation checks this.
- **Setup text:**
  - Close: "This world orbits close to its sun. It heats up quickly and cools down slowly."
  - Far: "This world orbits far from its sun. It cools down quickly and heats up slowly."
- **Effect (200 of 900 units Fire or Ice, the rest Void):**

  | Composition | Normal | Close | Far |
  | --- | --- | --- | --- |
  | Fire | 0.18 | 0.27 | 0.11 |
  | Ice | −0.22 | −0.13 | −0.33 |

- **Setup:** `ClimateModifierTools` builds both modifiers; the earlier Close to the Sun placeholder became a climate modifier. Unlocks are natural for now; an anomaly can be set later through `unlockedBy`.
- **Tests:** `ClimateModifierTools.Smoke -climateSmoke` checks that the setup screen lists the modifier, that the live planet uses its climate, and that the saved completion matches. The validation also checks placement and chance over 79 systems.

## Targeting level

Each level has a targeting level (`TargetingLevel`): 0 means no targeting line, 1 the normal line (the default), and 2 the full line plus an outline where the sphere will land. A `TargetingModifierDefinition` shifts it by its `targetingShift` (Dark Matter: −1), and the sum is clamped. Illuminate lifts the world's penalty back to 1 while it lasts, and each lasting **Scope** power-up adds +1 (`PowerupDefinition.targetingSteps`), up to 2 (`TargetingLevel.HighestBuilt`; see Powerups.md, *Scope*). So on a Dark Matter level one Scope restores the normal line and a second gives level 2; on a normal level one Scope gives level 2.

`DarkMatterTools.Smoke -darkMatterSmoke` checks a Dark Matter world: setup lists the modifier, no line shows while aiming with the real mouse or after shots, and real shots still fire (`Logs/DarkMatter-aiming.png`).
