# World and level modifiers

The design list of every modifier, collected before deciding how each one unlocks, how often it appears and what it does. Names are working names and may change.

The planned order of work:
1. Finish this list (in progress).
2. Decide how each modifier is unlocked and its chance of appearing, including conditions that change those chances.
3. Build each modifier's effects and rules.

## Two kinds

- **System modifiers** apply to a whole system. They can change the chance of level modifiers on that system's levels.
- **Level modifiers** apply to one level (world) and appear on that world's System badge and setup screen.

## The list

| Modifier | Kind | Placement and constraints | Unlock (so far) | Icon | Status |
| --- | --- | --- | --- | --- | --- |
| Black Hole | System | A system with a black hole in place of its sun: 20% of new systems once unlocked (never System 1). Star-only modifiers (Eclipse, Close/Far From the Sun) never appear there. Changing the chances of other level modifiers is still to come. | Black Hole anomaly: Gravity + Gravity (Gravity must hold the majority, the shared self-pair rule) | discovery image `Art/Anomalies/black-hole-sprite-v1.png`; no modifier icon yet | Built (unlock and spawning) |
| Alien Infestation | Level | Aliens infest some spheres; attaching beside an alien removes it. A 15% chance on each new procedural world once Alien Life is discovered (no fixed slot). | Alien Life anomaly: Life + Void | `alien-infestation-v3` | Built, unlockable |
| Alien Hive | Level | Starts with 3-5 aliens, and an egg replaces the core. Each shot opens it further: closed, open (red eyes blink inside), wide open with an alien on it; the next shot the alien leaps onto a random sphere and the egg closes. A shot that settles beside the core closes the egg and knocks off a waiting alien. 15% per new world once unlocked. | Alien Egg anomaly: Reptile + Void (discovery image `Art/Anomalies/alien-egg-v1.png`) | `alien-hive-v1` | Built |
| Dark Matter | Level | No targeting line on this world (the targeting level drops from 1 to 0). 15% per new world once unlocked. | Dark Matter anomaly: Void + Void (needs a Void majority; discovery image `Art/Anomalies/dark-matter-discovery-v1.png`) | `dark-matter-v1` | Built |
| Eclipse | Level | From the second shot, every other shot is blind: the board and background fade to black, the sun shows only its corona and the planet takes its night look; the cannon, ammo, chamber, aim line and UI stay visible. Light returns once the blind shot resolves. `eclipse.mp3` plays as the screen starts to fade. 15% per new world once unlocked, only in systems whose sun is a star (any color; never a Black Hole or other non-star sun). | Eclipse anomaly: Sunlight + Moon | `eclipse-v4` | Built |
| Close to the Sun | Level | The two levels nearest the sun (slots 0–1, bottom of the System screen), filled from the nearest: 35% on the nearest, and the second only if the nearest has it (about 12%). Heats up 1.5× as easily and cools 0.6× as easily. Star systems only. | Natural (no anomaly, for now) | `close-to-sun-v1` | Built |
| Far From the Sun | Level | The two levels farthest from the sun (the last two slots, top of the System screen), filled from the farthest: 35% on the farthest, and the next only if the farthest has it (about 12%). Cools 1.5× as easily and heats 0.6× as easily. Star systems only. | Natural (no anomaly, for now) | `far-from-sun-v2` | Built |
| Continuous Rotation | Level | The cluster rotates throughout play. Never on the same world as Stationary. | Undecided | `continuous-rotation-v1` | Placeholder (hidden) |
| Stationary | Level | Never on the same world as Continuous Rotation. | Undecided | `static-cluster-v1` (assumed) | Not built |
| Limited Shots | Level | Planned; details undecided. | Undecided | `limited-shots-v1` | Not built |
| Fertile (working name) | Level | A candidate a sun's color could apply; details undecided. | Undecided | none yet | Idea |
| Magic (working name) | Level | A candidate a sun's color could apply; details undecided. | Undecided | none yet | Idea |
| Smog | Level | Effect still to be designed and built (see the catalog blueprint's Anomalies sheet). | Smog anomaly: Industry + Industry or Mining + Coal (discovery image `Art/Anomalies/smog-discovery-v1.png`) | none yet | Anomaly built (discovered on Results); effect not built |
| Starfall | Level | Effect still to be designed and built (see the catalog blueprint's Anomalies sheet). | Starfall anomaly: Meteor + Constellation (discovery image `Art/Anomalies/starfall-discovery-v1.png`) | none yet | Anomaly built (discovered on Results); effect not built |
| Chaos | Level | Effect still to be designed and built (see the catalog blueprint's Anomalies sheet). | Chaos anomaly: Magic + Void (discovery image `Art/Anomalies/chaos-discovery-v1.png`) | none yet | Anomaly built (discovered on Results); effect not built |
| Frozen Cluster (Stationary) | Level | Effect still to be designed and built (see the catalog blueprint's Anomalies sheet). | Frozen Cluster anomaly: Glacier + Glacier (discovery image `Art/Anomalies/frozen-cluster-discovery-v1.png`) | none yet | Anomaly built (discovered on Results); effect not built |
| Ice Age | Level | Effect still to be designed and built (see the catalog blueprint's Anomalies sheet). | Ice Age anomaly: Glacier + Time (discovery image `Art/Anomalies/ice-age-discovery-v1.png`) | none yet | Anomaly built (discovered on Results); effect not built |
| Defense Grid | Level | Effect still to be designed and built (see the catalog blueprint's Anomalies sheet). | Defense Grid anomaly: Robot + Robot (discovery image `Art/Anomalies/defense-grid-discovery-v1.png`) | none yet | Anomaly built (discovered on Results); effect not built |
| Dyson Sphere | System | A structure around a random-colored star in 20% of new star systems once unlocked (never System 1, never all three Galaxy paths). Civilization and Technology yield ×1.25 and Sunlight ×0.75 in its levels; Close to the Sun, Far From the Sun and Eclipse never appear; Limited Shots, Defense Grid and Smog are more likely (×2) once each is built and unlocked. See Sun.md, Dyson Sphere. | Dyson Sphere anomaly: UFO + Sunlight (discovery image `Art/Anomalies/dyson-sphere-discovery-v1.png`) | none yet | Built |
| Bloom | Level | Effect still to be designed and built (see the catalog blueprint's Anomalies sheet). | Bloom anomaly: Forest + Forest (discovery image `Art/Anomalies/bloom-discovery-v1.png`) | none yet | Anomaly built (discovered on Results); effect not built |

## Rules collected so far

- **Anomalies** are unlocked like sphere recipes, from an element pair (or any of several: `PairUnlockDefinition.alsoUnlockedBy`, used by Smog). A discovery shows on Results after any sphere unlocks, with the anomaly-detected voice and its own text and image. Once unlocked, its modifier has a chance of appearing in future systems.
- **Mutually exclusive:** Continuous Rotation and Stationary can't appear on the same world.
- **Positional:** Close to the Sun is limited to the two levels nearest the sun, and Far From the Sun to the two farthest.
- **Star systems only:** Eclipse, Close to the Sun and Far From the Sun need a sun that is a star (any color). They never appear around a Black Hole or any other sun type with Is Star off.
- **System-level influence:** a Black Hole system changes the chances of some level modifiers on its levels.
- **Sun color:** some systems get a randomly colored sun, and a sun's color can give its levels a chance of further level modifiers (e.g. Fertile, Magic). Like the Black Hole, the sun acts as a system-level source of modifier chances. The groundwork exists: `WorldCatalog.sunTypes` holds sun types (currently Yellow Star and Black Hole), and each system stores a `sunTypeId`. A sun type can be unlocked by an anomaly (`unlockedBy`) with a chance per new system (`systemChance`) from a first system (`minimumSystem`); `WorldGeneration.ChooseSun` rolls them on the system's own stream before any modifier is placed. The Black Hole uses this; colored suns can too.
- **Placeholders:** a modifier with no gameplay yet (`WorldModifierDefinition.HasGameplay` false) is never placed or shown (see Worlds.md, Placeholder modifiers).

## Open questions

- Which sun colors exist, how often a system gets one, and which modifiers each color can apply.
- More modifiers are expected; this list is a starting point.

- Which level modifiers a Black Hole system makes more or less likely, and by how much.
- How Close/Far From the Sun, Continuous Rotation, Stationary and Limited Shots are unlocked.

## Alien Infestation (done)

- **Anomaly:** Alien Life (`Data/Worlds/Anomalies/alien.asset`), discovered when Life and Void lead a completed world.
- **Discovery text** (Results, with `alien-standalone-v1`): "Something has crawled out of the void. Alien life now lurks among the stars, and some worlds you discover may be infested."
- **Setup screen text:** "Aliens have infested some spheres. An infested sphere can't be matched until you knock its alien off by attaching a sphere beside it."
- **Chance:** 15% per new procedural world after the discovery. With four to six worlds per system, roughly every other system has one infested world. Predefined (Genesis) worlds never get it.

## Alien Hive (done)

- **Anomaly:** Alien Egg, discovered when Reptile and Void lead a completed world, shown with `alien-egg-v1`.
- **Discovery text:** "You've discovered an alien egg. These creatures are breeding, and some worlds you discover may contain a hive."
- **Modifier text:** "An alien hive has replaced this world's core. Its egg opens a little with each shot, then hatches an alien onto the cluster. Land a sphere beside the egg to close it and knock off any alien waiting on it."
- **Aliens:** the Alien Infestation species (art, animation, sounds and knock-off rules), 3-5 at the start instead of 8-12. A world with both modifiers uses the infestation's count.
- **Egg cycle (per turn, after the shot resolves):** closed (`alien-egg-top-v1`), open (`alien-egg-top-open-v1`, two red eyes inside that blink every few seconds), wide open (`alien-egg-top-wide-open-v1`, an alien waiting on it), then the alien leaps onto a random uninfested sphere and the egg closes. With no sphere to land on, the alien leaves.
- **Sounds:** `egg-hatch` each time the egg changes stage (including being struck shut); `alien-crawl` when the hatched alien moves onto a sphere beside the egg (it crawls, without a hop); `alien-leap` when it leaps to a sphere farther away.
- **Hitting the core:** a shot that settles beside the core strikes the egg. It closes at once, a waiting alien is knocked off (alien hit sound), and the egg doesn't advance at the end of that turn.
- **Chance:** 15% per new procedural world after the discovery.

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

Each level has a targeting level (`TargetingLevel`): 0 means no targeting line, 1 the normal line (the default), and 2 the full line plus an outline where the sphere will land. A `TargetingModifierDefinition` shifts it by its `targetingShift` (Dark Matter: −1), and the sum is clamped. A planned power-up will shift it +1. On a Dark Matter level that restores the normal line, and on a normal level it gives level 2. Level 2 isn't built yet, so the scale currently stops at 1 (`TargetingLevel.HighestBuilt`).

`DarkMatterTools.Smoke -darkMatterSmoke` checks a Dark Matter world: setup lists the modifier, no line shows while aiming with the real mouse or after shots, and real shots still fire (`Logs/DarkMatter-aiming.png`).
