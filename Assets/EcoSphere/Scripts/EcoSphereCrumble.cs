using UnityEngine;

namespace EcoSphere
{
    // Crumbling shots (SphereDefinition.crumblesOnOtherContact, e.g. Dust). When the shot touches a sphere of another type (the
    // core, a snowball or an infested sphere included) and the cell it would settle into touches none of its own type, it falls
    // apart in flight: its lost-sphere burst where it was, its crumble sound, and the turn goes on like a missed shot. Touching
    // its own type (or a wildcard), or settling beside one while also touching others, it attaches as usual.
    public sealed partial class EcoSpherePrototype
    {
        // Shots that crumbled this level, for the checks.
        internal int CrumbledShots { get; private set; }
        internal ParticleSystem LastCrumbleBurst { get; private set; }

        bool CrumblesAgainst(Vector2Int hitCell) => CrumblesAgainst(hitCell, projectile.transform.position);
        bool CrumblesAgainst(Vector2Int hitCell, Vector2 impact)
        {
            if (loadedType < 0 || !Definition(loadedType).crumblesOnOtherContact) return false;
            if (hitCell != Vector2Int.zero && board.Cells.TryGetValue(hitCell, out int type) && SphereCatalog.Current.SameType(type, loadedType)) return false;
            // It struck another type (or the core): it survives if the cell it would settle into also touches its own type.
            if (!TryChooseAttachCell(hitCell, impact, out var landing)) return true;
            return !TouchesOwnType(landing, loadedType);
        }

        bool TouchesOwnType(Vector2Int cell, int type)
        {
            foreach (var direction in BoardRules.Directions)
            {
                var neighbour = cell + direction;
                if (neighbour != Vector2Int.zero && board.Cells.TryGetValue(neighbour, out int other) && SphereCatalog.Current.SameType(other, type)) return true;
            }
            return false;
        }

        void CrumbleShot()
        {
            var shot = Definition(loadedType);
            var burst = shot.lostBurst == SphereBurst.None ? SphereBurst.Crumble : shot.lostBurst;
            LastCrumbleBurst = SphereBursts.Spawn(burst, projectile.transform.position, Radius * 2 * cluster.lossyScale.x, shot.LostBurstColor, cluster.gameObject.layer);
            if (levelAudio && shot.crumbleSound) levelAudio.PlayEffect(shot.crumbleSound);
            Destroy(projectile); projectile = null; lost++; lastMatch = lastRelease = 0; CrumbledShots++;
            ErodeAfterLostShot(loadedType);
            StartCoroutine(FinishTurn());
        }
    }
}
