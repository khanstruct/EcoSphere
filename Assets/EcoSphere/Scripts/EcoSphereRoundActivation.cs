using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // One power-up activation per round. Using any power-up (loading an Ammo one or a rider, starting a lasting Event or Gear,
    // using an Event at once, a Time Warp) is the round's activation; the slots of the others are dimmed until the round passes
    // (a shot, or Orbit's passed round). Lasting ones carry on into later rounds, where another can be used alongside them.
    // A power-up loaded this round and not yet fired can still be put back or swapped for another loaded one: that returns it to
    // storage and frees the round. A Time Warp counts for the round it goes back to, so a power-up it brings back loaded can be
    // fired but not swapped for a fresh activation.
    public sealed partial class EcoSpherePrototype
    {
        int activationRound = -1;
        bool activationReturnable;   // the round's activation is the loaded power-up, which can still go back to storage
        readonly Dictionary<SpriteRenderer, Color> heldColors = new Dictionary<SpriteRenderer, Color>();

        // For the checks.
        internal bool ActivatedThisRound => activationRound == Rounds;

        // TryUsePowerup and the Event prompt: whether this power-up may be used in the current round.
        bool RoundAllows(PowerupDefinition powerup) => !ActivatedThisRound || (activationReturnable && PowerupLoaded && !powerup.ActsWhenUsed);

        void MarkActivation(bool returnable) { activationRound = Rounds; activationReturnable = returnable; }

        // ReturnLoadedPowerup: the loaded power-up that was this round's activation goes back, freeing the round.
        void ReleaseActivation() { if (ActivatedThisRound && activationReturnable) activationRound = -1; }

        // UpdatePowerupDials: whether a slot's power-up can be used now (its look: dimmed when not).
        bool SlotUsable(int slot, PowerupDefinition powerup) =>
            slot == rewindingSlot || LastingIn(slot) || (SuitsLevel(powerup) && (!powerup.ActsWhenUsed || EventAvailable(powerup)) && RoundAllows(powerup));

        // Dims a slot's held icon or sphere by its catalog tint, keeping each part's own colour to go back to.
        void TintHeld(GameObject held, bool usable)
        {
            foreach (var part in held.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (!heldColors.TryGetValue(part, out var own)) heldColors[part] = own = part.color;
                part.color = usable ? own : own * powerupCatalog.unavailableTint;
            }
        }

        // RefreshPowerupSlots: forget the parts of held looks that are gone.
        void ForgetHeldColors()
        {
            var gone = new List<SpriteRenderer>();
            foreach (var part in heldColors.Keys) if (!part) gone.Add(part);
            foreach (var part in gone) heldColors.Remove(part);
        }
    }
}
