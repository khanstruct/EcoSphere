# Title screen

The game opens on the Title scene (`Assets/EcoSphere/Scenes/Title.unity`). `BuildSceneOrder` is the one place that orders the start of the build: Title, then Galaxy, then System. The Title, Galaxy, System and test-level tools all register their scenes through it.

## Layout

`TitleView` builds the whole screen at runtime from `Resources/TitleSettings` (`TitleSettings`). The scene holds only the camera, the music, the canvas with `TitleView`, and the EventSystem. The title loops its own track, `Audio/ecosphere-title.mp3`. Play switches it to the menu track (see MenuMusic.md).

- **Backdrop.** The camera draws a world-space backdrop under the overlay canvas, built the same way as a level's:
  - the shared `SpaceBackground`, with the starfield and twinkling stars;
  - the catalog's default sun, or `sunTypeId`, drawn with the shared animated sun material and its own appearance;
  - a slowly turning globe with the `solendri-surface` map.
- **Globe.** Its centre sits on the bottom edge, so only its upper half shows. Its radius is `planetWidthShare` of the view's width, capped at `planetHeightShare` of its height on wide screens.
  - The axis leans away from the viewer by `planetTilt`, which keeps the pole behind the horizon.
  - It uses the smooth `GlobeMesh` rather than the built-in sphere, whose facets show on a globe this large.
  - It has a soft atmosphere shell (`PlanetAtmosphere`).
- **Sun.** It rises from behind the globe, at `sunOffset` (in globe radii) with a disc of `sunRadiusShare` radii.
- **Logo.** At the top centre.
- **Play.** The shared `CelestialButton` prefab, just below the centre (`playOffset`).
- **Profile circle.** The gold ring (`profile-frame-v1`) sits left of Play. Above it is the current profile's name, or `createProfileText` ("Create a Profile") when there is none. Inside the ring, a `ProfileSphere` shows the current profile's sphere: its icon over its turning texture, at `framedIconScale` of the ring like the bottom row's framed icons. With no profile, only the ring shows. See Profiles.md.
- **Bottom row.** `bottomButtons`, spread evenly across the safe width: Exit (`power-button-v1`), Home World (`homeworld-button-v1`) and Settings (`settings-icon`). They use the shared icon-button colours from `SystemMenuSettings`. An entry can have a `frame`, a ring drawn around its icon, with the icon at `framedIconScale` of the button. Home World uses the sign-in circle's gold ring, so it stands out against the globe.

## Buttons

- **Play** opens the Galaxy (`SceneNavigation.ShowGalaxy`). Loading saved progress will happen here once profiles do.
- **The profile circle** opens the Profiles screen (`SceneNavigation.ShowProfiles`).
- **Popups.** A bottom-row entry can carry a `notice` or a `confirm` question (`TitleMenuEntry`). A notice shows in a centred popup with one button (`noticeCloseLabel`, "OK") instead of acting. A question asks first, with No lower left and Yes lower right (`confirmNoLabel`, `confirmYesLabel`), and only Yes acts. The popup is the shared `TutorialPopup` with `popupFrame` (the Galaxy's panel frame). It blocks clicks on the title behind it and leaves the globe turning. Every click still reports its id through `TitleView.Selected`.
- **Exit** asks "Exit the Game?". Yes calls `SceneNavigation.Quit`, which quits the player or stops play mode in the editor. Checks replace `QuitHandler`.
- **Home World** and **Settings** have no screens yet. They show "Home World Feature Coming Soon" and "Settings Not Yet Available".

## Art

- `power-button-v1.png` and `profile-frame-v1.png` are generated gold hammered-metal art, 256 px, made to match `settings-icon.png`.
- All other title art stays within 256 px (`TitleSettings.Validate`). The starfield keeps its existing exception.
- The globe's surface map is an authorized exception at 1024 px (`TitleSettings.PlanetSurfaceMaxSize`), because it fills most of the screen. `GameArtImportRules.Exceptions` imports it at that size. It repeats across and is clamped at the poles.
- The logo (`ecosphere-logo-*`) is an authorized exception at up to 1024 px (`TitleSettings.LogoMaxSize`), because it is drawn about 620 layout units wide and looks blurry at 256 px. `GameArtImportRules.Exceptions` imports it at that limit. The logo is `ecosphere-logo-1024.png`, 1024 x 512.

## Checks

`TitleTools.Smoke -noDevMode -titleSmoke` (`TitleSmoke`) checks the following:

- The build opens on the title, then the Galaxy.
- The logo, Play, the profile circle with "Create a Profile" above it, and the evenly spaced bottom row are where they should be. ProfileSmoke covers the circle's click and a named profile.
- The globe's centre is on the bottom edge and it turns.
- The animated sun is partly hidden behind it.
- Real mouse clicks: Home World and Settings show their notices, which OK closes, staying on the title. Exit asks "Exit the Game?" with No left of Yes: No keeps playing and Yes quits. Play opens the Galaxy. Each popup is captured (`Title-home-world-popup.png`, `Title-settings-popup.png`, `Title-exit-popup.png`, `Title-exit-popup-wide.png`).

It captures `Logs/Title-portrait.png` and `Logs/Title-wide.png`.
