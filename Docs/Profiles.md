# Player profiles

A device holds up to three profiles, each with its own game progress. Builds save them on disk; Editor play keeps them only while it runs (see [Autosave.md](Autosave.md)).

## Data

There are two kinds of profile data, each in one place:

- **Device profiles** (`DeviceProfiles.cs`, `GameServices.DeviceProfiles`) hold who plays on this device. Each `DeviceProfile` has an id, a name and a `ProfileLook`. The look holds an icon id and a texture id from `ProfileSettings`, not the art itself.
- **Game progress** (`PlayerProfile`, `GameServices.Profile`) holds worlds, unlocks, power-ups and recipes. It has no name of its own, because the name belongs to the device profile.

Each device profile has its own `PlayerProfile`, with the same id (`DeviceProfileService.Progress`). Making a profile current switches `GameServices.Profile` to its progress (`ProfileService.Use`), so the game plays and shows that profile. The first profile created keeps the progress played before any profile existed. Each later profile starts fresh (`ProfileService.NewProgress`).

`DeviceProfileRoster` is the device's saved record: the profiles in the order they were made, plus the current one's id. `ProfileSaveStore` keeps it in `roster.json` and each profile's `PlayerProfile` in a file named by its id. `DeviceProfileService.Load` reads them at startup, creating, choosing and deleting a profile writes the roster, and `ProfileService.Save` writes the progress being played. Progress played before any profile is kept as `unclaimed.json` until the first profile adopts it.

`DeviceProfileService.Create` checks the name and look against `ProfileSettings`. It trims the name and cuts it to `maxNameLength`, and it needs an icon and a texture from the catalog. It refuses a profile beyond `maxProfiles` (3); `CanAdd` says whether another fits. The new profile becomes the current one. Tapping a profile on the Profiles screen also makes it current.

`DeviceProfileService.Delete` removes a profile and its progress, including its save file. If it was the current profile, the first remaining one takes over. With none left, the game plays fresh progress without a profile.

## Art and settings

`Resources/ProfileSettings` (`ProfileSettings`) holds the profile art and the Profiles screen's text and layout. The backdrop, font, button and text colour are shared with the title (`TitleSettings`).

**EcoSphere > Build Profiles Scene** (`ProfileTools.Configure`) does the following:

- It syncs the icon and texture lists with `Art/Profiles/Profile Icons` and `Art/Profiles/Profile Textures`. Each id is the file name. Existing entries keep their order, new files are added at the end, and deleted files drop out. To add art, put the file in the folder and run the tool again.
- It imports icons as sprites. It imports textures to wrap around a sphere: repeating across and clamped at the poles. All profile art stays within 256 px, and `ProfileSettings.Validate` checks this.
- It builds `Scenes/Profiles.unity` and adds it to the build through `BuildSceneOrder`. The scene plays the title's music track.

## Profile spheres

`ProfileSphere` draws a profile's look with the game's own `SpherePreview`, so it renders and spins like the spheres in setup. `SpherePreview.SetLook` changes the surface, body colour and icon while the preview runs.

With no look, a `ProfileSphere` shows its empty state instead. On the Profiles screen, that is a black disc captioned "New". On the title, nothing shows but the ring.

## Profiles screen

`ProfileView` builds the screen. Along the top is one entry per profile, showing its sphere and name, followed by the black New sphere while there is room for another profile. With three profiles, New is gone. The current profile's name is gold. Back, in the lower left, returns to the title. **Delete Profile** is in the lower right.

Below the row, `ProfileStatsPanel` shows the current profile's stats. Each comes from that profile's progress through the game's shared rules:

- Spheres unlocked, starting spheres included (`ProfileService.OwnedSphereCount`).
- The system it is on (`ProfileService.CurrentSystem`) and the worlds it has completed (`ProfileService.CompletedWorlds`).
- "Powerup Storage: filled/slots": the power-ups stored, and `RecipeProgress.StorageSlots`.
- In smaller print, the hint on gaining storage, followed by a filled and an empty gold recipe circle (`RecipeCircleGraphic`).
- A row of the level modifiers new worlds can roll for it (`WorldModifierDefinition.IsAvailableTo`), each with its icon and name.

The panel refreshes when the current profile or its progress changes. Its text, sizes and colours are in `ProfileSettings`.

- **New** opens the picker. Its heading has Cancel and Apply, and below it are the **Icons** and **Textures** tabs. Picks show on the New sphere straight away: the "New" caption disappears and the sphere shows the chosen icon over the turning texture. An icon picked before any texture sits on a black body.
- **Cancel** drops the picks and returns to the default view.
- **Apply** is available once an icon and a texture are both picked. It opens the naming window, which has a name field, **Back** and **Create**. The field is focused when the window opens, which brings up the keyboard on touchscreens.
- **Back** returns to the picker with the picks kept.
- **Create** is available once the name has text. It creates the profile, which then joins the row with a fresh New sphere to its right, if another profile fits. Pressing Enter in the name field (or Done on a touchscreen keyboard) presses Create the way a click does (`UIInput.SubmitPresses`), so it does nothing until Create is available. Enter in the delete name field presses Continue the same way.
- **Delete Profile** asks for the current profile's exact name, with the field focused for the keyboard. **Continue** is available only when the typed name matches exactly, case included. It opens a last prompt with **Cancel** and **Delete**. Delete removes the profile and all its progress. Cancel, at either step, keeps it.

The name, delete and confirmation windows size themselves to their content.

The Cancel, Apply, Back, Create and footer buttons are the shared `CelestialButton` at `ProfileSettings.headingButtonSize` and `footerButtonSize`. Below the capsule art's own size, `CelestialButton` draws the art smaller as a whole rather than squeezing its 9-slices, and its travelling edge highlight (`ButtonEdgeHighlight`) follows the body's slicing, so the streak runs on the drawn border at any size.

## Checks

`ProfileTools.Smoke -noDevMode -profileSmoke` (`ProfileSmoke`) walks the whole flow with real mouse clicks (`PointerTestInput.ClickCenter`):

1. "Create a Profile" on the title opens the Profiles screen, which shows only New.
2. Picking an icon and a texture hides "New". The sphere draws that icon over that texture, and the texture turns.
3. Cancel restores the default. After a second pick, Apply and then Back keep the picks.
4. Enter with an empty name creates nothing. After Apply, a typed name and Enter (a real Input System key press, `PointerTestInput.PressKey`, which the UI input module submits), the profile appears with New to its right. Later profiles are made with the Create button. The name is typed through `TMP_InputField.ProcessEvent`, because batch mode has no keyboard text events.
5. The stats show the profile's own progress, with the gold circles drawn after the hint. Back sits in the lower left and Delete Profile in the lower right.
6. After the first profile unlocks a sphere, a second profile starts without it. Picking the first profile again shows its progress.
7. A third profile takes the New sphere's place.
8. Delete Profile: a lowercase name doesn't continue, but the exact name does. Cancel keeps the profile. Delete removes it, the next profile takes over, and New returns.
9. Back on the title, the circle shows the current profile's name and sphere.

It captures `Logs/Profiles-*.png`, portrait plus two wide views.
