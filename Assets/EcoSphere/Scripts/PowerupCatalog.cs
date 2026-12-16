using System;
using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // Every power-up and how they are used: stored on the profile in any number (kept between levels and systems), assigned
    // in setup to the level's slots, shown left of the cannon. Players start with startingSlots; each owned upgrade (an
    // UpgradeDefinition discovered from an element pair) adds its slots, up to maximumSlots, and its ammo chambers.
    [CreateAssetMenu(menuName = "EcoSphere/Powerup Catalog")]
    public sealed class PowerupCatalog : ScriptableObject
    {
        [Min(1), Tooltip("Power-up slots every player has.")] public int startingSlots = 1;
        [Min(1), Tooltip("The most slots a player can have (the slots drawn left of the cannon).")] public int maximumSlots = 3;
        [UnityEngine.Serialization.FormerlySerializedAs("slotUpgrades"), Tooltip("Upgrades that each add power-up slots or ammo chambers, in any order.")]
        public List<UpgradeDefinition> upgrades = new List<UpgradeDefinition>();
        public List<PowerupDefinition> powerups = new List<PowerupDefinition>();
        [Header("Slots left of the cannon")]
        [Tooltip("Frame of an empty slot (red light).")] public Sprite emptySlot;
        [Tooltip("Frame of a slot holding a power-up (green light). Same canvas as the empty frame.")] public Sprite fullSlot;
        [Tooltip("The first slot's centre: x from the cannon pivot, y from the ammo chamber row's height. Later slots continue left.")]
        public Vector2 firstSlotOffset = new Vector2(-1.75f, 0);
        [Min(.1f), Tooltip("Slot frame width in world units (an ammo chamber frame is about 1.7).")] public float slotWidth = 1.35f;
        [Range(.1f, 1), Tooltip("The frame's visible width as a share of its canvas (the art has a transparent margin).")] public float frameVisibleFraction = .84f;
        [Tooltip("Space between neighbouring frames, in world units; 0 = flush.")] public float slotGap = 0;
        // Centre-to-centre distance: the visible frame width plus the gap, so frames touch when the gap is 0.
        public float SlotSpacing => slotWidth * frameVisibleFraction + slotGap;
        // The visible left edge of the full slot row (maximumSlots), from the cannon pivot; the ammo chambers mirror it on the right.
        public float SlotRowLeftEdge => firstSlotOffset.x - (maximumSlots - 1) * SlotSpacing - slotWidth * frameVisibleFraction * .5f;
        [Range(.1f, 1.5f), Tooltip("A held power-up's sphere, relative to a board sphere.")] public float sphereScale = .8f;
        [Tooltip("An Event in its slot that can't be used yet (Time Warp with no shot to undo) is tinted this.")] public Color unavailableTint = new Color(.42f, .42f, .48f, 1);

        [Header("New power-ups")]
        [Tooltip("The dot setup puts on each new sphere and power-up the player hasn't clicked yet, and on their list's tab. Shared by both lists.")] public Color newMarkerColor = new Color(.93f, .16f, .16f, 1);
        [Min(1), Tooltip("The dot's diameter, in setup layout units.")] public float newMarkerSize = 22;
        [Tooltip("How far in from the upper-right corner the dot's centre sits.")] public float newMarkerInset = 18;
        public PowerupDefinition Get(string id) => powerups.Find(p => p && p.id == id);
        public void Validate()
        {
            if (startingSlots < 1 || maximumSlots < startingSlots || !emptySlot || !fullSlot) throw new InvalidOperationException("Power-ups need at least one slot and both slot frames");
            int reachable = startingSlots;
            foreach (var upgrade in upgrades)
            {
                if (!upgrade) throw new InvalidOperationException("Missing upgrade in the power-up catalog");
                upgrade.Validate(); reachable += upgrade.powerupSlots;
            }
            if (reachable != maximumSlots) throw new InvalidOperationException("Starting slots plus every slot upgrade must reach exactly the maximum (" + reachable + " vs " + maximumSlots + ")");
            if (emptySlot.rect.size != fullSlot.rect.size) throw new InvalidOperationException("The empty and full slot frames must share a canvas size");
            var ids = new HashSet<string>();
            foreach (var powerup in powerups)
            {
                if (!powerup) throw new InvalidOperationException("Missing power-up in the catalog");
                powerup.Validate();
                if (!ids.Add(powerup.id)) throw new InvalidOperationException("Duplicate power-up id " + powerup.id);
            }
        }
        static PowerupCatalog current;
        public static PowerupCatalog Current
        {
            get
            {
                if (!current) current = Resources.Load<PowerupCatalog>("PowerupCatalog");
                if (!current) throw new InvalidOperationException("Missing PowerupCatalog. Run EcoSphere power-up setup.");
                return current;
            }
        }
    }
}
