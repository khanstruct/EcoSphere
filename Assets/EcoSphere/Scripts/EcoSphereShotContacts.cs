using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Deflectors (e.g. Crystal) already hit by the current shot: each takes at most one hit per shot, whether the shot
        // bounced off it or settled beside it.
        readonly HashSet<GameObject> struckThisShot = new HashSet<GameObject>();

        // A shot that touches a deflector attaches instead of bouncing when settling there would make a match:
        // matches count before reflections.
        bool WouldMatch(Vector2Int cell, int type)
        {
            if (board.Cells.ContainsKey(cell)) return false;
            board.Cells.Add(cell, type);
            try { return board.MatchFrom(cell).Count > 0; }
            finally { board.Cells.Remove(cell); }
        }

        // Records a deflector's hit from this shot; false when it was already hit by it.
        bool TryStrikeOnce(GameObject sphere) => sphere && struckThisShot.Add(sphere);

        // Every sphere the shot attaches to counts, not only the one it collided with: each neighbouring deflector of another
        // type takes the hit a direct contact would give it (cracks, or breaks when it can take no more). Adjacent aliens are
        // knocked off separately by ClearAdjacentInfestations.
        void StrikeAdjacentDeflectors(Vector2Int attached, int shotType)
        {
            foreach (var direction in BoardRules.Directions)
            {
                var cell = attached + direction;
                if (!board.Cells.TryGetValue(cell, out int type) || !visuals.TryGetValue(cell, out var visual) || IsSnowball(cell)) continue;   // a snowball is no crystal
                var definition = Definition(type);
                var impact = ShotDeflection.Resolve(definition, shotType, SphereDamage.HitsOn(visual));
                if (impact == ShotImpact.Attach || !TryStrikeOnce(visual)) continue;
                if (impact == ShotImpact.Break) { BreakDeflector(cell); continue; }
                SphereDamage.Strike(visual); ShowDamage(visual, definition);
                if (levelAudio && definition.deflectSound) levelAudio.PlayEffect(definition.deflectSound);
            }
        }
    }
}
