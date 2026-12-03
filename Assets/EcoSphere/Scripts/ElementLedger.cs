using System;

namespace EcoSphere
{
    // The one gameplay path that turns earned points into planet element totals: each sphere's contribution lines,
    // in proportion to their amounts (SphereDefinition.ContributionYield).
    public sealed class ElementLedger
    {
        public readonly double[] Totals;

        public ElementLedger(double[] totals) { Totals = totals ?? throw new ArgumentNullException(nameof(totals)); }

        public void Clear() => Array.Clear(Totals, 0, Totals.Length);

        public void Add(SphereDefinition sphere, double points)
        {
            if (!sphere || !sphere.Contributes) return;
            foreach (var entry in sphere.contributions)
                Totals[(int)entry.element] += sphere.ContributionYield(entry, points);
        }
    }
}
