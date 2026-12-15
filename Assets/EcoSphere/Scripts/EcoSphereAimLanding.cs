using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // What a sphere does to a shot that meets it, decided once (ResolveHit) for the live shot (AdvanceStraight) and for the full
    // targeting line's prediction, so the line and its landing outline follow exactly the rules the shot will.
    enum ShotHit { Crumbles, Smashes, PassesThrough, Strikes, Attaches, Breaks, Stays, Deflects }

    // Full targeting (TargetingLevel.Full, from Scope): the aim line follows the shot its whole way, through every bounce,
    // deflection, snowball and portal, to where it settles or leaves the screen, and a faint outline in the shot's colour marks the
    // cell it will settle in (none when it leaves, crumbles or strikes without attaching). With the Mirror Shot loaded either copy
    // may lead, so the line follows the cannon's centre and no outline is shown.
    public sealed partial class EcoSpherePrototype
    {
        // Far more than any path on the screen; the trace ends where the shot does.
        const float FullAimLength = 500;
        const int FullAimContacts = 64;
        readonly ShotTraceEnd aimEnd = new ShotTraceEnd();
        readonly List<Vector2> aimSegment = new List<Vector2>(16), aimSegmentBeyond = new List<Vector2>(16);
        readonly List<Vector2> aimCenters = new List<Vector2>(64);
        readonly List<Vector2Int> aimCells = new List<Vector2Int>(64);
        readonly HashSet<Vector2Int> aimPassed = new HashSet<Vector2Int>();
        LineRenderer landingOutline;
        // For the checks: the cell the full targeting line says the loaded shot will settle in, and the cell the last shot settled in.
        internal Vector2Int? PredictedLanding { get; private set; }
        internal Vector2Int? LastLandingCell { get; private set; }
        internal LineRenderer LandingOutline => landingOutline;

        ShotHit ResolveHit(Vector2Int hitCell, Vector2 impact, out Vector2Int landing)
        {
            landing = hitCell;
            if (CrumblesAgainst(hitCell, impact)) return ShotHit.Crumbles;
            if (SmashesOnHit(hitCell)) return ShotHit.Smashes;
            if (IsSnowball(hitCell)) return ShotHit.PassesThrough;
            if (StrikesIsolated(loadedType)) return ShotHit.Strikes;
            var target = hitCell == Vector2Int.zero ? null : Definition(board.Cells[hitCell]);
            var impactKind = ShotDeflection.Resolve(target, loadedType, SphereDamage.HitsOn(visuals.TryGetValue(hitCell, out var struck) ? struck : null));
            if (impactKind == ShotImpact.Attach) return TryChooseAttachCell(hitCell, impact, out landing) ? ShotHit.Attaches : ShotHit.Deflects;
            if (impactKind == ShotImpact.Break) return ShotHit.Breaks;
            if (TryChooseAttachCell(hitCell, impact, out var matchCell) && WouldMatch(matchCell, loadedType)) { landing = matchCell; return ShotHit.Stays; }
            return ShotHit.Deflects;
        }

        // The full line into aimPoints (and aimBeyondPoints past a portal), with PredictedLanding set.
        List<Vector2> TraceFullAim(Vector2 origin, Vector2 heading)
        {
            aimPoints.Clear(); aimBeyondPoints.Clear(); aimPassed.Clear(); PredictedLanding = null;
            var line = aimPoints;
            var field = FieldFor(loadedType); var blockers = DroneBlockers(ShotRadius); var portals = Portals; var bounds = PlayBounds;
            CollectAimSpheres();
            for (int leg = 0; leg < FullAimContacts; leg++)
            {
                ProjectileSimulation.Trace(origin, heading, FullAimLength, bounds, aimCenters, ShotReach, aimSegment, field, blockers, portals, aimSegmentBeyond, aimEnd, FullAimContacts);
                Append(line, aimSegment);
                if (aimSegmentBeyond.Count > 0) { line = aimBeyondPoints; Append(line, aimSegmentBeyond); }
                var contact = aimEnd.Contact; Vector2 impact = line[line.Count - 1];
                if (contact.Kind == ShotContactKind.Ceiling) { if (TryCeilingCell(impact, out var top)) PredictedLanding = top; break; }
                if (contact.Kind != ShotContactKind.Sphere) break;   // it leaves the screen (or the line ran out)
                var hitCell = aimCells[contact.SphereIndex];
                var outcome = ResolveHit(hitCell, impact, out var landing);
                if (outcome == ShotHit.Attaches || outcome == ShotHit.Stays || outcome == ShotHit.Smashes || outcome == ShotHit.Breaks) { PredictedLanding = landing; break; }
                if (outcome == ShotHit.Crumbles || outcome == ShotHit.Strikes) break;
                if (outcome == ShotHit.PassesThrough) { aimPassed.Add(hitCell); CollectAimSpheres(); }
                else
                {
                    // Deflected (or an attach with no free cell): bounce off the sphere it met, as the live shot does.
                    Vector2 normal = (impact - aimCenters[contact.SphereIndex]).normalized;
                    heading = BoardRules.Reflect(aimEnd.Direction, normal).normalized;
                }
                origin = impact + heading * .0001f;
            }
            return aimPoints;
        }

        // The spheres the prediction can meet: the board's, less the snowballs the shot will already have passed through.
        void CollectAimSpheres()
        {
            aimCenters.Clear(); aimCells.Clear();
            for (int i = 0; i < collisionSnapshot.Centers.Count; i++)
            {
                var cell = collisionSnapshot.CellAt(i);
                if (aimPassed.Contains(cell)) continue;
                aimCenters.Add(collisionSnapshot.Centers[i]); aimCells.Add(cell);
            }
        }

        static void Append(List<Vector2> line, List<Vector2> segment)
        {
            for (int i = 0; i < segment.Count; i++)
                if (line.Count == 0 || (line[line.Count - 1] - segment[i]).sqrMagnitude > 1e-8f) line.Add(segment[i]);
        }

        // Update(): the outline over the predicted cell while the full line shows; hidden otherwise.
        void ShowLandingOutline()
        {
            bool full = aim.enabled && Targeting >= TargetingLevel.Full && !Definition(loadedType).FiresBeam;
            if (!full) PredictedLanding = null;
            if (!full || !PredictedLanding.HasValue || ShotCopies > 1) { if (landingOutline) landingOutline.enabled = false; return; }
            var style = AmmoChamberStyle.Current;
            if (!landingOutline)
            {
                landingOutline = Line("Landing outline", transform, Color.white, style.landingOutlineWidth, 6);
                landingOutline.loop = true; landingOutline.useWorldSpace = true;
                landingOutline.positionCount = Mathf.Max(12, style.landingOutlineSegments);
            }
            landingOutline.enabled = true;
            Vector2 at = cluster.TransformPoint(BoardRules.Position(PredictedLanding.Value));
            int count = landingOutline.positionCount;
            for (int i = 0; i < count; i++)
            {
                float angle = i * Mathf.PI * 2 / count;
                landingOutline.SetPosition(i, new Vector3(at.x + Mathf.Cos(angle) * Radius, at.y + Mathf.Sin(angle) * Radius, -2));
            }
            var c = Definition(loadedType).color; c.a = style.landingOutlineAlpha;
            landingOutline.startColor = landingOutline.endColor = c;
        }
    }
}
