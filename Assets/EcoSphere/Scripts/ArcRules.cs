using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // Which spheres an Arc shot strikes (SphereDefinition.StrikesIsolated), on board data. The sphere it hits gives the type; the arcs
    // strike every isolated sphere of that type: one with no neighbour of its own type. Spheres in a group of two or more are spared,
    // the hit one included. Snowballs have lost their type, so they are never struck and never keep a sphere company; an alien or
    // smog doesn't change the type underneath. The core and power-up spheres give no type.
    public static class ArcRules
    {
        // The type the arcs take from the sphere hit; false when it has none (the core, a snowball, a power-up sphere).
        public static bool TargetType(BoardRules board, Vector2Int hit, out int type)
        {
            type = -1;
            if (hit == Vector2Int.zero || board.Snowballs.Contains(hit) || !board.Cells.TryGetValue(hit, out int found) || found < 0) return false;
            if (!SphereCatalog.Current.Get(found).Matchable) return false;
            type = found;
            return true;
        }

        // Every isolated sphere of `type`.
        public static HashSet<Vector2Int> Isolated(BoardRules board, int type)
        {
            var isolated = new HashSet<Vector2Int>();
            foreach (var entry in board.Cells)
                if (entry.Value == type && entry.Key != Vector2Int.zero && !board.Snowballs.Contains(entry.Key) && !HasCompany(board, entry.Key, type))
                    isolated.Add(entry.Key);
            return isolated;
        }

        // The spheres the arcs strike when the shot hits `hit`: empty when it gives no type or none of its type is isolated.
        public static HashSet<Vector2Int> Targets(BoardRules board, Vector2Int hit) =>
            TargetType(board, hit, out int type) ? Isolated(board, type) : new HashSet<Vector2Int>();

        static bool HasCompany(BoardRules board, Vector2Int cell, int type)
        {
            foreach (var direction in BoardRules.Directions)
            {
                var neighbour = cell + direction;
                if (board.Cells.TryGetValue(neighbour, out int other) && other == type && !board.Snowballs.Contains(neighbour)) return true;
            }
            return false;
        }
    }
}
