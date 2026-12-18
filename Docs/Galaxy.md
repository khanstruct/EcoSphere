# Galaxy map

The title screen's Play button opens the Galaxy scene (`Assets/EcoSphere/Scenes/Galaxy.unity`, second in the build, after the title; see `Title.md`). It shows the player's journey as a trail of suns. The current system's sun sits at a fixed "here" point, and the systems chosen before it trail behind.

## Data (one place each)
- **Trail:** `PlayerProfile.systems`, ordered by number. `SystemRecord.turn` (-1 left, 0 straight, +1 right) is the path taken from the previous sun. Saves from before the Galaxy have no turns, so they load as one straight trail.
- **Pending choice:** `PlayerProfile.candidates`. These are the three systems offered once the newest system is complete. They are saved when first offered, so a reload shows the same suns, and they are cleared once one is chosen. Only the chosen system becomes a `SystemRecord` on the trail.
- **Generation:** `WorldGeneration.Candidates` builds the three systems without touching the profile. Each branch seed comes from the universe seed, the system number and the branch index. The straight branch keeps the original per-system seed, so `GetOrCreate` still makes the same systems as before.
- **Sun rules:** suns come from the shared rules (`unlockedBy`, `systemChance`, `colorWeight`, `minimumSystem`). The three never all share one type and are never all rare (non-color) suns. When they would be, the right branch picks a different star color.
- **When paths open:** `PlanetProgressService.CanChooseNextSystem` is true once every world of the newest system is complete. DEV mode follows the same rule.
- **Layout, timing and look:** `Resources/GalaxySettings.asset`.

## Flow
1. Completing the newest system's last world saves the three candidates. Results then goes to the Galaxy (`SceneNavigation.LeaveResults`).
2. The Galaxy plays the system-complete voice (`GameAudioSettings.newSystemAvailable`), draws the three paths forward at the same time, then shows the three suns.
3. Clicking a candidate saves it at once (`ChooseNextSystem`). The camera never moves: the galaxy root moves and turns so the chosen path bends straight ahead and its sun slides to "here", while the other two paths curve away and fade. After a short pause (`enterChosenDelay`) the chosen system's scene opens by itself.
4. Clicking a trail sun enters its System scene. The mouse wheel, a drag or a touch swipe scrolls back along the trail. The System screen's bottom-left Galaxy button (`SystemMenuSettings`, id `galaxy`) returns to the map.

## Sun info popup
Every sun on the map and the System screen's sun (the info button, or tapping the sun) open `SunInfoPopup`. Its content comes from `SunTypeDefinition.info`:
- `flavor`: one line under the sun's name.
- `always`: the sun's signature trait.
- `often`, `rarely`, `never`: lists of level modifiers, shown with their icons.

The Never list also includes every modifier the sun's own rules exclude (`AllowsSun`, such as star-only modifiers around a Black Hole). Only modifiers the player has unlocked are listed (`WorldModifierDefinition.IsAvailableTo`, the same rule generation uses). Sections with no data are left out, and tendencies are words, never percentages. The lists are also the generation rules (`WorldGeneration.SystemAllows` and `SystemChanceScale`, shared with sun structures such as the Dyson Sphere): worlds around the sun never get a Never modifier, and an Often or Rarely modifier's chance is scaled by the sun type's `oftenChanceScale` (2) or `rarelyChanceScale` (0.5). The Neutron Star lists Supernova as Often and the Black Hole lists it as Never. Signature traits (`always`) are separate work.

## Checks
- `EcoSphere.Editor.GalaxyTools.Configure`: settings, icons, flavor, scene and build order.
- `GalaxyTools.Validate -quit`: generation, saves and legacy saves.
- `GalaxyTools.Smoke -galaxySmoke -noDevMode`: the real-pointer flow, plus portrait/wide captures in `Logs/`.
