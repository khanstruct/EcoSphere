using UnityEngine;

namespace EcoSphere
{
    // A badge that flickers between pictures (SphereDefinition.badgeFrames, e.g. the Arc Beam's sparks): each shows for a random
    // spell in badgeFrameSeconds, then another picture (never the same one twice running) takes its place, turned to a random angle
    // when badgeFrameRandomAngle is set. Shared by the level's spheres (SphereAppearance) and setup's previews (SpherePreview).
    public sealed class BadgeFlicker
    {
        readonly SphereDefinition definition;
        float remaining;
        public int Frame { get; private set; }
        public float Angle { get; private set; }
        public Sprite Sprite => definition.badgeFrames[Frame];
        public Quaternion Rotation => Quaternion.Euler(0, 0, Angle);

        BadgeFlicker(SphereDefinition definition) { this.definition = definition; Frame = -1; }

        // A flicker for this definition, or null when its badge doesn't flicker.
        public static BadgeFlicker For(SphereDefinition definition) => definition && definition.FlickersBadge ? new BadgeFlicker(definition) : null;

        // Advances the clock; true when a new picture appears (the first call always shows one).
        public bool Step(float seconds)
        {
            remaining -= seconds;
            if (Frame >= 0 && remaining > 0) return false;
            int count = definition.badgeFrames.Length, next = Random.Range(0, count - (Frame >= 0 ? 1 : 0));
            if (Frame >= 0 && next >= Frame) next++;   // skip the one showing now
            Frame = next;
            Angle = definition.badgeFrameRandomAngle ? Random.Range(0f, 360f) : 0;
            remaining = Random.Range(definition.badgeFrameSeconds.x, definition.badgeFrameSeconds.y);
            return true;
        }
    }
}
