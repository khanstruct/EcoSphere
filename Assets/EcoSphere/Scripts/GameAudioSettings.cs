using System;
using UnityEngine;

namespace EcoSphere
{
    [CreateAssetMenu(menuName = "EcoSphere/Game Audio Settings")]
    public sealed class GameAudioSettings : ScriptableObject
    {
        public AudioClip music, shoot, ricochet, match, breakaway, miss, laser;
        public AudioClip worldComplete, creationFailed, impressive, ecosphere;
        public AudioClip sphereCombine, starScore, ammoSwap;
        [Tooltip("Voice played when an anomaly is discovered on Results.")] public AudioClip anomalyDetected;
        [Tooltip("Voice played on the System screen after completing a system's last world creates the next system.")] public AudioClip newSystemAvailable;
        [Tooltip("Voice played as a level holding a naturally occurring sphere opens by showing it.")] public AudioClip naturalElement;
        [Tooltip("Voice played on Results when a new recipe is found for a sphere the player already owns (New Recipe Found).")] public AudioClip newRecipe;
        [Tooltip("Voice played on Results when an upgrade (e.g. another power-up slot) is unlocked.")] public AudioClip upgrade;
        [Range(0,1),Tooltip("Ammo swap loudness relative to the effects channel. The swap clip is mastered ~10 dB above the cannon shot.")]
        public float ammoSwapVolume=.3f;
        [Min(3),Tooltip("Match size setting the voice threshold. Equivalent earned points from matches/breakaways qualify each sphere type; multiple types use EcoSphere. Independent of recipes.")]
        public int minimumMatchedSpheresForVoice=6;
        static GameAudioSettings current;
        public static GameAudioSettings Current
        {
            get
            {
                if (!current) current = Resources.Load<GameAudioSettings>("GameAudioSettings");
                if (!current) throw new InvalidOperationException("Missing shared GameAudioSettings asset");
                return current;
            }
        }

        public void Validate()
        {
            if(minimumMatchedSpheresForVoice<3)throw new InvalidOperationException("Sphere voices require at least three matched spheres");
            if (!music || !shoot || !ricochet || !match || !breakaway || !miss || !laser ||
                !worldComplete || !creationFailed || !impressive || !ecosphere || !sphereCombine || !ammoSwap)
                throw new InvalidOperationException("Shared game audio settings contain an unassigned clip");
        }
    }
}
