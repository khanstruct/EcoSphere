using UnityEngine;

namespace EcoSphere
{
    public sealed class SphereAppearance : MonoBehaviour
    {
        public Transform surface;
        public Transform icon;
        // A second copy of the icon turning the other way (SphereDefinition.twinBadge), if any.
        public Transform twin;
        public Transform glow;
        public float spin = 12;
        // Its definition: the icon turns in place by SphereDefinition.badgeSpin (0 keeps it upright).
        public SphereDefinition definition;
        public SphereShape shape;
        // A flickering badge (SphereDefinition.badgeFrames), if any.
        public BadgeFlicker flicker;
        // For the checks: how many pictures the flicker has shown.
        public int FramesShown { get; private set; }
        float elapsed;
        void Start() { if (shape != SphereShape.Sphere) elapsed = Random.Range(0, 100f); } // De-synchronize wobbling neighbors.
        void LateUpdate()
        {
            // Only the body moves: neither travel nor the board imparts rolling to the sphere.
            elapsed += Time.deltaTime;
            if (surface) surface.rotation = SphereShapes.Orientation(shape, elapsed, spin);
            if (icon && flicker != null)
            {
                if (flicker.Step(Time.deltaTime)) { icon.GetComponent<SpriteRenderer>().sprite = flicker.Sprite; FramesShown++; }
                icon.rotation = flicker.Rotation;
            }
            else if (icon) icon.rotation = definition ? definition.BadgeRotation(elapsed) : Quaternion.identity;
            if (twin && definition) twin.rotation = definition.TwinBadgeRotation(elapsed);
            if (glow) glow.rotation = Quaternion.identity;
        }
    }
}
