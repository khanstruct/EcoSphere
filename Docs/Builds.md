# Tester builds

**EcoSphere > Build Alpha** (`AlphaBuildTools`) makes release builds for testers:

- **Windows** writes `Builds/Windows/EcoSphere.exe`. Send the whole `Builds/Windows` folder (zipped): the .exe needs the `EcoSphere_Data` folder and DLLs beside it.
- **Android** writes `Builds/Android/EcoSphere-<version>.apk`, a single file testers install directly. Android asks them to allow installs from unknown sources the first time.
- **Windows and Android** makes both. Unity switches the active platform for the Android build, which re-imports assets the first time and takes a while.

`Builds/` is ignored by git.

Each build first applies the shared player settings (`AlphaBuildTools.Configure`):

- The package id `com.<company>.<product>`, made from the Player Settings names (currently `com.phoenixconcepts.ecosphere`). Keep it unchanged from now on: Android treats a different id as a different app, with its own saves.
- The app icons (`AppIconTools`, see [Art-guidelines.md](Art-guidelines.md)).
- Android: IL2CPP on 64-bit ARM (current phones need 64-bit), and an .apk rather than a Play Store bundle.
- Never a Development Build, so DEV mode is off and testers play the real progression ([Autosave.md](Autosave.md)).

Every Android build raises `bundleVersionCode` by one, so a new APK installs over the previous one and keeps the tester's saves. Without a custom keystore, Unity signs with this computer's Android debug key, so later APKs must be built on the same computer to install as updates. A Play Store release will need its own keystore.

`bundleVersion` (Player Settings > Version, currently 0.1.0) names the APK; raise it for each round of testing.
