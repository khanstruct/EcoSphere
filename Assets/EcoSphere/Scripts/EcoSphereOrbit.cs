using System.Collections;
using UnityEngine;

namespace EcoSphere
{
    // Rounds without a shot (PowerupDefinition.passesRound: Orbit), and bodies orbiting a slot's icon (orbiter).
    // A round is what follows every shot (PassRound): the level's own activity, countdown spheres, the Hive and a lasting Event's
    // turn. An Orbit passes one with no shot (and so no match): smog spreads, frost forms and everything else moves on as after a
    // missed shot; the cannon keeps its sphere. Its slot shows it (its own orbiting body turning with the round) until the round has
    // passed. Rounds counts both, for what goes by rounds: the eclipse's cycle, the watch's hour
    // hand and orbiting bodies, which turn orbiterDegreesPerRound clockwise each round (Orbit's sun and moon swap places above
    // its planet).
    public sealed partial class EcoSpherePrototype
    {
        const string OrbiterName = "Orbiter";
        int extraRounds;   // rounds passed without a shot
        bool roundWithoutShot;   // while one is passing: Starfall descends, Continuous Rotation speeds up (LevelTurn)
        internal int Rounds => shots + extraRounds;
        // For the checks.
        internal int Orbits => extraRounds;

        IEnumerator PassRoundWithoutShot(int slot, PowerupDefinition powerup)
        {
            ready = false; extraRounds++; status.text = "ROUND PASSING";
            SpreadSmog(false, false);   // as after a shot that made no match
            roundWithoutShot = true;
            try { yield return PassRound(false); } finally { roundWithoutShot = false; }
            if (slotPowerups[slot] == powerup.id) { slotPowerups[slot] = null; RefreshPowerupSlots(); }
            if (complete || failed) yield break;
            ready = true; status.text = AimStatus;
        }

        // RefreshPowerupSlots(): the orbiting body, behind the icon.
        void AddOrbiter(SpriteRenderer face, PowerupDefinition powerup)
        {
            var size = face.sprite.bounds.size;
            var centre = new Vector3(powerup.orbiterCenter.x * size.x, powerup.orbiterCenter.y * size.y, .01f);
            var body = SpritePart(OrbiterName, powerup.orbiter, face.transform, centre, size.x * powerup.orbiterScale, face.sortingOrder - 1);
            TurnOrbiter(face.gameObject, powerup);
        }

        // UpdatePowerupDials(): a step on per round, eased like the watch's hour hand.
        void TurnOrbiter(GameObject held, PowerupDefinition powerup)
        {
            if (!powerup.orbiter) return;
            var body = held.transform.Find(OrbiterName);
            if (body) body.localRotation = Quaternion.Euler(0, 0, -(powerup.orbiterStartDegrees + powerup.orbiterDegreesPerRound * dialHours));
        }
    }
}
