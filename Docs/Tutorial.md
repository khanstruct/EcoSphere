# Tutorial levels

The tutorial worlds are now named **Genesis Alpha** and **Genesis Beta**. Their identity, guaranteed System 1 placement, sphere requirements and numeric rules live in predefined-world assets; their specialized scene/layout code stays in place. See [Worlds.md](Worlds.md). “Tutorial 1/2” below identifies their lesson sequence and existing scene filenames.

Current opening: Tutorial 1 defaults to Fire and Void, using the actual pair chosen in preparation. The two-ring cluster has 9 spheres per half; each intended shot clears a half plus its ammo. Fire + Void discovers the existing Sunlight sphere when both reach inclusion on a successful world. Tutorial 2 uses all three selected spheres; Stone supplies its authored points and scripted discovery, but naturally occurring-only elements do not appear on the visualizer. See [Spheres.md](Spheres.md) for shared definitions.

## System — first selection

System 1 opens with no lesson. A world the collection can't enter yet (fewer owned spheres than its requirement, and not already completed; `PlanetProgressService.CanEnter`) is dimmed to `GalaxySettings.unavailableWorldAlpha` (.35), so on a fresh collection Genesis Alpha (two spheres) stands out and Genesis Beta (three) is dim. A dimmed world still takes a click: it pauses with “You do not have enough spheres for this world. Unlock new elements and try again.” Continue clears the popup and restores the previous time scale; the popup shields the map and the dismissing click never reaches a planet. Completing Genesis Alpha unlocks Sunlight, so back on the map Genesis Beta is bright; no lesson points at it. Completed worlds keep their direct-results route, and are never dimmed, even if the collection is now smaller than their requirement.

`WorldCatalogTools.SystemTutorialSmoke -systemTutorialSmoke` checks that no lesson opens, the dimming before and after Alpha's unlock, a real pointer click on a dimmed world, the popup's wording, pause, shield and click-through protection, the touch and desktop wording, sufficient collections and completed-world results. Renders: `Logs/SystemTutorial-insufficient-*.png` and `Logs/SystemTutorial-beta-available-*.png`.

## Genesis Alpha — setup

Genesis Alpha's setup has one lesson, authored in its `PredefinedWorld.setupTutorial` list: pointing at the collection, “Click spheres to add them to the level.” (“Tap spheres…” on touch screens). Continue dismisses it and selection resumes. TutorialPopup provides the shared modal, pointer, input shield, and pause restoration. GameServices.Progress stores each world's setup step so returning to setup does not repeat it; development exit resets this progress with the rest of the session. Other worlds have no setup lessons unless assigned in their data (steps can also point at the required slots or the Begin button, and wait for a full loadout).

`LevelPrepTools.TutorialSmoke -setupTutorialSmoke` checks the lesson's wording, pointer, pause, click-through guard and that no further lesson appears once the spheres are chosen. Renders: `Logs/Setup-tutorial-select-*.png`.

## Genesis Alpha — introduction

`Assets/EcoSphere/Scenes/Tutorial1.unity` is Genesis Alpha. Its Level Layout is First Tutorial: a two-ring board (18 spheres), the first selected sphere on the left half and the second on the right, with no Stone or laser.

It opens with one lesson pointing at the loaded sphere: “Move the mouse to aim, then click to fire.” On touch screens: “Touch and drag to aim, then release to fire. To cancel, drag back below the cannon.” Continue resumes play. After the first shot resolves, one lesson points at the leading element's bar: “When the level is complete, your two greatest elements will combine to form a new element, if possible.” Genesis Alpha can't self-match yet, so it shows no self-match line. The self line is taught once per profile (`self-match-line`), after the first shot of the first level that shows it (the third level, once four spheres are owned): “Push an element past the Self line (40% of the planet) and it will try to combine with itself.”, pointing at the line's label. The lessons are a table in `EcoSphereTutorial.cs` (wording on both devices, what each points at, where its box sits, the lesson Continue leads to). All pause gameplay and shield input, with dismissal-frame click protection, and none run in development mode. There are no Results lessons.

Genesis Alpha's own self line is 75% (`WorldRules.selfPercent`; 0 uses the shared ScoringSettings line, which with two elements is 50%, where any imbalance would self-match). Its two even halves finish 50/50, so only a lopsided finish self-matches, and Fire + Void unlocks Sunlight. The visualizer and completion read the same override through `ElementStandings.SelfPercentOverride`.

