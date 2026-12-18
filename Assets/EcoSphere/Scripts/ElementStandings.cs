using System;
using System.Collections.Generic;

namespace EcoSphere
{
    // One planet-wide ranking, independent of the spheres delivering each element.
    public sealed class ElementStandings
    {
        readonly List<ElementId> ranked = new List<ElementId>();
        // The pair rule is the top two, whatever their shares; the self-match line is a fixed share (ScoringSettings.selfMatchPercent).
        // ChannelCount (the element bars competing) is kept for readouts.
        public int ChannelCount { get; private set; }
        public double SelfPercent => SelfPercentOverride > 0 ? SelfPercentOverride : ScoringSettings.Current.SelfPercent;
        // The world's own self-match line (WorldRules.selfPercent); 0 uses the shared one. Set by whoever owns the world's rules.
        public double SelfPercentOverride { get; set; }
        // Whether this level can self-match at all (ScoringSettings.SelfMatchesUnlocked, from the player's owned spheres when the level
        // starts). Set by whoever owns the level, like SelfPercentOverride.
        public bool SelfMatchesEnabled { get; set; } = true;
        readonly Comparison<ElementId> comparison;
        IReadOnlyList<double> amounts;
        double[] integerBuffer=Array.Empty<double>();
        int[] previousPriority = Array.Empty<int>();
        public double Total { get; private set; }
        public IReadOnlyList<ElementId> Ranked => ranked;

        public ElementStandings() { comparison = Compare; }

        // channelCount is the number of element bars competing; zero means every element with points.
        public void Update(IReadOnlyList<double> totals, IReadOnlyList<ElementId> firstAppearanceOrder = null, int channelCount = 0)
        {
            amounts = totals; Total = new ElementComposition(totals).Total;
            if (channelCount <= 0) { channelCount = 0; for (int i = 0; i < totals.Count; i++) if (ElementComposition.PositiveFinite(totals[i]) > 0) channelCount++; }
            ChannelCount = channelCount;
            if (previousPriority.Length != totals.Count) previousPriority = new int[totals.Count];
            for (int i = 0; i < totals.Count; i++) previousPriority[i] = int.MaxValue;
            for (int i = ranked.Count-1; i >= 0; i--) if (Amount(ranked[i]) == 0) ranked.RemoveAt(i);
            if (firstAppearanceOrder != null)
                foreach (var element in firstAppearanceOrder) if (Amount(element) > 0 && !ranked.Contains(element)) ranked.Add(element);
            for (int i = 0; i < totals.Count; i++) if (Amount((ElementId)i) > 0 && !ranked.Contains((ElementId)i)) ranked.Add((ElementId)i);
            for (int i = 0; i < ranked.Count; i++) previousPriority[(int)ranked[i]] = i;
            ranked.Sort(comparison);
        }

        public void Update(IReadOnlyList<int> totals, IReadOnlyList<ElementId> order = null, int channelCount = 0)
        {
            if(integerBuffer.Length!=totals.Count)integerBuffer=new double[totals.Count];
            for (int i=0;i<integerBuffer.Length;i++) integerBuffer[i]=totals[i];
            Update(integerBuffer,order,channelCount);
        }

        int Compare(ElementId first, ElementId second)
        {
            int amount = Amount(second).CompareTo(Amount(first));
            // Incumbents retain their place until another element has a strictly larger amount.
            return amount != 0 ? amount : previousPriority[(int)first].CompareTo(previousPriority[(int)second]);
        }
        public double Amount(ElementId element) => amounts != null && (int)element >= 0 && (int)element < amounts.Count ? ElementComposition.PositiveFinite(amounts[(int)element]) : 0;
        public int Rank(ElementId element) { int index = ranked.IndexOf(element); return index < 0 ? 0 : index+1; }
        // One of the planet's two highest elements with any points (ties keep the incumbent). A world's pair recipe and anomaly
        // come from these two leaders; there is no share floor, and no fallback to the next element when they have no recipe.
        public bool IsLeading(ElementId element) => Total > 0 && Amount(element) > 0 && Rank(element) >= 1 && Rank(element) <= ScoringSettings.RecipeLeaders;
        public float Percentage(ElementId element) => Total > 0 ? (float)(Amount(element)*100.0/Total) : 0;
        // Strictly above the self-match line, once self-matches are enabled, among the highest ScoringSettings.maximumSelfMatches
        // elements (at 40% at most two elements can cross it anyway). It needn't lead the pair: a level can make both.
        public bool CanSelfCombine(ElementId element) => SelfMatchesEnabled && Total > 0 && Amount(element)*100 > Total*SelfPercent &&
            Rank(element) >= 1 && Rank(element) <= ScoringSettings.Current.maximumSelfMatches;
    }
}
