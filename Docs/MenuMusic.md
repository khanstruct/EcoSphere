# Menu music

Every menu scene (Title, Galaxy, System, LevelPrep) has a `MenuMusic` entry naming its track. `MenuMusicTools.Scenes` lists each scene's track: the Title plays `ecosphere-title.mp3`, and Galaxy, System and LevelPrep play `system-background.mp3`. Both play at 18% volume.

- The first entry creates a looping 2D AudioSource and keeps it across scene changes.
- A later scene's entry with the **same track** discards itself, so playback continues from where it was, with no duplicate.
- An entry with a **different track** takes over: the old track stops and the new one starts. Pressing Play on the Title switches from the title track to the menu track in the Galaxy.
- A scene with **no entry** (gameplay) stops and removes the music so level audio can take over. Opening any menu scene directly starts its track.

`MenuMusicTools.Setup` patches all four scenes from the list. Their builders configure the same entries.

`MenuMusicTools.Smoke` with `-menuMusicSmoke` (`MenuMusicSmoke`) starts on the Title. It checks that the title track loops, and that Play, clicked through the button's pointer handler, switches to the menu track in the Galaxy. It then checks that the same source and an advancing sample position carry on through Galaxy, System, LevelPrep and Back, with only one music component; that gameplay removes it; and that entering Prep directly restarts it. Log: `Logs/MenuMusic-title-smoke.log`. The editor's existing SearchDatabase indexing exception does not prevent completion.
