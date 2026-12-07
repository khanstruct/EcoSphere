using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace EcoSphere.Editor
{
    // The Prismatic Shot's sphere (seeded by SphereCatalogTools, its power-up by PowerupTools) and the wildcard match rules
    // (BoardRules.MatchFrom, SphereCatalog.SameType), checked on small boards.
    public static class PrismaticTools
    {
        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Prismatic Shot: " + message); }
            var catalog = SphereCatalog.Current; var prismatic = catalog.Get(SphereIds.Prismatic);
            const int W = SphereIds.Prismatic, F = SphereIds.Fire, A = SphereIds.Water;
            Expect(prismatic.role == SphereRole.Wildcard && prismatic.MatchesAnyType && !prismatic.Matchable && !prismatic.AmmoEligible && !prismatic.selectable,
                "a wildcard power-up sphere, never ammo");
            Expect(!prismatic.Contributes && !prismatic.Scores && !prismatic.HasField && !prismatic.powerup && prismatic.deflectedHits == 0,
                "it gives no points or elements and has no field, power-up or deflection of its own");
            Expect(prismatic.flatBadge && prismatic.icon && prismatic.icon.name == "prismatic-shot-ammo-v1", "drawn as its flat badge");
            Expect(prismatic.badgeSpin > 0 && prismatic.BadgeRotation(1).eulerAngles.z > 180, "its gem turns clockwise");
            Expect(catalog.Get(SphereIds.Fire).badgeSpin == 0 && catalog.Get(SphereIds.Bomb).badgeSpin == 0, "other icons stay upright");
            Expect(catalog.SameType(W, F) && catalog.SameType(A, W) && !catalog.SameType(F, A), "every sphere treats it as its own type");
            Expect(ShotDeflection.Resolve(catalog.Get(SphereIds.Crystal), W, 0) == ShotImpact.Attach, "a deflector lets it attach as its own type");

            BoardRules Board(params (int x, int y, int type)[] cells)
            {
                var board = new BoardRules();
                foreach (var c in cells) board.Cells.Add(new Vector2Int(c.x, c.y), c.type);
                return board;
            }
            // A line of Fire, wildcard, Fire matches all three, from either end or the middle.
            var line = Board((1, 0, F), (2, 0, W), (3, 0, F));
            Expect(line.MatchFrom(new Vector2Int(2, 0)).Count == 3 && line.MatchFrom(new Vector2Int(1, 0)).Count == 3, "Fire + Prismatic + Fire is a match");
            Expect(line.MatchFrom(new Vector2Int(1, 0), wildcards: false).Count == 0, "the strict group leaves the wildcard out");
            // Fire beside a wildcard: two spheres, no match; the wildcard stays.
            Expect(Board((1, 0, F), (2, 0, W)).MatchFrom(new Vector2Int(2, 0)).Count == 0, "a wildcard making no three stays");
            // Wildcards alone never match, but they count toward a type's three.
            Expect(Board((1, 0, W), (2, 0, W), (3, 0, W)).MatchFrom(new Vector2Int(2, 0)).Count == 0, "wildcards alone never match");
            Expect(Board((1, 0, F), (2, 0, W), (3, 0, W)).MatchFrom(new Vector2Int(3, 0)).Count == 3, "wildcards count toward a type's three");
            // A wildcard touching a Fire pair and a Water pair matches both.
            var both = Board((2, 0, W), (3, 0, F), (4, 0, F), (1, 0, A), (0, 1, A));
            var matched = both.MatchFrom(new Vector2Int(2, 0));
            Expect(matched.Count == 5, "a wildcard matches with every type it touches (" + matched.Count + ")");
            // A wildcard links two of a type without letting other types in.
            var linked = Board((1, 0, F), (2, 0, W), (3, 0, F), (2, 1, A), (1, 2, A));
            Expect(linked.MatchFrom(new Vector2Int(3, 0)).Count == 3, "a Fire group through a wildcard takes no Water");
            // Hazards stay with their own spheres: an infested sphere or a snowball beside a wildcard never matches.
            var infested = Board((1, 0, F), (2, 0, W), (3, 0, F)); infested.Infested.Add(new Vector2Int(3, 0));
            Expect(infested.MatchFrom(new Vector2Int(2, 0)).Count == 0, "an infested sphere does not match through a wildcard");
            var snowball = Board((1, 0, F), (2, 0, W), (3, 0, F)); snowball.Snowballs.Add(new Vector2Int(1, 0));
            Expect(snowball.MatchFrom(new Vector2Int(3, 0)).Count == 0, "a snowball does not match through a wildcard");
            var infestedWild = Board((1, 0, F), (2, 0, W), (3, 0, F)); infestedWild.Infested.Add(new Vector2Int(2, 0));
            Expect(infestedWild.MatchFrom(new Vector2Int(1, 0)).Count == 0, "an infested wildcard never matches");
            // Spheres that cannot match (a Laser) never join.
            Expect(Board((1, 0, SphereIds.Laser), (2, 0, W), (3, 0, SphereIds.Laser)).MatchFrom(new Vector2Int(2, 0)).Count == 0, "only spheres that can match count");
            Debug.Log("ECOSPHERE_PRISMATIC_DATA_PASSED: the Prismatic Shot sphere and the wildcard match rules");
        }
    }
}
