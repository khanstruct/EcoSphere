using System;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // One cell the Seed's roots reach: converted to the seed's type, or crossed (already that type).
    public readonly struct RootStep
    {
        public readonly Vector2Int Cell;
        public readonly bool Converts;
        public RootStep(Vector2Int cell, bool converts) { Cell = cell; Converts = converts; }
    }

    // Where the Seed's roots grow (PowerupDefinition.GrowsRoots), from the cell the seeded shot attached in. Each step goes to a
    // touching sphere not yet reached: by default the one nearest the core; but when a sphere of the seed's type lies within
    // `attraction` cells and the roots have not crossed it (or its group), toward that sphere instead. A sphere of the seed's type
    // is crossed without converting (it and its group join the roots); any other sphere `convertible` allows is converted. The roots never
    // go back over a cell: they stop after `conversions` conversions or when no touching sphere is left to reach.
    public static class RootRules
    {
        public static List<RootStep> Plan(BoardRules board, Vector2Int start, int type, int conversions, int attraction, Func<Vector2Int, bool> convertible)
        {
            var steps = new List<RootStep>();
            var visited = new HashSet<Vector2Int> { start };
            var joined = new HashSet<Vector2Int>();
            var planned = new Dictionary<Vector2Int, int>(board.Cells) { [start] = type };   // the board as the roots leave it
            Join(start);
            var current = start; int converted = 0;
            while (converted < conversions && steps.Count < board.Cells.Count)
            {
                var candidates = new List<Vector2Int>();
                foreach (var direction in BoardRules.Directions)
                {
                    var cell = current + direction;
                    if (!visited.Contains(cell) && planned.TryGetValue(cell, out int other) && (Same(cell, other) || convertible(cell))) candidates.Add(cell);
                }
                if (candidates.Count == 0) break;
                var next = Toward(current, candidates, Attractor(current), out bool attracted);
                if (!attracted) next = Nearest(candidates, CoreDistance);
                visited.Add(next);
                bool converts = !Same(next, planned[next]);
                if (converts) { planned[next] = type; converted++; }
                steps.Add(new RootStep(next, converts));
                if (!converts) Join(next);   // crossed: it and its group are part of the roots
                current = next;
            }
            return steps;

            bool Same(Vector2Int cell, int other) => other == type && board.CanMatch(cell);
            // The cell and its connected spheres of the seed's type are part of the roots now.
            void Join(Vector2Int cell)
            {
                var open = new Stack<Vector2Int>(); open.Push(cell); joined.Add(cell);
                while (open.Count > 0)
                {
                    var at = open.Pop();
                    foreach (var direction in BoardRules.Directions)
                    {
                        var near = at + direction;
                        if (!joined.Contains(near) && planned.TryGetValue(near, out int other) && Same(near, other)) { joined.Add(near); open.Push(near); }
                    }
                }
            }
            // The nearest sphere of the seed's type within reach that the roots have not joined (nearest the core on a tie).
            Vector2Int? Attractor(Vector2Int from)
            {
                Vector2Int? best = null; float bestScore = float.PositiveInfinity;
                foreach (var entry in planned)
                {
                    int distance = Distance(from, entry.Key);
                    if (distance < 1 || distance > attraction || joined.Contains(entry.Key) || !Same(entry.Key, entry.Value)) continue;
                    float score = distance * 1e6f + CoreDistance(entry.Key);
                    if (score < bestScore) { bestScore = score; best = entry.Key; }
                }
                return best;
            }
        }

        // The candidate that gets closest to `target`, if any gets closer than `from` is.
        static Vector2Int Toward(Vector2Int from, List<Vector2Int> candidates, Vector2Int? target, out bool attracted)
        {
            attracted = false;
            if (target is not Vector2Int goal) return from;
            var next = Nearest(candidates, cell => Distance(cell, goal) * 1e6f + CoreDistance(cell));
            attracted = Distance(next, goal) < Distance(from, goal);
            return next;
        }

        static Vector2Int Nearest(List<Vector2Int> candidates, Func<Vector2Int, float> score)
        {
            var best = candidates[0]; float bestScore = score(best);
            for (int i = 1; i < candidates.Count; i++) { float s = score(candidates[i]); if (s < bestScore) { bestScore = s; best = candidates[i]; } }
            return best;
        }

        // Steps between two cells.
        public static int Distance(Vector2Int a, Vector2Int b)
        {
            var d = a - b;
            return (Mathf.Abs(d.x) + Mathf.Abs(d.y) + Mathf.Abs(d.x + d.y)) / 2;
        }

        // Nearness to the core: steps first, then straight-line distance, so ties go to the more central cell.
        static float CoreDistance(Vector2Int cell) => Distance(cell, Vector2Int.zero) * 1000 + BoardRules.Position(cell).magnitude;
    }
}
