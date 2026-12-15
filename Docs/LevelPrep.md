# Level preparation prototype

System now checks the player's number of distinct available sphere types before opening setup for an unfinished world. An insufficient collection produces the System warning popup instead. The introduction and warning are documented in [Tutorial.md](Tutorial.md).

Preparation reads names, required sphere counts and variable modifier lists from [world records](Worlds.md). Completed worlds bypass preparation and open their results, preventing replay. Genesis Alpha and Genesis Beta are predefined worlds; procedural records require at least four spheres and can require more than four. Procedural worlds now use the shared Procedural scene, with four required spheres; Begin enables when all four slots are filled.

Current implementation: preparation builds its collection from the shared [sphere catalog](Spheres.md), initially Fire and Void, plus later session discoveries. Begin passes the actual selected pair into Tutorial 1, or the actual three-sphere loadout into Tutorial 2 on the second planet in System 1. Preview artwork and lit/unlit settings come from the same definitions as gameplay. The scrolling collection expands for its current entries and responsive column count. These changes supersede the original Ice/Sunlight-only collection described below; later planets use their saved seed, clustering and selected loadout in the shared procedural gameplay scene.

The layout now adapts to portrait and wide windows; see Responsive-layout.md for sizing and validation details.

Clicking a System planet loads LevelPrep directly. System number, planet index and required sphere count are passed through LevelPrepView's temporary session context. Back returns to the same system number. Begin enables only for a complete loadout. The first world in System 1 is Genesis Alpha; after selecting its two spheres, Begin loads the Tutorial1 gameplay scene. WorldLevels supplies the shared display name and scene mapping for System, prep, and results.

Ice and Sunlight are the only collection entries. Select either to fill the first available slot; duplicates are prevented. Click a filled slot to remove it, compacting the selection. Planets require 2, 3, 4, 4, 4 sphere types, so only the two-slot planet can currently enable Begin. The collection uses a masked ScrollRect and is top-aligned; with only two entries there is no overflow to scroll yet.

SpherePreview renders the existing lit 3D surface textures and stationary icons to transparent 256-square render textures, retaining 12-degree-per-second surface rotation in the collection and filled slots. Preview stages, materials and targets are disposed with their UI entries.

Both world modifiers are displayed unconditionally as visual placeholders. They do not change gameplay. Outfit TMP fonts, heading decorations and the reusable animated button prefab are reused. A single panel-frame sprite is nine-sliced for panels and collection tiles.

LevelPrepTools.Build creates the scene and registers it in build settings. The runtime controller constructs its interface from the serialized art/font/prefab references. Unity compilation and play-mode checks passed for rotating surfaces, selection, duplicate prevention, removal/compaction, Begin gating, System-to-Prep navigation, system/planet context, Back navigation and Tutorial 1 launch behavior. A 900x1600 preview was visually inspected and saved to Logs/LevelPrep-preview.png. Validation ran in work/UnityValidation; the editor's pre-existing SearchDatabase indexing exception did not affect these checks.

## Choosing spheres

Spheres are listed alphabetically by name (`SphereCatalog.CompareForDisplay`, case-insensitive, ID as tie-break), the shared player-facing order the collection screen will reuse. The selection smoke checks the order and that the tiles are laid out in it.

Each tile is a described row (`LevelPrepTiles`): the turning sphere (or a power-up's sphere or icon) on the left, and on the right its name, its description (`SphereDefinition.description`, or the power-up's `Description`) wrapping to as many lines as it needs, and for a sphere one line of the elements it contributes (`SphereCatalog.ContributionLine`, e.g. "Plant ×2, Sunlight ×1, Air ×1", in its own order; its unallocated Null share isn't listed). Rows grow to fit their text. The list is one column, in portrait and on a 16:9 screen; once it is wide enough for each description to keep a line of about 400 px (`TwoColumnWidth`, an ultrawide screen) it shows two columns, the tiles sharing a row taking the taller one's height.

Clicking a sphere tile chooses it, and clicking a chosen tile removes it (`LevelPrepView.ToggleSphere`; the loadout slots still remove on click too). A chosen tile is fully opaque and shows the gold checkbox (`Art/UI/gold-checkbox-v1.png`, the `selectedCheck` sprite) just inside its upper-right corner.

Choosing or removing a sphere relays out the screen. The sphere list keeps its scroll position through that relayout (clamped to the new bounds), so it no longer jumps to the top. Only switching category tabs returns the list to the top. `LevelPrepTools.ConfigureSelectionCheck` imports the checkbox and assigns it in the existing setup scene; `LevelPrepTools.Build` assigns it when rebuilding the scene.

`LevelPrepTools.Smoke` with `-prepSelectionSmoke` (DEV mode, so the list is long enough to scroll) uses real pointer clicks. It scrolls halfway, clicks a visible tile and checks that the list did not move, the checkbox shows in the upper-right corner and the sphere is chosen. A second click must remove the sphere, its checkbox and its slot without scrolling, and switching category must return the list to the top. It then lays the list out at 900×1600, 1920×1080 and 2560×1080: one, one and two columns, every tile's name, description and elements line in their own places inside it, without overlapping its picture or each other, each sphere listing exactly its contribution line. Renders: `Logs/LevelPrep-selected.png`, `-wide` and `-ultrawide`. The power-up smoke checks the same for the Gear tab's power-up tiles.
