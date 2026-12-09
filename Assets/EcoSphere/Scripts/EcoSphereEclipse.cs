using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // In front of the cluster (spheres, icons, aliens) and behind the cannon (z -1), loaded/chamber spheres and the aim line.
        const float EclipseShadeDepth = -.85f;
        // The eclipsed sun steps in front of the shade so its corona shows, still behind the cannon.
        const float EclipsedSunDepth = -.95f;
        static readonly int DarknessId = Shader.PropertyToID("_Darkness"), SunEclipseId = Shader.PropertyToID("_Eclipse");
        EclipseModifierDefinition eclipse;
        MeshRenderer eclipseShade;
        Material eclipseShadeMaterial;
        internal float EclipseDarkness { get; private set; }
        internal bool EclipseBlind => eclipseBlindTurn;
        // The level sun's depth, shared with its layout (PositionLevelSun): in front of the shade while it shows.
        float LevelSunZ => eclipseShade && eclipseShade.enabled ? EclipsedSunDepth : LevelSunDepth;
        bool eclipseBlindTurn, eclipseDark;

        void ApplyEclipse()
        {
            if (preparedWorld == null) return;
            foreach (var modifier in preparedWorld.ModifierDefinitions)
                if (modifier is EclipseModifierDefinition definition) { eclipse = definition; break; }
            if (!eclipse) return;
            eclipse.Validate();
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad); quad.name = "Eclipse shade";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.position = new Vector3(view.transform.position.x, view.transform.position.y, EclipseShadeDepth);
            quad.transform.localScale = new Vector3(400, 400, 1);
            eclipseShade = quad.GetComponent<MeshRenderer>();
            eclipseShadeMaterial = new Material(eclipse.shadeMaterial) { name = "Eclipse shade (level)" }; materials.Add(eclipseShadeMaterial);
            eclipseShade.sharedMaterial = eclipseShadeMaterial;
            eclipseShade.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; eclipseShade.receiveShadows = false;
            // Sorting order outranks depth for transparents: draw the shade just before the sun so the eclipsed sun
            // (in front) shows its corona. Everything behind it is still hidden by the shade's depth write.
            eclipseShade.sortingOrder = LevelSunSortingOrder - 1;
            eclipseShade.enabled = false;
            if (planet) planetDepth = planet.position.z;
        }

        // Blind while the shot about to be fired (or still resolving) is the cycle's blind one; the screen returns when the
        // next shot loads, i.e. once the blind shot has resolved. A finished level always shows. Shots fired while the level is
        // frozen don't move the cycle on; an Orbit's round does. While a lasting Event holds off the eclipse (Illuminate) the cycle
        // counts on but the screen never darkens.
        internal bool EclipseHeldOff => LastingWith(powerup => powerup.holdsOffEclipse);
        void UpdateEclipse()
        {
            if (!eclipse) return;
            if (ready && !LevelFrozen) eclipseBlindTurn = eclipse.IsBlind(LevelRounds);   // Stasis: it stays as it is
            bool dark = eclipseBlindTurn && !complete && !failed && !EclipseHeldOff;
            if (dark && !eclipseDark && levelAudio) levelAudio.PlayEffect(eclipse.darkenSound);
            eclipseDark = dark;
            EclipseDarkness = Mathf.MoveTowards(EclipseDarkness, dark ? 1 : 0, Time.deltaTime / eclipse.fadeSeconds);
            float amount = Mathf.SmoothStep(0, 1, EclipseDarkness);
            eclipseShade.enabled = amount > .001f;
            eclipseShadeMaterial.SetFloat(DarknessId, amount * eclipse.darkness);
            if (levelSun)
            {
                if (levelSun.sharedMaterial) levelSun.sharedMaterial.SetFloat(SunEclipseId, amount);
                var position = levelSun.transform.position; position.z = LevelSunZ;
                levelSun.transform.position = position;
            }
            // The planet stays visible, in front of the shade, and darkens with the same night look as the Results view
            // (planet shaders only, so the ammo and cannon keep their light).
            if (planet)
            {
                var position = planet.position; position.z = amount > .001f ? EclipsedPlanetDepth : planetDepth;
                planet.position = position;
            }
            PlanetDayNight.ApplyToPlanetOnly(amount);
        }
        // In front of the shade even at the planet's back (it is 10 units across); the orthographic view keeps its size.
        const float EclipsedPlanetDepth = -8;
        float planetDepth;
        void OnEclipseDestroyed() { if (eclipse) PlanetDayNight.ApplyToPlanetOnly(0); }
    }
}
