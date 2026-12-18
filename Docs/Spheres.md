# Sphere definitions

World identity, saved system generation, Genesis Alpha/Beta placement and per-world requirements/modifiers are documented in [Worlds.md](Worlds.md). Tutorials retain their specialized layouts while using those shared world records.

Sphere data now lives in `Assets/EcoSphere/Data/Spheres/*.asset`, referenced by `Assets/EcoSphere/Resources/SphereCatalog.asset`. Edit these assets in the Unity Inspector. Gameplay, cannon loading, previews, preparation, discovery results, streaks, resource bars and element voice selection all read this catalog. Scene-local copies of artwork and colors are no longer used.

Each definition has a stable integer ID, explicit namesake element, category, display name, surface texture, icon, color, 1–4 total contribution units (repeats allowed via amount), a nonnegative `unallocatedWeight`, a gameplay role, selection/initial-availability flags, an unlit flag, and an optional resource voice. A sphere is not an element: its contribution list and the ingredients required to unlock it are independent. Recipes reference their output sphere directly; artwork and element voices resolve through the explicit namesake, never the first contribution or a single-contribution test. Catalog validation rejects duplicate IDs and namesakes. Large-match voices also use the matched sphere's own definition.

| Sphere | ID | Default contribution | Role |
| --- | --- | --- | --- |
| Core | -1 | Core: 1 | Structural, never collected or selected |
| Ice | 0 | Water: 1, Ice: 2, Null: 1 | Element; Void + Stone recipe |
| Sunlight | 1 | Fire: 1, Sunlight: 2, Null: 1 | Element; Fire + Void, Plasma + Plasma or Plasma + Void recipes |
| Laser | 2 | Laser: 1 | Powerup; does not match or enter ordinary ammo |
| Stone | 3 | Stone: 3, Null: 1 | Element; also Dust + Dust |
| Fire | 4 | Fire: 3, Null: 1 | Starting element; Spark + Oil recipe |
| Void | 5 | Void: 2, Null: 2 | Starting element, unlit surface |
| Water | 6 | Water: 3, Null: 1 | Element; DEV available, unlocked by Ice + Fire |
| Plant Life | 7 | Life: 1, Plant: 2, Null: 1 | Element; DEV available, normal locked |
| Life | 8 | Life: 3, Null: 1 | Element; DEV available, Mud + Lightning, Mud + Spirit or Spark + Mud recipes |
| Mud | 9 | Water: 1, Stone: 1, Mud: 2 | Element; DEV available, Stone + Water, Sand + Water or Dust + Water recipes |
| Air | 10 | Air: 3, Null: 1 | Element; DEV available, Fire + Sunlight recipe |
| Crystal | 11 | Stone: 1, Magic: 1, Crystal: 2 | Element; faceted crystal shape, DEV available, Stone + Magic recipe |
| Civilization | 12 | Civilization: 2, Human: 1, Null: 1 | Element; sandstone #E8B772, technology category, politosphere voice, DEV available, Brick + Human or Farm + Brick recipes |
| Magic | 13 | Magic: 3, Void: 1 | Element; turquoise #35CBB6, Beyond category, arcanosphere voice, DEV available, Human + Void or Forest + Spirit recipes |
| Technology | 14 | Civilization: 1, Technology: 2, Null: 1 | Element; electric blue #0D98ED, Technology category, technosphere voice, DEV available, Tools + Lightning recipe |
| Spirit | 15 | Magic: 1, Spirit: 2, Void: 1 | Element; mint #A8E6C2, Beyond category, ectosphere voice, DEV available, no recipe; occurs naturally (at most one natural sphere per system) |
| Forest | 16 | Forest: 2, Plant: 1, Water: 1 | Element; forest green #1F6B2A, Life category, florasphere voice, DEV available, Plant + Plant recipe |
| Fish | 17 | Fish: 2, Life: 1, Null: 1 | Element; orange #F76B0D, Life category, biosphere voice, Water's surface with the v2 fish icon, DEV available, Plankton + Plankton or Plankton + Life recipes |
| Sand | 18 | Sunlight: 1, Sand: 2, Null: 1 | Element; pale yellow #FADE9B, Basic category, lithosphere voice, erodes on a miss (sandfall), DEV available, Wind + Stone, Sunlight + Stone, Dust + Ocean or Dust + Sunlight recipes |
| Bird | 19 | Bird: 2, Life: 1, Air: 1 | Element; sky blue #78BEF5, Life category, biosphere voice, feather surface with the v2 bird icon, DEV available, Life + Air or Life + Wind recipes |
| Metal | 20 | Metal: 2, Null: 2 | Element; dark gray #5A6170, Basic category, ferrosphere voice, DEV available, Lava + Stone recipe; occurs naturally |
| Wind | 21 | Wind: 2, Air: 1, Null: 1 | Element; pale lavender-white #DCD6F5, Weather category, atmosphere voice, DEV available, Air + Air or Sunlight + Air recipes |
| Lava | 22 | Lava: 2, Fire: 1, Null: 1 | Element; deep red-orange #CC2A14, Basic category, pyrosphere voice, self-lit with an orange glow, DEV available, Fire + Stone recipe |
| Mountain | 23 | Mountain: 2, Stone: 1, Null: 1 | Element; pale purple #A893D6, Basic category, lithosphere voice, Stone's surface tinted pale purple, DEV available, Stone + Stone recipe |
| Obsidian | 24 | Obsidian: 2, Void: 1, Stone: 1 | Element; near-black #231C2E, Basic category, lithosphere voice, purple glow, Obsidian element (87), DEV available, Lava + Water recipe; Obsidian + Spark makes Magnet |
| Volcano | 25 | Volcano: 2, Mountain: 1, Lava: 0 | Element; amber-orange #F59628, Basic category, lithosphere voice, orange glow, DEV available, Mountain + Lava recipe |
| Lightning | 26 | Lightning: 3, Null: 1 | Element; blue-white #B0C8FF, Weather category, electrosphere voice, blue glow, DEV available, Air + Fire, Wind + Fire, Spark + Spark or Plasma + Air recipes |
| Tools | 27 | Tools: 2, Civilization: 1, Metal: 1 | Element; light gray #AAAFB8, Technology category, technosphere voice, DEV available, Human + Metal recipe |
| Moon | 28 | Moon: 3, Gravity: 1 | Element; pale yellow #E6E08A, Forces category, stellarsphere voice, stays when freed with a strong, wide pale blue freed glow (strength 1, width 2.5), DEV available, Mountain + Void recipe |
| Reptile | 29 | Reptile: 2, Life: 1, Null: 1 | Element; olive green #8DB83A, Life category, biosphere voice, DEV available, Fish + Stone or Fish + Mud recipes |
| Mammal | 30 | Mammal: 2, Life: 1, Null: 1 | Element; red-brown #A55A2A, Life category, biosphere voice, DEV available, Reptile + Life recipe |
| Human | 31 | Human: 3, Null: 1 | Element; warm peach #F7C4A5, Life category, politosphere voice, DEV available, Mammal + Fire recipe |
| Gravity | 32 | Gravity: 3, Void: 1 | Element; violet #7B3FE4, Forces category, stellarsphere voice, pulls shots (stronger in groups), DEV available, Moon + Void recipe |
| Magnet | 33 | Magnet: 2, Metal: 1, Null: 1 | Element; cobalt #3A4FD0, Forces category, magnetosphere voice, pushes shots without Metal (stronger in groups), aurora, DEV available, Metal + Lightning, Navigation + Metal or Spark + Metal recipes |
| Beast | 34 | Beast: 2, Life: 1, Mammal: 1 | Element; warm gray #7E7A78, Life category, biosphere voice, DEV available, Mammal + Forest recipe |
| Livestock | 35 | Livestock: 2, Mammal: 1, Null: 1 | Element; cream white #F4EFE4, Life category, biosphere voice, DEV available, Mammal + Human or Beast + Human recipes |
| Storm | 36 | Storm: 2, Wind: 1, Null: 1 | Element; gray #707682, Weather category, atmosphere voice, DEV available, Wind + Water or Wind + Lightning recipes |
| Rainbow | 37 | Rainbow: 2, Magic: 1, Sunlight: 1 | Element; spectrum gradient (representative #D696EC), Weather category, chromasphere voice, DEV available, Sunlight + Storm or Sunlight + Crystal recipes |
| Glass | 38 | Glass: 2, Sand: 1, Null: 1 | Element; #9ED9E8, Basic, latisphere; Sand + Fire or Sand + Lightning |
| Blizzard | 39 | Storm: 2, Ice: 2 | Element; booster (no namesake element); #A9C4D8, Weather, cryosphere; Ice + Storm |
| Algae | 40 | Plant: 2, Sunlight: 1, Air: 1 | Element; booster (no namesake element); #3E8C7A, Life, florasphere; Water + Plant |
| Oil | 41 | Oil: 2, Null: 2 | Element; #3B2F1E, Technology, chronosphere; Plankton + Time or Fossil + Time; occurs naturally (weight 1) |
| Brick | 42 | Brick: 2, Mud: 1, Null: 1 | Element; #B4523A, Technology, politosphere; Mud + Fire |
| Flower | 43 | Flower: 2, Plant: 1, Null: 1 | Element; #FF7F9E, Life, florasphere; Plant + Rainbow or Cactus + Water |
| Ocean | 44 | Ocean: 3, Water: 1 | Element; #0B3D91, Basic, hydrosphere; Water + Water |
| Swamp | 45 | Swamp: 2, Mud: 1, Plant: 1 | Element; #5B6B3A, Basic, pelitosphere; Mud + Plant |
| Farm | 46 | Farm: 2, Civilization: 1, Human: 1 | Element; #C9A43B, Technology, politosphere; Human + Plant or Human + Livestock |
| Industry | 47 | Industry: 2, Tools: 1, Null: 1 | Element; #6E6259, Technology, ferrosphere; Civilization + Coal, Civilization + Oil or Steam + Tools |
| Ley Lines | 48 | Ley Lines: 2, Magic: 1, Crystal: 1 | Element; #C9A0FF, Beyond, arcanosphere; Magic + Crystal (art files `ley-lines-*`) |
| Glacier | 49 | Glacier: 2, Ice: 1, Mountain: 1 | Element; #87B9D6, Basic, cryosphere, v2 icon; Mountain + Ice or Island + Ice |
| Firefly | 50 | Firefly: 2, Insect: 1, Null: 1 | Element; #E8FF5A, Life, biosphere; Insect + Magic, Insect + Fire or Insect + Lightning |
| Portal | 51 | Portal: 2, Magic: 1, Void: 1 | Element; #FF4FD8, Beyond, arcanosphere; Magic + Ley Lines or Void + Gravity |
| Robot | 52 | Robot: 2, Technology: 1, Null: 1 | Element; #8FA3B8, Technology, technosphere; Human + Technology |
| Plankton | 53 | Plankton: 3, Life: 1 | Element; #D9F27E, Life, biosphere, Water's surface; Water + Life |
| Insect | 54 | Insect: 2, Life: 1, Null: 1 | Element; #9C7A2E, Life, biosphere, Flower's grass surface; Life + Plant, Flower + Life or Swamp + Life |
| Time | 55 | Time: 3, Null: 1 | Element; #8C6E4A, Forces, chronosphere, Sand's surface; Sand + Glass |
| Steam | 56 | Steam: 2, Water: 1, Air: 1 | Element; #CFD8E3, Weather, atmosphere, Fire's surface; Fire + Water |
| Meteor | 57 | Meteor: 2, Stone: 1, Ice: 1 | Element; #6B4A3A, Forces, stellarsphere, Void's surface with a red glow; Stone + Gravity or Ice + Void; occurs naturally (weight 2.7) |
| Island | 58 | Island: 2, Stone: 1, Ocean: 1 | Element; #8FCB7A, Basic, lithosphere, Ocean's surface; Lava + Ocean, Mountain + Ocean or Volcano + Water |
| Cactus | 59 | Cactus: 2, Sand: 1, Sunlight: 1 | Element; #7FA66B, Life, florasphere, Sand's surface; Plant + Sand |
| Fossil | 60 | Fossil: 2, Stone: 1, Null: 1 | Element; #C2B59B, Basic, lithosphere, Stone's v1 surface; Mammal + Stone or Reptile + Stone; occurs naturally (weight 1.7) |
| Starlight | 61 | Starlight: 2, Sunlight: 1, Null: 1 | Element; #FFF4C2, Forces, heliosphere, Void's surface with a blue-white glow; Sunlight + Void |
| Constellation | 62 | Constellation: 2, Starlight: 1, Null: 1 | Element; #1C2A5E, Beyond, stellarsphere, Void's surface with a gold glow; Human + Starlight |
| Coal | 63 | Coal: 2, Null: 2 | Element; #2A2A2A, Technology, lithosphere, Stone's v2 surface; Forest + Time, Forest + Fire or Mining + Stone; occurs naturally (weight 1.3) |
| Mining | 64 | Mining: 2, Stone: 1, Metal: 1 | Element; #9A6B3F, Technology, ferrosphere, Metal's surface; Human + Tools |
| Navigation | 65 | Navigation: 2, Human: 1, Water: 1 | Element; #3C8D93, Technology, stellarsphere, Ocean's surface; Water + Magnet or Human + Constellation |
| UFO | 66 | UFO: 2, Civilization: 1, Void: 1 | Element; #6BFF8E, Beyond, stellarsphere, Void's surface with a bright green glow; Meteor + Civilization or Portal + Meteor; occurs naturally (weight 0.13) |
| Spark | 74 | Spark: 2, Lightning: 1, Null: 1 | Element; #D6E2FF, Weather, electrosphere, a lightened copy of Lightning's surface with a faint blue glow; Metal + Stone; awards the Arc Beam |
| Plasma | 75 | Plasma: 2, Fire: 1, Null: 1 | Element; #BA48E6, Forces, pyrosphere; Fire + Lightning, Fire + Fire or Sunlight + Sunlight; awards the Plasma Beam |
| Diamond | 76 | Diamond: 2, Null: 2 | Element; white #F2F6FC, Basic, lithosphere; Coal + Gravity or Ice + Magic; sparkles on land |
| Dust | 77 | Dust: 2, Air: 1, Null: 1 | Element; pale purple-gray #C4B8CE, Weather, atmosphere; Stone + Air or Sand + Air; its shot crumbles against anything but Dust; draws the planet ring |

Fire and Void contribute only their namesake elements. Ice contributes Water plus Ice; Sunlight contributes only Sunlight. All six playable elemental spheres now use four total units including Null. Water now has its own registered sphere definition and matching surface/icon. Its assigned blue is #1464E1, darker than Ice, and its voice is hydrosphere. Laser now contributes its own resource when consumed, while retaining zero total score for the consumed powerup. Core has the same attribute schema but its structural role prevents collection. Its existing halo serves as its artwork icon, while the board keeps its special halo presentation.

## Amounts and colors

Each definition's `resourceVoice` is its editable sphere voice: Fire → pyrosphere, Void → shadowsphere, Ice → cryosphere, Sunlight → heliosphere, Stone → lithosphere. Callouts are decided once for the entire shot using raw earned points grouped by source sphere ID, before contribution percentages or Null. GameAudioSettings.minimumMatchedSpheresForVoice (default 6, minimum 3) defines the threshold as that match size's total score: currently 96 points, equivalent to a six-sphere match or two 50-point breakaways of one type. Matched and released spheres of the same type accumulate together. One qualifying type plays its assigned voice; two or more qualifying types play EcoSphere once instead of any individual voices. A mixed-element sphere remains one sphere type and cannot trigger EcoSphere by itself. The audio threshold is independent of recipe requirements; gain-only compatibility callouts use the same audio point threshold.

Contribution amounts are integer units, with at most four total units per sphere including unallocated units. Repeated units use a single entry with amount 2–4. The visualizer creates one bar per real unit; unallocated units create no bars. Existing single-element definitions were migrated from 10 to 1 with unchanged proportional yield. The denominator includes `unallocatedWeight` (default 0), which consumes its share without delivering element points or reducing total match/breakaway score. For example, Fire: 1 + unallocated: 1 supplies 6 Fire from 12 points; Fire: 2 + unallocated: 0 supplies 12 Fire. Unallocated weight consumes part of the four-unit budget and has no element ID, bar, percentage, or recipe. After calculating each sphere’s earned points, divide those points proportionally among its elements. A sphere weighted Void: 1 and Fire: 3 distributes a 12-point match as 3 Void + 9 Fire, or a 50-point breakaway as 12.5 Void + 37.5 Fire. Element totals use double precision throughout the level, including final recipe evaluation. Displayed element scores truncate toward zero without changing the stored totals. No completion-time rounding is applied to eligibility.

Every contribution is accumulated by element ID, independently of sphere ID. Each source sphere's visualizer channels use that sphere's color, exactly as its ascent streak does. Repeated elements in different source groups display the same planet-wide total. Channels are created only from the selected loadout definitions at level initialization. Board-only spheres and powerups never add channels when collected. Naturally occurring-only elements remain outside visualizer standings, composition percentages, and recipe evaluation; their separately scripted discoveries still occur. A natural element can appear normally when a selected sphere also supplies that element. Losing clears every element total.

## Opening and discovery

The catalog's opening pair is Fire and Void. Tutorial 1 uses this pair by default, or the actual pair selected on the preparation screen. Its balanced two-half layout requires two distinct sphere types. Tutorial 2 consumes a distinct three-sphere setup loadout and retains the guided Stone sequence with assigned ring types.

The preparation collection is built from initially available definitions and session discoveries. Fire and Void are initially available; Stone retains its existing breakaway discovery. Recipe-discovered spheres become selectable on subsequent preparations. The second planet in System 1 now maps to Tutorial 2 (`FirstLight`) with three selected spheres. The first selected non-Stone type supplies the outer ring and Stone’s inward support. Stone occupies the outer ring; the remaining interior mixes all selected types. Guided ammo repeats that support type until Stone actually releases, then returns to normal board-aware selection. The natural-element lesson appears at level start. Direct launch defaults to Fire, Void and Sunlight. Later worlds use the shared Procedural scene with a four-sphere loadout and saved randomized grouping.

Recipes live separately in `Assets/EcoSphere/Data/ElementRecipes.asset`. Each has exactly two element inputs and an output SphereDefinition reference. Input order does not matter and duplicate unordered pairs are rejected. The initial recipe is Fire + Void → the Sunlight sphere. Both ingredients must each have at least 35% of the selected elemental contribution total and meet the level’s inclusion goal. A self-pair additionally requires strictly more than 50% of total contributions. Successful worlds award every qualifying authored recipe once; failure awards no discoveries. Matching spheres on the board does not perform direct crafting or consume recipe resources. See [Element-composition.md](Element-composition.md) for ranking and tie behavior.

## Adding a sphere

1. Create an **EcoSphere / Sphere Definition** asset and assign its identity, artwork, color and 1–4 contributions. Give it a unique stable ID; never renumber existing IDs.
2. Add it to the catalog. Set its selection and availability flags as appropriate. New element identities require an `ElementId` enum entry appended at the end; a sphere using existing elements needs no code changes.
3. Add any recipes to the recipe book, assigning two element ingredients and the output sphere asset independently of its contribution list.
4. Run **EcoSphere / Validate Sphere Catalog**. Startup also validates missing art, invalid amounts, duplicate IDs/elements, invalid opening pairs and duplicate recipes.

**EcoSphere / Configure Sphere Catalog** creates missing built-in assets without resetting existing contributions, colors, artwork or recipes. Sphere textures and icons retain the 256px import limit.

### Element ledger

No contribution is capped: a sphere's lines always yield their share of its earned points. (Lines could once be capped by another element's planet total, with a "Not enough…" notice; Fish, Bird and Civilization used it. It was removed.)

