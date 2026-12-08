using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // Beam-role power-up spheres (SphereDefinition.FiresBeam: the Plasma Beam). Firing one doesn't launch the sphere: a straight beam
    // runs from the muzzle along the aim, through every sphere in its single-sphere-wide line, until it reaches the core, a wall or the
    // ceiling (no ricochet). Beamed spheres are lost without reward (LoseWithoutReward); what that cuts off falls away as an ordinary
    // breakaway. Defense Grid drones don't stop it: each in its path is knocked aside. The beam starts as a thin line, grows to its
    // widest over beamGrowSeconds, then shrinks away; the whole lasts as long as its sound. Then the sphere is spent.
    public sealed partial class EcoSpherePrototype
    {
        // For the checks: the last beam's start and end, the spheres it destroyed, and its line while it shows.
        internal Vector2 LastBeamStart { get; private set; }
        internal Vector2 LastBeamEnd { get; private set; }
        internal readonly HashSet<Vector2Int> LastBeamed = new HashSet<Vector2Int>();
        internal LineRenderer LastBeamLine { get; private set; }
        internal int BeamsFired { get; private set; }
        // How thin the beam starts and ends, as a share of its widest.
        const float BeamThinShare = .08f;

        // The aim guide for a beam: one straight line to where the beam would stop.
        List<Vector2> BeamPath(Vector2 muzzle, Vector2 heading)
        {
            aimPoints.Clear();
            aimPoints.Add(muzzle); aimPoints.Add(muzzle + heading.normalized * LaserDistance(muzzle, heading.normalized, false));
            return aimPoints;
        }

        IEnumerator FireBeam()
        {
            var definition = Definition(loadedType);
            status.text = "PLASMA BEAM";
            Vector2 heading = direction.normalized;
            Vector2 origin = (Vector2)loaded.transform.position + heading * (.55f * VisualScale);
            float distance = LaserDistance(origin, heading, false);
            LastBeamStart = origin; LastBeamEnd = origin + heading * distance; BeamsFired++;
            if (levelAudio) levelAudio.PlayEffect(definition.beamSound);
            float widest = definition.beamWidth * Radius * 2;
            KnockDronesFromBeam(origin, heading, distance, widest * .5f);
            var hit = new List<Vector2Int>();
            foreach (var entry in board.Cells)
                if (BoardRules.Sweep(origin, heading, cluster.TransformPoint(BoardRules.Position(entry.Key)), Radius, distance, out _)) hit.Add(entry.Key);
            ResolveAfterLoss(true, LoseWithoutReward(hit, LastBeamed));
            RefreshFreedGlows();
            yield return DrawBeam(definition, origin, LastBeamEnd, widest);
            if (loaded) { Destroy(loaded); loaded = null; }   // spent
            StartCoroutine(FinishTurn());
        }

        // Thin, growing to `widest` over beamGrowSeconds, then shrinking away for the rest of the sound.
        IEnumerator DrawBeam(SphereDefinition definition, Vector2 from, Vector2 to, float widest)
        {
            var beam = Line("Plasma beam", transform, definition.beamColor, widest * BeamThinShare, 12);
            beam.positionCount = 2;
            beam.SetPosition(0, new Vector3(from.x, from.y, -1)); beam.SetPosition(1, new Vector3(to.x, to.y, -1));
            LastBeamLine = beam;
            float total = definition.beamSound.length, grow = definition.beamGrowSeconds;
            for (float t = 0; t < total; t += Time.deltaTime)
            {
                float share = t < grow ? Mathf.Lerp(BeamThinShare, 1, Mathf.SmoothStep(0, 1, t / grow))
                    : Mathf.Lerp(1, 0, Mathf.SmoothStep(0, 1, (t - grow) / Mathf.Max(.0001f, total - grow)));
                beam.startWidth = beam.endWidth = widest * share;
                yield return null;
            }
            Destroy(beam.gameObject);
        }
    }
}
