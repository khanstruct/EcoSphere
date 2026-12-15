using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // Amplify, Suppress and Siphon (PowerupDefinition.elementFactor): lasting Gear, one round each, that change the elements the
    // round's shot earns. From the moment it is fired until the round's own turn (PassRound), every sphere its matches and
    // breakaways remove earns elementFactor times its usual elements (ElementLedger.Add): Amplify doubles them, Suppress gives
    // none, Siphon takes them away, each element's total stopping at zero. That covers whatever the shot sets off (a Laser it
    // strikes, a Bomb's blast); what the level does in its own turn afterwards (a Time Bomb, Bloom) earns as usual. Points,
    // voices and awarded power-ups stay as they are.
    // While one lasts, the loaded sphere (and the shot in flight, with any copies) glows in its ammoGlowColor, in place of the
    // sphere's own glow, which comes back as it settles.
    public sealed partial class EcoSpherePrototype
    {
        bool shotEarning;   // the round's shot is resolving: from firing until the round's own turn

        // What the shot's spheres earn, times their usual elements (1: unchanged).
        internal double ShotElementFactor
        {
            get
            {
                if (!shotEarning) return 1;
                double factor = 1;
                foreach (var entry in lasting) if (entry.powerup.ChangesElements) factor *= entry.powerup.elementFactor;
                return factor;
            }
        }

        // The sound the shot's match plays in place of the match and breakaway sounds, if a lasting power-up brings one (null: the usual).
        internal AudioClip ShotResolveSound
        {
            get
            {
                if (!shotEarning) return null;
                foreach (var entry in lasting) if (entry.powerup.resolveSound) return entry.powerup.resolveSound;
                return null;
            }
        }

        internal const string AmmoGlowName = "Power-up glow";
        readonly Dictionary<GameObject, (PowerupDefinition source, Transform glow)> ammoGlows = new Dictionary<GameObject, (PowerupDefinition, Transform)>();
        readonly List<GameObject> glowTargets = new List<GameObject>(), glowGone = new List<GameObject>();
        // For the checks: the power-up glow on a sphere, if any.
        internal Transform AmmoGlowOn(GameObject sphere) => sphere && ammoGlows.TryGetValue(sphere, out var entry) ? entry.glow : null;

        // Each frame: the glowing power-up's glow on the loaded sphere and every shot in flight.
        void SyncAmmoGlows()
        {
            var source = LastingWith(powerup => powerup.GlowsAmmo);
            glowTargets.Clear();
            if (source)
            {
                if (projectile) glowTargets.Add(projectile);
                foreach (var member in formation) if (member && !glowTargets.Contains(member)) glowTargets.Add(member);
                if (loaded && !glowTargets.Contains(loaded)) glowTargets.Add(loaded);
            }
            glowGone.Clear();
            foreach (var entry in ammoGlows) if (!entry.Key || !glowTargets.Contains(entry.Key) || entry.Value.source != source) glowGone.Add(entry.Key);
            foreach (var sphere in glowGone) ClearAmmoGlow(sphere);
            foreach (var sphere in glowTargets)
            {
                if (ammoGlows.ContainsKey(sphere)) continue;
                var own = sphere.GetComponent<SphereAppearance>();
                if (own && own.glow) own.glow.gameObject.SetActive(false);   // replaced, not added to
                var glow = SphereGlow.Create(sphere.transform, source.ammoGlowColor, source.ammoGlowStrength, Radius * 2, sphere.layer, AmmoGlowName, source.ammoGlowWidth);
                ammoGlows[sphere] = (source, glow);
            }
        }

        // The sphere's power-up glow goes, and its own comes back (a shot settling, or the power-up ending).
        void ClearAmmoGlow(GameObject sphere)
        {
            if (!ammoGlows.TryGetValue(sphere, out var entry)) return;
            ammoGlows.Remove(sphere);
            if (entry.glow) Remove(entry.glow.gameObject);   // hidden at once: a match dissolving the sphere this frame never gathers it
            if (!sphere) return;
            var own = sphere.GetComponent<SphereAppearance>();
            if (own && own.glow) own.glow.gameObject.SetActive(true);
        }
    }
}
