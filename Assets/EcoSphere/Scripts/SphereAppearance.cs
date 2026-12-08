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
        float elapsed;
        void Start() { if (shape != SphereShape.Sphere) elapsed = Random.Range(0, 100f); } // De-synchronize wobbling neighbors.
        void LateUpdate()
        {
            // Only the body moves: neither travel nor the board imparts rolling to the sphere.
            elapsed += Time.deltaTime;
            if (surface) surface.rotation = SphereShapes.Orientation(shape, elapsed, spin);
            if (icon) icon.rotation = definition ? definition.BadgeRotation(elapsed) : Quaternion.identity;
            if (twin && definition) twin.rotation = definition.TwinBadgeRotation(elapsed);
            if (glow) glow.rotation = Quaternion.identity;
        }
    }
}
