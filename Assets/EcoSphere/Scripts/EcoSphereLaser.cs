using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // The Laser sphere the laser checks place and load; gameplay itself recognizes any sphere by its Laser role.
        const int LaserType = SphereIds.Laser;
        bool IsLaser(int type) => type >= 0 && Definition(type).role == SphereRole.Laser;

        void RotateLaserContact(Vector2Int cell)
        {
            if (visuals.TryGetValue(cell, out var visual) && visual.TryGetComponent<LaserSphere>(out var laser))
                laser.RotateClockwise();
        }
        bool LaserTesting => LaunchFlags.Has("-ecosphereLaserSmoke");

        IEnumerator LaserSmokeRun()
        {
            void Expect(bool value, string message) { if (!value) throw new System.Exception("Laser: " + message); }
            Expect(loadedType == LaserType && loaded.GetComponent<LaserSphere>(), "First shot must be a laser");
            yield return new WaitForSeconds(.5f);
            CapturePreview();
            System.IO.File.Copy(System.IO.Path.Combine(Application.dataPath, "../Logs/EcoSphere-test-level.png"),
                System.IO.Path.Combine(Application.dataPath, "../Logs/Laser-preview.png"), true);
            yield return new WaitForSeconds(.4f);
            foreach (var visual in visuals.Values) Destroy(visual);
            visuals.Clear(); board.Cells.Clear();
            cluster.rotation = Quaternion.identity;
            var cell = new Vector2Int(1, 0);
            var powerup = MakeSphere("Test laser", LaserType, cluster, BoardRules.Position(cell));
            visuals.Add(cell, powerup); board.Cells.Add(cell, LaserType);
            var laser = powerup.GetComponent<LaserSphere>(); var countdown = powerup.GetComponent<TurnCountdown>();
            shots = 1; countdown.placedTurn = 1;
            yield return ResolveCountdowns();
            int start = Definition(LaserType).countdownTurns;
            Expect(countdown.turns == start, "Placement turn must not decrement timer");
            laser.RotateClockwise();
            Expect(laser.directionIndex == 1 && laser.LocalDirection.y < 0, "Hit rotates clockwise 60 degrees");
            for (int i = 0; i < 5; i++) laser.RotateClockwise();
            Expect(laser.directionIndex == 0, "Six rotations wrap");
            // Attachment picks a random facing: every one of the six directions occurs, and the mechanism always shows it.
            var faced = new HashSet<int>();
            for (int i = 0; i < 200; i++)
            {
                laser.FaceRandomly(); faced.Add(laser.directionIndex);
                Expect(Quaternion.Angle(laser.mechanism.localRotation, laser.MechanismRotation) < .01f, "The mechanism shows the random facing");
            }
            Expect(faced.Count == LaserSphere.Directions, "Attachment can face all six directions (saw " + faced.Count + ")");
            laser.Face(0);
            // A glancing shot can snap beside a laser after colliding with another sphere.
            for (int shot = 0; shot < 3; shot++)
            {
                var attached = cell + BoardRules.Directions[shot];
                foreach (var offset in BoardRules.Directions) RotateLaserContact(attached + offset);
                Expect(laser.directionIndex == shot + 1, "Each adjacent attachment must rotate exactly once");
            }
            RotateLaserContact(new Vector2Int(20, 20));
            Expect(laser.directionIndex == 3, "Unrelated attachment must not rotate laser");
            for (int i = 0; i < 3; i++) laser.RotateClockwise();
            Expect(Mathf.Abs(LaserDistance(powerup.transform.position, Vector2.left) - (BoardRules.Spacing - Radius)) < .001f,
                "Beam must stop at core surface");
            Expect(Mathf.Abs(LaserDistance(powerup.transform.position, Vector2.right) - (Right - BoardRules.Spacing)) < .001f,
                "Beam must stop at wall");
            for (int i = 2; i <= 4; i++)
            {
                var target = new Vector2Int(i, 0);
                board.Cells.Add(target, 0);
                visuals.Add(target, MakeSphere("Beam target", 0, cluster, BoardRules.Position(target)));
            }
            Expect(board.MatchFrom(cell).Count == 0, "Laser must not match");
            shots++; yield return ResolveCountdowns(); Expect(countdown.turns == start - 1, "First subsequent turn");
            shots++; yield return ResolveCountdowns(); Expect(countdown.turns == start - 2, "Second subsequent turn");
            var expected=(double[])totals.Clone();int expectedScore=score;
            foreach(var target in board.Cells)
            {
                Definition(target.Value).AddContributions(expected,ElementScoring.Breakaway);
                if(!IsLaser(target.Value))expectedScore+=ElementScoring.Breakaway;
            }
            shots++; yield return ResolveCountdowns();
            Expect(board.Cells.Count == 0 && score==expectedScore,"Beam consumes laser, pierces all targets and scores");
            for(int i=0;i<totals.Length;i++)Expect(totals[i]==expected[i],"Beam uses the target definitions' weighted elemental yields");
            Debug.Log("ECOSPHERE_LASER_SMOKE_PASSED: first shot, placement grace, random facing, six aiming steps, core/wall stop, countdown, piercing, consumption, scoring.");
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
            #endif
        }

        IEnumerable<int> ElementTypes()
        {
            bool found = false;
            // A sphere placed by nature is never offered as ammo; it has to be released to be discovered.
            foreach (var cell in board.Cells)
                if (Definition(cell.Value).AmmoEligible && !IsNaturalPlacement(cell.Key, cell.Value)) { found = true; yield return cell.Value; }
            // A lone armed laser still needs ordinary turns to finish counting down.
            if (!found && board.Cells.Count > 0) { foreach (int type in activeSphereTypes) yield return type; }
        }

        // A Laser-role sphere: its icon is the socket that shows which way it will fire (turned by Face), and its countdown sits on top.
        // As a flat badge the icon covers the whole sphere and the digits can be large.
        void MakeLaserDisplay(GameObject root, SphereDefinition definition)
        {
            var laser = root.AddComponent<LaserSphere>();
            laser.mechanism = SpritePart("Laser socket and channel", definition.icon, root.transform,
                new Vector3(0, 0, -Radius - .02f), definition.IconWidth(Radius * 2, Radius * 2), 5).transform;
            laser.mechanism.localRotation = Quaternion.Euler(0, 0, -90);
            MakeCountdown(root, definition);
        }

        // The turns left, drawn upright over the sphere's face in its countdown size and color (any HasCountdown sphere).
        void MakeCountdown(GameObject root, SphereDefinition definition)
        {
            var countdown = root.AddComponent<TurnCountdown>();
            countdown.turns = definition.countdownTurns;
            var digits = new GameObject("Countdown");
            digits.transform.SetParent(root.transform, false);
            digits.transform.localPosition = new Vector3(0, 0, -Radius - .04f);
            countdown.digits = digits.AddComponent<TextMeshPro>();
            countdown.digits.font = uiFont;
            countdown.digits.fontSize = definition.countdownSize;
            countdown.digits.fontStyle = FontStyles.Bold;
            countdown.digits.alignment = TextAlignmentOptions.Center;
            countdown.digits.textWrappingMode = TextWrappingModes.NoWrap;
            countdown.digits.rectTransform.sizeDelta = Vector2.one * Radius * 2;
            countdown.digits.color = definition.countdownColor;
            countdown.digits.text = countdown.turns.ToString();
            digits.GetComponent<MeshRenderer>().sortingOrder = 6;
        }

        // Once per turn every counting-down sphere ticks (not on the turn it attached); those run out act in turn: a Laser fires
        // its beam, a Time Bomb explodes.
        IEnumerator ResolveCountdowns()
        {
            var due = new List<Vector2Int>();
            foreach (var entry in visuals)
                if (entry.Value.TryGetComponent<TurnCountdown>(out var countdown) && countdown.Tick(shots)) due.Add(entry.Key);
            foreach (var cell in due)
            {
                // Another laser, blast or breakaway may already have removed this powerup.
                if (!visuals.TryGetValue(cell, out var visual)) continue;
                if (IsTimeBomb(cell)) { yield return ExplodeTimeBomb(cell); continue; }
                var laser = visual.GetComponent<LaserSphere>();
                if (!laser) continue;
                Vector2 origin = visual.transform.position;
                Vector2 direction = cluster.TransformDirection(laser.LocalDirection).normalized;
                float distance = LaserDistance(origin, direction);
                var hit = new HashSet<Vector2Int>();
                foreach (var entry in board.Cells)
                {
                    if (entry.Key == cell) continue;
                    Vector2 point = cluster.TransformPoint(BoardRules.Position(entry.Key));
                    if (BoardRules.Sweep(origin, direction, point, Radius, distance, out _)) hit.Add(entry.Key);
                }
                hit.Add(cell);
                status.text = "LASER FIRING";
                RemoveCells(hit, ElementScoring.Breakaway, true);
                BreakAway(FallingAfterBreak());
                RefreshFreedGlows();
                yield return LaserBeam(origin, origin + direction * distance);
            }
        }

        // How far a beam from `origin` reaches: to a wall, the ceiling, the bottom or the core (none on Starfall), and to a Defense Grid
        // drone unless `dronesStop` is false (the Plasma Beam knocks drones aside instead).
        float LaserDistance(Vector2 origin, Vector2 direction, bool dronesStop = true)
        {
            float distance = float.PositiveInfinity;
            if (direction.x > .00001f) distance = Mathf.Min(distance, (Right - origin.x) / direction.x);
            if (direction.x < -.00001f) distance = Mathf.Min(distance, (Left - origin.x) / direction.x);
            if (direction.y > .00001f) distance = Mathf.Min(distance, (Top - origin.y) / direction.y);
            if (direction.y < -.00001f) distance = Mathf.Min(distance, (Bottom - origin.y) / direction.y);
            var core = CoreCenter;   // no core on Starfall
            if (core.HasValue && BoardRules.Sweep(origin, direction, core.Value, Radius, distance, out float coreHit)) distance = coreHit;
            if (dronesStop) distance = BeamBlockers(origin, direction, distance);   // a Defense Grid drone stops the beam
            return Mathf.Max(0, distance);
        }

        IEnumerator LaserBeam(Vector2 origin, Vector2 end)
        {
            if (levelAudio) levelAudio.FireLaser();
            var beam = Line("Laser beam", transform, Color.red, Radius, 12);
            beam.positionCount = 2;
            beam.SetPosition(0, new Vector3(origin.x, origin.y, -1));
            beam.SetPosition(1, new Vector3(end.x, end.y, -1));
            const float duration = .28f;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float remaining = 1 - t / duration;
                beam.startWidth = beam.endWidth = Radius * remaining * remaining;
                beam.startColor = beam.endColor = new Color(1, 0, 0, remaining);
                yield return null;
            }
            Destroy(beam.gameObject);
        }
    }
}
