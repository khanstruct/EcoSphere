using System;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // Something built around a system's star (first: the Dyson Sphere). A new system rolls one after its star color is picked,
    // so the star keeps its random color; only real stars (SunTypeDefinition.isStar) can have one. It changes the system's
    // rules (element yields, which level modifiers appear and how often) and draws bands around the star wherever it is shown.
    [Serializable] public sealed class SunStructureDefinition
    {
        public string id, displayName;
        [Tooltip("The anomaly that lets new systems have this structure.")] public AnomalyDefinition unlockedBy;
        [Range(0, 1), Tooltip("Once unlocked, the chance that a new star system gets this structure.")] public float systemChance;
        [Min(1), Tooltip("The first system that can get it.")] public int minimumSystem = 2;
        [Tooltip("What the sun info popup says, and the modifier rules: Often and Rarely scale a modifier's chance, Never excludes it.")]
        public SunInfo info = new SunInfo();
        [Min(1), Tooltip("Chance multiplier for its Often modifiers (they still need to be unlocked).")] public float oftenChanceScale = 2;
        [Range(0, 1), Tooltip("Chance multiplier for its Rarely modifiers.")] public float rarelyChanceScale = .5f;
        [Tooltip("Element yield multipliers in this system's levels (1 = unchanged).")] public List<ElementYieldScale> yields = new List<ElementYieldScale>();
        public SunBandStyle bands = new SunBandStyle();

        public bool IsAvailableTo(PlayerProfile profile, int system) => unlockedBy && systemChance > 0 && system >= minimumSystem && ProfileService.OwnsAnomaly(profile, unlockedBy.id);
        public bool Allows(WorldModifierDefinition modifier) => info.Allows(modifier);
        public float ChanceScale(WorldModifierDefinition modifier) => info.ChanceScale(modifier, oftenChanceScale, rarelyChanceScale);
        public float YieldScale(ElementId element) => ElementYieldScale.Find(yields, element);

        public void Validate(WorldCatalog catalog)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(displayName)) throw new InvalidOperationException("A sun structure needs an id and a name");
            if (unlockedBy && !catalog.anomalies.Contains(unlockedBy)) throw new InvalidOperationException(displayName + " is unlocked by an anomaly missing from the catalog");
            foreach (var entry in yields) if (!ElementIds.IsActive(entry.element) || entry.scale < 0) throw new InvalidOperationException(displayName + " has an invalid yield scale");
            bands.Validate(displayName);
        }
    }

    [Serializable] public struct ElementYieldScale
    {
        public ElementId element; [Min(0)] public float scale;
        // An element's multiplier in a yield list (sun types and sun structures share it); 1 when the list doesn't name it.
        public static float Find(List<ElementYieldScale> yields, ElementId element)
        {
            if (yields != null) foreach (var entry in yields) if (entry.element == element) return entry.scale;
            return 1;
        }
    }

    // Bands circling a star: each orbit is a belt seen at an angle, its back half behind the star and its front half in front.
    // The albedo strip tiles along the belt and scrolls to turn it; the emission mask's lights glow in the star's corona color.
    [Serializable] public sealed class SunBandStyle
    {
        [Tooltip("Panel strip, tiling along the band (256 px at most).")] public Texture2D albedo;
        [Tooltip("Where the band's lights are (white = lit), on the same layout as the albedo.")] public Texture2D emissionMask;
        [Tooltip("EcoSphere/Sun Band (meshes: the level sun).")] public Shader shader;
        [Tooltip("EcoSphere/UI/Sun Band (UI: System screen, Galaxy map).")] public Shader uiShader;
        [Min(.1f), Tooltip("Orbit radius multiplier around the large level sun, so its bands hug the disc rather than sweep the screen.")] public float levelRadiusScale = .82f;
        [Min(0)] public float glowStrength = 1.6f;
        [Range(0, 1), Tooltip("Brightness of the far (back) half of each band.")] public float backShade = .6f;
        [Min(8)] public int segments = 64;
        public List<SunBandOrbit> orbits = new List<SunBandOrbit>();

        // The star's visible disc radius as a share of its image's half-width: the animated sun material's own _DiscRadius.
        public static float DiscFraction => WorldCatalog.Current.animatedSunMaterial ? WorldCatalog.Current.animatedSunMaterial.GetFloat("_DiscRadius") : .5f;
        public Material CreateMaterial(SunBandOrbit orbit, SunTypeDefinition sun, string name, bool ui = false)
        {
            var material = new Material(ui ? uiShader : shader) { name = name };
            material.SetTexture("_MainTex", albedo); material.SetTexture("_EmissionMask", emissionMask);
            material.SetColor("_GlowColor", sun != null ? sun.appearance.coronaColor : Color.white);
            material.SetFloat("_GlowStrength", glowStrength); material.SetFloat("_Speed", orbit.speed);
            return material;
        }
        public float TextureAspect => albedo ? albedo.width / (float)albedo.height : 2;

        public void Validate(string owner)
        {
            if (orbits.Count == 0) return;
            if (!albedo || !emissionMask || !shader || !uiShader) throw new InvalidOperationException(owner + "'s bands need their albedo, emission mask and shader");
            if (Mathf.Max(albedo.width, albedo.height) > 256 || Mathf.Max(emissionMask.width, emissionMask.height) > 256) throw new InvalidOperationException(owner + "'s band textures exceed 256 px");
        }
    }

    [Serializable] public sealed class SunBandOrbit
    {
        [Min(.5f), Tooltip("Orbit radius in star-disc radii.")] public float radius = 1.35f;
        [Range(5, 85), Tooltip("How far the orbit's plane starts tipped toward the viewer (small = nearly edge-on).")] public float elevation = 22;
        [Range(-90, 90), Tooltip("The orbit's screen rotation.")] public float tilt;
        [Min(.02f), Tooltip("Band height in star-disc radii.")] public float width = .16f;
        [Tooltip("Turns of the panel texture per second along the band (negative turns the other way).")] public float speed = .02f;
        [Tooltip("Tumble: degrees per second the whole ring turns about one of its own diameters, like a coin spinning on a table, so it sweeps around the star (negative turns the other way, 0 holds it still).")]
        public float tumbleSpeed;
        [Range(0, 180), Tooltip("Which diameter the ring tumbles about, in degrees around the ring from its left-right line (90 = its near-far line).")] public float tumbleAxis = 90;
        [Range(0, 360), Tooltip("Where in its tumble the ring starts, in degrees, so rings don't move in lockstep.")] public float tumblePhase;

        // The ring's orientation at a time: its two in-plane axes and its normal, in view space (x right, y up, z away from the
        // viewer), before the screen tilt. Untumbled, the ring is a circle tipped by elevation (u along x, v rising away).
        public void Frame(float time, out Vector3 u, out Vector3 v, out Vector3 normal)
        {
            float elevation = this.elevation * Mathf.Deg2Rad, axis = tumbleAxis * Mathf.Deg2Rad;
            Vector3 u0 = Vector3.right, v0 = new Vector3(0, Mathf.Sin(elevation), Mathf.Cos(elevation));
            var spin = Quaternion.AngleAxis(tumblePhase + tumbleSpeed * time, Mathf.Cos(axis) * u0 + Mathf.Sin(axis) * v0);
            u = spin * u0; v = spin * v0; normal = Vector3.Cross(u, v);
        }
    }

    // One band half as a strip: positions in star-disc radii (the caller scales), u along the belt (tiling), v across it. The ring
    // is placed in 3D by its orbit's Frame at the given time and projected flat; the half whose points lie away from the viewer
    // is the back, so a tumbling ring hands its halves between back and front as it turns. The band is a short wall standing on
    // the ring (along its normal), so an edge-on ring still shows its height.
    public static class SunBandGeometry
    {
        public static void Build(SunBandOrbit orbit, bool front, int segments, float textureAspect, float time, List<Vector3> positions, List<Vector2> uvs, List<int> triangles)
        {
            orbit.Frame(time, out var u, out var v, out var normal);
            float tilt = orbit.tilt * Mathf.Deg2Rad, half = orbit.width * .5f;
            // Tiles along the full belt so a tile is about textureAspect band-heights long.
            float repeats = Mathf.Max(1, Mathf.Round(2 * Mathf.PI * orbit.radius / (orbit.width * textureAspect)));
            int count = Mathf.Max(4, segments / 2), start = positions.Count;
            // Depth along the ring is cos(theta) u.z + sin(theta) v.z, deepest at farthest; the back half is centred there.
            float farthest = Mathf.Atan2(v.z, u.z), from = farthest + (front ? .5f : -.5f) * Mathf.PI;
            float cos = Mathf.Cos(tilt), sin = Mathf.Sin(tilt);
            Vector3 Project(Vector3 p) => new Vector3(p.x * cos - p.y * sin, p.x * sin + p.y * cos, 0);
            Vector3 wall = normal * half;
            for (int i = 0; i <= count; i++)
            {
                float theta = from + Mathf.PI * i / count;
                var centre = orbit.radius * (Mathf.Cos(theta) * u + Mathf.Sin(theta) * v);
                // Repeats is whole, so the tiling lines up however far the start angle has moved.
                float texture = theta / (2 * Mathf.PI) * repeats;
                positions.Add(Project(centre + wall)); uvs.Add(new Vector2(texture, 0));
                positions.Add(Project(centre - wall)); uvs.Add(new Vector2(texture, 1));
                if (i == count) continue;
                int k = start + i * 2;
                triangles.AddRange(new[] { k, k + 1, k + 2, k + 1, k + 3, k + 2 });
            }
        }
    }
}
