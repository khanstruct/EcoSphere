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
        // Whether gameplay actually implements this modifier. A plain definition is a placeholder (a name, text and icon only);
        // a modifier type with real behavior (e.g. InfestationModifierDefinition) overrides this. Placeholders are never
        // placed on new worlds and never shown, so the icons on screen always match what a level really does.
        public virtual bool HasGameplay => false;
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
