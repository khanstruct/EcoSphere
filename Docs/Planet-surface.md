# Receiving planet surface

Planet appearance now uses the [shared planet stat model](Planet-stats.md). Element profiles in Resources/PlanetStatCatalog.asset convert whole-planet contribution percentages into temperature, water, ruggedness, geological activity, atmosphere and other stats. The stat catalog supersedes the former per-element shader wiring and atmosphere list.

The existing surface and matching linear heightmap remain 256 x 128. Surface water fills low terrain through a cached, area-weighted elevation distribution. PlanetSurface smoothly transitions sea level, stats and atmosphere while rotating at two degrees per second; gameplay pause also pauses these transitions.

Temperature controls polar snow/ice and heat/scorching. Freezing advances on three fronts from one freezing amount (see Planet-stats.md, Ice fronts): polar caps that stop at a fixed latitude, a snow line that descends from the peaks to the shore, and sea ice that freezes last. Surface water remains present beneath frozen oceans. Stone's relief remains visible through snow. Lava fissures depend on the `Magma` stat (from Lava and Volcano) independently of average temperature, allowing frozen volcanic worlds; heat alone, including Fire, cannot create lava. A minority of Magma keeps sparse, dim fissures rather than cutting off abruptly. A stat appended later gets its default response curve from `PlanetStatCatalog.EnsureProfiles`, the same way a new element gets its profile. Ruggedness, sediment and soil contribute independently to ground shading.

Resources/PlanetVisualStyle.asset holds rendering materials only. PlanetAtmosphere is a transparent front-facing shell with a barely visible face tint, stronger rim and soft outer fade. Element profiles control atmosphere color/strength/width; Fire, Ice and Water keep their established colors. UIPlanetPreview corrects camera alpha compositing so Results/System previews preserve the same relative atmosphere profile. Preview textures remain 256 x 256.

Completed worlds save their full stats, sea level and rotation for the frame-free results globe and System previews. Legacy appearances remain supported. Procedural foliage now favors temperate, middle-elevation land in stable clusters, with soft peak/valley falloff. Plant also supplies a very faint green water tint and faint blue-green atmosphere. Lightning remains future rendering work.

PlanetVisualTools.Configure creates/validates shared assets. PlanetVisualTools.Smoke with -planetSmoke renders neutral, water, ice, balanced Fire/Ice, hot desert, rocky volcano and minority-Fire cases. Previews are written to the validation project's Logs/planet-stats-*.png.

## Terrains

Each world has a terrain: a heightmap (and optionally its own rock texture) that gives its oceans, coasts and mountains their shapes. `PlanetVisualStyle.terrains` lists them. New worlds pick one by `weight` from their own seed (`PlanetVisualStyle.TerrainFor`, called by `WorldGeneration`) and save its id in `terrainStyleId`. Gameplay, Results and System all draw that terrain, and existing saves keep theirs. A weight of 0 retires a terrain for new worlds only. The current terrains are barren (v1, v3), continental, archipelago, basins, hemispheric, rifted and supercontinent at weight 1, and earth at 0.5, so an Earth-like map turns up about half as often as each of the others.

Sea level, beaches, foliage, the snow line and city lights are all measured against each terrain's own elevation spread, so the same stats give the same amount of ocean and land on any terrain, in different places.

To add one, drop `<kind>-heightmap-<version>.png` into `Art/Planets` (256 x 128, equirectangular, grayscale, seamless left to right, calm at the poles). Add `<kind>-surface-<version>.png` beside it for its own rock. Then run `PlanetTerrainTools.Configure`. It creates `<kind>-planet-<version>.mat` as a copy of the default terrain's material (`barren-planet-v1.mat`, the template) and registers style `<kind>-<version>` at weight 1. Material tuning belongs on the template; Configure copies it to every terrain and Validate fails if one drifts. Validate also checks size, wrap and linear import, the weighted pick, and real generation using every terrain.

`PlanetTerrainTools.Smoke` with `-terrainSmoke` renders every terrain through the Results preview in five climates (dry, temperate, wet, cold, frozen): `Logs/planet-terrains.png`.
