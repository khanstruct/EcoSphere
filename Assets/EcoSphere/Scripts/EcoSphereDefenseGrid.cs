using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // Defense Grid in play (definition: DefenseGridModifierDefinition; each drone: DefenseDrone). Drones patrol between the
    // cannon and the cluster; shots bounce off them (AdvanceStraight), the aim guide bounces off them too, and they stop beams
    // (BeamBlockers). Under an Eclipse a red glow marks each drone's eye above the darkness.
    public sealed partial class EcoSpherePrototype
    {
        // In front of the cluster, behind the eclipse shade (EclipseShadeDepth) so darkness hides the drone itself.
        const float DroneDepth = -.4f;
        // The eye's glow sits in front of the shade and behind the cannon.
        const float DroneGlowDepth = -.9f;
        const int DroneSortingOrder = 8;
        DefenseGridModifierDefinition defenseGrid;
        readonly List<DefenseDrone> drones = new List<DefenseDrone>();
        readonly List<SpriteRenderer> droneGlows = new List<SpriteRenderer>();
        readonly List<ShotBlocker> shotBlockers = new List<ShotBlocker>();
        readonly List<DefenseDrone> blockerOwners = new List<DefenseDrone>();
        static Sprite droneGlowSprite;
        internal IReadOnlyList<DefenseDrone> Drones => drones;
        internal IReadOnlyList<SpriteRenderer> DroneGlows => droneGlows;
        internal int DroneHits { get; private set; }

        void ApplyDefenseGrid()
        {
            if (preparedWorld == null) return;
            foreach (var modifier in preparedWorld.ModifierDefinitions) if (modifier is DefenseGridModifierDefinition definition) defenseGrid = definition;
            if (!defenseGrid) return;
            defenseGrid.Validate();
            for (int i = 0; i < defenseGrid.drones; i++)
            {
                var renderer = SpritePart("Defense drone " + (i + 1), defenseGrid.droneSprite, transform, new Vector3(0, 0, DroneDepth), defenseGrid.Width, DroneSortingOrder);
                var drone = renderer.gameObject.AddComponent<DefenseDrone>();
                drone.Initialize(defenseGrid, DroneArea, preparedWorld.seed ^ (0xd20e + i * 7919), _ => { if (levelAudio) levelAudio.PlayEffect(defenseGrid.moveSound); },
                    _ => { if (levelAudio) levelAudio.PlayEffect(defenseGrid.spinSound); });
                drones.Add(drone);
                if (eclipse)
                {
                    var glow = SpritePart("Drone eye glow " + (i + 1), DroneGlowSprite(), transform, new Vector3(0, 0, DroneGlowDepth), defenseGrid.Width * defenseGrid.eclipseGlowSize, DroneSortingOrder);
                    glow.color = Color.clear; droneGlows.Add(glow);
                }
            }
        }

        // Where a drone's centre may go: clear of the walls, above the cannon, and below the cluster's lowest sphere (the room
        // shrinks as the cluster grows down, but never below the lowest line).
        Rect DroneArea()
        {
            float half = defenseGrid.Width * .5f, body = 0;
            foreach (var circle in defenseGrid.hitCircles) body = Mathf.Max(body, (Mathf.Abs(circle.offset.y) + circle.radius) * defenseGrid.Width);
            float lowest = CoreCenter.HasValue ? CoreCenter.Value.y - Radius : float.PositiveInfinity;
            foreach (var cell in board.Cells.Keys) lowest = Mathf.Min(lowest, cluster.TransformPoint(BoardRules.Position(cell)).y - Radius);
            float top = Mathf.Max(defenseGrid.lowestY, Mathf.Min(defenseGrid.highestY, lowest - defenseGrid.clusterGap - body));
            float left = Left + defenseGrid.wallGap + half, right = Right - defenseGrid.wallGap - half;
            return Rect.MinMaxRect(left, defenseGrid.lowestY, Mathf.Max(left, right), top);
        }

        // Every drone's circles, widened by the radius of what is swept against them; the owners list matches by index.
        IReadOnlyList<ShotBlocker> DroneBlockers(float widen)
        {
            shotBlockers.Clear(); blockerOwners.Clear();
            foreach (var drone in drones)
            {
                int before = shotBlockers.Count; drone.AddBlockers(shotBlockers, widen);
                for (int i = before; i < shotBlockers.Count; i++) blockerOwners.Add(drone);
            }
            return shotBlockers.Count > 0 ? shotBlockers : null;
        }

        // A shot bounced off blocker `index` at `impact`: the drone is nudged and plays its hit sound.
        AudioClip StrikeBlocker(int index, Vector2 impact)
        {
            if (index < 0 || index >= blockerOwners.Count) return null;
            blockerOwners[index].Nudge(impact); DroneHits++;
            return defenseGrid.hitSound;
        }

        // Every drone a beam of half-width `halfWidth` passes through is knocked aside out of its path, to the hit sound (the Plasma
        // Beam; it doesn't stop the beam).
        void KnockDronesFromBeam(Vector2 origin, Vector2 direction, float distance, float halfWidth)
        {
            var reached = new List<ShotBlocker>();
            foreach (var drone in drones)
            {
                reached.Clear(); drone.AddBlockers(reached, halfWidth);
                bool inPath = false;
                foreach (var blocker in reached) inPath |= blocker.Sweep(origin, direction, distance, out _);
                if (!inPath) continue;
                drone.KnockAside(origin, direction, halfWidth + Radius * .25f, defenseGrid.knockExtra * Radius * 2); DroneHits++;
                if (levelAudio) levelAudio.PlayEffect(defenseGrid.hitSound);
            }
        }

        // How far a beam from `origin` goes before a drone stops it (the Laser; the Plasma Beam knocks drones aside instead).
        float BeamBlockers(Vector2 origin, Vector2 direction, float distance)
        {
            var blockers = DroneBlockers(0);
            if (blockers == null) return distance;
            foreach (var blocker in blockers) if (blocker.Sweep(origin, direction, distance, out float hit)) distance = Mathf.Min(distance, hit);
            return distance;
        }

        // The eye glows red through an Eclipse's darkness, as strongly as the darkness.
        void UpdateDefenseGrid()
        {
            foreach (var drone in drones) drone.Frozen = LevelFrozen;   // Stasis: drones stop where they are
            float amount = Mathf.SmoothStep(0, 1, EclipseDarkness);
            for (int i = 0; i < droneGlows.Count; i++)
            {
                var glow = droneGlows[i]; var eye = drones[i].Position;
                glow.transform.position = new Vector3(eye.x, eye.y, DroneGlowDepth);
                var color = defenseGrid.eclipseGlow; color.a *= amount * (.85f + .15f * Mathf.Sin(Time.time * 6));
                glow.color = color; glow.enabled = amount > .001f;
            }
        }

        // A soft round glow, bright at the centre (built once; 64px).
        static Sprite DroneGlowSprite()
        {
            if (droneGlowSprite) return droneGlowSprite;
            const int size = 64; var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Drone eye glow", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(size * .5f, size * .5f)) / (size * .5f);
                    float a = Mathf.Clamp01(1 - d); a *= a; float core = Mathf.Clamp01(1 - d * 3.5f);
                    pixels[y * size + x] = new Color(1, Mathf.Lerp(1, .55f, 1 - core), Mathf.Lerp(1, .5f, 1 - core), a);
                }
            texture.SetPixels32(pixels); texture.Apply();
            return droneGlowSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
        }
    }
}
