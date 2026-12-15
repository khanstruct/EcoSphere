using UnityEngine;

namespace EcoSphere
{
    // Events that happen at once (neither rewinding nor lasting): spent from their slot and storage to their useSound as they act
    // (Resupply here; Orbit's round, EcoSphereOrbit).
    // RerollsAmmo (Resupply) draws new ammo for the cannon and every chamber, the way the line draws it, the new spheres growing
    // into place; a power-up sphere loaded in the cannon stays there (the ammo it displaced, waiting in the line, is drawn again).
    // RestoresShots gives shots on a level with limited shots (Depletion), through the same counter and "+N" as breakaways.
    public sealed partial class EcoSpherePrototype
    {
        // For the checks.
        internal int Rerolls { get; private set; }

        void UseAtOnce(int slot, PowerupDefinition powerup)
        {
            if (!GameServices.Profile.SpendPowerup(powerup.id)) return;
            MarkActivation(false);
            if (!powerup.passesRound) { slotPowerups[slot] = null; RefreshPowerupSlots(); }   // an Orbit leaves once its round has passed
            if (levelAudio && powerup.useSound) levelAudio.PlayEffect(powerup.useSound);
            if (powerup.rerollsAmmo) RerollAmmo();
            GiveShots(powerup.restoresShots, null);   // its own sound has played
            if (powerup.passesRound) StartCoroutine(PassRoundWithoutShot(slot, powerup));   // e.g. Orbit (EcoSphereOrbit)
        }

        void RerollAmmo()
        {
            FinishRingTurn(); RestoreCannonCopies();
            bool cannon = !PowerupLoaded || LoadedRider;   // a rider's (Mirror Shot, Seed) cannon holds plain ammo
            var order = new System.Collections.Generic.List<GameObject> { loaded };
            if (cannon && TryDrawAmmo(out int type)) { if (loaded) Destroy(loaded); order[0] = null; loadedType = type; }
            foreach (int i in ammoRing.ReplaceWhere(t => Definition(t).AmmoEligible, TryDrawAmmo))
                if (i < chamberSpheres.Count && chamberSpheres[i]) { Destroy(chamberSpheres[i]); chamberSpheres[i] = null; }
            for (int i = 0; i < ammoRing.Chambers.Count; i++) order.Add(i < chamberSpheres.Count ? chamberSpheres[i] : null);
            ArrangeRing(order);
            loaded.name = "Loaded " + Definition(loadedType).displayName;
            Rerolls++;
        }
    }
}