`ElementLedger` (`Scripts/ElementLedger.cs`) is the only gameplay path from earned points to element totals; `RemoveCells` adds through it, and losing calls `ElementLedger.Clear`. `SphereDefinition.ContributionYield` is the single per-line formula, and `AddContributions` gives the same yield for previews and expectations.

## Validation

Validated with Unity 6000.6.7f1 in the isolated `work/UnityValidation` project, leaving existing editor sessions undisturbed. Compilation, catalog/recipe checks, board-rule checks and seven play-mode smoke runs passed: four-element data flow, the Fire/Void opening, general gameplay/scoring/announcements, Laser, the guided Stone tutorial, preparation/navigation, and results/discovery animations. Portrait and wide multi-contribution renders and the opening/collection art were inspected. All 35 serialized GUID references in the nine catalog/data assets resolve in the main workspace.

Logs are under `Logs/SphereCatalog-*.log`; rendered previews are under `work/UnityValidation/Logs`. The Unity editor continues to log its pre-existing `UnityEditor.Search.SearchDatabase` indexing exception, which does not prevent these gameplay checks. The local regression runner is `work/validate-spheres.ps1`.

Recipe awards now retain their two ingredient element IDs with the output sphere ID in CompletedWorld.discoveryDetails. Results use this recorded provenance for fusion reveals, including self-recipes, and retain the existing ID list for historical collection display. See Results.md for the animation and shared shader/style assets.

