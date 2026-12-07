using UnityEngine;

namespace EcoSphere
{
    // Morph-role power-up spheres (SphereDefinition.TakesTargetType). The moment a Morph shot attaches it becomes the type of the
    // touching sphere it was heading at most directly (MorphRules.Choose), looks and plays its sound, then the shot resolves as a
    // shot of that type: it matches, erodes, strikes deflectors and scores exactly as that sphere would. With nothing touching that
    // it can become (only the core, power-ups or snowballs), it disappears with its fail sound and the turn goes on like a lost shot.
    public sealed partial class EcoSpherePrototype
    {
        bool IsMorph(int type) => type >= 0 && Definition(type).TakesTargetType;
        // The last morph, for the checks: the sphere it copied (null when it disappeared) and the type it became.
        internal Vector2Int? LastMorphSource { get; private set; }
        internal int LastMorphType { get; private set; } = -1;
        internal int MorphFailures { get; private set; }

        // The Morph shot that just attached at `cell` takes its type. False: it disappeared and the turn is already finishing.
        bool ResolveMorph(Vector2Int cell)
        {
            var morph = Definition(loadedType);
            Vector2 heading = cluster.InverseTransformDirection(projectileDirection);
            if (!MorphRules.Choose(board, cell, heading, out var source, out int type))
            {
                LastMorphSource = null; LastMorphType = -1; MorphFailures++;
                LoseSphere(cell, morph.morphFailSound, SphereBurst.Crumble);
                lastMatch = lastRelease = 0;
                ErodeAfterLostShot(loadedType);   // nothing erodes for a power-up; anything already cut loose falls away
                RefreshFreedGlows();
                complete = BoardCleared;
                StartCoroutine(FinishTurn());
                return false;
            }
            var shot = visuals[cell];
            visuals[cell] = MakeSphere(Definition(type).displayName + " " + cell, type, cluster, BoardRules.Position(cell));
            Destroy(shot);
            board.Cells[cell] = type; loadedType = type;   // from here the shot is that sphere
            LastMorphSource = source; LastMorphType = type;
            if (levelAudio) levelAudio.PlayEffect(morph.morphSound);
            return true;
        }
    }
}
