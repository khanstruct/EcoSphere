using UnityEngine;
namespace EcoSphere
{
    // A smashing shot in play (rule: ShotSmash). The smashed sphere is lost like a broken deflector: no points, elements, match or
    // breakaway. Its own smashed sound plays if it has one (Crystal, Glass, Sand), else the shot's; a snowball shatters as always.
    public sealed partial class EcoSpherePrototype
    {
        internal int SpheresSmashed { get; private set; }
        internal AudioClip LastSmashSound { get; private set; }

        bool SmashesOnHit(Vector2Int cell) =>
            board.Cells.TryGetValue(cell, out int type) &&
            ShotSmash.Smashes(Definition(loadedType), cell == Vector2Int.zero ? null : Definition(type), cell == Vector2Int.zero, board.Infested.Contains(cell), IsSnowball(cell));

        void Smash(Vector2Int cell)
        {
            SpheresSmashed++;
            if (IsSnowball(cell)) { LastSmashSound = iceAge.snowballSound; ShatterSnowball(cell); return; }
            var shot = Definition(loadedType); var target = Definition(board.Cells[cell]);
            LastSmashSound = target.smashedSound ? target.smashedSound : shot.smashSound;
            LoseSphere(cell, LastSmashSound, shot.smashBurst);
        }
    }
}
