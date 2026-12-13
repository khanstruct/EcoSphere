using System;
using UnityEngine;

namespace EcoSphere.Editor
{
    // The Plasma Beam's sphere (seeded by SphereCatalogTools, its power-up by PowerupTools). Its play (the beam, knocking drones aside)
    // is checked in play mode by the power-up and Defense Grid smokes.
    public static class PlasmaBeamTools
    {
        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Plasma Beam: " + message); }
            var catalog = SphereCatalog.Current; var beam = catalog.Get(SphereIds.PlasmaBeam);
            Expect(beam.role == SphereRole.Beam && beam.FiresBeam && !beam.Matchable && !beam.AmmoEligible && !beam.selectable && !beam.Contributes && !beam.Scores,
                "a Beam-role power-up sphere: never ammo, giving nothing itself");
            Expect(beam.flatBadge && beam.icon && beam.icon.name == "plasma-beam-ammo-v1" && beam.twinBadge, "drawn as two copies of its swirl");
            Expect(beam.badgeSpin > 0 && beam.BadgeRotation(1).eulerAngles.z > 180 && beam.TwinBadgeRotation(1).eulerAngles.z < 180 &&
                Mathf.Abs(Mathf.DeltaAngle(beam.BadgeRotation(.5f).eulerAngles.z, -beam.TwinBadgeRotation(.5f).eulerAngles.z)) < .01f,
                "one copy turns clockwise, the other counterclockwise at the same speed");
            Expect(beam.beamSound && beam.beamSound.name == "plasma-beam", "it fires to the plasma-beam sound");
            Expect(Mathf.Approximately(beam.beamGrowSeconds, .5f) && beam.beamGrowSeconds < beam.beamSound.length && beam.beamWidth > 0 && beam.beamWidth < 1 && beam.beamColor.a > 0,
                "a thin line growing for half a second, then shrinking for the rest of the sound");
            foreach (var other in catalog.spheres) if (other && other != beam) Expect(!other.twinBadge, other.displayName + " has no twin badge");
            var powerup = PowerupCatalog.Current.Get("plasma-beam");
            Expect(powerup && powerup.category == PowerupCategory.Ammo && powerup.ammo == beam, "the Plasma Beam is an Ammo power-up loading the Plasma Beam sphere");
            Expect(catalog.Get(SphereIds.Plasma).powerup == powerup, "Plasma awards the Plasma Beam");
            foreach (var other in catalog.spheres) if (other && other.id != SphereIds.Plasma) Expect(other.powerup != powerup, other.displayName + " no longer awards the Plasma Beam");
            Debug.Log("ECOSPHERE_PLASMA_DATA_PASSED: the Plasma Beam sphere and its power-up");
        }
    }
}