`FirstTutorialTools.Build` creates/updates the scene; `SphereCatalogTools.FirstTutorialSmoke -firstTutorialSmoke` checks the aim lesson and its pointer, pause and input shielding, the equal split, the pair lesson after the first real shot (pointing at the leading bar) with no self-match line, the 75% line, the second shot and the Sunlight unlock. Renders: `Logs/tutorial-aim.png`, `Logs/tutorial-pair.png`, and `Logs/Tutorial1-preview.png`.

## Genesis Beta — Stone discovery

The existing `FirstLight.unity` scene is Genesis Beta. The second planet in System 1 (the three-sphere planet) routes through preparation to this scene. It opens paused with the naturally occurring elements lesson pointing to Stone; the aim and threshold lessons are Genesis Alpha's alone. Its large temporary thresholds and the two Stone-related messages are retained.

The authored four-ring cluster places Stone on the outer ring at axial (0, -4). The remaining 23 outer cells and Stone’s one inward support at (0, -3) use the first selected non-Stone sphere type. All occupied neighbors of Stone therefore belong to the connected outer match. Remaining interior cells are shuffled among the chosen sphere types; the immediate core neighbors remain balanced so a mixed interior survives the guided clear. Setup order is preserved; direct launch defaults to Fire, Void and Sunlight.

Ammo uses the supporting outer-ring type until Stone is actually released, including after misses or nonmatching attachments. Clearing the connected outer match removes every support and guarantees Stone becomes disconnected. After release, ammo uses the ordinary remaining-board selector and repeat cap. Stone remains excluded from the visualizer unless a selected sphere contributes its element.

The naturally occurring elements message appears as soon as Genesis Beta begins and points to outer Stone. After Stone releases, the finishing message appears after turn resolution. Continue restores gameplay; modal shielding and dismissal-frame guards remain in effect.

Run `EcoSphere.Editor.TestLevelTools.RunSmoke` with `-tutorialSmoke` for actual-shot checks of ring layout, modal pause/input, repeated supporting ammo after two misses, single-match Stone release, and final dismissal. Preview renders are written under the validation project's Logs directory. Regular gameplay and laser smoke modes bypass interactive messages.

Run `EcoSphere.Editor.SphereCatalogTools.TutorialTwoNavigationSmoke` with both `-tutorialTwoNavigationSmoke -tutorialSmoke` to verify System planet 2, the three-slot preparation gate, a deliberately reordered Sunlight/Fire/Void loadout, the opening natural-element lesson, Stone release and subsequent board-aware ammo. The run logs `ECOSPHERE_TUTORIAL_TWO_NAVIGATION_PASSED` and `ECOSPHERE_TUTORIAL_SMOKE_PASSED`.

StoneTutorialTools.Validate checks 192 seeded layouts and alternate loadout orders for outer Stone placement, controlled supports, guaranteed disconnection after the outer match, and surviving mixed interior.

## First ammo chamber

The first level with an ammo chamber opens with a lesson pointing at the chamber: “Press spacebar or click the ammo chamber to swap your current ammo with the upcoming ammo shown inside it.” On touch screens: “Tap the ammo chamber to swap your current ammo with the upcoming ammo shown inside it.” Continue resumes play.

The Genesis worlds have no chamber, so this is the first level after Genesis Beta, whichever world the player picks. It is the gameplay lessons' first once-per-profile lesson. In the `EcoSphereTutorial.cs` table it carries a `onceId` (`ammo-chamber`) and an `opensLevel` rule (the level has a chamber). Any level where the rule holds opens with it until it is dismissed, which records the id with the profile's other one-time lessons (`ProfileService.MarkLessonSeen`), so it is saved with the profile and never shows again. Like the other lessons, it never shows in DEV mode.

`WorldCatalogTools.SystemTutorialSmoke -ammoLessonSmoke -noDevMode` (`AmmoLessonSmoke`) checks that the Genesis worlds have no chamber, and opens the third world of System 1 through setup. It checks that the level opens paused on the lesson, with both wordings and the pointer ending on the chamber. A real click on Continue resumes play, records the lesson, and leaves it never due again. Render: `Logs/AmmoLesson.png`.

## Touch and desktop wording

Touch and mouse play differently: on a touch screen the player touches and drags to aim, releases to fire, and drags back below the cannon to cancel; with a mouse the aim follows the pointer and a click fires. Text about controls therefore carries both wordings, and `InputModes.Pick` chooses by `InputModes.TouchPrimary` (a phone or tablet, or a touchscreen with no mouse). `InputText` holds a desktop and a touch wording for text in code: the gameplay lessons, the aiming status line (`AimStatus`). A setup lesson in world data has `message` and an optional `touchMessage`; an empty touch wording means the message suits both. `WorldCatalogTools.SystemTutorialSmoke` checks every control message in both modes (`InputModes.Override`).
