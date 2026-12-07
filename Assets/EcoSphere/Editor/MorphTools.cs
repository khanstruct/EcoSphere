using System;
using UnityEngine;

namespace EcoSphere.Editor
{
    // The Morph's sphere (seeded by SphereCatalogTools, its power-up by PowerupTools) and the rule for what it becomes
    // (MorphRules.Choose), checked on small boards.
    public static class MorphTools
    {
        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Morph: " + message); }
            var catalog = SphereCatalog.Current; var morph = catalog.Get(SphereIds.Morph);
            Expect(morph.role == SphereRole.Morph && morph.TakesTargetType && !morph.Matchable && !morph.AmmoEligible && !morph.selectable && !morph.MatchesAnyType,
                "a power-up sphere that takes its target's type, never ammo");
            Expect(!morph.Contributes && !morph.Scores && !morph.HasField && !morph.powerup && morph.deflectedHits == 0,
                "it gives no points or elements as itself and has no field, power-up or deflection");
            Expect(morph.flatBadge && morph.icon && morph.icon.name == "morph-ammo-v1" && morph.badgeSpin > 0 && morph.BadgeRotation(1).eulerAngles.z > 180,
                "drawn as its flat badge, turning clockwise");
            Expect(morph.morphSound && morph.morphSound.name == "morph" && morph.morphFailSound && morph.morphFailSound.name == "sandfall",
                "it plays morph as it changes and sandfall when it disappears");
            var powerup = PowerupCatalog.Current.Get("morph");
            Expect(powerup && powerup.category == PowerupCategory.Ammo && powerup.ammo == morph, "the Morph is an Ammo power-up loading the Morph sphere");
            Expect(catalog.Get(SphereIds.Mud).powerup == powerup && catalog.Get(SphereIds.Spirit).powerup == powerup, "Mud and Spirit award the Morph");
            Expect(ShotDeflection.Resolve(catalog.Get(SphereIds.Crystal), SphereIds.Morph, 0) == ShotImpact.Attach, "a deflector lets it attach, as it takes the deflector's type");
            Expect(ShotDeflection.Resolve(catalog.Get(SphereIds.Crystal), SphereIds.Fire, 0) == ShotImpact.Deflect, "other shots still deflect");

            const int F = SphereIds.Fire, A = SphereIds.Water, I = SphereIds.Ice;
            var landing = new Vector2Int(2, 0); var east = Vector2.right;
            BoardRules Board(params (int x, int y, int type)[] cells)
            {
                var board = new BoardRules();
                foreach (var c in cells) board.Cells.Add(new Vector2Int(c.x, c.y), c.type);
                return board;
            }
            void ExpectChoice(BoardRules board, Vector2 heading, int expected, string message)
            {
                bool found = MorphRules.Choose(board, landing, heading, out _, out int type);
                Expect(expected < 0 ? !found : found && type == expected, message + " (got " + (found ? catalog.Get(type).displayName : "nothing") + ")");
            }
            // The sphere straight ahead wins over the others it touches; turning the heading picks another.
            var three = Board((3, 0, F), (1, 1, A), (2, -1, I));
            ExpectChoice(three, east, F, "it becomes the sphere it was heading at most directly");
            ExpectChoice(three, new Vector2(-.5f, .866f), A, "heading up and left it becomes the Water there");
            ExpectChoice(three, new Vector2(0, -1), I, "heading down it becomes the Ice there");
            // Spheres it cannot become are passed over for the next most direct one.
            ExpectChoice(Board((3, 0, SphereIds.Laser), (3, -1, A), (1, 0, I)), east, A, "a Laser ahead is passed over for the next sphere");
            ExpectChoice(Board((3, 0, SphereIds.Prismatic), (1, 0, I)), east, I, "a Prismatic ahead is passed over too");
            var snowball = Board((3, 0, F), (1, 0, A)); snowball.Snowballs.Add(new Vector2Int(3, 0));
            ExpectChoice(snowball, east, A, "a snowball has no type to take");
            // Infested and smogged spheres keep their type underneath.
            var infested = Board((3, 0, F), (1, 0, A)); infested.Infested.Add(new Vector2Int(3, 0));
            ExpectChoice(infested, east, F, "an infested sphere still gives its type");
            var smogged = Board((3, 0, F), (1, 0, A)); smogged.Smogged.Add(new Vector2Int(3, 0));
            ExpectChoice(smogged, east, F, "a smog-covered sphere still gives its type");
            // Only the core or power-ups to touch: nothing to become.
            ExpectChoice(Board((3, 0, SphereIds.Laser), (1, 0, SphereIds.Bomb)), east, -1, "power-ups alone give nothing to become");
            landing = new Vector2Int(1, 0);
            ExpectChoice(Board((0, 0, SphereIds.Core)), new Vector2(-1, 0), -1, "the core gives nothing to become");
            Debug.Log("ECOSPHERE_MORPH_DATA_PASSED: the Morph sphere, its power-up and the rule for what it becomes");
        }
    }
}
