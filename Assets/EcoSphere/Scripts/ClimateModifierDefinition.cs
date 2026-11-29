using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // A world modifier that changes how easily the planet heats and cools (Close to the Sun, Far From the Sun).
    [CreateAssetMenu(menuName = "EcoSphere/Climate Modifier")]
    public sealed class ClimateModifierDefinition : WorldModifierDefinition
    {
        [Min(0), Tooltip("Multiplies every warming contribution to the planet's temperature (1 = unchanged).")] public float heating = 1;
        [Min(0), Tooltip("Multiplies every cooling contribution to the planet's temperature (1 = unchanged).")] public float cooling = 1;
        public override bool HasGameplay => true;
        public override void Validate()
        {
            base.Validate();
            if (float.IsNaN(heating) || float.IsNaN(cooling) || heating < 0 || cooling < 0) throw new System.InvalidOperationException("Invalid climate modifier: " + name);
        }
    }

    // How a world's modifiers scale its temperature: warming and cooling contributions are multiplied separately.
    public readonly struct PlanetClimate
    {
        public readonly float Heating, Cooling;
        public PlanetClimate(float heating, float cooling) { Heating = heating; Cooling = cooling; }
        public static PlanetClimate Neutral => new PlanetClimate(1, 1);
        public bool IsNeutral => Mathf.Approximately(Heating, 1) && Mathf.Approximately(Cooling, 1);
        public float Scale(float temperatureContribution) => temperatureContribution * (temperatureContribution > 0 ? Heating : Cooling);

        // The combined climate of a world: every climate modifier it carries multiplies in.
        public static PlanetClimate For(IEnumerable<WorldModifierDefinition> modifiers)
        {
            float heating = 1, cooling = 1;
            if (modifiers != null)
                foreach (var modifier in modifiers)
                    if (modifier is ClimateModifierDefinition climate) { heating *= climate.heating; cooling *= climate.cooling; }
            return new PlanetClimate(heating, cooling);
        }
        public static PlanetClimate For(WorldRecord world) => world == null ? Neutral : For(world.ModifierDefinitions);
    }
}
