using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        internal const string FreedGlowName = "Freed glow";

        // A sphere that stays when freed (SphereDefinition.staysWhenFreed, e.g. Moon) keeps its cell after a breakaway cuts it
        // off from the core, unless it is hazarded. Once it has settled free it anchors spheres attached to it. Every
        // breakaway (shots, lost shots, the laser) asks FallingAfterBreak, not Disconnected.
        bool StaysWhenFreed(Vector2Int cell) => Definition(board.Cells[cell]).staysWhenFreed && !IsHazarded(cell);

        // Staying spheres that were already freed when the last resolution settled: they anchor anything attached to them
        // since, the way the core anchors the cluster. A sphere freed by the current breakaway keeps only itself.
        HashSet<Vector2Int> settledFreed = new HashSet<Vector2Int>();

        HashSet<Vector2Int> FallingAfterBreak()
        {
            var loose = board.Disconnected();
            // Spheres hanging on a settled freed sphere (e.g. shots attached to a floating Moon) stay with it.
            var anchored = new HashSet<Vector2Int>(); var queue = new Queue<Vector2Int>();
            foreach (var cell in settledFreed)
                if (loose.Contains(cell) && StaysWhenFreed(cell) && anchored.Add(cell)) queue.Enqueue(cell);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                foreach (var direction in BoardRules.Directions)
                {
                    var next = cell + direction;
                    if (loose.Contains(next) && anchored.Add(next)) queue.Enqueue(next);
                }
            }
            loose.ExceptWith(anchored);
            loose.RemoveWhere(StaysWhenFreed);
            return loose;
        }

        // Board spheres cut off from the core that stayed: they show their freed glow until reconnected, matched or knocked loose.
        internal HashSet<Vector2Int> FreedCells()
        {
            var loose = board.Disconnected();
            loose.RemoveWhere(cell => !StaysWhenFreed(cell));
            return loose;
        }

        // Adds or removes each board sphere's freed glow to match the board. Ammo, chambers and connected spheres never have one.
        void RefreshFreedGlows()
        {
            var freed = FreedCells();
            settledFreed = new HashSet<Vector2Int>(freed);   // they anchor from the next resolution on
            foreach (var entry in visuals)
            {
                if (!entry.Value) continue;
                var glow = entry.Value.transform.Find(FreedGlowName);
                bool show = freed.Contains(entry.Key);
                if (show && !glow)
                {
                    var definition = Definition(board.Cells[entry.Key]);
                    SphereGlow.Create(entry.Value.transform, definition.freedGlowColor, definition.freedGlowStrength, Radius * 2, entry.Value.layer, FreedGlowName, definition.freedGlowWidth);
                }
                else if (!show && glow) Destroy(glow.gameObject);
            }
        }
    }
}
