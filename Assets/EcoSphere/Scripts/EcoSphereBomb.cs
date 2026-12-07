using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // Bomb-role power-up spheres. A bomb explodes the moment it attaches, destroying itself and every sphere within its blast range
    // (SphereDefinition.blastRange; never the core): infested spheres (their aliens knocked off), lasers and other power-up spheres
    // included. Blasted spheres are lost like broken or eroded ones (LoseSphere): no points, no elements, no voice. Whatever the
    // blast cuts off from the core then falls away as an ordinary breakaway. The explosion is the sphere's BlastEffect.
    public sealed partial class EcoSpherePrototype
    {
        bool IsBomb(int type) => type >= 0 && Definition(type).role == SphereRole.Bomb;
        // The last explosion, for the checks: where the bomb attached, the cells it destroyed and its animation.
        internal Vector2Int? LastBlastCell { get; private set; }
        internal readonly HashSet<Vector2Int> LastBlasted = new HashSet<Vector2Int>();
        internal SpriteRenderer LastBlastEffect { get; private set; }

        // Every cell within `range` steps of `center`, the center included.
        static HashSet<Vector2Int> CellsWithin(Vector2Int center, int range)
        {
            var reached = new HashSet<Vector2Int> { center };
            var edge = new List<Vector2Int> { center };
            for (int step = 0; step < range; step++)
            {
                var next = new List<Vector2Int>();
                foreach (var cell in edge) foreach (var direction in BoardRules.Directions) if (reached.Add(cell + direction)) next.Add(cell + direction);
                edge = next;
            }
            return reached;
        }

        // The shot that just attached at `cell` is a bomb: it explodes, then the turn goes on like any shot that made no match.
        void ResolveBlast(Vector2Int cell)
        {
            var definition = Definition(board.Cells[cell]);
            Vector3 center = visuals[cell].transform.localPosition;
            LastBlastCell = cell; LastBlasted.Clear();
            bool clearedSmog = false;
            foreach (var target in CellsWithin(cell, definition.blastRange))
            {
                if (!board.Cells.TryGetValue(target, out int type) || type < 0 || Definition(type).role == SphereRole.Core) continue;
                clearedSmog |= board.Smogged.Contains(target);
                LastBlasted.Add(target);
                if (IsSnowball(target)) ShatterSnowball(target); else LoseSphere(target, null);
            }
            StartCoroutine(PlayBlast(definition.blast, center));
            resolutionSpherePoints.Clear();
            lastMatch = 0;
            var released = FallingAfterBreak(); lastRelease = released.Count;
            RecordResolution(0, lastRelease, shotRicochets);
            BreakAway(released, resolutionSpherePoints);
            SpreadSmog(false, clearedSmog);   // a blast that clears smog keeps it from spreading, as a cleared cloud does
            if (levelAudio) { levelAudio.Resolve(0, lastRelease); shotHasElementCallout = levelAudio.AnnounceResolution(resolutionSpherePoints); }
            AwardPowerups(resolutionSpherePoints);
            RefreshFreedGlows();
            complete = BoardCleared;
            StartCoroutine(FinishTurn());
        }

        // Plays the explosion once on the board, in front of the spheres; the sound may run on after the last frame.
        IEnumerator PlayBlast(BlastEffect effect, Vector3 localCenter)
        {
            if (levelAudio) levelAudio.PlayEffect(effect.sound);
            var frames = effect.Frames;
            var blast = SpritePart("Bomb blast", frames[0], cluster, new Vector3(localCenter.x, localCenter.y, -Radius * 2), effect.diameters * Radius * 2, 20);
            blast.gameObject.layer = cluster.gameObject.layer;
            LastBlastEffect = blast;
            foreach (var frame in frames)
            {
                blast.sprite = frame;
                yield return new WaitForSeconds(1 / effect.framesPerSecond);
            }
            Destroy(blast.gameObject);
        }
    }
}
