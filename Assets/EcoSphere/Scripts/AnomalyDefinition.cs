using UnityEngine;

namespace EcoSphere
{
    // A pair unlock (see PairUnlockDefinition) that changes future systems: unlocking it makes the things that name it in
    // their `unlockedBy` (e.g. WorldModifierDefinition, SunTypeDefinition) available. Announced as "Anomaly Detected".
    [CreateAssetMenu(menuName = "EcoSphere/Anomaly")]
    public sealed class AnomalyDefinition : PairUnlockDefinition
    {
        public override string DiscoveryTitle => "Anomaly Detected";
        public override AudioClip DiscoveryVoice => GameAudioSettings.Current.anomalyDetected;
        public override bool IsOwnedBy(PlayerProfile profile) => ProfileService.OwnsAnomaly(profile, id);
        internal override void Unlock(PlayerProfile profile) { if (!profile.unlockedAnomalies.Contains(id)) profile.unlockedAnomalies.Add(id); }
    }
}