Sphere definitions also expose optional glowColor and glowStrength. Void enables a subtle white halo at strength 0.42; other built-in spheres default to no added halo. SphereGlow supplies one shared procedural 256px alpha sprite in both gameplay and SpherePreview stages, preserving the black surface and galaxy icon. Gameplay halos face the camera independently of sphere/cluster rotation. Match dissolves multiply each sprite's original alpha so the halo never jumps to full opacity.

Temporary DEV mode exposes the entire selectable collection and skips tutorial messages without marking them completed. See Development.md for the shared toggle and normal-mode testing override.

Ice + Fire → Water is now authored in ElementRecipes.asset and is order-independent. Both ingredients use the shared 35% composition and per-world minimum requirements; successful matches do not bypass recipe qualification.

Current test contribution mixes (four total units each): Fire = 3 Fire + 1 Null; Sunlight = 3 Sunlight + 1 Null; Water = 3 Water + 1 Null; Ice = 1 Water + 2 Ice + 1 Null; Stone = 3 Stone + 1 Null; Void = 2 Void + 2 Null. Null remains unallocatedWeight. This changes elemental yields, visualizer unit counts and resulting composition/planet stats; total score rates, recipes and thresholds are unchanged. Element voice selection prefers a dedicated single-element definition, then the strongest matching mixed contribution, so Sunlight cannot steal Fire's voice and Ice cannot steal Water's. Large-match voices remain assigned per sphere.

Balance consequence: the intended two-shot Genesis Alpha clear still scores 1240, but yields 465 Fire and 310 Void. Both are below its unchanged 500-point minimum, so the normal opening clear no longer guarantees the Sunlight recipe. This is an intentional contribution-test observation pending separate balance decisions.

Genesis Alpha's inclusion minimum is now 300 (excess remains 1500). Its intended two-shot clear yields 465 Fire and 310 Void, so both ingredients meet the minimum and the normal Fire + Void Sunlight unlock is restored.

Genesis Alpha now uses a 300-point inclusion minimum and a 1,000,000-point excess threshold. Self-combination remains enabled under the shared rules, but requires reaching that high excess threshold.

Plant Life is registered as sphere ID 7 with medium green #3EA04A, the 256 x 128 foliage surface, transparent 256 x 256 leaf icon, and Audio/Voice/florasphere.mp3. Contributions: 1 Life, 2 Plant, 1 Null (25% Life / 50% Plant / 25% unallocated). It is selectable in DEV, not a normal starting sphere, and has no unlock recipe yet. Existing Life/Plant base-stat profiles receive its yields; no new vegetation rendering is added at this step. PlantSphereTools.Configure validates authored data and PlantSphereTools.Smoke with -plantSphereSmoke verifies normal/DEV availability, setup, a balanced generated board, actual match/breakaway yields, real-unit bars, source color, voice and portrait/wide previews.

## Life sphere

Life uses the pink-white cellular surface and cell icon in Art/Spheres/Life, pale pink #F6B7CD, and the biosphere voice. It is the canonical namesake for ElementId.Life, so Life recipe ingredients and element callouts use this artwork and voice rather than borrowing Plant's. Its 3 Life / 1 Null split yields 9 Life from a 12-point match and 37.5 Life from a 50-point breakaway. The existing Life planet profile supplies biological coverage and soil tint. DEV mode exposes it through the shared catalog rules; ordinary starting availability is false. Its creation recipes are Mud + Lightning (a spark in the primordial mud), Spark + Mud and Mud + Spirit; Water + Mud was retired.

## Mud sphere

Mud (sphere ID 9, appended element ID 52) uses its wet-mud artwork, light brown #CA9C6B (distinct from pale-gray Stone #D0D3D8), and pelitosphere voice. Its four units are 1 Water / 1 Stone / 2 Mud, with no Null: a 12-point sphere yields 3 Water, 3 Stone and 6 Mud; a 50-point breakaway yields 12.5 Water, 12.5 Stone and 25 Mud. Stone + Water unlocks Mud; Mud + Lightning or Mud + Spirit unlocks Life through the shared recipe/discovery rules. Both are available for DEV testing while remaining locked normally until earned. Mud's planet profile contributes Soil at weight 1, compared with Life 0.2 and Plant 0.25, strongly warming exposed land toward brown through the existing percentage/buildup and soil shader response. The Water and Stone units additionally use their existing independent planet profiles.

## Civilization sphere

Civilization (ID 12) represents population sprawl. It adds the appended `ElementId.Civilization`, whose planet profile drives the `Civilization` stat. That stat sets how far city lights spread; it does not brighten them. Brightness comes from `CityLightIntensity`: Technology, City and Energy. A pure Civilization world shows dim, sprawling lights, and Technology on the same sprawl roughly doubles their brightness (see Planet-stats.md, City lights). The art is `Art/Spheres/Civilization/civilization-{surface,icon}-v1.png` (256×128 surface, 256 sprite icon), and the voice is `Audio/Voice/politosphere.mp3`. Human + Tools or Human + Livestock unlocks it.

