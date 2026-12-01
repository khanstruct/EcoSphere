using System;
using UnityEngine;

namespace EcoSphere
{
    // The play area's border: a crisp line on the ricochet walls (left, top, right) with wavy smoke on its outer side.
    // The smoke art is white, so the color here tints it; the noise texture makes the outer edge waver and drift.
    [CreateAssetMenu(menuName = "EcoSphere/Play Area Style")]
    public sealed class PlayAreaStyle : ScriptableObject
    {
        [Tooltip("Border tint (line and smoke).")] public Color color = new Color(.62f, .38f, 1f, 1);
        [Header("Crisp line")]
        [Min(.005f)] public float lineWidth = .045f;
        [Range(0, 1)] public float lineAlpha = .95f;
        [Header("Smoke")]
        [Tooltip("Smoke along a wall: white on transparent, densest at its left (inner) edge, tiling along its length.")]
        public Texture2D strip;
        [Tooltip("Smoke around the top-left corner, the playfield to its lower right; the inner corner at innerCorner.")]
        public Texture2D corner;
        [Tooltip("The corner art's inner corner (where the walls meet), in its UVs (0,0 bottom-left).")]
        public Vector2 innerCorner = new Vector2(.504f, .496f);
        [Tooltip("Seamless grayscale noise that bends the smoke.")] public Texture2D noise;
        [Min(.05f), Tooltip("World width of the smoke strip art (its smoke fades out about two thirds of the way); the corner art uses the same texel scale.")]
        public float reach = .9f;
        [Range(0, 1)] public float smokeAlpha = .55f;
        [Range(0, .3f), Tooltip("How far (in smoke UVs) the noise bends the outer edge. The inner edge stays still.")]
        public float waver = .12f;
        [Min(.01f), Tooltip("Noise repeats per smoke texture.")] public float noiseScale = 1.5f;
        [Tooltip("Noise drift per second, in noise UVs.")] public Vector2 drift = new Vector2(.07f, .14f);
        [Min(0), Tooltip("World units over which the side smoke fades out above the bottom of the walls.")]
        public float bottomFade = 1.2f;
        [Tooltip("Shader drawing the smoke (EcoSphere/Play Area Smoke).")] public Shader smokeShader;

        public void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new InvalidOperationException("Play area style: " + message); }
            foreach (var texture in new[] { strip, corner, noise })
            {
                Expect(texture, "missing smoke, corner or noise texture");
                Expect(Mathf.Max(texture.width, texture.height) <= 256, texture.name + " exceeds 256 px");
            }
            Expect(smokeShader, "missing smoke shader");
            Expect(innerCorner.x > 0 && innerCorner.x < 1 && innerCorner.y > 0 && innerCorner.y < 1, "inner corner must lie inside the corner art");
        }

        static PlayAreaStyle current;
        public static PlayAreaStyle Current
        {
            get
            {
                if (current) return current;
                current = Resources.Load<PlayAreaStyle>("PlayAreaStyle");
                if (!current) throw new InvalidOperationException("Missing PlayAreaStyle asset");
                return current;
            }
        }
    }
}
