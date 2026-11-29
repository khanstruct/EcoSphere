using UnityEngine;

namespace EcoSphere
{
    // Switches a planet view between day and night. Night dims the scene's sun and sets the planet shaders' shared
    // globals toward the PlanetVisualStyle night levels (never fully dark):
    //   _PlanetNight               0..1, luminescent effects (city lights) at full night strength everywhere
    //   _PlanetNightAmbientDim     how much the surface and cloud ambient term is dimmed
    //   _PlanetNightAtmosphereDim  how much the atmosphere glow is dimmed
    //   _PlanetNightLightDim       planet-only sunlight dim (ApplyToPlanetOnly), so other lit objects keep the scene light
    // All default to 0, so screens without this component are unaffected; they are reset when it is destroyed.
    // Lava and other emissive effects ignore lighting, so they stand out as the light falls.
    public sealed class PlanetDayNight : MonoBehaviour
    {
        static readonly int Night = Shader.PropertyToID("_PlanetNight");
        static readonly int AmbientDim = Shader.PropertyToID("_PlanetNightAmbientDim");
        static readonly int AtmosphereDim = Shader.PropertyToID("_PlanetNightAtmosphereDim");
        static readonly int LightDim = Shader.PropertyToID("_PlanetNightLightDim");
        Light sun;
        float dayIntensity, current, target;

        public bool IsNight => target > 0;
        public float Blend => current;   // 0 = day, 1 = night

        public void Initialize(Light sceneSun) { sun = sceneSun; dayIntensity = sun.intensity; Apply(0); }

        public void Toggle() => target = IsNight ? 0 : 1;

        void Update()
        {
            if (!sun || Mathf.Approximately(current, target)) return;
            current = Mathf.MoveTowards(current, target, Time.unscaledDeltaTime / PlanetVisualStyle.Current.dayNightTransitionSeconds);
            Apply(current);
        }

        void Apply(float night)
        {
            var style = PlanetVisualStyle.Current;
            sun.intensity = dayIntensity * Mathf.Lerp(1, style.nightLightScale, night);
            SetPlanetGlobals(night, 0);
        }

        // The same night look applied to the planet shaders only (via _PlanetNightLightDim), leaving the scene light and
        // everything else it lights untouched, e.g. the gameplay planet during an eclipse.
        public static void ApplyToPlanetOnly(float night) =>
            SetPlanetGlobals(night, (1 - PlanetVisualStyle.Current.nightLightScale) * night);

        static void SetPlanetGlobals(float night, float lightDim)
        {
            var style = PlanetVisualStyle.Current;
            Shader.SetGlobalFloat(Night, night);
            Shader.SetGlobalFloat(AmbientDim, (1 - style.nightAmbientScale) * night);
            Shader.SetGlobalFloat(AtmosphereDim, (1 - style.nightAtmosphereScale) * night);
            Shader.SetGlobalFloat(LightDim, lightDim);
        }

        void OnDestroy() => SetPlanetGlobals(0, 0);
    }
}
