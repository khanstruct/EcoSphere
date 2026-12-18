# Animated suns

The System screen's sun is an animated shader on its existing UI Image (`EcoSphere/UI/Animated Sun`), not a static sprite. It has three layers:

- **Surface:** two samples of the tiling plasma mask drift in different directions and distort each other through a slow warp field, so bright regions form and fade rather than simply rotating. Features are projected onto a sphere and darken toward the limb, with a thin bright rim.
- **Corona:** two copies of the corona mask turn slowly in opposite directions, and plasma-driven flicker streams outward through the wisps.
- **Glow:** a soft exponential glow around the disc. Corona and glow only add light, so stars stay visible through them; only the disc is opaque.

## Data

- Shared: `Art/Suns/animated-sun.mat` holds the shader and both grayscale masks (`sun-plasma-mask-v1.png`, repeat wrap; `sun-corona-mask-v1.png`, clamp; both 256×256, linear). `WorldCatalog.animatedSunMaterial` points at it.
- Per sun type: `SunTypeDefinition.appearance` (`SunAppearance`) sets core, surface, spot and corona colors, surface and corona speeds, surface contrast, corona strength and glow strength. A new sun color is a new sun type entry with its own appearance; no new textures or code.
- `SunView` (added to the System sun Image at runtime) makes one material instance per sun and applies the appearance. With no animated material assigned it falls back to the sun type's static `sprite`.

The corona mask's dark disc ends at 0.475 of the image radius, which is the shader's `_DiscRadius`.

## Black holes

A sun type can name its own `material`; empty uses the catalog's animated sun material. The **Black Hole** type (`black-hole`) uses `Art/Suns/black-hole.mat` with `EcoSphere/UI/Black Hole` and two dedicated masks (256×256, linear):

- `black-hole-disk-mask-v1.png` (clamp): a face-on swirling disk whose hole ends at 0.235 of the image radius (`_DiskMaskInner`), aligned with the disk's inner edge.
- `black-hole-turbulence-mask-v1.png` (repeat): horizontal streaks. It tiles vertically but not perfectly horizontally, so the shader blends two samples half a repeat apart to hide the seam.

- **Accretion disk:** a tilted ring (`_Tilt` 0.19) built from the disk mask in the disk's own plane. Two rigid copies turn at inner and outer speeds and blend by radius, so the inner disk spins faster without the spiral winding up over time. Turbulence streaks flow along the orbit, and the approaching (left) side is brighter.
- **Lensing:** the disk's far side is bent into an arc around the horizon, strongest overhead, sampled from the same disk mask so its swirls match. A thin photon ring sits at the edge of the horizon.
- **Event horizon:** an opaque black disc; the near side of the disk passes in front of it, the far side is hidden behind it.

`SunTypeDefinition.displayScale` sizes a type relative to the System sun slot. The black hole uses 2.375 (sun `_DiscRadius` 0.475 ÷ horizon `_HorizonRadius` 0.2), so its black horizon is the same size as a sun's disc and the disk extends beyond the slot. `SunView` applies it as a local scale and turns off raycasts on the sun image, so an enlarged sun never blocks planet buttons.

The same `SunAppearance` fields drive it: core/surface/spot colors are the disk's inner/middle/outer colors, corona color is the photon ring and glow, surface speed is disk rotation, corona speed is turbulence drift and corona strength is the lensed arc and ring.

## Neutron stars

The **Neutron Star** type (`neutron-star`) uses `Art/Suns/neutron-star.mat` with `EcoSphere/UI/Neutron Star` and three 256px textures (`NeutronStarTools` seeds them, the material and the type once; later Inspector edits stay):

