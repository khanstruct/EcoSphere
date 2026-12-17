using System;
using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    [Serializable]
    public sealed class CompletedWorld
    {
        public int system = 1, planet;
        public float seaLevel = -.02f, rotation;
        public double score;
        public int terrainSeed;
        public string terrainStyleId="barren-v1";
        public PlanetStats planetStats=new PlanetStats();
        public float stoneRuggedness=>AppearanceStats.Ruggedness;
        public float iceCoverage=>AppearanceStats.IceCoverage;
        public float fireHeat=>AppearanceStats.Heat;
        public float atmosphereStrength=>AppearanceStats.AtmosphereDensity;
        public float atmosphereWidth=>AppearanceStats.atmosphereWidth;
        public Color atmosphereColor=>AppearanceStats.atmosphereColor;
        public List<int> discoveries = new List<int>();
        public List<DiscoveryRecord> discoveryDetails = new List<DiscoveryRecord>();
        public List<string> anomalyDiscoveries = new List<string>();   // pair unlock ids (anomalies and upgrades; see PairUnlocks) discovered on this world
        public PlanetStats AppearanceStats=>planetStats ?? (planetStats=new PlanetStats());
        public void SetStats(PlanetStats stats){planetStats=stats.Copy();}
    }
    public sealed class WorldResult
    {
        public CompletedWorld world;
        public bool revisiting;
        public IReadOnlyList<int> DisplayedDiscoveries => revisiting ? (IReadOnlyList<int>)world.discoveries : discoveries;
        public readonly List<int> discoveries = new List<int>();
        public readonly List<DiscoveryRecord> discoveryDetails = new List<DiscoveryRecord>();
        public readonly List<string> anomalies = new List<string>();   // pair unlock ids (anomalies and upgrades) discovered now
        public IReadOnlyList<string> DisplayedAnomalies => revisiting ? (IReadOnlyList<string>)world.anomalyDiscoveries : anomalies;
        // The power-ups the level awarded, in order, each stored or lost (storage full). Shown only on a fresh completion.
        public readonly List<PowerupAward> powerupAwards = new List<PowerupAward>();
        // The Results tip dealt for this visit (ResultsTipCatalog id), kept so reopening the same result shows the same tip.
        public string tip;
        // The catalogue hint parts this completion revealed (RecipeHints.Award); the star rating announces a new hint when any were.
        public readonly List<string> revealedHints = new List<string>();
    }

}
