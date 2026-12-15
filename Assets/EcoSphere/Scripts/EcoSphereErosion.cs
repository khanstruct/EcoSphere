using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        internal int ErosionCount { get; private set; }
        internal Vector2Int? LastEroded { get; private set; }

        // A hazarded cell (currently: infested by an alien) doesn't count as its sphere type for type-based rules.
        // Future hazards join here.
        bool IsHazarded(Vector2Int cell) => board.Infested.Contains(cell) || board.Snowballs.Contains(cell);   // an alien or a snowball: it doesn't count as its type

        // The eroding sphere farthest from the core; ties go to the lowest, then leftmost cell so the choice is stable.
        internal Vector2Int? ErosionTarget()
        {
            Vector2Int? best = null; float bestDistance = -1;
            foreach (var entry in board.Cells)
            {
                if (!Definition(entry.Value).erodesOnMiss || IsHazarded(entry.Key)) continue;
                float distance = BoardRules.Position(entry.Key).sqrMagnitude;
                var cell = entry.Key;
                if (best == null || distance > bestDistance + 1e-5f ||
                    (Mathf.Abs(distance - bestDistance) <= 1e-5f && (cell.y < best.Value.y || (cell.y == best.Value.y && cell.x < best.Value.x))))
                { best = cell; bestDistance = distance; }
            }
            return best;
        }

        // After a shot of a matchable sphere that made no match: one eroding sphere disappears (no points or elements). A shot of
        // an eroding sphere itself (Sand) never erodes: firing sand piles sand up, so a lone sand sphere can always be matched
        // (otherwise each new sand shot, now the farthest, would slip away at once).
        // Callers resolve the breakaway afterwards, so anything it held falls away normally and the ammo check sees the result.
        bool ErodeAfterMiss(int shotType)
        {
            if (LevelFrozen) return false;   // Stasis: nothing erodes
            if (!Definition(shotType).Matchable || Definition(shotType).erodesOnMiss) return false;
            var target = ErosionTarget();
            if (target == null) return false;
            var definition = Definition(board.Cells[target.Value]);
            LoseSphere(target.Value, definition.erodeSound);
            ErosionCount++; LastEroded = target;
            return true;
        }

        // A shot lost out the bottom makes no match: erode, then let anything freed fall away as a normal breakaway.
        // Anything a lost shot already cut loose (a snowball it shattered on the way) falls the same way. Then erupting
        // spheres erupt (EcoSphereEruption), as after any miss.
        void ErodeAfterLostShot(int shotType)
        {
            if (ErodeAfterMiss(shotType) || FallingAfterBreak().Count > 0) BreakAwayAfterLostShot();
            EruptAfterMiss(shotType);
        }
        void BreakAwayAfterLostShot()
        {
            resolutionSpherePoints.Clear();
            var released = FallingAfterBreak(); lastRelease = released.Count;
            RecordResolution(0, lastRelease, 0);
            BreakAway(released, resolutionSpherePoints);
            if (levelAudio) { levelAudio.Resolve(0, lastRelease); levelAudio.AnnounceResolution(resolutionSpherePoints); }
            AwardPowerups(resolutionSpherePoints);
            RefreshFreedGlows();
            complete = BoardCleared;
        }

        // A damaged sphere (struck but not broken) shows its definition's damaged overlay, e.g. Crystal's cracks, over the whole sphere.
        void ShowDamage(GameObject sphere, SphereDefinition definition)
        {
            if (!sphere || !definition || !definition.damagedOverlay || sphere.transform.Find("Damaged overlay")) return;
            SpritePart("Damaged overlay", definition.damagedOverlay, sphere.transform, new Vector3(0, 0, -.5f * VisualScale), Radius * 2, 5);
        }

        // Removes a sphere without points or elements (a broken deflector, an eroded sphere): it dissolves, plays its sound
        // and bursts into its definition's particles (Sand crumbles, Crystal shatters).
        // `fallback`: the burst for a sphere that has none of its own (a smashed sphere crumbles).
        void LoseSphere(Vector2Int cell, AudioClip sound, SphereBurst fallback = SphereBurst.None)
        {
            if (board.Infested.Contains(cell)) KnockOffAlien(cell, false);
            ReleaseSmog(cell);
            var definition = Definition(board.Cells[cell]);
            var burst = LostBurst(cell, definition);
            if (burst.burst == SphereBurst.None) burst.burst = fallback;
            IceAgeRules.Release(board, cell);
            var visual = visuals[cell]; visuals.Remove(cell); board.Cells.Remove(cell);
            SphereBursts.Spawn(burst.burst, visual.transform.position, Radius * 2 * cluster.lossyScale.x, burst.color, cluster.gameObject.layer);
            StartCoroutine(DissolveMatch(visual));
            if (levelAudio && sound) levelAudio.PlayEffect(sound);
        }
    }
}
