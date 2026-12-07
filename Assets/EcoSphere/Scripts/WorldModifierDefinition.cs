using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    [CreateAssetMenu(menuName = "EcoSphere/World Modifier")]
    public class WorldModifierDefinition : ScriptableObject
    {
        public string id, displayName;
        [TextArea] public string description;
        public Sprite icon;
        [Range(0, 1)] public float proceduralChance = .25f;
        [Min(0),Tooltip("Optional guaranteed system; zero uses ordinary placement only.")]
        public int guaranteedSystem;
        [Min(0),Tooltip("Zero-based world slot for guaranteed placement.")]
        public int guaranteedSlot;
        public enum SunDistance { AnySlot, NearestSlots, FarthestSlots }
        [Tooltip("Which of a system's worlds this modifier can appear on, by distance from the sun (slot 0 is nearest).")]
        public SunDistance placement = SunDistance.AnySlot;
        [Tooltip("Only systems whose sun is a star (SunTypeDefinition.isStar) can have this modifier, e.g. Eclipse.")]
        public bool requiresStar;
        public bool AllowsSun(SunTypeDefinition sun) => !requiresStar || (sun != null && sun.isStar);
        [Min(1),Tooltip("How many of the nearest or farthest slots qualify.")] public int placementSlots = 2;
        public bool AllowsSlot(int slot, int slotCount) =>
            placement == SunDistance.AnySlot || (placement == SunDistance.NearestSlots ? slot < placementSlots : slot >= slotCount - placementSlots);
        // Sun-distance placements fill inward from their edge: Close to the Sun can reach the second slot only if the first
        // (nearest) has it, Far From the Sun the next-farthest only if the farthest has it. Returns the slots in that order.
        public IEnumerable<int> SlotsFromEdge(int slotCount)
        {
            if (placement == SunDistance.NearestSlots) for (int slot = 0; slot < Mathf.Min(placementSlots, slotCount); slot++) yield return slot;
            else if (placement == SunDistance.FarthestSlots) for (int slot = slotCount - 1; slot >= Mathf.Max(0, slotCount - placementSlots); slot--) yield return slot;
        }
        // Whether gameplay actually implements this modifier. A plain definition is a placeholder (a name, text and icon only);
        // a modifier type with real behavior (e.g. InfestationModifierDefinition) overrides this. Placeholders are never
        // placed on new worlds and never shown, so the icons on screen always match what a level really does.
        public virtual bool HasGameplay => false;
        [Tooltip("Needs the rotating cluster and its core (e.g. Alien Hive, Continuous Rotation). Dropped from worlds whose board replaces the cluster (Starfall).")]
        public bool requiresCluster;
        // Spheres a world starts with when this modifier replaces the rotating cluster with its own board; 0 when it doesn't.
        public virtual int BoardSpheres => 0;
        public bool ReplacesCluster => BoardSpheres > 0;
        [Tooltip("Modifiers that never share a world with this one (e.g. Frozen Cluster and Continuous Rotation). Listing it on either side is enough; the one rolled later is dropped.")]
        public List<WorldModifierDefinition> excludes = new List<WorldModifierDefinition>();
        public bool Excludes(WorldModifierDefinition other) => other && other != this && (excludes.Contains(other) || other.excludes.Contains(this));
        // Changes this modifier makes to its world's rules, applied once the world's modifiers are settled (e.g. Frozen Cluster
        // stops the rotation). Levels read the rules, so nothing else needs to know which modifier did it.
        public virtual void ApplyRules(WorldRules rules) { }
        [Tooltip("The anomaly the player must discover before this modifier can appear on new worlds. Empty: available from the start.")]
        public AnomalyDefinition unlockedBy;
        // Whether new worlds for this profile may roll this modifier (shared ownership rules: DEV owns every anomaly).
        public bool IsAvailableTo(PlayerProfile profile) => HasGameplay && (!unlockedBy || ProfileService.OwnsAnomaly(profile, unlockedBy.id));
        public virtual void Validate()
        {
            if(string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(displayName) || !icon ||
                float.IsNaN(proceduralChance) || proceduralChance<0 || proceduralChance>1 || guaranteedSystem<0 || guaranteedSlot<0)
                throw new System.InvalidOperationException("Invalid modifier: "+name);
        }
    }
}
