using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // Where things sit on the Galaxy map, in map space (the rotating galaxy root's local space). System 1 sits at the origin
    // heading up; each later system's sun is one spacing along a heading turned by its turn (SystemRecord.turn: -1 left,
    // 0 straight, +1 right). The paths are Hermite splines leaving each sun along its heading. The same Step places the trail
    // and the three candidates, so a chosen candidate lands exactly where the rebuilt trail puts it.
    public readonly struct GalaxyPose
    {
        public readonly Vector2 position;
        public readonly float angle;   // degrees counter-clockwise from up
        public GalaxyPose(Vector2 position, float angle) { this.position = position; this.angle = angle; }
        public Vector2 Direction => GalaxyLayout.Direction(angle);
    }

    public sealed class GalaxyLayout
    {
        readonly GalaxySettings settings;
        public GalaxyLayout(GalaxySettings settings) { this.settings = settings; }

        public static Vector2 Direction(float angle) { float radians = angle * Mathf.Deg2Rad; return new Vector2(-Mathf.Sin(radians), Mathf.Cos(radians)); }

        // The next sun's pose from a sun's pose and a turn; bend scales the turn (1 normally, more for paths curving away).
        public GalaxyPose Step(GalaxyPose from, float turn, float bend = 1)
        {
            float angle = from.angle - turn * settings.turnAngle * bend;
            return new GalaxyPose(from.position + Direction(angle) * settings.spacing, angle);
        }

        // Each trail system's pose, oldest first.
        public List<GalaxyPose> Trail(IReadOnlyList<SystemRecord> systems)
        {
            var poses = new List<GalaxyPose>();
            var pose = new GalaxyPose(Vector2.zero, 0);
            for (int i = 0; i < systems.Count; i++)
            {
                if (i > 0) pose = Step(pose, systems[i].turn);
                poses.Add(pose);
            }
            return poses;
        }

        // A point and heading on the path between two suns, t in [0,1].
        public GalaxyPose OnPath(GalaxyPose from, GalaxyPose to, float t)
        {
            float tangent = settings.spacing * settings.pathTension;
            Vector2 p0 = from.position, p1 = to.position, m0 = from.Direction * tangent, m1 = to.Direction * tangent;
            float t2 = t * t, t3 = t2 * t;
            Vector2 point = (2 * t3 - 3 * t2 + 1) * p0 + (t3 - 2 * t2 + t) * m0 + (-2 * t3 + 3 * t2) * p1 + (t3 - t2) * m1;
            Vector2 velocity = (6 * t2 - 6 * t) * p0 + (3 * t2 - 4 * t + 1) * m0 + (-6 * t2 + 6 * t) * p1 + (3 * t2 - 2 * t) * m1;
            float angle = velocity.sqrMagnitude < 1e-6f ? Mathf.LerpAngle(from.angle, to.angle, t) : Vector2.SignedAngle(Vector2.up, velocity);
            return new GalaxyPose(point, angle);
        }

        public void Sample(GalaxyPose from, GalaxyPose to, List<Vector2> points, int segments = 32)
        {
            points.Clear();
            for (int i = 0; i <= segments; i++) points.Add(OnPath(from, to, i / (float)segments).position);
        }

        // The pose at a fractional place along a sequence of suns (0 is the first sun).
        public GalaxyPose Along(IReadOnlyList<GalaxyPose> poses, float place)
        {
            place = Mathf.Clamp(place, 0, poses.Count - 1);
            int index = Mathf.Min(Mathf.FloorToInt(place), poses.Count - 2);
            if (index < 0) return poses[0];
            return OnPath(poses[index], poses[index + 1], place - index);
        }

        // The galaxy root's local position and rotation that put a map pose at the "here" point, heading straight up.
        public static void Focus(GalaxyPose pose, Vector2 here, float scale, out Vector2 position, out float rotation)
        {
            rotation = -pose.angle;
            position = here - (Vector2)(Quaternion.Euler(0, 0, rotation) * pose.position) * scale;
        }
    }
}
