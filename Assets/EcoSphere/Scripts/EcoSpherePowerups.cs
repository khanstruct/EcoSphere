using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // Power-ups in a level. The player stores any number on the profile (kept between levels and systems); setup assigns some
    // to this level's slots (ProfileService.PowerupSlots: 1 to start, more from slot upgrades), shown left of the cannon.
    // Clicking a slot loads its power-up sphere into the cannon and spends that power-up from storage; the sphere it displaced
    // moves into the first ammo chamber, every chamber moving one place back, so it is the next shot. Power-ups never enter the
    // chambers: choosing another while one is loaded returns the loaded one to its slot (and storage), and the chamber won't swap it.
    // Clicking an empty slot while one is loaded puts it back there (and in storage), and the ammo it displaced returns to the cannon.
    // A Gear power-up that rides on the ammo (PowerupDefinition.RidesAmmo: the Mirror Shot copying it, EcoSphereShotCopies; the Seed growing
    // roots from it, EcoSphereSeed) displaces nothing and lets the chamber swap the ammo it rides on. Unused assignments simply stay in storage. Power-ups earned during the level (the top voiced
    // sphere's SphereDefinition.powerup, or the infestation's on the alien breakaway voice) go to storage, not the slots.
    public sealed partial class EcoSpherePrototype
    {
        PowerupCatalog powerupCatalog;
        readonly List<SpriteRenderer> powerupFrames = new List<SpriteRenderer>();
        readonly List<GameObject> powerupSpheres = new List<GameObject>();
        // The power-up id assigned to each slot for this level (null = empty or already used).
        string[] slotPowerups = new string[0];
        readonly List<string> shownPowerups = new List<string>();
        // Every power-up this level awarded, in order, stored or lost (storage full); handed to Results on completion.
        readonly List<PowerupAward> powerupAwards = new List<PowerupAward>();
        internal IReadOnlyList<PowerupAward> PowerupAwards => powerupAwards;
        internal int PowerupsAwarded => powerupAwards.FindAll(award => award.stored).Count;
        internal IReadOnlyList<SpriteRenderer> PowerupFrames => powerupFrames;
        internal IReadOnlyList<GameObject> PowerupSpheres => powerupSpheres;
        internal IReadOnlyList<string> SlotPowerups => slotPowerups;
        float PowerupFrameWidth => powerupCatalog.slotWidth;
        // The cannon's power-up while it is loaded and not yet fired, and the slot it came from; null and -1 for ordinary ammo.
        string loadedPowerup;
        int loadedPowerupSlot = -1;
        internal int LoadedPowerupSlot => loadedPowerupSlot;
        internal bool PowerupLoaded => loadedPowerup != null;

        void BuildPowerupSlots()
        {
            powerupCatalog = PowerupCatalog.Current; powerupCatalog.Validate();
            // Level with the ammo chamber row on the right, running left from the cradle; only the player's owned slots.
            float rowHeight = chamberStyle.ChamberOffset(0, 1).y;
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

        // A slot with a power-up shows its sphere (or, without one, its icon: the Mirror Shot) in the green-light frame; an empty slot the red one.
        void RefreshPowerupSlots()
        {
            if (!powerupCatalog) return;
            for (int i = 0; i < powerupFrames.Count; i++)
            {
                var powerup = slotPowerups[i] != null ? powerupCatalog.Get(slotPowerups[i]) : null;
                powerupFrames[i].sprite = powerup ? powerupCatalog.fullSlot : powerupCatalog.emptySlot;
                string id = SlotLook(i, powerup);   // a lasting Event (Stasis) changes its look
                if (shownPowerups[i] == id) continue;
                if (powerupSpheres[i]) Destroy(powerupSpheres[i]);
                powerupSpheres[i] = null; shownPowerups[i] = id;
                if (!powerup) continue;
                var held = powerupFrames[i].transform.localPosition + new Vector3(0, 0, -.1f);
                if (powerup.ammo)
                {
                    var sphere = MakeSphere("Held " + powerup.displayName, powerup.ammo.id, chamberRoot, held);
                    sphere.transform.localScale = Vector3.one * powerupCatalog.sphereScale;
                    powerupSpheres[i] = sphere;
                }
                else
                {
                    var face = SpritePart("Held " + powerup.displayName, SlotIcon(i, powerup), chamberRoot, held, Radius * 2 * powerupCatalog.sphereScale, chamberStyle.cradleSortingOrder + 2);
                    if (powerup.HasDial) AddDialHands(face, powerup);   // e.g. the Time Warp's watch (EcoSphereTimeWarp)
                    if (LastingIn(i)) AddTurnsLeft(face, i, powerup);   // e.g. Stasis's turns left (EcoSphereLasting)
                    if (powerup.orbiter) AddOrbiter(face, powerup);   // e.g. Orbit's sun and moon (EcoSphereOrbit)
                    powerupSpheres[i] = face.gameObject;
                }
            }
            ForgetHeldColors();
        }

        int PowerupSlotAt(Vector2 world)
        {
            for (int i = 0; i < powerupFrames.Count; i++)
                if (((Vector2)powerupFrames[i].transform.position - world).magnitude <= PowerupFrameWidth * .5f) return i;
            return -1;
        }

        bool CanUsePowerup => ready && loaded && !armBusy && !tutorialPaused && !complete && !failed;

        // Loads the slot's power-up sphere into the cannon and spends it from storage. The sphere it replaces moves into the first
        // chamber and every chamber's sphere moves one place back (AmmoRing.Push), so the replaced sphere is the next shot. A power-up
        // it replaces instead goes back to its own slot and storage; the line, already holding the ammo, stays as it is.
        public bool TryUsePowerup(int slot)
        {
            if (!CanUsePowerup || slot < 0 || slot >= slotPowerups.Length) return false;
            if (slotPowerups[slot] == null) return PowerupLoaded && PutBackPowerup(slot);
            var powerup = powerupCatalog.Get(slotPowerups[slot]);
            if (!powerup || !SuitsLevel(powerup)) return false;   // e.g. the Wormhole on a Starfall world
            if (!RoundAllows(powerup)) return false;   // one activation a round (EcoSphereRoundActivation)
            if (powerup.ActsWhenUsed) return TryUseEvent(slot, powerup);   // an Event or Gear happens, rather than loading (EcoSphereTimeWarp)
            if (!GameServices.Profile.SpendPowerup(powerup.id)) return false;
            FinishRingTurn();   // like firing: snap a ring still sliding into place
            // A loaded rider goes back to its slot, leaving the ammo it rode on; a rider chosen sends a loaded power-up back the way
            // an empty slot would, the ammo it displaced returning to the cannon. Either way the cannon then holds plain ammo.
            if (LoadedRider) ReturnLoadedPowerup(loadedPowerupSlot);
            else if (PowerupLoaded && powerup.RidesAmmo) PutBackPowerup(loadedPowerupSlot);
            if (powerup.RidesAmmo)
            {
                slotPowerups[slot] = null; loadedPowerup = powerup.id; loadedPowerupSlot = slot; RefreshPowerupSlots();   // the ammo stays, shown copied or rooted
                MarkActivation(true);
                if (levelAudio) levelAudio.AmmoSwap();
                return true;
            }
            if (PowerupLoaded)
            {
                ReturnLoadedPowerup(loadedPowerupSlot);
                slotPowerups[slot] = null; RefreshPowerupSlots();
                loadedType = powerup.ammo.id; loadedPowerup = powerup.id; loadedPowerupSlot = slot; MarkActivation(true);
                var swapped = new List<GameObject> { null }; swapped.AddRange(chamberSpheres);
                StartCoroutine(ShrinkAway(loaded));
                ArrangeRing(swapped);
                loaded.name = "Loaded " + powerup.displayName; PlayLoadSound();
                if (levelAudio) levelAudio.AmmoSwap();
                return true;
            }
            slotPowerups[slot] = null; RefreshPowerupSlots();
            ammoRing.Push(loadedType);
            loadedType = powerup.ammo.id; loadedPowerup = powerup.id; loadedPowerupSlot = slot; MarkActivation(true);
            // The power-up grows in the cannon (a null slot is spawned), the cannon's sphere slides into chamber 1, each chamber's
            // sphere slides back one place, and the last chamber's sphere, now waiting behind the line, shrinks away.
            var order = new List<GameObject> { null };
            if (ammoRing.ChamberCount > 0)
            {
                order.Add(loaded);
                for (int i = 0; i < ammoRing.ChamberCount - 1; i++) order.Add(i < chamberSpheres.Count ? chamberSpheres[i] : null);
                if (chamberSpheres.Count >= ammoRing.ChamberCount && chamberSpheres[ammoRing.ChamberCount - 1]) StartCoroutine(ShrinkAway(chamberSpheres[ammoRing.ChamberCount - 1]));
            }
            else Destroy(loaded);   // no chambers: it waits, unseen, at the front of the line
            ArrangeRing(order);
            loaded.name = "Loaded " + powerup.displayName; PlayLoadSound();
            if (levelAudio) levelAudio.AmmoSwap();
            return true;
        }

        // For the checks: load sounds played.
        internal int LoadSoundsPlayed { get; private set; }
        // A power-up just loaded into the cannon announces itself once (SphereDefinition.loadSound, e.g. the Arc Beam's crackle).
        void PlayLoadSound()
        {
            var sound = Definition(loadedType).loadSound;
            if (!sound) return;
            if (levelAudio) levelAudio.PlayEffect(sound);
            LoadSoundsPlayed++;
        }

        // The loaded, unfired power-up goes back into a slot (the one it came from, or an empty one clicked) and into storage.
        void ReturnLoadedPowerup(int slot)
        {
            GameServices.Profile.ReturnPowerup(loadedPowerup);
            ReleaseActivation();
            slotPowerups[slot] = loadedPowerup;
            loadedPowerup = null; loadedPowerupSlot = -1;
            RefreshPowerupSlots();
        }

        // An empty slot clicked with a power-up loaded: the power-up goes back into that slot, and the ammo it displaced (the front of
        // the line, AmmoRing.TakeFront) returns to the cannon, every chamber's sphere moving one place forward and the one waiting
        // behind the last chamber coming into sight.
        // A rider displaced nothing: it simply goes back, leaving the ammo it rode on.
        bool PutBackPowerup(int slot)
        {
            FinishRingTurn();
            if (LoadedRider) { ReturnLoadedPowerup(slot); if (levelAudio) levelAudio.AmmoSwap(); return true; }
            if (!ammoRing.TakeFront(out int ammo)) return false;
            ReturnLoadedPowerup(slot);
            loadedType = ammo;
            var order = new List<GameObject>();
            if (ammoRing.ChamberCount > 0) { order.AddRange(chamberSpheres); order.Add(null); }
            else order.Add(null);
            StartCoroutine(ShrinkAway(loaded));
            ArrangeRing(order);
            loaded.name = "Loaded " + Definition(loadedType).displayName;
            if (levelAudio) levelAudio.AmmoSwap();
            return true;
        }

        // A fired power-up is gone for good.
        void ClearLoadedPowerup() { loadedPowerup = null; loadedPowerupSlot = -1; }

        // A sphere leaving sight behind the last chamber shrinks away as the ring turns.
        IEnumerator ShrinkAway(GameObject sphere)
        {
            float start = sphere.transform.localScale.x;
            for (float t = 0; t < chamberStyle.turnDuration && sphere; t += Time.deltaTime)
            {
                sphere.transform.localScale = Vector3.one * Mathf.Lerp(start, 0, t / chamberStyle.turnDuration);
                yield return null;
            }
            if (sphere) Destroy(sphere);
        }

        // After a shot resolves: the top voiced sphere's power-up, into storage.
        void AwardPowerups(IReadOnlyDictionary<int, int> spherePoints)
        {
            int top = LevelAudio.TopVoicedSphere(spherePoints);
            if (top >= 0) GrantPowerup(Definition(top).powerup);
        }

        // Into storage; lost when storage is full. Either way it is recorded for Results.
        void GrantPowerup(PowerupDefinition powerup)
        {
            if (!powerup) return;
            powerupAwards.Add(new PowerupAward(powerup, GameServices.Profile.GrantPowerup(powerup)));
        }

    }
}
