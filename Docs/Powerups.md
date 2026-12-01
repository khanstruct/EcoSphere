# Power-ups

A player holds up to **three** power-ups (`PowerupCatalog.maximumHeld`). Held power-ups live on the profile (`PlayerProfile.powerups`), so unused ones carry over from level to level and system to system. They show as three slots to the left of the cannon, level with the ammo chamber row. An empty slot shows the red-light frame (`Art/Cannon/powerup-slot-v1.png`); a slot holding a power-up shows the green-light frame (`powerup-slot-green-v1.png`) with the power-up's sphere inside. Both frames share one 256×256 canvas, so the frame never shifts when it changes.

## Earning them

Power-ups come from the same big moments that play a sphere's voice (Lithosphere, Atmosphere and so on):

- **Voiced matches and breakaways:** after a shot resolves, the voiced sphere type that scored most (`LevelAudio.TopVoicedSphere`, the same rule as the voice) awards its power-up, `SphereDefinition.powerup`. When several types qualify (the Ecosphere voice), the top-scoring one decides. A sphere with no power-up assigned awards nothing.
- **Alien breakaways:** when enough aliens break away to play "Xenosphere", the infestation's `breakawayPowerup` is awarded: the **Laser**.
- **Full slots:** an award with no open slot is lost.

## Using them

Clicking or tapping a held power-up loads its sphere (`PowerupDefinition.ammo`) into the cannon, without firing. The sphere it displaced becomes the next shot, ahead of the ammo ring. If that sphere's type has left the board by then, it is skipped. A power-up slot takes the click instead of the cannon, the same way the ammo chamber does.

## Data

- **Power-up definitions:** `PowerupDefinition` assets in `Data/Powerups/`, each with an id, display name and ammo sphere. The **Laser** (`laser.asset`) is the first.
- **Catalog:** `Resources/PowerupCatalog.asset` lists the power-ups and holds the slot frames and layout (offset from the cannon, frame width, gap between frames with 0 = flush, sphere scale).
- **Assigning one:** set a sphere's **Powerup** field in the Inspector to make that sphere award it.

## Checks

- `PowerupTools.Validate` (from `WorldCatalogTools.Configure`): three slots with the red and green frames, the Laser loads the Laser sphere, the alien breakaway awards it, every assigned power-up is in the catalog, and the top voiced sphere decides.
- `PowerupTools.Smoke -powerupSmoke`, on a level with aliens:
  - a real Fire match cuts loose two infested spheres, and Xenosphere awards a Laser into the first slot;
  - the slots hold three, and a fourth award is lost;
  - a real click on a slot loads its Laser without firing, and after the Laser shot the displaced sphere is the next shot;
  - back through the System screen into another level, the two remaining power-ups are still shown.
  - Renders: `Logs/Powerup-empty.png`, `Logs/Powerup-held.png`, `Logs/Powerup-loaded.png`.

## Planned

More power-ups per sphere, and a **targeting** power-up that raises the targeting level by one (see Modifiers.md, Targeting level).
