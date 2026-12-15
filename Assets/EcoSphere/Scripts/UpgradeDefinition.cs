using System;
using UnityEngine;

namespace EcoSphere
{
    // A pair unlock (see PairUnlockDefinition) that permanently improves the player: more power-up slots and/or more ammo
    // chambers (PowerupCatalog.upgrades). Announced as "Upgrade" with the upgrade voice.
    [CreateAssetMenu(menuName = "EcoSphere/Upgrade")]
    public sealed class UpgradeDefinition : PairUnlockDefinition
    {
        [Min(0), Tooltip("Power-up slots this upgrade adds.")] public int powerupSlots = 1;
        [Min(0), Tooltip("Ammo chambers this upgrade adds beside the cannon, on worlds that have chambers (ProfileService.AmmoChambers).")] public int ammoChambers;

        public override string DiscoveryTitle => "Upgrade";
        public override AudioClip DiscoveryVoice => GameAudioSettings.Current.upgrade;
        // Upgrades are announced by their text alone (e.g. "Additional Powerup Slot Added").
        public override string DiscoveryName => null;
        public override bool IsOwnedBy(PlayerProfile profile) => ProfileService.OwnsUpgrade(profile, id);
        internal override void Unlock(PlayerProfile profile) { if (!profile.unlockedUpgrades.Contains(id)) profile.unlockedUpgrades.Add(id); }

        public override void Validate()
        {
            base.Validate();
            if (powerupSlots + ammoChambers < 1) throw new InvalidOperationException(displayName + " must add a power-up slot or an ammo chamber");
        }
    }
}
