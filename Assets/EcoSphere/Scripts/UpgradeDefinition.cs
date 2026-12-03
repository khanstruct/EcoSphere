using System;
using UnityEngine;

namespace EcoSphere
{
    // A pair unlock (see PairUnlockDefinition) that permanently improves the player: for now, more power-up slots
    // (PowerupCatalog.slotUpgrades). Announced as "Upgrade Unlocked".
    [CreateAssetMenu(menuName = "EcoSphere/Upgrade")]
    public sealed class UpgradeDefinition : PairUnlockDefinition
    {
        [Min(1), Tooltip("Power-up slots this upgrade adds.")] public int powerupSlots = 1;

        public override string DiscoveryTitle => "Upgrade Unlocked";
        public override bool IsOwnedBy(PlayerProfile profile) => ProfileService.OwnsUpgrade(profile, id);
        internal override void Unlock(PlayerProfile profile) { if (!profile.unlockedUpgrades.Contains(id)) profile.unlockedUpgrades.Add(id); }

        public override void Validate()
        {
            base.Validate();
            if (powerupSlots < 1) throw new InvalidOperationException(displayName + " must add at least one power-up slot");
        }
    }
}
