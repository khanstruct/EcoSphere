using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace EcoSphere.Editor
{
    // The Arc Beam's sphere (seeded by SphereCatalogTools, its power-up by PowerupTools) and the isolation rule (ArcRules) on small
    // boards. Its play (the flicker and its crackle, the arcs) is checked in play mode by the power-up smoke.
    public static class ArcBeamTools
    {
        const int FrameCount = 3;   // its pictures come from SphereCatalogTools.BadgeFrameArt

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Arc Beam: " + message); }
            var catalog = SphereCatalog.Current; var arc = catalog.Get(SphereIds.ArcBeam);
            Expect(arc.role == SphereRole.Arc && arc.StrikesIsolated && !arc.Matchable && !arc.AmmoEligible && !arc.selectable && !arc.Contributes && !arc.Scores && !arc.MatchesAnyType,
                "an Arc-role power-up sphere: never ammo, never matching, giving nothing itself");
            Expect(arc.flatBadge && arc.icon && arc.icon.name == "arc-beam-ammo-frame-1-v1" && arc.FlickersBadge && arc.badgeFrames.Length == FrameCount && arc.badgeFrameRandomAngle && arc.badgeSpin == 0,
                "drawn as its three spark pictures, flickering at random angles");
            for (int i = 0; i < FrameCount; i++)
                Expect(arc.badgeFrames[i] && arc.badgeFrames[i].name == $"arc-beam-ammo-frame-{i + 1}-v1" && arc.badgeFrames[i].texture.width <= 256 && arc.badgeFrames[i].texture.height <= 256,
                    $"frame {i + 1} is its 256 px picture");
            Expect(arc.badgeFrameSeconds.x > 0 && arc.badgeFrameSeconds.y <= .25f, "the pictures change rapidly");
            Expect(arc.loadSound && arc.loadSound.name == "electricity" && arc.arcSound == arc.loadSound, "loading, hitting and each strike play the electricity sound");
            Expect(arc.arcColor.b > arc.arcColor.r && arc.arcColor.b > arc.arcColor.g && arc.arcCoreColor.r > .85f && arc.arcCoreColor.g > .85f && arc.arcCoreColor.b > .85f,
                "blue arcs with white cores, like its art");
            foreach (var other in catalog.spheres) if (other && other != arc) Expect(!other.FlickersBadge && other.role != SphereRole.Arc, other.displayName + " neither flickers nor arcs");
            var powerup = PowerupCatalog.Current.Get("arc-beam");
            Expect(powerup && powerup.category == PowerupCategory.Ammo && powerup.ammo == arc, "the Arc Beam is an Ammo power-up loading the Arc Beam sphere");
            Expect(catalog.Get(SphereIds.Lightning).powerup == powerup && catalog.Get(SphereIds.Storm).powerup == powerup && catalog.Get(SphereIds.Spark).powerup == powerup, "Lightning, Storm and Spark award the Arc Beam");
            CheckRules(Expect);
            Debug.Log("ECOSPHERE_ARC_DATA_PASSED: the Arc Beam sphere, its power-up and the isolation rule");
        }

        // Fire at (1,0) beside Fire (1,-1) is a pair; Fire (-2,2), (2,-3) and (-1,-2) stand alone. Water (0,2) is alone too.
        static void CheckRules(Action<bool, string> expect)
        {
            int fire = SphereIds.Fire, water = SphereIds.Water;
            var board = new BoardRules();
            board.Cells[Vector2Int.zero] = SphereIds.Core;
            void Put(int q, int r, int type) => board.Cells[new Vector2Int(q, r)] = type;
            Put(1, 0, fire); Put(1, -1, fire); Put(-2, 2, fire); Put(2, -3, fire); Put(-1, -2, fire); Put(0, 2, water); Put(-1, 0, SphereIds.Laser);
            var alone = new HashSet<Vector2Int> { new Vector2Int(-2, 2), new Vector2Int(2, -3), new Vector2Int(-1, -2) };
            expect(ArcRules.Targets(board, new Vector2Int(1, 0)).SetEquals(alone), "hitting a Fire pair strikes every lone Fire but spares the pair");
            expect(ArcRules.Targets(board, new Vector2Int(-2, 2)).SetEquals(alone), "hitting a lone Fire strikes it along with the other lone Fires");
            expect(ArcRules.Targets(board, new Vector2Int(0, 2)).SetEquals(new[] { new Vector2Int(0, 2) }), "a lone Water with no kin is struck alone");
            expect(ArcRules.Targets(board, Vector2Int.zero).Count == 0 && ArcRules.Targets(board, new Vector2Int(-1, 0)).Count == 0, "the core and power-up spheres give no type");
            board.Snowballs.Add(new Vector2Int(1, -1));   // the pair's partner freezes: the Fire beside it now stands alone, and the snowball is never struck
            alone.Add(new Vector2Int(1, 0));
            expect(ArcRules.Targets(board, new Vector2Int(2, -3)).SetEquals(alone), "a snowball keeps no sphere company and is never struck");
            expect(ArcRules.Targets(board, new Vector2Int(1, -1)).Count == 0, "a snowball gives no type");
            board.Infested.Add(new Vector2Int(-2, 2)); board.Smogged.Add(new Vector2Int(2, -3));
            expect(ArcRules.Targets(board, new Vector2Int(1, 0)).SetEquals(alone), "aliens and smog don't hide the type underneath");
        }
    }
}
