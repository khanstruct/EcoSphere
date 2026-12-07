using UnityEngine;

namespace EcoSphere
{
    // What a Morph shot (SphereDefinition.TakesTargetType) becomes when it settles in `landing`: the type of a touching sphere.
    // The neighbours are tried in the order the shot was heading at them (most directly ahead first); the first that has a type
    // to take wins. Infested and smog-covered spheres keep their type underneath, so they count. The core, power-up spheres
    // (anything that cannot match, wildcards included) and snowballs, which have lost their type, are passed over.
    public static class MorphRules
    {
        // `direction` is the shot's travel in board (cluster-local) space. False: nothing touching has a type to take.
        public static bool Choose(BoardRules board, Vector2Int landing, Vector2 direction, out Vector2Int source, out int type)
        {
            source = default; type = -1;
            var heading = direction.sqrMagnitude > 0 ? direction.normalized : Vector2.zero;
            Vector2 from = BoardRules.Position(landing);
            float best = float.NegativeInfinity; bool found = false;
            var catalog = SphereCatalog.Current;
            foreach (var offset in BoardRules.Directions)
            {
                var cell = landing + offset;
                if (!board.Cells.TryGetValue(cell, out int other) || other < 0 || !catalog.Get(other).Matchable || board.Snowballs.Contains(cell)) continue;
                float facing = Vector2.Dot((BoardRules.Position(cell) - from).normalized, heading);
                if (facing > best + 1e-5f) { best = facing; source = cell; type = other; found = true; }
            }
            return found;
        }
    }
}
