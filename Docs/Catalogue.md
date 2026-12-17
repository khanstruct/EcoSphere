# Recipe Catalogue

The Catalogue lists every recipe in the game. The System screen's **Collection** button (top right) opens it, and **Back**, pinned to the bottom, returns to the same system.

## Screen

`CatalogueView` builds the screen at runtime from `Resources/CatalogueSettings` (`CatalogueSettings`), with the title's shared look (backdrop, font, button and text colour from `TitleSettings`).

- **Top left:** "Total Recipes: found/all". Found is every recipe `RecipeProgress.Found` reports for the profile; all is the recipe book's count.
- **Top right**, right-justified: a small world rating star (`WorldCatalog.ratingStar`) and "stars/20", the stars earned toward the next hint (`RecipeHints.StarsTowardNext`), with "Until next hint" in small text beneath.
- **Hide Completed:** a checkbox (the empty gold box is `Art/UI/gold-checkbox-empty-v1.png`; ticked, `Art/UI/gold-checkbox-v1.png` is drawn over it) that hides discovered recipes. Its state lasts while the game runs (`CatalogueView.HidesCompleted`). If it hides every row, the list says "Every recipe discovered!".
- **Hide Unknown:** a second checkbox beside Hide Completed (same art, `CatalogueSettings.hideUnknownLabel`) that hides recipes with no part revealed yet (`CatalogueView.IsUnknown`: undiscovered and no hint has reached them). Its state also lasts while the game runs (`CatalogueView.HidesUnknown`). When the checkboxes hide every row and some recipes are still undiscovered, the list says "No recipes to show" (`nothingShownMessage`).
- **The list** scrolls vertically. Each row is ingredient + ingredient = result:
  - A revealed part (ingredient or result) is its sphere, turning as in setup (`SpherePreview`), with its name beneath. Each sphere is rendered once and shared by every row that shows it. An element with no namesake sphere is a shaded orb of its colour.
  - A hidden sphere is a light gray circle with a white question mark.
  - A hidden non-sphere (a flat badge, such as an anomaly) is a light gray silhouette of its icon (the whitening Discovery Sphere material) under the question mark.
  - Anomalies and upgrades (`PairUnlocks`) are listed too, one row per element pair that unlocks them (`CatalogueRecipe`). Hidden, the result is a light gray silhouette of the discovery image under the question mark; found (owned), the image itself.
- **Order:** discovered recipes come first, sorted by result name and then ingredient names. Undiscovered recipes follow in recipe-book order, so a hidden recipe's position gives nothing away.

## Stars and hints

Each world keeps its best score (`WorldRecord.highestScore`), and its stars (`WorldRecord.EarnedStars`) come from that score and the world's thresholds. `RecipeHints.TotalStars` adds them up across every world.

Every `WorldCatalog.starsPerRecipeHint` stars (20) pays one hint. The counter starts over, and one hidden part of an undiscovered recipe is revealed (`RecipeHints.Award`):

- An ingredient can be revealed only if its element is unlocked, meaning the element's namesake sphere is owned (`RecipeHints.ElementUnlocked`, which uses the shared `ProfileService.Owns`).
- A result can be revealed only if the result sphere is owned, for example an alternate recipe for a sphere the player already has.
- When no part qualifies, the hint is still spent and nothing is revealed.
- The pick is random among the parts that qualify. It is seeded by the profile and the hint's number, so it is repeatable.

A discovered recipe shows every part, so hints never go to one.

Hints are paid when a world is completed (`PlanetProgressService.Complete`, after that world's recipes are recorded) and when the Catalogue opens (for stars earned before hints existed). The profile saves `recipeHintsAwarded` (milestones paid) and `revealedRecipeParts` (`RecipeHints.PartKey`: recipe key plus part).

When a completed world's stars pay a hint that reveals a part, the star rating (`StarRatingPresentation`) shows "New Hint Unlocked" (`CatalogueSettings.hintUnlockedNotice`) beneath the stars once they are revealed, above Continue. `WorldResult.revealedHints` carries the parts that completion revealed; a hint spent with nothing to reveal shows no notice.

DEV mode finds every recipe, so the whole Catalogue shows as discovered there.

## Building and checks

`CatalogueTools` builds the Catalogue by itself after a recompile whenever its settings, scene or build entry are missing, or the scene is older than `CatalogueTools.Version` (raise it when the scene or settings change). It builds in a scene of its own beside the open one, which it leaves alone. **EcoSphere > Build Catalogue Scene** (`CatalogueTools.Configure`) does the same on demand: it creates `CatalogueSettings`, assigns its art, builds `Scenes/Catalogue.unity` and adds it to the build. The scene keeps the System screen's music playing.

`CatalogueTools.Smoke` with `-catalogueSmoke -noDevMode` (`CatalogueSmoke`) runs from the System scene. It checks the hint rule:

- Stars pay hints, and the counter carries the remainder.
- Only unlocked ingredients and owned results are revealed.
- A hint with nothing to reveal is spent.
- Discovered recipes show whole.

It then uses real mouse clicks. Collection opens the Catalogue, and the counters and rows must match the profile, with discovered rows first. Hide Completed hides only discovered rows, Hide Unknown (beside it) hides only rows with nothing revealed, both together leave only hinted undiscovered rows, and Back returns to the same system. Renders: `Logs/Catalogue-portrait.png` and `Logs/Catalogue-wide.png`.