`SphereIntroTools.Configure` imports the art for its listed spheres (Civilization, Magic, Technology, Spirit, Forest) through the shared `SphereCatalogTools.ImportSphereArt` (Air's tool uses it too). It then seeds the spheres, adds their planet profiles through `CityLightTools.Configure`, and validates. `SphereIntroSmoke` (`-sphereIntroSmoke <sphere id>`, DEV mode) checks any sphere entirely from its definition: DEV and normal availability, setup selection, board shape, breakaway yield through `RemoveCells`, one bar per contributed element in the shared colors, streak color, voice and a preview render. Run it with `SphereIntroTools.Smoke` and `-sphereIntroSmoke <id>` (12 Civilization, 13 Magic, 14 Technology, 15 Spirit, 16 Forest). New spheres can reuse it instead of adding a sphere-specific smoke.

## Magic and Technology spheres

**Magic** (ID 13) is turquoise and contributes 3 Magic and 1 Void. Human + Void unlocks it, and so does Plant + Spirit; the recipe book allows several recipes for one sphere. The second recipe stands in for Forest + Spirit: recipes combine elements, and the planned Forest sphere (Plant + Plant) contributes only Plant, so any strong Plant source qualifies. Revisit it once the Forest and Spirit spheres exist. On the planet, Magic tints vegetation and city lights violet through the shared color traits and leaves water and land alone. Its earlier stand-in purple visualizer color was removed: Configure drops any stand-in `elementColors` entry whose element has gained a sphere.

**Technology** (ID 14) is electric blue and contributes 1 Civilization, 2 Technology and 1 Null. The Technology element brightens city lights (`CityLightIntensity` 1), adds some coverage (Civilization 0.7) and shifts the lights toward cool white. Its recipe is unset.

## Spirit and Forest spheres

**Spirit** (ID 15) is mint and contributes 1 Magic, 2 Spirit and 1 Void. Its Air + Life recipe was retired (Air + Life is reserved for Bird). Spirit instead occurs naturally (see Natural occurrence below). It now supplies the Spirit element's color, so the old gray-blue stand-in was dropped automatically.

**Forest** (ID 16) is forest green and contributes 2 Forest, 1 Plant and 1 Water. Plant + Plant (a self-recipe) unlocks it, and Forest + Spirit is Magic's second recipe (the earlier Plant + Spirit stand-in was retired with `RetireRecipe`). Forest represents the appended `ElementId.Forest`. Its planet profile (`PlanetStatCatalog.SeedForest`) shapes the planet more than Plant does:

- vegetation coverage 1 (Plant has 0.8), so it builds coverage faster;
- a deep green vegetation tint (strength 0.9);
- some soil, moisture and cloud cover;
- a stronger blue-green atmosphere.

At a majority share both saturate vegetation coverage, so the visible difference is the darker, lusher green. At the same small share Forest measured about 4% more coverage and 14% darker foliage than Plant. `SphereIntroTools.Configure` migrated the existing Forest asset with `SphereCatalogTools.ReseedSphere`. The no-namesake option (`SphereDefinition.NoNamesake`) remains for future spheres that should not represent an element.

## Spirit element

`ElementId.Spirit` (appended) exists ahead of its sphere, which will come from Air + Life. Until then its visualizer color is a gray-blue stand-in (#7A8CAA) in `SphereCatalog.elementColors`; `SeedElementColor` adds a stand-in only for elements without a sphere, and Configure drops stand-ins once a namesake sphere exists. Its planet profile is empty (no globe effect yet). `PlanetStatCatalog.EnsureProfiles` gives every appended element an empty profile, so new elements never break the one-profile-per-element rule; `SphereIntroTools.Configure` calls it and runs `PlanetStatChecks`.

## Crystal sphere and shapes

Crystal (sphere ID 11, element ID 26) uses the faceted violet surface and crystal-cluster icon in Art/Spheres/Crystal, magenta pink #E36CF2 (the pinkest streaks in its texture), and the latisphere voice, which plays under the same shared large-match/breakaway rules as the other sphere voices. Its four units are 1 Stone / 1 Magic / 2 Crystal: a 12-point sphere yields 3 Stone, 3 Magic and 6 Crystal. Stone + Magic unlocks it through the shared recipe rules; it is DEV available and locked normally.

`SphereDefinition.shape` (Sphere or Crystal) is visual only: collision, matching, scoring and the hex footprint always use the round sphere. `SphereShapes` is the single builder every surface goes through (board, ammo, chambers, setup/results previews, discovery reveal, match flash). Crystal bodies are a code-generated pointy-top hexagonal gem (flat front table, triangular crown facets, thin girdle, pointed back) whose corners touch the sphere footprint and whose flat sides face the six board neighbors. They keep facing the camera with a gentle tilt instead of the round spheres' Y spin. Mesh proportions, texture jitter, smoothness and wobble live in `Resources/SphereShapeStyle`.

### Shot deflection

`SphereDefinition.deflectedHits` makes any element sphere a deflector (Crystal: 1). A shot of a different sphere type that touches it bounces off like a boundary, reflecting about the contact normal. That bounce counts as a ricochet everywhere a wall bounce does (the per-shot ricochet bonus on a match and the impressive callout) and plays the definition's `deflectSound` (crystal-hit) instead of the wall ricochet sound. The hit after `deflectedHits` breaks it: the sphere is simply lost (no score, no element contributions, no streak), `breakSound` (crystal-breaking) plays, and the shot takes its cell and resolves matches and breakaways from there. Shots of the same type (Crystal into Crystal) attach normally. `ShotDeflection.Resolve` is the single rule (attach, deflect or break); hit counts live on the board sphere in `SphereDamage`. Crystal goes solid, then cracked, then shatters: a struck deflector shows its definition's `damagedOverlay` (Crystal: `crystal-cracks-v1.png`) over the whole sphere until it breaks. The Crystal smoke checks the overlay and saves a close-up, `Logs/burst-cracked-crystal.png`. The aim guide still stops at the first sphere it touches; it does not predict deflections.

**Every sphere a shot attaches to counts**, not only the one it collided with:
- **Crystals:** when a shot lands, each neighbouring deflector of another type takes the hit a direct contact would give it (`StrikeAdjacentDeflectors`, using the same `ShotDeflection.Resolve`). It cracks, or shatters if it can take no more hits. So a shot that matches Air while landing beside a Crystal still cracks the Crystal.
- **Aliens:** infested neighbours were already expelled by `ClearAdjacentInfestations`, whatever the shot touched.
- **Once per shot:** a deflector is hit at most once per shot (`struckThisShot`), so a crystal the shot bounced off and then landed beside isn't hit twice.

**Matches count before reflections.** When a shot touches a deflector that would bounce it, the game first works out the cell the shot would settle into (`TryChooseAttachCell`, shared with ordinary attachment). If settling there makes a match (`WouldMatch`), the shot attaches and matches instead of bouncing, and the deflector takes its hit as a neighbour. Otherwise it bounces as before.

A shot that shatters a cracked crystal still takes the crystal's cell first, and matches are checked from there.

`ShotContactSmoke` (`SphereIntroTools.Smoke -shotContactSmoke`) runs shots through the real sweep and attach code and checks:
- a crack and then a shatter beside the landing cell;
- an alien expelled beside it;
- match before reflection, and a bounce without the match;
- one hit per shot;
- shatter, then match from the crystal's cell.

Magic has no sphere yet. Elements without a namesake sphere take their visualizer/reveal color from `SphereCatalog.elementColors` (Magic: purple #7A3CE0), falling back to the sphere that contributes most of them. `SphereCatalog.ElementColor` is the one lookup for element colors.

## Match clear visuals

Ordinary shot matches pass their attachment cell to MatchWave, which walks matched hex neighbors in breadth-first layers. Equal-distance branches flash/collapse together. Each layer starts up to 0.035 seconds after the preceding one; long chains compress the interval so the last layer starts within 0.22 seconds. Each sphere flashes white briefly and collapses over 0.20 seconds, keeping the scheduled visual clear within 0.42 seconds plus frame presentation. The shared additive MatchFlare material works on lit and unlit surfaces, including Void, without changing source materials or brightening its persistent halo. No new sprite assets are needed. Scoring, connectivity, release detection, announcements and the existing turn-resolution wait remain immediate/unchanged; the wave is visual only and uses the same rules in every level. Run MatchWaveTools.Configure for shader/graph/timing checks and MatchWaveTools.Smoke with -matchWaveSmoke for the branched visual test.

## Gravity-captured planet streaks

Every breakaway uses a cubic path with randomized downward/lateral controls, then accelerates into a sampled point on the actual receiving sphere. Impact points spread evenly over the lower half of the disc as the camera sees it. That half hangs below the top wall into the play area. Points are lifted onto the globe's camera-facing side and kept off the rim (`PlanetStreakPath.RimLimit`) and the equator (`EquatorClearance`). Visual-only System.Random is independent of board/ammo random sequences. Flights take 0.68-0.80 seconds, preserve the source sphere color and shrink its visible head. Trails stop at the surface and fade for 0.23 seconds instead of being cut off immediately. Each arrival creates a bright additive white-core flash lasting 0.24 seconds, attached to the planet. Impacts start at a visible size, hold peak brightness for 0.045 seconds, then expand and fade. Their dedicated shared material draws over the surface so the planet cannot clip the glow; travelling energy retains normal depth testing. The procedural EnergyFlash shader needs no sprite texture.

A shot match still clears within the MatchWave time budget. Exactly one sphere from the latest wave layer (stable coordinate tie-break) emits a smaller single energy streak when it finishes dissolving; other matched spheres emit none. This representative is a visual cue, with no change to awarded points or elemental totals. Completed-world transitions allow active flights/tails to finish before changing scenes. Per-sphere identities, colors, contribution weights and audio remain catalog-driven.

PlanetStreakTools.Configure checks 500 randomized paths against the planet as `WorldCatalog` places it, for initial downward motion, accelerating approach and endpoint surface geometry. It also checks that impacts span at least three quarters of the radius in height and one and a half radii in width, with at least 100 in the half of the disc nearest the equator. PlanetStreakTools.Smoke with -planetStreakSmoke checks breakaway counts, initial falls, impact flashes, representative selection on tied branches, scores and effect cleanup.

Stone now uses stone-surface-v2.png and stone-icon-v3.png (icon updated from v2), a pale-gray rock/mountain motif, through its shared sphere definition. Its #D0D3D8 color drives both streaks and visualizer bars. The original brown v1 artwork remains archived; the lithosphere voice and 3 Stone / 1 Null contributions are unchanged.

## Setup categories

SphereDefinition.category is an editable SphereCategory enum: Basic, Forces, Weather, Life, Technology, Beyond. All is a setup filter, not an assignable category. Existing elemental spheres, including Air, are Basic except Void (Forces) and Plant Life/Life (Life). Core is Forces and Laser is Technology for data completeness, but these nonselectable roles never create empty collection tabs.

Each setup opens on All. The tab row contains All followed by categories represented by owned, selectable spheres, in the enum order. DEV availability uses the same collection rules and therefore shows all current elemental spheres/categories. New unlocks appear on reopening setup. Filtering repacks visible tiles, starts the collection at the top, and preserves the chosen loadout and Begin gating. Hidden collection previews disable their separate render stages/cameras. When all categories do not fit, the row supports horizontal scrolling and arrow navigation. No per-world category lists or new art assets are needed.

Category tabs use dim, nearly neutral gray for inactive labels/borders. The active tab keeps its warm highlight and shows a small white-gold light immediately before its label. TabSelectionLight renders the soft glow directly as UI geometry, with no sprite or texture asset. Space is reserved in every tab so changing the active category does not shift the labels.

## Descriptions

Each definition has a short player-facing `description` (required, at most `SphereDefinition.MaximumDescriptionLength` = 160 characters). It says, in plain words, what the sphere brings to a planet (e.g. Water: "A flowing element that fills oceans and aids in humidity."); clearing spheres is a given and isn't repeated. For now it appears only on the results screen when a sphere is discovered: beneath the name in the recipe reveal, and beside the sphere under its name in the natural-discovery modal. A dedicated description screen and setup viewing are planned later. Descriptions will need revisiting when broad planet stats (such as Humidity) arrive.

`ContributionSummary()` also builds an exact yield line from `contributions` (largest share first, unallocated units omitted, Core empty), e.g. Ice → "Ice 50% · Water 25%", for later detail screens. **Validate Sphere Catalog** checks descriptions and summaries; results and recipe-reveal smoke checks confirm the description is shown for each discovery.

## Retired elements

Element IDs are saved as numbers, so an unused element is retired rather than deleted: it keeps its slot with `[Obsolete]`, which also hides it from Unity dropdowns. `ElementIds.IsRetired` and `ElementIds.IsActive` read that attribute. Retired elements get no planet profile (`EnsureProfiles` removes leftovers), and sphere contributions, namesakes, contribution limits and recipes reject them. Tree (ID 37) is retired as `RetiredTree`; Forest covers it.

## Fish sphere

Fish (ID 17) is orange (#F76B0D, from the icon; close to Fire's orange-red) and uses the biosphere voice. It reuses Water's surface texture with its own `fish-icon-v2.png`. It contributes 2 Fish, 1 Life and 1 Null, in the Life category. Life + Water unlocks it.

Spheres whose art doesn't follow the `<label>-{surface,icon}-v1.png` pattern are listed in `SphereCatalogTools.ArtOverrides` (Stone's v2 art, Fish borrowing Water's surface). `ImportSphereArt` imports whichever files a folder has. `SphereIntroSmoke` checks each sphere's breakaway yield against its contribution lines.

## Brick sphere and smashing

Brick **smashes** (`SphereDefinition.smashesOnImpact`, with `smashSound` `Audio/brick-break.mp3`). This is sphere data, not a Brick-only branch: validation requires a smash sound on a matchable sphere, and `ShotSmash.Smashes` is the single rule. Its description ends "Smashes most spheres it hits."

- A Brick shot smashes the first sphere it touches and takes its cell, then resolves matches and breakaways from there as any placed shot does. It never flies on.
- The smashed sphere is lost like a broken deflector: no points, no elements, and it counts as neither a match nor a breakaway. Only the shot's own match counts.
- Not smashed: spheres with `resistsSmash` (Brick, Metal), the core, and an infested sphere. The shot attaches beside these as usual, so an alien is knocked off while its sphere stays.
- A deflector (Crystal) doesn't deflect a Brick: it is smashed at once. A snowball (Ice Age) is always smashed, whatever it was before, and shatters as a snowball does.
- Sound and particles: the smashed sphere's `smashedSound` if it has one (Crystal and Glass: crystal-breaking; Sand: sandfall), else the shot's `smashSound`. It bursts with its own `lostBurst` (Crystal and Glass shatter, Sand crumbles), else the shot's `smashBurst` (crumble) in its color.
- Seeding (`SphereCatalogTools.SeedSmashing`) runs once, while Brick has no smash sound, so Inspector edits stay.
- Tests: the sphere catalog validation checks the data and the rule. `SphereIntroTools.Smoke -brickSmoke` fires real pointer Brick shots: Fire, Crystal, Glass and Sand are smashed with their sounds and no points, elements, match or breakaway; Brick, Metal, the core and an infested sphere (its alien knocked off) are not; and a Brick that smashes into a match of three Bricks scores only those three. The Ice Age smoke checks a Brick smashing a snowball. Render: `Logs/Brick-smash.png`.

## Sand sphere and erosion

Sand (ID 18) is pale yellow (#FADE9B, between the icon's highlights and mid-tones), uses the lithosphere voice, and contributes 1 Sunlight, 2 Sand and 1 Null. Wind + Stone or Sunlight + Stone (sun-baked stone, restored as an early route) unlocks it. Wind has no sphere yet, so this recipe becomes reachable once one supplies Wind.

Sand **erodes**: `SphereDefinition.erodesOnMiss` with `erodeSound` (`Audio/sandfall.mp3`). This is sphere data, not a Sand-only branch; validation requires an erode sound on a matchable sphere. After any shot of a matchable sphere that makes no match (it attaches without matching, breaks a Crystal without matching, or is lost out the bottom):

1. The eroding sphere farthest from the core disappears (`ErosionTarget`; ties go to the lower, then leftmost cell). It gives no points or elements, plays its sound, dissolves and bursts into particles (see Lost-sphere bursts).
2. Anything it was holding then falls away as a normal breakaway, with scoring, elements and audio. On an attached shot this is the same breakaway as the shot's own.
3. The ammo check (`TryLoadFromRing`, at the next load) runs after all of this, so eroding the last sand replaces Sand in the cannon and chambers.

A hazarded cell (`IsHazarded`, currently: infested by an alien) doesn't count as its sphere type, so infested sand never erodes; future hazards join that one check. Laser shots aren't matchable, so they never trigger erosion. A shot of an eroding sphere (Sand) never triggers erosion either: firing sand piles sand up. Otherwise a lone last sand could never be matched, because each new Sand shot, being the farthest, would slip away at once. Crystal breaks and erosion share `LoseSphere` (remove without points, dissolve, play the sphere's sound).

`ErosionSmoke` (`SphereIntroTools.Smoke` with `-erosionSmoke`, DEV mode) uses real pointer shots on test boards with rotation held at 0. It checks:
- a miss erodes the farthest non-infested sand with sandfall and grains;
- a Sand shot that makes no match erodes nothing, so two Sand shots beside a lone sand match it;
- a farther infested sand is skipped;
- what the sand held falls away and scores, with no Sand from the eroded sphere;
- after the last sand erodes, the cannon and chambers drop Sand;
- a matching shot erodes nothing;
- infested sand alone erodes nothing;
- a lost shot erodes and drops what the sand held (called directly, since the lost-shot path calls the same method).

## Lost-sphere bursts

A sphere lost without points (eroded, or broken by a shot) bursts into particles where it was. This happens in the shared `LoseSphere` step, using the definition's `lostBurst` (`None`, `Crumble`, `Shatter`) and `lostBurstColor` (fully transparent means the sphere's own color). `SphereBursts.Spawn` builds the burst from the matching profile in `SphereShapeStyle`:
- **Crumble:** grains that sag and fall.
- **Shatter:** fewer, slightly larger shards that fly outward fast, with almost no gravity and about half the lifetime, so it reads as breaking glass.

Both share the saved particle material `Art/Effects/sphere-crumble.mat` (`burstMaterial`), so builds include its shader. Sand crumbles in its own color, and Crystal shatters in purple (#9B5AEB). `SeedLostBurst` only sets a burst that is still unset, so later Inspector edits stay. The erosion smoke checks the crumble and the Crystal smoke checks the shatter. Close-ups: `Logs/burst-crumble.png` and `burst-shatter.png`.

Civilization uses its house icon (`civilization-icon-v2.png`) so it no longer resembles Sand. The art table (`ArtOverrides`) is the single source for spheres whose art doesn't follow the default file names, and `ReapplyArt` updates an existing sphere asset from it.

## Civilization and xenosphere

Civilization contributes 2 Civilization, 1 Human and 1 Null, uncapped. `SphereIntroSmoke 12` checks its yield.

When one breakaway frees at least `InfestationModifierDefinition.breakawayVoiceMinimum` (default 2) infested spheres, the infestation's `breakawayVoice` (`Audio/Voice/xenosphere.mp3`) plays through `LevelAudio.Announce`. Both are modifier data seeded by `InfestationTools.Configure`. The erosion smoke drops two, then one, infested sphere with real shots and expects xenosphere only for two.

## Sphere seed table

`Editor/SphereSeeds.cs` holds each sphere's authored starting data in one table: label, display name, namesake element, color, role, starter flag, category, voice, description, contributions (with any caps), Null units, natural weight, and an optional `extra` step for traits beyond the common fields (Crystal's shape and deflection, Sand's erosion, Void's glow). `SphereCatalogTools.Configure` seeds a new asset from its entry, and `ReseedSphere` and `SeedNaturalWeight` re-apply parts of an entry to existing assets. Existing assets otherwise keep their Inspector edits. This replaced the per-ID branches for categories, descriptions, voices and contributions; a new sphere is now one entry here, plus its ID, its art (default file names or an `ArtOverrides` entry) and its recipes.

## Bird sphere

Bird (ID 19, the existing `ElementId.Bird`) is sky blue #78BEF5, sampled from its feather surface. It uses `bird-surface-v1.png` and the red-bird `bird-icon-v2.png` through `ArtOverrides`, plus the biosphere voice and the Life category. It contributes 2 Bird, 1 Life and 1 Air. Life + Air and Life + Wind both unlock it. Wind has no sphere yet, so the second recipe becomes reachable once one supplies Wind. Bird's planet profile is empty for now (`EnsureProfiles`), so it doesn't change the globe yet. `SphereIntroSmoke 19` covers it.

## Metal sphere

Metal (ID 20, the existing `ElementId.Metal`) is dark gray #5A6170, uses its brushed-steel surface and ingot icon (`metal-{surface,icon}-v1.png`), the ferrosphere voice and the Basic category. It contributes 2 Metal and 2 Null. Lava + Stone unlocks it, and until then it can occur naturally (weight 1). With the Lava sphere, Lava + Stone is reachable too. Its planet profile is empty for now. `SphereIntroSmoke 20` covers it.

Metal is the element that Magnet and Tools will contribute, and spheres that contribute Metal won't be repelled by magnets.
## Wind sphere

Wind (ID 21, the existing `ElementId.Wind`) uses `wind-{surface,icon}-v1.png` and the atmosphere voice. It is the first sphere in the Weather category. Its color is pale lavender-white #DCD6F5, taken from the art, instead of pure white, so its bars stay distinct from Void's and Air's near-white ones. It contributes 1 Wind, 2 Air and 1 Null. Air + Air unlocks it (a self-recipe like Forest's Plant + Plant), and so does Sunlight + Air.

With Wind available, Sand's Wind + Stone recipe and Bird's Life + Wind recipe can now be reached. The Wind element already had a planet profile (`WeatherActivity` 1), so Wind stirs up the planet's weather. `SphereIntroSmoke 21` covers it.

The category smoke (`-sphereCategorySmoke`) now takes its expectations from the catalog: categories with no owned sphere must have no tab, and each filter must show as many tiles as the player owns in that category. It used to hard-code empty Weather, Technology and Beyond tabs and fixed Life counts, which broke as soon as Civilization, Magic and Fish were added. It no longer assumes Void is the only Forces sphere, or that a particular recipe earns a Life sphere: in normal mode it unlocks a sphere from the first category the player doesn't own yet and checks that category's new tab and filter. It passes in DEV and normal mode.
## Lava sphere

Lava (ID 22, the existing `ElementId.Lava`) uses `lava-{surface,icon}-v1.png`, the pyrosphere voice (shared with Fire) and the Basic category. Its color, deep red-orange #CC2A14, is darker and redder than Fire's #FF5618 so their bars stay apart. Lava is self-lit (`unlit`) with an orange `SphereGlow` (strength 0.35), using the same data-driven glow Void uses. It contributes 2 Lava, 1 Fire and 1 Null. Fire + Stone unlocks it, and that makes Metal's Lava + Stone recipe reachable.

Lava's planet profile: Magma 1 (the glowing fissures), Temperature 0.3 (only slight warming), GeologicalActivity 1 and TerrainRuggedness 0.4. `SphereIntroSmoke 22` covers it.
## Mountain sphere

Mountain (ID 23) adds the appended `ElementId.Mountain`. It has its own icon (`mountain-icon-v1.png`) and borrows Stone's surface through `ArtOverrides`, tinted pale purple. Its bar and streak color is pale purple #A893D6, and it uses the lithosphere voice and the Basic category. It contributes 1 Mountain, 2 Stone and 1 Null. Stone + Stone unlocks it, a self-recipe.

`SphereDefinition.surfaceTint` is a new general field. It is multiplied over the surface texture wherever a sphere is drawn: board, ammo and chambers through `ApplySurface`, and setup, Results and the discovery reveal through `SpherePreview`. White, the default, leaves the texture unchanged. Mountain uses a warm tint, #FFDEFF, because the cool scene lighting pushes Stone's mid-gray texture toward blue; the tint can be tuned in the Inspector. Validation allows only Mountain to tint for now.

Mountain raises the land much more than Stone does. The planet has no separate land-height stat: land shows as high when less of it is under the sea, and sea level comes from the SurfaceWater stat. So Mountain's profile has SurfaceWater -0.7, which lowers the sea so the land stands out of it. It also has TerrainRuggedness 1 and Mineralization 0.15. Stone only affects ruggedness and minerals, never sea level. With 400 Water each, Water + Stone leaves the planet fully under water (sea cover 1.00), while Water + Mountain leaves two-thirds of it as land (0.33). Catalog validation checks that comparison.

The profile is set with the new general `PlanetStatCatalog.SeedEffects(element, effects…)` instead of a per-element method. `SeedForest` predates it and could move to it later. `SphereIntroSmoke 23` covers the sphere.
## Obsidian sphere

Obsidian (ID 24) uses `obsidian-{surface,icon}-v1.png`, the lithosphere voice and the Basic category. Since the revised catalog (2026-12-18) it is its own element (`ElementId.Obsidian`, 87): it contributes 2 Obsidian, 1 Void and 1 Stone, and Obsidian + Spark makes Magnet. Its planet profile is a modest rugged, mineral land (TerrainRuggedness 0.5, Mineralization 0.4). Lava + Water unlocks it.

It is black, with a hint of purple (#231C2E) so its streak isn't pure black. Its purple glow (#9650FF, strength 0.4) uses the same `SphereGlow` data as Void and Lava, and it shows on the board, the ammo, the chambers and every preview. Unlike Lava, it isn't self-lit, so its glassy surface still catches the light. `SphereIntroSmoke 24` covers it.
## Volcano sphere

Volcano (ID 25) adds the appended `ElementId.Volcano` and uses `volcano-{surface,icon}-v1.png`, the lithosphere voice and the Basic category. It contributes 2 Volcano and 1 Mountain, with no Null, so each gets a third of its points more than a four-unit sphere would. It also lists Lava at 0 units. A 0-unit line adds nothing, but it puts that element on the visualizer whenever the sphere is in the loadout. Volcano erupts Lava, and that Lava gives Lava when it breaks away, so the Lava bar must show even with no Lava sphere in the loadout. Player-facing yield lists leave 0-unit lines out, and a sphere must give at least one unit. Mountain + Lava unlocks it.

Fire (#FF5618), Lava (#CC2A14) and Fish (#F76B0D) already cover red through orange, so Volcano's color is amber-orange #F59628, between Fish and Sunlight, to keep its bars distinct. A mild orange glow (strength 0.25) brings out its lava cracks.

Its planet profile, seeded with `SeedEffects`: Magma 1 (the glowing fissures), GeologicalActivity 1, Temperature 0.25 (slight), CloudCover 0.25 and CloudDarkness 0.5 (a few ash-darkened clouds), Pollution 0.2, SurfaceWater -0.4 (new land) and TerrainRuggedness 0.8. Its Mountain and Lava units add their own profiles on top, so a Volcano world is hot, active and high. `SphereIntroSmoke 25` covers it.

Volcano **erupts**: `SphereDefinition.missEruption` (Lava) with `eruptSound` (`Audio/magma.mp3`), `eruptSeconds` 1.1, `eruptShake` 0.05 sphere diameters and `eruptShakeRate` 30 per second (`EcoSphereEruption`). This is sphere data, not a Volcano-only branch; validation requires another ordinary sphere that doesn't erupt itself, and an erupt sound. After any shot of a matchable sphere that makes no match (the same misses that erode Sand, including a shot lost out the bottom), each kind of erupting sphere on the board erupts once:

1. A random cell next to one of its spheres is chosen (seeded from the world). The cell may be empty, or hold another sphere, which is replaced: whatever rode on it (an alien, smog, frost) goes with it. It never touches the core, and never holds another erupting sphere, a sphere already of the eruption's kind, a snowball or a natural sphere. Infested or snowballed Volcanoes don't erupt, and nothing erupts while the board is frozen (Stasis).
2. The Lava swells out of the Volcano into the cell while the magma sound plays. The Volcano vibrates meanwhile, easing off as the Lava arrives, and settles back on its cell.
3. The Lava is **natural**, like a world's natural placements: it is marked in `BoardRules.Natural`, one of the sphere marks that travel with a sphere (Chaos, Bloom, Time Warp), and `IsNaturalPlacement` reads that mark. So it is never offered as ammo, and the cannon's choices don't change. Chaos, Seed, Ice Age and smog leave it alone, as they do natural spheres, and releasing it in a breakaway discovers Lava. Its mark is forgotten once the sphere is gone (`ForgetEmptyNatural`, before each shot and after each miss), and when Transmute changes its type.

`EruptionSmoke` (`SphereIntroTools.Smoke` with `-eruptionSmoke`, DEV mode) uses real pointer shots on test boards with rotation held at 0. It checks:
- three misses each erupt Lava beside the Volcano, never beside the core, to magma (`Logs/Eruption.png`). The Volcano vibrates a little around its cell while it erupts, then stops back on it, with the Lava at full size in its cell. The Lava is natural and never offered as ammo, and its mark goes once it is removed;
- with every free cell beside the Volcano taken, the Lava replaces exactly one of the Stones there, which is gone once covered (`Logs/Eruption-replace.png`);
- a match, an infested Volcano and a lost power-up shot erupt nothing; a lost ordinary shot erupts.
## Lightning sphere

Lightning (ID 26, the existing `ElementId.Lightning`) uses `lightning-{surface,icon}-v1.png`, the electrosphere voice (shared with Spark; it was atmosphere until Spark arrived, re-applied by `SphereCatalogTools.ReapplyVoice`) and the Weather category. Its color is blue-white #B0C8FF, bluer than Void's and Wind's near-whites and paler than Bird's sky blue. It has a mild blue glow (strength 0.3). It contributes 3 Lightning and 1 Null. Air + Fire, Wind + Fire, Spark + Spark or Plasma + Air unlocks it. It awards the Arc Beam, with Storm and Spark.

Its element's planet profile was already in place: ElectricalActivity 1 and WeatherActivity 0.5. `PlanetStats.CloudLightning` (cloud cover × weather activity × electrical activity) measures lightning inside actual storm clouds. The Air unit supplies cloud cover, so a Lightning world has the clouds the lightning lives in. `SphereIntroSmoke 26` covers it.

## Spark sphere

Spark (ID 74) adds the appended `ElementId.Spark`. It is a lesser Lightning: a crackle of static struck from metal and stone.

- **Look:** pale blue-white #D6E2FF, Lightning's hue a little lighter (Lightning is #B0C8FF), with a fainter blue glow (0.2 against Lightning's 0.3). Its icon is `Spark/spark-icon-v2.png` and its surface `Spark/spark-surface-v1.png`, a copy of Lightning's surface lightened 30% toward white (256×128), both through `ArtOverrides`.
- **Category and voice:** Weather, and the electrosphere voice, which Lightning now shares.
- **Contribution:** 2 Spark, 1 Lightning and 1 Null, so Spark leads its own sphere (the self-match rule for Spark + Spark).
- **Made by:** Metal + Stone.
- **Feeds:** Spark + Spark → Lightning, Spark + Oil → Fire, Spark + Mud → Life, Spark + Metal → Magnet. The last three stand in for Lightning's own pairings (Lightning has Mud + Lightning and Metal + Lightning).
- **Power-up:** its voiced large matches and breakaways award the Arc Beam, like Lightning and Storm (`PowerupTools.AmmoPowerups`).
- **Planet profile:** Lightning's, scaled to 0.35 (`PlanetStatCatalog.ScaledProfiles`): ElectricalActivity .35, WeatherActivity .175, the same small heat and aurora nudges and the same atmosphere color at 0.35 of the strength. Like Lightning it adds no clouds, so it only storms inside clouds that other elements bring. `PlanetStatChecks` checks the echo and that a Spark storm is well under a Lightning one.
- **Reachability:** Metal occurs naturally and Stone is found in Genesis Beta, so Spark comes in the first round of `ProgressionTools`. Spark + Spark then makes Lightning reachable a round earlier than before.

Checks: the sphere catalog checks its identity (color, glow, art, contribution, voice shared with Lightning) and its five recipes. `SphereIntroSmoke 74` plays it in a real level and then, outside DEV, discovers each recipe that makes it or uses its element through completed worlds' element totals.

Its world shows lightning flashes inside the clouds (see Planet-stats.md, clouds).
## Plasma sphere

Plasma (ID 75) adds the appended `ElementId.Plasma`: fire driven past its limit into a glowing, charged gas.

- **Look:** pink-violet #BA48E6, between Gravity's blue-violet and Crystal's lighter orchid. Its art is the default `plasma-{surface,icon}-v1.png`.
- **Category and voice:** Forces, and the pyrosphere voice, which it shares with Fire.
- **Contribution:** 2 Plasma, 1 Fire and 1 Null, so Plasma leads its own sphere (the self-match rule for Plasma + Plasma).
- **Made by:** Fire + Lightning, Fire + Fire (Fire's sphere gives 3 Fire) or Sunlight + Sunlight (Sunlight's gives 3 Sunlight). Fire + Fire puts it in the first round of `ProgressionTools`.
- **Feeds:** Plasma + Plasma → Sunlight, Plasma + Void → Sunlight, Plasma + Air → Lightning.
- **Power-up:** its voiced large matches and breakaways award the Plasma Beam, which Technology and Robot no longer award.
- **Planet profile:** Temperature .15 (slight warming, on top of its Fire unit) and Aurora .15 (a faint aurora), seeded with the secondary effects (`SeedSecondaryEffects`). `PlanetStatChecks` checks both stay small.

Checks: the sphere catalog checks its identity and its six recipes; `PlasmaBeamTools.Validate` checks that Plasma alone awards the Plasma Beam. `SphereIntroSmoke 75` plays it in a real level and discovers all six recipes through completed worlds.

## Diamond sphere

Diamond (ID 76) adds the appended `ElementId.Diamond`: carbon crushed into flawless crystal.

- **Look:** white #F2F6FC, with its default `diamond-{surface,icon}-v1.png` art.
- **Category and voice:** Basic, and the lithosphere voice.
- **Contribution:** 2 Diamond and 2 Null.
- **Made by:** Coal + Gravity or Ice + Magic.
- **Feeds:** Diamond + Magic → Crystal, Diamond + Sunlight → Rainbow, Diamond + Metal → Tools. Diamond + Metal gives a shorter way to Tools, so `ProgressionTools` now reaches every sphere in 10 rounds instead of 12.
- **Planet:** its element raises the appended `Sparkle` stat (profile: Sparkle 1), which scatters small, brief glints over exposed land. See Planet-stats.md, Sparkles.

Checks: the sphere catalog checks its identity and its five recipes, `PlanetStatChecks` checks that only Diamond sparkles, and `SphereIntroSmoke 76` plays it in a real level and discovers all five recipes through completed worlds.

## Dust sphere

Dust (ID 77) is the sphere for the existing `ElementId.Dust`: fine grit worn from stone and lifted by the wind.

- **Look:** pale purple-gray #C4B8CE, with its default `dust-{surface,icon}-v1.png` art.
- **Category and voice:** Weather, and the atmosphere voice.
- **Contribution:** 2 Dust, 1 Air and 1 Null.
- **Made by:** Stone + Air or Sand + Air.
- **Feeds:** Dust + Water → Mud, Dust + Ocean → Sand, Dust + Dust → Stone, Dust + Sunlight → Sand. Sand + Water → Mud was added alongside.
- **Shot:** a crumbling shot (`SphereDefinition.crumblesOnOtherContact`, the shared rule in `EcoSphereCrumble.cs`). When a Dust shot touches a sphere of another type (the core, a snowball or an infested sphere included) and the cell it would settle into touches no Dust, it falls apart in flight. It bursts into its lost-sphere particles (Crumble), plays its `crumbleSound` (`Audio/dust.mp3`), and the turn goes on like a missed shot (it counts as lost, and erosion follows as after any miss). As long as it settles touching Dust (a wildcard counts) it stays, even when it struck or also touches other spheres, so it can only build on Dust already on the board. Walls still bounce it.
- **Planet:** its element draws the planetary ring (the `Ring` stat; Gravity makes it more visible), adds a little cloud cover (.15) and greys the clouds (`CloudDarkness` .3), on top of its existing sediment and haze. See Planet-stats.md, Planetary ring.

Checks: the sphere catalog checks its identity, the crumbling rule (only Dust has it) and its seven recipes. `SphereIntroTools.Smoke -sphereIntroSmoke 77` plays it in a real level and discovers its six Dust recipes through completed worlds. `SphereIntroTools.Smoke -dustSmoke` fires real pointer Dust shots: they crumble against Fire, Stone, Crystal and the core with the dust sound and a burst, leaving the board unchanged; a shot that strikes Fire but settles beside Dust stays; and they settle and match against Dust. Renders: `Logs/Dust-crumble.png`, `Logs/Dust-beside-dust.png`.

## Tools sphere

Tools (ID 27) adds the appended `ElementId.Tools` and uses `tools-{surface,icon}-v1.png` (a leather-brown surface with a crossed hammer and wrench), the technosphere voice and the Technology category. It contributes 2 Tools, 1 Civilization and 1 Metal, with no Null. Human + Metal unlocks it. Human has no sphere yet, so outside DEV, Tools stays locked until Human exists.

Its color is light gray #AAAFB8, darker than Stone's pale gray #D0D3D8 so their bars stay apart. Because it contributes Metal, magnets won't repel Tools shots once Magnet exists. Its Civilization and Metal units use their existing planet profiles, and the Tools element's own profile is empty for now. `SphereIntroSmoke 27` covers it.
## Moon sphere and freed spheres

Moon (ID 28) adds the appended `ElementId.Moon`. It uses `moon-{surface,icon}-v1.png` (a cratered gray surface with a gold crescent), the stellarsphere voice and the Forces category. Its color is pale yellow #E6E08A, more lemon than Sand's peachy #FADE9B. It contributes 3 Moon and 1 Gravity, with no Null. Mountain + Void unlocks it. Its world gains orbiting moons, one to three depending on how much Moon it has (see Planet-stats.md, Moons). Its Gravity bar uses the Gravity sphere's violet.

**Stays when freed.** `SphereDefinition.staysWhenFreed` is general sphere data; only Moon sets it for now. Every breakaway asks the shared `FallingAfterBreak` instead of `BoardRules.Disconnected`: normal shots, lost shots (erosion) and the laser. It drops from the falling set any cut-off sphere that stays when freed, unless it is hazarded (currently: infested). **Floating anchors:** once a freed sphere has settled (it was already free when the last resolution ended), it anchors anything attached to it, the way the core anchors the cluster. Shots that land on a floating Moon stay, and so does whatever attaches to them. A sphere cut loose in the current breakaway still keeps only itself, so the chunk it broke off with falls. If the Moon is matched away, what hung on it breaks away in that same resolution. `FreedSphereSmoke` checks two real shots chaining onto a floating Moon with nothing released.

- **What happens to it:** that sphere keeps its cell, earns nothing and doesn't count as released.
- **What it held:** anything that hung only from it still falls and scores as a normal breakaway.
- **Hazarded:** a hazarded Moon falls like any other sphere.
- **Clearing it:** a freed Moon can still be matched, the laser can still remove it, and a later shot can reconnect it. The level still completes only once the board is empty, so freed Moons have to be matched.

**Freed glow.** `freedGlowColor` and `freedGlowStrength` (Moon: pale blue #AAD2FF at 0.55) draw a halo only while a board sphere is freed. `RefreshFreedGlows` runs after every resolution and adds or removes each board sphere's "Freed glow" to match `FreedCells()`. Ammo, chambers, previews and connected Moons never get it, because the glow belongs to the board rule and not to the sphere's look. `SphereGlow.Create` gained a general overload (any tint and strength) that both the definition glow and the freed glow use.

`FreedSphereSmoke` (`SphereIntroTools.Smoke -freedSphereSmoke`) fires a real pointer shot. A Fire match cuts a Moon off from the core, and the smoke checks that:
- that Moon stays, with the pale blue freed glow;
- the Stone it held and an infested Moon fall, two released, and the shot scores;
- a Moon touching the core doesn't glow;
- Moon ammo and the cannon don't glow;
- linking the Moon back to the core removes its glow.

Close-up: `Logs/burst-freed-moon.png`. `SphereIntroSmoke 28` covers the sphere's data. The board builder and real-click shot that the erosion and freed-sphere smokes share now live in `EcoSphereTestShots.cs` (`SetTestBoard`, `RealShot`).
## Reptile, Mammal and Human

The animal chain uses the existing Reptile, Mammal and Human elements and their art folders (`<label>-{surface,icon}-v1.png`: scales, fur and clay). All three are in the Life category.

- **Reptile** (ID 29) is olive green #8DB83A, apart from Plant's and Forest's greens. It uses the biosphere voice and contributes 2 Reptile, 1 Life and 1 Null. Fish + Stone or Fish + Mud unlocks it.
- **Mammal** (ID 30) is red-brown #A55A2A, darker and redder than Mud. It uses the biosphere voice and contributes 1 Life, 2 Mammal and 1 Null. Reptile + Life unlocks it.
- **Human** (ID 31) is warm peach #F7C4A5. The notes asked for pale pink, but Life already has the rosy pink #F6B7CD, so the warmer peach keeps their bars apart. It uses the politosphere voice and contributes 3 Human and 1 Null. Mammal + Fire unlocks it.

**Beast** (ID 34) and **Livestock** (ID 35) branch off the chain, each with a new appended element (`ElementId.Beast`, `ElementId.Livestock`) and its own art (a gray wolf on charcoal fur; a cow on black-and-white hide). Both use the biosphere voice and the Life category.

- **Beast:** warm gray #7E7A78, lighter and warmer than Metal, darker than Tools and Stone. It contributes 1 Life, 1 Mammal and 2 Beast. Mammal + Forest unlocks it.
- **Livestock:** cream white #F4EFE4, kept off Void's and Air's bluish whites. It contributes 1 Mammal, 2 Livestock and 1 Null. Mammal + Human or Beast + Human unlocks it.

Neither element changes the planet yet. `SphereIntroSmoke 34` and `35` cover them.
With a Human sphere, the existing Human recipes can be reached: Human + Void (Magic) and Human + Metal (Tools). The Human element's planet profile was already in place for city lights. Catalog validation checks all three in one data-driven loop. `SphereIntroSmoke 29`, `30` and `31` cover them, and the city-light smoke passes with Human as a sphere.
**Storm** (ID 36) and **Rainbow** (ID 37) are Weather spheres with new appended elements (`ElementId.Storm`, `ElementId.Rainbow`).

- **Storm:** gray #707682, atmosphere voice, art `storm-{surface,icon}-v1`. Wind + Water or Wind + Lightning unlocks it. Its planet profile thickens and darkens the clouds (CloudCover .4, CloudThickness .6, CloudDarkness .6), stirs the weather for more lightning (WeatherActivity .6, ElectricalActivity .4), and raises humidity (Moisture .5).
- **Rainbow:** chromasphere voice, art `rainbow-surface-v1` with the `rainbow-icon-v2` icon. Sunlight + Storm or Sunlight + Crystal unlocks it. Its planet profile raises the `Rainbow` stat (.6), a moderate boost to the planet's rainbows next to the subtle share from Sunlight with water (see Planet-stats.md, Rainbows).
- **Color gradients:** a sphere can carry an optional `colorGradient` (`SphereDefinition.HasGradient`, `ColorAt`; `SphereCatalog.ElementGradient`). Rainbow's runs red, orange, yellow, green, blue, violet. The visualizer's element bar (`EnergyBarGraphic`, drawn as a strip of columns) and the aiming line show the full gradient. Everywhere else that needs one color uses the representative `color`.

## Gravity sphere and shot fields

Gravity (ID 32, the existing `ElementId.Gravity`) is violet #7B3FE4. It uses `gravity-{surface,icon}-v1.png`, the stellarsphere voice and the Forces category, and contributes 3 Gravity and 1 Void. Moon + Void unlocks it.

**Shot fields** are general sphere data that bend shots in flight. Gravity pulls; Magnet will push.

- **`fieldStrength`** (−1 to 1): positive pulls and negative pushes. The value is how sharply a shot turns right at the sphere's surface (1 = a curve one sphere across), so it stays the same at any board scale. It fades smoothly to nothing at `fieldRange` (in sphere diameters).
- **Groups:** every field sphere adds its own pull. `fieldGroupBonus` also strengthens each sphere by its connected same-type group (0.5: each sphere of a group of three pulls twice as hard), so gathered fields grow faster than their count.
- **`fieldIgnoresShotsContributing`:** lists elements whose shots pass unaffected (Magnet: Metal).
- **Hazards:** hazarded (infested) spheres exert no field.

Gravity: strength 0.25, range 3.5, group bonus 0.5, and it pulls every shot.

`ShotField` holds the sources, and `EcoSpherePrototype.FieldFor(shot type)` builds it from the board. Shots keep their speed; only their direction turns, and only the part of the pull across the path bends it. The live projectile advances through a field in `ShotField.StepLength` (0.1) steps, each one an ordinary straight sweep with the usual walls, deflectors, attachment and bottom (`AdvanceStraight`). `ProjectileSimulation.Trace` bends the aim guide with the same field and steps, so the guide shows the curve the shot will actually take.

`ShotFieldSmoke` (`SphereIntroTools.Smoke -shotFieldSmoke`) fires real pointer shots at the same cell past three plain Stones, one Gravity sphere and a group of three:

| Board | Sideways pull (world units) |
| --- | --- |
| Plain Stone | 0 |
| One Gravity sphere | 0.12 |
| Gravity group of three | 0.34 |

The shot tracks the guide's curve to within 0.001. The smoke also checks falloff, range, a negative push, exemptions and that hazarded spheres exert no field. `SphereIntroSmoke 32` covers the sphere. The freed-sphere, erosion, crystal and gameplay smokes still pass with the stepped flight.
## Magnet sphere

Magnet (ID 33) adds the appended `ElementId.Magnet`. It uses `magnet-{surface,icon}-v1.png`, the magnetosphere voice and the Forces category. Its color is cobalt #3A4FD0, more violet than Water's #1464E1. It contributes 2 Magnet, 1 Metal and 1 Null. Metal + Lightning unlocks it.

**Push.** Magnet uses the shared shot field with a negative strength: −0.15, range 3, and group bonus 1.0, so each magnet in a group of three pushes three times as hard. Its exemption list holds Metal, so shots of spheres that contribute Metal pass freely: Metal, Tools and Magnet itself. One magnet is a mild push. A straight shot at a lone magnet still connects, because a head-on shot has no sideways component to push. Groups push noticeably.

**Aurora.** The Magnet element raises an appended `Aurora` stat (profile: Aurora 1). `PlanetAurora` draws it on the live planet and on Results/System previews, the same way `PlanetClouds` does. It is an irregular oval of curtains around each magnetic pole, rather than a glowing cap.

- **Shells:** two transparent additive shells just above the planet: a lower one at 1.03 and a fainter, taller one at 1.055 for height. Both use `EcoSphere/Planet Aurora` (`Art/Planets/planet-aurora.mat`).
- **Masks:** the curtain mask (`aurora-curtain-mask-v1`) wraps around the pole. Its bright lower edge sits on the equatorward side of the oval, and its streaks rise poleward. Two samples of the distortion mask (`aurora-distortion-mask-v1`) drift at different speeds and directions: one sweeps around the pole and the other wanders slowly the other way. Together they make the curtains advance, recede and break apart without an obvious repeating rotation.
- **Surges:** waves travel around the ring (`_SurgeWaves`, 2, a whole number so the ring stays seamless). Each one washes the curtains up to `_Surge` (8°) toward the equator and then recedes over about 7 seconds (`_SurgeSpeed`), brightening a little as it pushes out. A slow breath also swells and settles the whole oval, and the noise keeps neighbouring waves out of step.
- **Color:** pale green along the lower edge, fading to fainter red higher up, with near-white only in the brightest folds. The green/red balance drifts slowly, and the upper shell leans red.
- **Shape:** the magnetic axis is tilted 12° from the spin axis. Since the shells turn with the globe, the oval sweeps toward and away from the viewer as the planet rotates. A matching southern aurora is on a strength slider.
- **Driven by the stat:** more Aurora brightens the curtains and widens the oval from about 17° to 30° from the pole, roughly a quarter of the hemisphere at full strength. The curtains are 22° tall.
- **Tuning:** oval size, curtain height, tilt, repeats, drift, advance, breakup, colors and red reach are on the material. Brightness and shell sizes are on `PlanetVisualStyle`.
- **Pause:** the curtains hold while the game is paused.
- **Setup:** `PlanetAuroraTools.Configure` imports both masks (linear, 256px; the curtain mask repeats around the ring and clamps vertically), builds the material and validates it.
**Tests.** The shot-field smoke checks Magnet with real shots:
- a Magnet group pushes a Stone shot 0.10 away from it, along the aim guide;
- a Metal shot passes the same group untouched;
- a straight shot at a lone magnet lands beside it.

The planet smoke (`-planetMoonSmoke`) checks the aurora:
- two shells; off without the stat; more Aurora brightens the curtains and widens the oval; over eight frames 0.6 s apart from above the pole the lit area keeps swelling and receding (`Logs/Planet-aurora-pole-0..7.png`) (`Logs/Planet-aurora-half.png`, `Planet-aurora.png`, `Planet-aurora-later.png`, and `Planet-aurora-pole.png` from above the pole);
- held while paused;
- one Magnet sphere among four raises a visible aurora;
- previews show it only when the world has one.

`SphereIntroSmoke 33` covers the sphere.
## Natural occurrence

A system holds at most one naturally occurring sphere, authored or rolled. A system whose predefined world already holds one gets no rolled one, so Genesis Beta's Stone is System 1's only natural sphere. Otherwise, when a system is created, `NaturalOccurrence.Roll` goes through its procedural worlds in slot order and gives each one `WorldCatalog.naturalOccurrenceChance` (10%) to hold one. The first world that rolls it gets one, and the rest of that system is not checked. That world then gets one sphere the player doesn't own yet, picked from the spheres with a `SphereDefinition.naturalWeight` above 0. The weight is relative, so a sphere with weight 2 is picked twice as often as one with weight 1. Spirit and Metal each have weight 1. If the player owns every candidate, nothing is placed. Predefined worlds keep only their authored placements.

Natural spheres are also spread out across systems. After a system that holds one, authored or rolled (the tutorial System 1's Stone included), the next `WorldCatalog.naturalOccurrenceRestSystems` systems (2) roll none (`NaturalOccurrence.Resting`, which reads the earlier systems on the player's path). So a natural sphere in one system means none there or in the next two; from the system after that, the chance applies again. Two whole systems (four to six levels each) always lie between two natural spheres, so at least eight levels; `NaturalIntroTools` checks that the rest systems times the fewest levels per system reach eight. `NaturalIntroTools.Validate` generates twelve systems for twenty seeds at chance 1 and checks one natural sphere, then two rest systems, repeating, with Systems 2 and 3 resting after the tutorial.

The roll uses its own random stream from the system seed, so tuning the chance or the weights never changes world names, rules or boards.

A natural sphere never touches the core. `NaturalOccurrence.IsAllowedCell` allows ring 2 out to the cluster edge, because the player never has that sphere as ammo, can't match it, and has to be able to break it away. Any other cell, the outer ring included, is allowed: the sphere can never be matched, so it always has to be broken away. The same rule applies to authored placements: gameplay refuses a placement that breaks it, and `GameplayGeometryChecks` validates the authored worlds against it.

A rolled sphere becomes an ordinary `NaturalSpherePlacement` on the world record. From there it takes the same path as Genesis Beta's authored Stone: the board places it, `IsNaturalPlacement` marks it, releasing it in a breakaway counts it as released, and completion records a Natural discovery that Results shows.

- **Ammo:** naturally placed spheres are never offered as ammo, so the only way to get one is to release it. Ordinary spheres of the same type still count.
- **Ownership:** generation uses the shared `ProfileService.Owns(profile, id)`, the same rule as collection, selection and rewards. In DEV mode every collectable sphere is owned, so nothing occurs naturally there. `WorldGeneration.Eligible` (predefined-world sphere requirements) uses the same rule.
- **Existing saves:** only systems generated after this change roll. Systems already in a save don't gain natural spheres.

### Natural Element intro

Players weren't noticing natural spheres, so a level holding one opens by showing it (`EcoSphereNaturalIntro`):
1. The sphere appears large in the middle of the screen, in front of the board, with "Natural Element" above it (outlined so it reads over the cluster), and the `natural-element` voice plays (`GameAudioSettings.naturalElement`).
2. After about a second the title goes and the sphere shrinks into its cell.
3. Only then is the cannon ready. Clicks during the intro fire nothing, and a level's opening tutorial (Genesis Beta's) follows the intro.

The title, size and timings are `WorldCatalog.naturalElementIntro`. Automated gameplay smokes skip it, as they skip tutorials. `NaturalIntroTools` seeds the voice and checks the data and the one-per-system rule (every one of Systems 1–6 holds exactly one at chance 1, and System 1's is Genesis Beta's Stone).

The natural-occurrence smoke (`SphereIntroTools.Smoke -naturalSmoke`) checks these cases on throwaway profiles:
- at chance 1, only the first procedural world gets one;
- over 200 systems, never more than one per system, none in the rest systems after one (the tutorial's Stone included), never touching the core, some on the outer ring, and roughly the expected number of systems with one (allowing for the rest systems);
- the pick, sampled at chance 1 over 400 fresh profiles, draws from every unowned candidate, and owned ones are skipped;
- nothing is placed when every candidate is owned, at chance 0, or in DEV;
- rolls are deterministic and don't reshuffle the rest of generation.

It then plays a real world record: the level opens with the Natural Element intro (sphere large in the middle, title above, voice playing, a real click firing nothing, then the sphere settles into its cell; Logs/Natural-intro.png), and the rolled Spirit stays out of ammo through setup and a real shot. A first attempt then earns a Bomb, breaks the natural sphere free and fails: no results open, the sphere stays undiscovered, no recipe is recorded, and the Bomb stays in storage through a retry. On the retry the intro plays again, and the sphere releases and is discovered as Natural on Results.

## Progression in normal play

A new player starts with Fire and Void, discovers Sunlight in Genesis Alpha (Fire + Void), and finds Stone naturally in Genesis Beta. Metal and Spirit can also occur naturally. A pair recipe needs both elements in a world's top two (see Scoring.md), so an element only helps once some owned sphere gives it as its largest contribution.

- **Foundations from the early elements:** Void + Stone → Ice, Fire + Sunlight → Air, Sunlight + Water → Plant (also Life + Sunlight). Water follows from Ice + Fire, and Life, Mud and the rest from there.
- **Namesakes lead their spheres:** Mountain (2 Mountain, 1 Stone), Wind (2 Wind, 1 Air) and Fish (2 Fish, 1 Life) give their own element most, so Volcano, Moon, Reptile, Sand, Lightning (via Wind), Bird (via Wind) and Storm can be reached.
- **Technology:** Tools + Lightning.
- **Check:** `ProgressionTools.Validate` (run at the end of `SphereIntroTools.Configure`) walks the recipes from the starting set in rounds and fails if any sphere can't be reached. It also warns about recipes with an ingredient that no sphere leads with. Sunlight + Storm → Rainbow is one: Storm gives 2 Wind, 1 Water, 1 Storm. Rainbow is still reachable through Sunlight + Crystal.
- **Self-match rule:** if an element has a self-match recipe (X + X), its own sphere must contribute more X than anything else. ``ProgressionTools.Validate`` fails otherwise. Other spheres may lead with a different element on purpose, to boost it in a level (Air, Wind and Storm all add Air), so an ingredient that never leads is only a warning.
- **Still open:** Void + Void, and some other early pairs, make nothing yet.

## Catalog blueprint spheres (IDs 38–66)

These 29 spheres come from `Docs/EcoSphere Sphere Catalog.xlsx`; the table above lists them. Spheres with only an icon borrow another sphere's surface through `SphereCatalogTools.ArtOverrides`.

Changes to existing spheres made with them:
- **Civilization:** now Brick + Human or Farm + Brick. Human + Livestock moved to Farm, and Human + Tools to Mining.
- **Fish:** now Plankton + Plankton or Plankton + Life. Life + Water moved to Plankton.
- **Storm:** now 2 Storm, 1 Wind, 1 Null, so Storm can lead a world. That makes Ice + Storm (Blizzard) and Sunlight + Storm (Rainbow) reachable.
- **New recipes for existing spheres:** Human + Mining makes Stone, and Navigation + Metal makes Magnet.

Natural occurrence: Oil, Meteor, Fossil, Coal and UFO occur naturally. Their weights are the blueprint's per-world chance divided by Spirit's 0.15. The blueprint's planned natural model isn't built yet: per-sphere absolute chances, a minimum system, and 5% per world.

New elements have empty planet profiles for now.

Checks:
- **Sphere catalog checks:** each blueprint sphere's art (256 px at most), voice, place in setup, namesake leading its own sphere (Blizzard and Algae are boosters with none), and its recipes.
- **`ProgressionTools.Validate`:** every sphere is reachable in normal play.

## Shared side elements removed

Recipe pairs whose two ingredient spheres both gave the same side element tied in the element standings (ties keep the incumbent), so those recipes were coin flips however the player played. Five mixes drop the shared side element for Null:

- Human: 3 Human + 1 Null (was 2 Human, 1 Life, 1 Mammal). Fixes Farm (Human + Plant, Human + Livestock) and Livestock (Beast + Human, Mammal + Human), and raises Human's share to 75% for all its recipes.
- Storm: 2 Storm, 1 Wind, 1 Null (was 1 Water). Fixes Blizzard (Ice + Storm).
- Fish: 2 Fish, 1 Life, 1 Null (was 1 Water). Fixes Reptile (Fish + Mud).
- Starlight: 2 Starlight, 1 Sunlight, 1 Null (was 1 Void). Fixes Neutron Star (Gravity + Starlight).
- Lightning: 3 Lightning + 1 Null (was 2 Lightning, 1 Air). Fixes Storm (Wind + Lightning).
