using System;
using UnityEngine;

namespace EcoSphere
{
    // Shared scoring and recipe-threshold values. Every level, the visualizer, completion and the checks read these.
    [CreateAssetMenu(menuName = "EcoSphere/Scoring Settings")]
    public sealed class ScoringSettings : ScriptableObject
    {
        [Header("Points")]
        [Tooltip("Points per sphere in a three-sphere match.")]
        [Min(1)] public int matchPointsPerSphere = 20;
        [Tooltip("Extra points per sphere for each sphere beyond three in the matched group (a streak).")]
        [Min(0)] public int streakBonusPerExtraSphere = 5;
        [Tooltip("Highest points per matched sphere, however large the group.")]
        [Min(1)] public int maximumMatchPointsPerSphere = 50;
        [Tooltip("Points per sphere released from the cluster.")]
        [Min(1)] public int breakawayPoints = 75;
        [Tooltip("Bonus points per ricochet on a shot that makes a match. Bonus points count toward stars but not element shares.")]
        [Min(0)] public int ricochetBonus = 15;

        [Header("Recipe rules")]
        [Tooltip("An element combines with itself (a self-match) when it holds strictly more than this share of the level's element points. " +
            "A world's pair recipe needs no share: its two highest elements always try to combine.")]
        [Range(1, 100)] public float selfMatchPercent = 40;
        [Tooltip("The most self-matches one level can make (the highest elements over the line first). A level can make its pair and these.")]
        [Min(0)] public int maximumSelfMatches = 2;
        [Tooltip("Self-matches start once the player owns this many spheres (4: Fire, Void, Sunlight and Stone, so from the third level). " +
            "Before that only the pair combines, and the visualizer hides its self-match line.")]
        [Min(0)] public int selfMatchMinimumOwnedSpheres = 4;

        [Header("Star thresholds (fractions of par = starting cluster cells x breakaway points)")]
        [Range(0, 2)] public float oneStarPar = .30f, twoStarPar = .46f, threeStarPar = .60f;

        public int MatchRate(int count) => count < 3 ? 0 :
            Mathf.Min(maximumMatchPointsPerSphere, matchPointsPerSphere + streakBonusPerExtraSphere * (count - 3));
        // The two leaders (the two highest elements) make a world's pair; there is no share floor and no fallback to other elements.
        public const int RecipeLeaders = 2;
        public double SelfPercent => selfMatchPercent;
        // Whether a player owning this many spheres can self-match (the one gate: gameplay's visualizer and completion both use it).
        public bool SelfMatchesUnlocked(int ownedSpheres) => ownedSpheres >= selfMatchMinimumOwnedSpheres;
        public double Par(int cells) => cells * (double)breakawayPoints;

        public void Validate()
        {
            if (maximumMatchPointsPerSphere < matchPointsPerSphere) throw new InvalidOperationException("Match point cap is below the base match rate");
            if (!(oneStarPar > 0 && twoStarPar > oneStarPar && threeStarPar > twoStarPar)) throw new InvalidOperationException("Star fractions of par must increase from one to three stars");
            if (float.IsNaN(selfMatchPercent) || selfMatchPercent <= 0 || selfMatchPercent > 100) throw new InvalidOperationException("The self-match line must be a share above 0% and at most 100%");
        }

        static ScoringSettings current;
        public static ScoringSettings Current
        {
            get
            {
                if (current) return current;
                current = Resources.Load<ScoringSettings>("ScoringSettings");
                if (!current) { current = CreateInstance<ScoringSettings>(); current.hideFlags = HideFlags.DontSave; }
                return current;
            }
        }
    }
}
