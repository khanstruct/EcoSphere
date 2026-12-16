# Saving

Each profile and its progress are saved on disk in builds. The Editor stays session-only during development: each Play starts fresh, and nothing is read from or written to disk.

## Policy

`ProfileSaveStore.Enabled` is the one rule, set in the world catalog (`WorldCatalog`):

- `persistInBuilds` (on): builds save.
- `persistInEditor` (off): the Editor doesn't. Turn it on to test saving from the Editor.
- Checks never touch real saves. `-saveFolder <path>` saves into that folder instead, even in the Editor or a check, which is how the save checks run.

## Files

Saves live in `Application.persistentDataPath/profiles` (on Windows, `%USERPROFILE%/AppData/LocalLow/<company>/<product>/profiles`):

- `roster.json`: the device's profiles in the order they were made (id, name, look) and the current one (`DeviceProfileRoster`).
- `<profile id>.json`: that profile's progress (`PlayerProfile`: worlds, unlocks, power-ups, recipes, lessons, audio settings).
- `unclaimed.json`: progress played before any profile exists. The first profile made adopts it, and the file is removed.

Every write goes to a temporary file that then replaces the old one, so a crash mid-write leaves the previous save intact. A file that cannot be read is renamed `<name>.<time>.corrupt` and logged, and play continues without it.

## When it happens

- At startup (`GameServices`), `DeviceProfileService.Load` reads the roster and the current profile's progress (or the unclaimed progress when there is no profile). Other profiles' progress loads when first shown or chosen.
- Every progress change already calls `ProfileService.Save`, which writes the progress being played to its profile's file (`DeviceProfileService.SaveId`).
- Creating, choosing and deleting a profile writes the roster. Deleting also removes that profile's file.

DEV's starting power-ups are added when progress loads, as before, so a Development Build with DEV on saves them too. Alpha and release builds should be built without Development Build, where DEV is always off.

Schema version 2 nests completed records under their planets; `WorldSaveStore.Deserialize` migrates version-1 saves and fills lists added since. The old single `worlds-v1.json` save is no longer read.

## Checks

`ProfileTools.SaveCheck` runs twice with `-noDevMode` and the same `-saveFolder` (`ProfileSaveCheck`):

1. `-profileSaveWrite` plays without a profile (saved as unclaimed), creates a profile that adopts it, completes a world, stores a power-up and changes audio on it, creates a second profile that starts fresh, creates and deletes a third, and chooses the first again. It checks each file as it is written, and that an unreadable file is set aside.
2. `-profileSaveRead` starts the game again and checks that the roster, the current profile and its look, its unlocks, completed world, power-ups and audio came back, that the title shows its name, and that switching to the second profile brings that profile's own progress back and is saved.

`DevelopmentProgressCheck` still confirms that ordinary Editor play neither reads nor writes saves. `AutoSaveTools` checks progress within one session.
