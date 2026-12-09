# Receiving planet surface

Planet appearance now uses the [shared planet stat model](Planet-stats.md). Element profiles in Resources/PlanetStatCatalog.asset convert whole-planet contribution percentages into temperature, water, ruggedness, geological activity, atmosphere and other stats. The stat catalog supersedes the former per-element shader wiring and atmosphere list.

The existing surface and matching linear heightmap remain 256 x 128. Surface water fills low terrain through a cached, area-weighted elevation distribution. PlanetSurface smoothly transitions sea level, stats and atmosphere while rotating at two degrees per second; gameplay pause also pauses these transitions.

Temperature controls polar snow/ice and heat/scorching. Freezing advances on three fronts from one freezing amount (see Planet-stats.md, Ice fronts): polar caps that stop at a fixed latitude, a snow line that descends from the peaks to the shore, and sea ice that freezes last. Surface water remains present beneath frozen oceans. Stone's relief remains visible through snow. Lava fissures depend on the `Magma` stat (from Lava and Volcano) independently of average temperature, allowing frozen volcanic worlds; heat alone, including Fire, cannot create lava. A minority of Magma keeps sparse, dim fissures rather than cutting off abruptly. A stat appended later gets its default response curve from `PlanetStatCatalog.EnsureProfiles`, the same way a new element gets its profile. Ruggedness, sediment and soil contribute independently to ground shading.

Resources/PlanetVisualStyle.asset holds rendering materials only. PlanetAtmosphere is a transparent front-facing shell with a barely visible face tint, stronger rim and soft outer fade. Element profiles control atmosphere color/strength/width; Fire, Ice and Water keep their established colors. UIPlanetPreview corrects camera alpha compositing so Results/System previews preserve the same relative atmosphere profile. Preview textures remain 256 x 256.

Completed worlds save their full stats, sea level and rotation for the frame-free results globe and System previews. Legacy appearances remain supported. Procedural foliage now favors temperate, middle-elevation land in stable clusters, with soft peak/valley falloff. Plant also supplies a very faint green water tint and faint blue-green atmosphere. Lightning remains future rendering work.

PlanetVisualTools.Configure creates/validates shared assets. PlanetVisualTools.Smoke with -planetSmoke renders neutral, water, ice, balanced Fire/Ice, hot desert, rocky volcano and minority-Fire cases. Previews are written to the validation project's Logs/planet-stats-*.png.

In gameplay the planet hangs from the top wall behind the sphere cluster, with its southern half showing across the top of the play area. `WorldCatalog`'s receiving-planet fields set its drop below the wall, its radius and its depth (see [Responsive-layout](Responsive-layout.md)). The appearance checks (planet, foliage, colour, city light, mud) frame it through `EcoSpherePrototype.FramePlanetCloseup`. That close-up sizes its square view from the planet's own scale, so their pixel samples don't depend on how large the catalog makes the planet. It also draws only the planet, on its own layer, since the cluster and the top wall sit in front of it; `EndPlanetCloseup` restores the layers and refits the gameplay camera.

**Appearance check setup.** These checks measure land, lowlands, coasts and settlements, so they share two helpers instead of hand-picked mixes:
- **`UseCheckTerrain`** swaps the planet onto the catalog's default terrain (`PlanetSurface.SetTerrain` re-reads its elevation spread), because the test world otherwise rolls a terrain from its seed. The terrain smoke covers every terrain.
- **`SetCheckWater`** gives each mix the Water points that flood 45% of the surface (`CheckOceanShare`), found through the same stat evaluation the planet uses. A comparison can also hold another stat at a level through its element's points, since responses saturate early:
  - a small civilization (0.15) for the city-light 'settled' case;
  - a modest vegetation cover (`CheckModestVegetation`, 0.3) for Forest against Plant and for temperate foliage;
  - a little sediment (0.1) for beaches.
  If the rest of a mix already reaches a held level without that element, the helper throws instead of comparing two identical planets. Comparisons fill with Sound, which has no planet effects; Stone and Life now add sediment and growth of their own.

## Terrains

Each world has a terrain: a heightmap (and optionally its own rock texture) that gives its oceans, coasts and mountains their shapes. `PlanetVisualStyle.terrains` lists them. New worlds pick one by `weight` from their own seed (`PlanetVisualStyle.TerrainFor`, called by `WorldGeneration`) and save its id in `terrainStyleId`. Gameplay, Results and System all draw that terrain, and existing saves keep theirs. A weight of 0 retires a terrain for new worlds only. The current terrains are barren (v1, v3), continental, archipelago, basins, hemispheric, rifted and supercontinent at weight 1, and earth at 0.5, so an Earth-like map turns up about half as often as each of the others.

Sea level, beaches, foliage, the snow line and city lights are all measured against each terrain's own elevation spread, so the same stats give the same amount of ocean and land on any terrain, in different places.

To add one, drop `<kind>-heightmap-<version>.png` into `Art/Planets` (256 x 128, equirectangular, grayscale, seamless left to right, calm at the poles). Add `<kind>-surface-<version>.png` beside it for its own rock. Then run `PlanetTerrainTools.Configure`. It creates `<kind>-planet-<version>.mat` as a copy of the default terrain's material (`barren-planet-v1.mat`, the template) and registers style `<kind>-<version>` at weight 1. Material tuning belongs on the template; Configure copies it to every terrain and Validate fails if one drifts. Validate also checks size, wrap and linear import, the weighted pick, and real generation using every terrain.

`PlanetTerrainTools.Smoke` with `-terrainSmoke` renders every terrain through the Results preview in five climates (dry, temperate, wet, cold, frozen): `Logs/planet-terrains.png`.
