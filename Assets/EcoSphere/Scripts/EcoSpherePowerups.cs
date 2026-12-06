using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // Power-ups in a level. The player stores any number on the profile (kept between levels and systems); setup assigns some
    // to this level's slots (ProfileService.PowerupSlots: 1 to start, more from slot upgrades), shown left of the cannon.
    // Clicking a slot loads its power-up sphere into the cannon and spends that power-up from storage; the sphere it displaced
    // becomes the next shot. Unused assignments simply stay in storage. Power-ups earned during the level (the top voiced
    // sphere's SphereDefinition.powerup, or the infestation's on the alien breakaway voice) go to storage, not the slots.
    public sealed partial class EcoSpherePrototype
    {
        PowerupCatalog powerupCatalog;
        readonly List<SpriteRenderer> powerupFrames = new List<SpriteRenderer>();
        readonly List<GameObject> powerupSpheres = new List<GameObject>();
        // The power-up id assigned to each slot for this level (null = empty or already used).
        string[] slotPowerups = new string[0];
        readonly List<string> shownPowerups = new List<string>();
        // Loaded spheres displaced by a power-up, loaded again (most recent first) before the ring advances.
        readonly Stack<int> heldBackAmmo = new Stack<int>();
        internal int PowerupsAwarded { get; private set; }
        internal IReadOnlyList<SpriteRenderer> PowerupFrames => powerupFrames;
        internal IReadOnlyList<GameObject> PowerupSpheres => powerupSpheres;
        internal IReadOnlyList<string> SlotPowerups => slotPowerups;
        float PowerupFrameWidth => powerupCatalog.slotWidth;

        void BuildPowerupSlots()
        {
            powerupCatalog = PowerupCatalog.Current; powerupCatalog.Validate();
            // Level with the ammo chamber row on the right, running left from the cradle; only the player's owned slots.
            float rowHeight = chamberStyle.ChamberOffset(0).y;
            int slots = GameServices.Profile.PowerupSlots();
            for (int i = 0; i < slots; i++)
            {
                var offset = powerupCatalog.firstSlotOffset + new Vector2(-powerupCatalog.SlotSpacing * i, rowHeight);
                powerupFrames.Add(SpritePart("Power-up slot " + (i + 1), powerupCatalog.emptySlot, chamberRoot, new Vector3(offset.x, offset.y, -.7f), PowerupFrameWidth,
                    chamberStyle.cradleSortingOrder - 1));
                powerupSpheres.Add(null); shownPowerups.Add(null);
            }
            AssignPowerups(GameServices.Session.TakePowerups());
        }

        // Fills the slots from setup's assignment, keeping only what storage still holds (a retry after firing one, say).
        internal void AssignPowerups(IReadOnlyList<string> assigned)
        {
            slotPowerups = new string[powerupFrames.Count];
            var available = new Dictionary<string, int>();
            for (int i = 0; assigned != null && i < assigned.Count && i < slotPowerups.Length; i++)
            {
                string id = assigned[i];
                if (string.IsNullOrEmpty(id) || !powerupCatalog.Get(id)) continue;
                if (!available.ContainsKey(id)) available[id] = GameServices.Profile.PowerupCount(id);
                if (available[id] <= 0) continue;
                available[id]--; slotPowerups[i] = id;
            }
            RefreshPowerupSlots();
        }

        // A slot with a power-up shows its sphere in the green-light frame; an empty slot the red one.
        void RefreshPowerupSlots()
        {
            if (!powerupCatalog) return;
            for (int i = 0; i < powerupFrames.Count; i++)
            {
                var powerup = slotPowerups[i] != null ? powerupCatalog.Get(slotPowerups[i]) : null;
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

        // Loads the slot's power-up sphere into the cannon and spends it from storage; the replaced sphere is the next shot.
        public bool TryUsePowerup(int slot)
        {
            if (!CanUsePowerup || slot < 0 || slot >= slotPowerups.Length || slotPowerups[slot] == null) return false;
            var powerup = powerupCatalog.Get(slotPowerups[slot]);
            if (!powerup || !GameServices.Profile.SpendPowerup(powerup.id)) return false;
            FinishRingTurn();   // like firing: snap a ring still sliding into place
            slotPowerups[slot] = null; RefreshPowerupSlots();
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

        // After a shot resolves: the top voiced sphere's power-up, into storage.
        void AwardPowerups(IReadOnlyDictionary<int, int> spherePoints)
        {
            int top = LevelAudio.TopVoicedSphere(spherePoints);
            if (top >= 0) GrantPowerup(Definition(top).powerup);
        }

        // Into storage; lost when storage is full.
        void GrantPowerup(PowerupDefinition powerup)
        {
            if (powerup && GameServices.Profile.GrantPowerup(powerup)) PowerupsAwarded++;
        }

    }
}
