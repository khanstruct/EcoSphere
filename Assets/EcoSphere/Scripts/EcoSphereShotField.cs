using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        readonly ShotField shotField = new ShotField();
        readonly System.Collections.Generic.Dictionary<Vector2Int, int> groupSizes = new System.Collections.Generic.Dictionary<Vector2Int, int>();

        // The field a shot of `shotType` flies through right now: every board sphere whose definition has a field that acts on it.
        // Hazarded spheres (e.g. infested) don't count as their type, so they exert no field.
        internal ShotField FieldFor(int shotType)
        {
            shotField.Clear();
            var shot = Definition(shotType);
            groupSizes.Clear();
            foreach (var entry in board.Cells)
            {
                var source = Definition(entry.Value);
                if (!source.FieldActsOn(shot) || IsHazarded(entry.Key)) continue;
                // Larger connected groups of the same field sphere pull harder per sphere (fieldGroupBonus).
                if (!groupSizes.TryGetValue(entry.Key, out int group))
                {
                    var members = board.MatchFrom(entry.Key, wildcards: false); group = Mathf.Max(1, members.Count);   // a wildcard adds no field
                    foreach (var member in members) groupSizes[member] = group;
                }
                float strength = source.fieldStrength * (1 + source.fieldGroupBonus * (group - 1));
                shotField.Add(cluster.TransformPoint(BoardRules.Position(entry.Key)), strength, source.fieldRange, Radius * 2);
            }
            AddOwnTypePull(shotType);   // the Magnetic Shot (EcoSphereMagneticShot)
            return shotField;
        }

        // Moves the shot `remaining` world units, bending it through any field in ShotField.StepLength steps.
        void AdvanceProjectile(float remaining)
        {
            var field = FieldFor(loadedType);
            if (field.IsEmpty) { AdvanceStraight(remaining); return; }
            while (remaining > .00001f && projectile)
            {
                float step = Mathf.Min(remaining, ShotField.StepLength);
                projectileDirection = field.Bend(projectileDirection, projectile.transform.position, step);
                AdvanceStraight(step);
                remaining -= step;
            }
        }
    }
}