- `neutron-star-surface-v1.png` (256×128, repeats horizontally): wrapped around a globe that turns about its vertical axis.
- `neutron-star-halo-v1.png` (sprite, also the type's `sprite`): a glowing ring whose inner edge sits at 0.375 of the image (`_HaloInner`). It is scaled so that edge sits just under the star's limb (`_HaloFit` 0.9, so no dark seam shows), and turns slowly the other way.
- `neutron-star-beams-v1.png`: two beams whose tips reach 0.9 of the image (`_BeamImageReach`). They are scaled to reach 0.98 of the sun slot (`_BeamReach`), sit behind the star (which hides their central gap) and sweep around it.

- **Size:** the star's radius is `_DiscRadius` 0.2 of the image at `displayScale` 1, against a sun's 0.475, so it is drawn at about 42% of a star's size. `WorldCatalog.DiscShare` gives any type's drawn disc relative to a sun's (1 for colored suns and the black hole), and `NeutronStarTools.Validate` checks the neutron star stays under 60%. In a level the sun is placed by that share, so the smaller star rises higher and its disc top still sits `levelSunTopBelowCannon` below the cannon, as every sun's does.
- **Pulses:** time is cut into slots of `_PulseSlot` (0.5 s). Each slot has `_PulseChance` (30%) to pulse: the star and its halo jump to `_PulseScale` (1.35×) at once, brighten, and ease back over `_PulseSeconds` (0.22 s). So pulses come at random intervals. `SunAppearance.Apply` gives each view's material its own `_Seed` (any shader with that property), so neutron stars on one screen don't pulse together.
- **SunAppearance:** core color tints the surface, surface color is the rim glow (surface contrast its strength), corona color tints the halo and beams, surface speed is the spin and corona speed the beam sweep (turns per second); glow strength and corona strength are the halo and beam strengths.

The Neutron Star anomaly (Gravity + Starlight, or Plasma + Gravity) unlocks it at 15% of new systems (never System 1). Sun types roll in catalog order and the Black Hole comes first, so with both unlocked about 12% of systems get a neutron star. Like the black hole it is not a star (`isStar` off): no colors, no Dyson Sphere, no Eclipse or Close/Far From the Sun.

The neutron-star smoke (`NeutronStarTools.Smoke -neutronSmoke`) discovers the anomaly from both pairs and dismisses its Results panel with a real click (`Logs/Results-neutron-star.png`). It then renders the System screen's neutron star frame by frame for 8 seconds. It checks that the light within half the sun's square jumps now and then but not every slot (pulses at random), and that the beams' axis turns at about the sweep speed (`Logs/Neutron-system.png`, `Logs/Neutron-system-pulse.png`). Finally, a level in that system draws it as its sun (`Logs/Neutron-level.png`). `AnomalySunTools.CheckGeneration` is the shared Black Hole and Neutron Star generation check.

Per-system sun type: `SystemRecord.sunTypeId` is saved per system and chosen by `WorldGeneration.ChooseSun`. An unlocked sun type with a `systemChance` (the Black Hole after the Gravity + Gravity anomaly, the Neutron Star after Gravity + Starlight or Plasma + Gravity) replaces the sun when it wins its roll (the first in catalog order that wins); otherwise the system gets a star color picked by `colorWeight`: yellow, red, green, blue, white or purple, equally weighted for now (`SystemGenerationTools` seeds the colored types with their animated-sun colors). System 1 always keeps the yellow star. Color effects on modifiers are planned.

## Sun in gameplay levels

Every gameplay level shows its system's sun (`SystemRecord.sunTypeId`, falling back to the catalog default) as a reminder of the sun type. `EcoSphereLevelSun` creates a world-space sprite with the same material choice as the System screen (`WorldCatalog.SunMaterial`): in front of the starfield (depth 15, sorting order -50) and behind the cannon, with the HUD visualizer drawing over it.

It forms a very low arch across the bottom of the screen, anchored to the cannon rather than the screen edge so every screen shape shows the same arch:

- `levelSunRadius` (7.5 world units; the playfield is 9.3 wide) sets the disc size: larger is flatter.
- `levelSunTopBelowCannon` (3.2) places the top of the disc below the cannon base, just above the visualizer frame in portrait.
- The animated sun shader's `_CoronaExtent` shortens the corona for this large sun so it rises only to the cannon base: extent = top-below-cannon ÷ (radius × `levelSunCoronaReach`), where `levelSunCoronaReach` (0.85) is how far the full corona visibly extends beyond the disc as a fraction of its radius. The System screen keeps the full corona (extent 1).

The sun type's `displayScale` keeps a black hole's horizon the same size as a sun's disc. The sun repositions whenever the camera refits.

A black hole in a level keeps its full reach by design: its lensed arc sweeps up behind the cannon and its glow tints the lower playfield up to the cluster (the black hole shader has no extent setting; the sun's `_CoronaExtent` does not apply to it).

Known follow-up: in portrait the HUD score line and control hints sit over the corona or lensed arc and are hard to read, especially with a black hole. Options are a text outline/shadow or a different color; the text may also be removed, since the visualizer already shows the important scores.

Checked in Play mode on a procedural level in portrait (900×1600) and wide (1600×900) renders (`Logs/LevelSun-portrait.png`, `Logs/LevelSun-wide.png`). The black hole has not been checked in a level yet.

## Planned: sun selection during system generation

Not implemented yet. Intended design:

- When every planet in a system is complete, **Next** on the System screen generates a new system.
- Generation chooses that system's sun type and/or color from other progress variables, such as unlocked spheres and achievements.
- It then generates the system's planets/levels and their modifiers. Modifier selection is weighted by the system's sun type.

Sun types, appearances and materials are already data (see above), so this should become an eligibility/weighting rule in shared generation data rather than per-sun code.

## Validation

Checked in Play mode on the System scene: the Yellow Star renders through `SunView` with the animated material, its surface and corona visibly change over five seconds, and a blue appearance applied through the same path renders correctly (`Logs/Sun-compare.png`, `Logs/Sun-yellow-blue.png`, `Logs/Sun-final.png`). Not yet checked: mobile performance, and the portrait System layout (only a wide Game view was captured). Flares are not implemented.

## Dyson Sphere

A Dyson Sphere is a **structure** around a star (`SunStructureDefinition`, listed on `WorldCatalog.sunStructures`), not a sun type. A system keeps its random star colour and records the structure as `SystemRecord.structureId`.

**Generation:**
- `WorldGeneration.ChooseStructure` rolls after the star colour, on its own random stream, so it never reshuffles the rest of generation.
- Only real stars (`isStar`) can have one, from System 2 on, once the Dyson Sphere anomaly (UFO + Sunlight) is owned.
- 20% of star systems get one (black holes take their share first, so about 16% of all systems).
- At most two of the three Galaxy paths can be Dyson systems.

**Rules** (`DysonTools` seeds them):
- **Yields:** Civilization and Technology ×1.25, Sunlight ×0.75. The level's `ElementLedger` applies `YieldScale`, which also raises or lowers the score.
- **Sun type yields:** sun types have the same `yields` list (`SunTypeDefinition.yields`). A level applies `WorldCatalog.YieldScale(system, element)`: the sun type's multiplier times its structure's. From the revised catalog: Green Life ×1.25, Plant ×1.5; Purple Magic ×1.25, Spirit ×1.25; Black Hole Gravity ×1.5, Sunlight ×0.5, Time ×0.75; Neutron Star Gravity ×1.25. Their Always line says so in the sun info popup.
- **Never:** Close to the Sun, Far From the Sun and Eclipse.
- **Often:** these modifiers get ×2 chance (`info.often`), but still only once each is unlocked. Smog, Defense Grid and Depletion (formerly Limited Shots) are on the list (`DysonTools` adds each once it exists with gameplay).
- **Popup:** the sun info popup shows "Dyson Sphere, around a <star>" with its flavour, trait and modifier rules.

**Look** (`SunBandStyle`):
- **Bands:** three belts at different tilts, sizes and speeds, one turning the other way. Each orbit is a ring placed in 3D and projected flat (`SunBandGeometry`): the half that lies away from the viewer draws behind the star and the near half in front. The band is a short wall standing on the ring, so an edge-on ring still shows its height.
- **Tumble:** each ring also turns slowly about one of its own diameters, like a coin spinning on a table, so it sweeps around the star. Per orbit (`SunBandOrbit`): `tumbleSpeed` (degrees per second; negative turns the other way, 0 holds still), `tumbleAxis` (which diameter, in degrees around the ring from its left-right line) and `tumblePhase` (where it starts). The three Dyson rings use 6, -4.5 and 7.5 degrees per second, on different axes and phases, so they never move in lockstep. `elevation` and `tilt` are the starting orientation. Tumbling halves rebuild every frame: `SunBandGraphic` on the UI, `SunBandMesh` on the level sun.
- **Textures:** `Art/Suns/dyson-band-albedo-v1.png` tiles along each belt and scrolls to turn it. The lights in `dyson-band-emission-mask-v1.png` glow in the star's corona colour.
- **UI (System screen, Galaxy map):** `SunBands` and `SunBandGraphic`, drawn with `EcoSphere/UI/Sun Band`.
- **Level sun:** meshes drawn with `EcoSphere/Sun Band`. The orbits are scaled by `levelRadiusScale` so they hug that very large sun.
- **Disc size:** the star's disc size comes from the animated sun material's `_DiscRadius`.

**Checks:**
- **`DysonTools.Validate`:** about 20% of systems over 300, around many star colours, never all three paths, never a Never modifier, none before the anomaly, and the ledger's yield scale.
- **`DysonSmokeTools.Smoke -dysonSmoke`:** System 2 as a Dyson Sphere around a red star. It checks three bands, back halves behind and front halves in front, lit in the star's corona colour; the popup; and a level with its sun bands and yield rules. It also checks that the rings tumble: the band geometry on both screens moves over 4 seconds. Renders: `Logs/Dyson-system.png`, `Logs/Dyson-level.png`, and `-later` versions of each 4 seconds on.
