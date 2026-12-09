using System;
using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // One Defense Grid drone: moves a random distance at a random speed in a random direction, pauses (sometimes spinning
    // rapidly, always back to upright), and repeats, staying inside the patrol area it is given each move. A hit nudges it
    // away from the impact; a beam knocks it well aside, spinning silently; it then carries on. Settings: DefenseGridModifierDefinition.
    public sealed class DefenseDrone : MonoBehaviour
    {
        DefenseGridModifierDefinition definition;
        Func<Rect> area;
        System.Random random;
        Action<DefenseDrone> moved, spun;
        Vector2 target, moveStart;
        const float EaseDistance = .25f;
        float speed, pauseLeft, spinTime, spinLength, spinDegrees, nudgeTime, nudgeLength = 1;
        Vector2 nudgeFrom, nudgeTo;
        bool moving, knockSpin;
        // Checks may hold a drone still (its spins and nudges still play).
        internal bool Held;
        // The level is frozen (Stasis): it stops where it is, mid-move or mid-spin (a beam still knocks it aside).
        internal bool Frozen;
        internal int Moves { get; private set; }
        internal int Spins { get; private set; }
        internal float LastPause { get; private set; }
        internal float LastSpeed { get; private set; }
        internal bool Moving => moving;
        internal bool Spinning => spinLength > 0;
        internal int Knocks { get; private set; }
        internal bool KnockSpinning => Spinning && knockSpin;
        internal float SpinAngle { get; private set; }
        public Vector2 Position => transform.position;

        public void Initialize(DefenseGridModifierDefinition definition, Func<Rect> area, int seed, Action<DefenseDrone> moved, Action<DefenseDrone> spun)
        {
            this.definition = definition; this.area = area; random = new System.Random(seed); this.moved = moved; this.spun = spun;
            var start = area(); transform.position = new Vector3(Range(start.xMin, start.xMax), Range(start.yMin, start.yMax), transform.position.z);
            Pause();
        }

        float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);
        float Range(Vector2 range) => Range(range.x, range.y);

        // The circles shots bounce off, in world space, each widened by `widen` (the radius of what is swept against them).
        public void AddBlockers(List<ShotBlocker> blockers, float widen)
        {
            float width = definition.Width;
            foreach (var circle in definition.hitCircles)
                blockers.Add(new ShotBlocker((Vector2)transform.position + (Vector2)(transform.rotation * (circle.offset * width)), circle.radius * width + widen));
        }

        // A shot struck at `impact`: the drone is pushed a short way directly away from it.
        public void Nudge(Vector2 impact)
        {
            var away = (Vector2)transform.position - impact; away = away.sqrMagnitude > 1e-8f ? away.normalized : Vector2.up;
            nudgeFrom = transform.position; nudgeTo = Clamp(nudgeFrom + away * definition.nudgeDistance); nudgeTime = nudgeLength = definition.nudgeSeconds;
        }

        // How far the drone's body reaches from its centre (its farthest hit circle), however it is turned.
        public float BodyRadius
        {
            get
            {
                float reach = 0;
                foreach (var circle in definition.hitCircles) reach = Mathf.Max(reach, (circle.offset.magnitude + circle.radius) * definition.Width);
                return reach;
            }
        }

        // A beam from `origin` along `direction` passes through: the drone is knocked sideways, off the side it is on, clear of the
        // beam by `clearance` and `extra` farther (less where the patrol area ends; the other side when there is no room to clear it),
        // spinning silently as it slides (knockTurns over knockSeconds), and rests there a moment.
        public void KnockAside(Vector2 origin, Vector2 direction, float clearance, float extra)
        {
            direction.Normalize(); var across = new Vector2(-direction.y, direction.x);
            Vector2 at = transform.position; float side = Vector2.Dot(at - origin, across), reach = BodyRadius + clearance;
            Vector2 Aside(float sign) => Clamp(at + across * (sign * (reach + extra) - side));
            bool Clear(Vector2 point) => Mathf.Abs(Vector2.Dot(point - origin, across)) >= reach - .001f;
            float preferred = side >= 0 ? 1 : -1;
            var to = Aside(preferred); if (!Clear(to) && Clear(Aside(-preferred))) to = Aside(-preferred);
            nudgeFrom = at; nudgeTo = to; nudgeTime = nudgeLength = definition.knockSeconds;
            moving = false; Rest();
            StartSpin(definition.knockTurns, definition.knockSeconds, silent: true);
            pauseLeft = LastPause = Mathf.Max(pauseLeft, definition.knockSeconds);
            Knocks++;
        }

        internal void SpinNow() => StartSpin(random.Next(definition.spinTurns.x, definition.spinTurns.y + 1), Range(definition.spinSeconds), silent: false);

        void Update()
        {
            float dt = Time.deltaTime;
            if (nudgeTime > 0)
            {
                nudgeTime = Mathf.Max(0, nudgeTime - dt);
                float t = 1 - nudgeTime / nudgeLength; t = 1 - (1 - t) * (1 - t);
                SetPosition(Vector2.Lerp(nudgeFrom, nudgeTo, t));
            }
            else if (Frozen) { if (!knockSpin) return; }   // Stasis: only a knock's spin plays on
            else if (moving && !Held)
            {
                // Eases in and out over the first and last stretch of each move.
                Vector2 position = transform.position;
                float edge = Mathf.Min(Vector2.Distance(position, target), Vector2.Distance(position, moveStart)), ease = Mathf.Clamp(edge / EaseDistance, .3f, 1);
                SetPosition(Vector2.MoveTowards(position, target, speed * ease * dt));
                if (Vector2.Distance(transform.position, target) < .0005f) { moving = false; Pause(); }
            }
            else if (!Held && (pauseLeft -= dt) <= 0) Move();
            if (spinLength > 0 && (!Frozen || knockSpin))   // a knock spins on through Stasis, as its slide does
            {
                spinTime += dt;
                float t = Mathf.Clamp01(spinTime / spinLength);
                SpinAngle = spinDegrees * Mathf.SmoothStep(0, 1, t);
                if (t >= 1) { spinLength = 0; SpinAngle = 0; }
                transform.rotation = Quaternion.Euler(0, 0, SpinAngle);
            }
        }

        void SetPosition(Vector2 position) => transform.position = new Vector3(position.x, position.y, transform.position.z);

        void Pause()
        {
            Rest();
            if (random.NextDouble() < definition.spinChance) { SpinNow(); pauseLeft = LastPause = Mathf.Max(pauseLeft, spinLength); }
        }
        void Rest() => LastPause = pauseLeft = Range(definition.pauseSeconds);

        // `turns` full turns either way over `seconds`, back to upright; a patrol spin plays its sound (spun), a knock's is silent.
        void StartSpin(int turns, float seconds, bool silent)
        {
            spinDegrees = 360 * turns * (random.Next(2) == 0 ? 1 : -1); spinLength = seconds; spinTime = 0; knockSpin = silent;
            if (silent) return;
            Spins++; spun?.Invoke(this);
        }

        // A random direction and distance, shortened to stay inside the patrol area (a fresh direction when that leaves too little).
        void Move()
        {
            Vector2 from = Clamp(transform.position);
            for (int attempt = 0; attempt < 8; attempt++)
            {
                float angle = Range(0, Mathf.PI * 2), distance = Range(definition.moveDistance);
                var to = Clamp(from + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance);
                if (Vector2.Distance(from, to) >= definition.moveDistance.x * .5f || attempt == 7) { target = to; break; }
            }
            LastSpeed = speed = Range(definition.moveSpeed); moveStart = from; moving = true; Moves++;
            moved?.Invoke(this);
        }

        Vector2 Clamp(Vector2 point)
        {
            var box = area();
            return new Vector2(Mathf.Clamp(point.x, box.xMin, box.xMax), Mathf.Clamp(point.y, box.yMin, box.yMax));
        }
    }
}
