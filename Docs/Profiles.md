# Player profiles

This stage covers creating profiles. Profiles last only while the game runs: saving them, and keeping game progress per profile, come later.

## Data

There are two kinds of profile data, each in one place:

- **Device profiles** (`DeviceProfiles.cs`, `GameServices.DeviceProfiles`) hold who plays on this device. Each `DeviceProfile` has an id, a name and a `ProfileLook`. The look holds an icon id and a texture id from `ProfileSettings`, not the art itself.
- **Game progress** (`PlayerProfile`, `GameServices.Profile`) is unchanged: worlds, unlocks, power-ups and recipes. It no longer has a name of its own, because the name belongs to the device profile.

`DeviceProfileRoster` is the one record a save store will write: the profiles in the order they were made, plus the current one's id. To add saving:

1. Load the roster with `DeviceProfileService.Restore`.
2. Write it whenever `Changed` fires.
3. Keep each profile's `PlayerProfile` under its device profile's id.

`DeviceProfileService.Create` checks the name and look against `ProfileSettings`. It trims the name and cuts it to `maxNameLength`, and it needs an icon and a texture from the catalog. The new profile becomes the current one. Tapping a profile on the Profiles screen also makes it current.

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

`ProfileView` builds the screen. Along the top is one entry per profile, showing its sphere and name, followed by the black New sphere. The current profile's name is gold. The row scrolls sideways once it is wider than the screen. Back returns to the title.

- **New** opens the picker. Its heading has Cancel and Apply, and below it are the **Icons** and **Textures** tabs. Picks show on the New sphere straight away: the "New" caption disappears and the sphere shows the chosen icon over the turning texture. An icon picked before any texture sits on a black body.
- **Cancel** drops the picks and returns to the default view.
- **Apply** is available once an icon and a texture are both picked. It opens the naming window, which has a name field, **Back** and **Create**. The field is focused when the window opens, which brings up the keyboard on touchscreens.
- **Back** returns to the picker with the picks kept.
- **Create** is available once the name has text. It creates the profile, which then joins the row with a fresh New sphere to its right.

## Checks

`ProfileTools.Smoke -noDevMode -profileSmoke` (`ProfileSmoke`) walks the whole flow with real mouse clicks (`PointerTestInput.ClickCenter`):

1. "Create a Profile" on the title opens the Profiles screen, which shows only New.
2. Picking an icon and a texture hides "New". The sphere draws that icon over that texture, and the texture turns.
3. Cancel restores the default. After a second pick, Apply and then Back keep the picks.
4. After Apply, a typed name and Create, the profile appears with New to its right. The name is typed through `TMP_InputField.ProcessEvent`, because batch mode has no keyboard events.
5. Back on the title, the circle shows the profile's name and sphere.

It captures `Logs/Profiles-*.png`, portrait plus two wide views.
