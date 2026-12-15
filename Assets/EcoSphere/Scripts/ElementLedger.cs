using System;

namespace EcoSphere
{
    // The one gameplay path that turns earned points into planet element totals: each sphere's contribution lines,
    // in proportion to their amounts (SphereDefinition.ContributionYield), times the system's yield scale for that element
    // (a sun structure such as a Dyson Sphere; 1 otherwise).
    public sealed class ElementLedger
    {
        public readonly double[] Totals;
        Func<ElementId, float> yieldScale;
        public void SetYieldScale(Func<ElementId, float> scale) => yieldScale = scale;
        public float YieldScale(ElementId element) => yieldScale != null ? yieldScale(element) : 1;

        public ElementLedger(double[] totals) { Totals = totals ?? throw new ArgumentNullException(nameof(totals)); }

        public void Clear() => Array.Clear(Totals, 0, Totals.Length);

        // factor scales what this sphere earns (a shot's Amplify 2, Suppress 0); below zero it takes that much away instead
        // (Siphon -1), each element's total stopping at zero.
        public void Add(SphereDefinition sphere, double points, double factor = 1)
        {
            if (!sphere || !sphere.Contributes || factor == 0) return;
            foreach (var entry in sphere.contributions)
            {
                ref double total = ref Totals[(int)entry.element];
                total += sphere.ContributionYield(entry, points) * YieldScale(entry.element) * factor;
                if (total < 0) total = 0;
            }
        }
    }
}
