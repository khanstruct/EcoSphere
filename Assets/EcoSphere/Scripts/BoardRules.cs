using System;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // All coordinates are local to the rotating cluster. Visual transforms never define adjacency.
    public sealed class BoardRules
    {
        public static readonly Vector2Int[] Directions = {
            new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(-1, 1),
            new Vector2Int(-1, 0), new Vector2Int(0, -1), new Vector2Int(1, -1)
        };
        public readonly Dictionary<Vector2Int, int> Cells = new Dictionary<Vector2Int, int>();
        public readonly HashSet<Vector2Int> Infested = new HashSet<Vector2Int>();
        // Spheres hidden under smog (SmogRules); they still match.
        public readonly HashSet<Vector2Int> Smogged = new HashSet<Vector2Int>();
        // Ice Age (IceAgeRules): frosted spheres still behave normally; snowballs have lost their type and never match.
        public readonly HashSet<Vector2Int> Frosted = new HashSet<Vector2Int>();
        public readonly HashSet<Vector2Int> Snowballs = new HashSet<Vector2Int>();
        // Spheres nature put on the board during play (a Volcano's Lava): natural like a world's natural placements.
        public readonly HashSet<Vector2Int> Natural = new HashSet<Vector2Int>();
        // Marks that belong to the sphere in a cell and travel with it when spheres move (Chaos).
        public IEnumerable<HashSet<Vector2Int>> SphereMarks { get { yield return Infested; yield return Smogged; yield return Frosted; yield return Snowballs; yield return Natural; } }
        // Whether the sphere in a cell can take part in a match: not infested and not a snowball.
        public bool CanMatch(Vector2Int cell) => !Infested.Contains(cell) && !Snowballs.Contains(cell);

        // Moves spheres (from -> to, distinct targets; a target may be another moving sphere's old cell) with every mark riding on
        // them. Shared by everything that moves spheres between cells (Chaos's shuffle, Bloom's push).
        public void MoveSpheres(IReadOnlyDictionary<Vector2Int, Vector2Int> moves)
        {
            var types = new List<KeyValuePair<Vector2Int, int>>();
            foreach (var move in moves) if (Cells.TryGetValue(move.Key, out int type)) types.Add(new KeyValuePair<Vector2Int, int>(move.Value, type));
            foreach (var move in moves) Cells.Remove(move.Key);
            foreach (var entry in types) Cells[entry.Key] = entry.Value;
            foreach (var marks in SphereMarks)
            {
                var moved = new List<Vector2Int>();
                foreach (var move in moves) if (marks.Remove(move.Key)) moved.Add(move.Value);
                marks.UnionWith(moved);
            }
        }

        // Moves cell-keyed scene state (sphere models, aliens, smog covers) along with MoveSpheres.
        public static void RemapCells<T>(Dictionary<Vector2Int, T> map, IReadOnlyDictionary<Vector2Int, Vector2Int> moves)
        {
            var moved = new List<KeyValuePair<Vector2Int, T>>();
            foreach (var move in moves) if (map.TryGetValue(move.Key, out var value)) { moved.Add(new KeyValuePair<Vector2Int, T>(move.Value, value)); map.Remove(move.Key); }
            foreach (var entry in moved) map[entry.Key] = entry.Value;
        }
        // Which ring around the core a cell is on (the core is ring 0, its neighbours ring 1): the one hex distance rule.
        public static int Ring(Vector2Int cell) => Mathf.Max(Mathf.Abs(cell.x), Mathf.Max(Mathf.Abs(cell.y), Mathf.Abs(cell.x + cell.y)));
        public const float Spacing = GameplayGeometry.CellSpacing;
        public static Vector2 Position(Vector2Int c) =>
            new Vector2(Spacing * (c.x + c.y * .5f), Spacing * .8660254f * c.y);

        // The match a sphere at `start` makes: its connected same-type group, when it holds three or more. A wildcard (the Prismatic
        // Shot, SphereDefinition.MatchesAnyType) counts as every type: it joins any type's group and links groups through itself,
        // and a wildcard at `start` matches with every type it touches (each group of three or more). Wildcards alone never match,
        // and infested spheres and snowballs never match, wildcards included. `wildcards: false` gives the strict same-type group.
        public HashSet<Vector2Int> MatchFrom(Vector2Int start,ISet<Vector2Int> excludedThisShot=null,bool wildcards=true)
        {
            var result = new HashSet<Vector2Int>();
            if (!Eligible(start,excludedThisShot) || !Cells.TryGetValue(start, out int type)) return result;
            var catalog = SphereCatalog.Current;
            if (wildcards && catalog.IsWildcard(type))
            {
                foreach (int touching in TypesTouching(start,excludedThisShot)) result.UnionWith(Group(start,touching,excludedThisShot,true));
                return result;
            }
            if (!catalog.Get(type).Matchable) return result;
            return Group(start,type,excludedThisShot,wildcards);
        }

        bool Eligible(Vector2Int cell,ISet<Vector2Int> excluded) => CanMatch(cell) && (excluded==null || !excluded.Contains(cell));

        // The connected spheres of `type` (and wildcards, when they count) reached from `start`; empty below three.
        HashSet<Vector2Int> Group(Vector2Int start,int type,ISet<Vector2Int> excluded,bool wildcards)
        {
            var catalog = SphereCatalog.Current;
            var result = new HashSet<Vector2Int> { start };
            var queue = new Queue<Vector2Int>(); queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                foreach (var d in Directions)
                {
                    var next = cell + d;
                    if (Eligible(next,excluded) && Cells.TryGetValue(next, out int other) && (other == type || (wildcards && catalog.IsWildcard(other))) && result.Add(next))
                        queue.Enqueue(next);
                }
            }
            if (result.Count < 3) result.Clear();
            return result;
        }

        // The matchable types a wildcard touches, directly or through other wildcards.
        HashSet<int> TypesTouching(Vector2Int start,ISet<Vector2Int> excluded)
        {
            var catalog = SphereCatalog.Current;
            var types = new HashSet<int>();
            var visited = new HashSet<Vector2Int> { start };
            var queue = new Queue<Vector2Int>(); queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                foreach (var d in Directions)
                {
                    var next = cell + d;
                    if (!visited.Add(next) || !Eligible(next,excluded) || !Cells.TryGetValue(next, out int other)) continue;
                    if (catalog.IsWildcard(other)) queue.Enqueue(next);
                    else if (catalog.Get(other).Matchable) types.Add(other);
                }
            }
            return types;
        }

        // What holds the board up: by default the core (cells beside it); Starfall anchors its ceiling row instead.
        public Predicate<Vector2Int> Anchor;
        public bool IsAnchor(Vector2Int cell) => Anchor != null ? Anchor(cell) : Array.IndexOf(Directions, cell) >= 0;

        public HashSet<Vector2Int> Disconnected()
        {
            var connected = new HashSet<Vector2Int>();
            var queue = new Queue<Vector2Int>();
            foreach (var cell in Cells.Keys)
                if (IsAnchor(cell)) { connected.Add(cell); queue.Enqueue(cell); }
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                foreach (var d in Directions)
                {
                    var next = cell + d;
                    if (Cells.ContainsKey(next) && connected.Add(next)) queue.Enqueue(next);
                }
            }
            var loose = new HashSet<Vector2Int>(Cells.Keys);
            loose.ExceptWith(connected);
            return loose;
        }

        // Swept circle versus stationary circle. Direction must be normalized.
        public static bool Sweep(Vector2 origin, Vector2 direction, Vector2 center,
            float combinedRadius, float maximum, out float distance)
        {
            Vector2 offset = origin - center;
            float b = Vector2.Dot(offset, direction);
            float c = offset.sqrMagnitude - combinedRadius * combinedRadius;
            float discriminant = b * b - c;
            distance = 0;
            if (c <= 0) return true;
            if (b >= 0 || discriminant < 0) return false;
            distance = -b - Mathf.Sqrt(discriminant);
            return distance >= 0 && distance <= maximum;
        }

        public static Vector2 Reflect(Vector2 direction, Vector2 normal) =>
            direction - 2 * Vector2.Dot(direction, normal) * normal;

        public static bool TouchesEdge(Vector2 point, float radius, float left, float right, float top, float bottom) =>
            point.x - radius <= left + .00001f || point.x + radius >= right - .00001f ||
            point.y - radius <= bottom + .00001f || point.y + radius >= top - .00001f;

        public static bool CircleTouchesTriangle(Vector2 point, float radius, Vector2 a, Vector2 b, Vector2 c)
        {
            float Cross(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;
            float ab = Cross(b - a, point - a), bc = Cross(c - b, point - b), ca = Cross(a - c, point - c);
            if (Mathf.Abs(Cross(b - a, c - a)) > .000001f &&
                ((ab >= 0 && bc >= 0 && ca >= 0) || (ab <= 0 && bc <= 0 && ca <= 0))) return true;
            float DistanceSquared(Vector2 start, Vector2 end)
            {
                Vector2 edge = end - start;
                float t = edge.sqrMagnitude > 0 ? Mathf.Clamp01(Vector2.Dot(point - start, edge) / edge.sqrMagnitude) : 0;
                return (point - (start + edge * t)).sqrMagnitude;
            }
            float square = radius * radius + .000001f;
            return DistanceSquared(a, b) <= square || DistanceSquared(b, c) <= square || DistanceSquared(c, a) <= square;
        }

        // The guide follows the same center-of-sphere wall limits as the live projectile.
        public static List<Vector2> AimPath(Vector2 origin, Vector2 direction, float length,
            float left, float right, float top, float bottom,
            IReadOnlyList<Vector2> obstacles = null, float combinedRadius = 0)
        {
            return TraceAimPath(origin,direction,length,left,right,top,bottom,new List<Vector2>(13),obstacles,combinedRadius);
        }

        public static List<Vector2> TraceAimPath(Vector2 origin, Vector2 direction, float length,
            float left, float right, float top, float bottom, List<Vector2> points,
            IReadOnlyList<Vector2> obstacles = null, float combinedRadius = 0)
        {
            return ProjectileSimulation.Trace(origin,direction,length,new ShotBounds(left,right,top,bottom),obstacles,combinedRadius,points);
        }
    }
}
