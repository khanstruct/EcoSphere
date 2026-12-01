using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // Power-ups: up to PowerupCatalog.maximumHeld, kept on the profile (so they carry between levels and systems) and shown
    // as slots left of the cannon. A voiced match or breakaway awards the top voiced sphere's power-up (SphereDefinition.powerup),
    // and the alien breakaway voice awards the infestation's. Clicking a held power-up loads its sphere into the cannon; the
    // sphere it displaced becomes the next shot.
    public sealed partial class EcoSpherePrototype
    {
        PowerupCatalog powerupCatalog;
        readonly List<SpriteRenderer> powerupFrames = new List<SpriteRenderer>();
        readonly List<GameObject> powerupSpheres = new List<GameObject>();
        readonly List<string> shownPowerups = new List<string>();
        // Loaded spheres displaced by a power-up, loaded again (most recent first) before the ring advances.
        readonly Stack<int> heldBackAmmo = new Stack<int>();
        internal int PowerupsAwarded { get; private set; }
        internal IReadOnlyList<SpriteRenderer> PowerupFrames => powerupFrames;
        internal IReadOnlyList<GameObject> PowerupSpheres => powerupSpheres;
        float PowerupFrameWidth => powerupCatalog.slotWidth;

        void BuildPowerupSlots()
        {
            powerupCatalog = PowerupCatalog.Current; powerupCatalog.Validate();
            // Level with the ammo chamber row on the right, running left from the cradle.
            float rowHeight = chamberStyle.ChamberOffset(0).y;
            for (int i = 0; i < powerupCatalog.maximumHeld; i++)
            {
                var offset = powerupCatalog.firstSlotOffset + new Vector2(-powerupCatalog.SlotSpacing * i, rowHeight);
                powerupFrames.Add(SpritePart("Power-up slot " + (i + 1), powerupCatalog.emptySlot, chamberRoot, new Vector3(offset.x, offset.y, -.7f), PowerupFrameWidth,
                    chamberStyle.cradleSortingOrder - 1));
                powerupSpheres.Add(null); shownPowerups.Add(null);
            }
            GameServices.Profile.Changed += RefreshPowerupSlots;
            RefreshPowerupSlots();
        }

        // Matches the slots to the profile: a held power-up shows its sphere in the green-light frame; an empty slot the red one.
        void RefreshPowerupSlots()
        {
            if (!powerupCatalog) return;
            var held = GameServices.Profile.Powerups;
            for (int i = 0; i < powerupFrames.Count; i++)
            {
                var powerup = i < held.Count ? powerupCatalog.Get(held[i]) : null;
                powerupFrames[i].sprite = powerup ? powerupCatalog.fullSlot : powerupCatalog.emptySlot;
                string id = powerup ? powerup.id : null;
                if (shownPowerups[i] == id) continue;
                if (powerupSpheres[i]) Destroy(powerupSpheres[i]);
                powerupSpheres[i] = null; shownPowerups[i] = id;
                if (!powerup) continue;
                var sphere = MakeSphere("Held " + powerup.displayName, powerup.ammo.id, chamberRoot, powerupFrames[i].transform.localPosition + new Vector3(0, 0, -.1f));
                sphere.transform.localScale = Vector3.one * powerupCatalog.sphereScale;
                powerupSpheres[i] = sphere;
            }
        }

        int PowerupSlotAt(Vector2 world)
        {
            for (int i = 0; i < powerupFrames.Count; i++)
                if (((Vector2)powerupFrames[i].transform.position - world).magnitude <= PowerupFrameWidth * .5f) return i;
            return -1;
        }

        bool CanUsePowerup => ready && loaded && !armBusy && !tutorialPaused && !complete && !failed;

        // Loads the slot's power-up sphere into the cannon; the sphere it replaces is held back as the next shot.
        public bool TryUsePowerup(int slot)
        {
            if (!CanUsePowerup || slot < 0 || slot >= GameServices.Profile.Powerups.Count) return false;
            FinishRingTurn();   // like firing: snap a ring still sliding into place
            var powerup = GameServices.Profile.TakePowerup(slot);
            if (!powerup) return false;
            heldBackAmmo.Push(loadedType);
            Destroy(loaded);
            loadedType = powerup.ammo.id;
            loaded = MakeSphere("Loaded " + powerup.displayName, loadedType, gun, LoadedLocal);
            if (levelAudio) levelAudio.AmmoSwap();
            return true;
        }

        // The next held-back sphere, skipping any whose type has left the board (a power-up sphere such as the Laser always loads).
        bool TryLoadHeldBack(out int type)
        {
            var onBoard = new HashSet<int>(ElementTypes());
            while (heldBackAmmo.Count > 0)
            {
                type = heldBackAmmo.Pop();
                if (onBoard.Contains(type) || !Definition(type).Matchable) return true;
            }
            type = default; return false;
        }

        // After a shot resolves: the top voiced sphere's power-up, if a slot is open.
        void AwardPowerups(IReadOnlyDictionary<int, int> spherePoints)
        {
            int top = LevelAudio.TopVoicedSphere(spherePoints);
            if (top >= 0) GrantPowerup(Definition(top).powerup);
        }

        void GrantPowerup(PowerupDefinition powerup)
        {
            if (powerup && GameServices.Profile.GrantPowerup(powerup)) PowerupsAwarded++;
        }

        void OnPowerupsDestroyed() { if (powerupCatalog) GameServices.Profile.Changed -= RefreshPowerupSlots; }
    }
}
