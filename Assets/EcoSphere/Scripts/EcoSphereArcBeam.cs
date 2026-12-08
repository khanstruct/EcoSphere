using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // Arc-role power-up spheres (SphereDefinition.StrikesIsolated: the Arc Beam). The shot never attaches or matches: the moment it hits
    // a sphere it is destroyed, and erratic arcs leap from that sphere to every isolated sphere of its type (ArcRules), nearest first,
    // each to the arc sound. Each struck sphere is lost when its arc ends, without reward (LoseWithoutReward, as blasts and beams);
    // what that cuts off falls away as an ordinary breakaway. Hitting a sphere with no type to give, or one with no isolated kin, the
    // shot fizzles with one spark. The electricity sounds once as it hits, then once for each sphere struck.
    public sealed partial class EcoSpherePrototype
    {
        bool StrikesIsolated(int type) => type >= 0 && Definition(type).StrikesIsolated;
        // For the checks: the last Arc shot's hit sphere and the spheres it destroyed, arcs drawn and sounds played, and the arcs showing.
        internal Vector2Int? LastArcHit { get; private set; }
        internal readonly HashSet<Vector2Int> LastArced = new HashSet<Vector2Int>();
        internal int ArcShots { get; private set; }
        internal int ArcsDrawn { get; private set; }
        internal int ArcFizzles { get; private set; }
        internal int ArcSoundsPlayed { get; private set; }
        internal readonly List<LineRenderer> LiveArcs = new List<LineRenderer>();
        const float ArcKinkSeconds = .03f;   // how often an arc's kinks jump
        bool arcClearedSmog;

        void PlayArcSound(SphereDefinition definition) { if (levelAudio) levelAudio.PlayEffect(definition.arcSound); ArcSoundsPlayed++; }

        // The Arc shot hit the sphere at `hit`, touching it at `impact`.
        IEnumerator StrikeArcs(Vector2Int hit, Vector2 impact)
        {
            var definition = Definition(loadedType);
            status.text = definition.displayName.ToUpperInvariant();
            var shot = projectile; projectile = null; if (shot) Destroy(shot);   // the shot is spent on impact
            ArcShots++; LastArcHit = hit; LastArced.Clear(); arcClearedSmog = false;
            Vector2 source = cluster.TransformPoint(BoardRules.Position(hit));
            var targets = new List<Vector2Int>(ArcRules.Targets(board, hit));
            targets.Sort((a, b) => Distance(a).CompareTo(Distance(b)));
            float Distance(Vector2Int cell) => ((Vector2)cluster.TransformPoint(BoardRules.Position(cell)) - source).sqrMagnitude;
            PlayArcSound(definition);   // the hit
            if (targets.Count == 0)
            {
                ArcFizzles++;
                yield return Arc(definition, impact, source);
            }
            else
            {
                yield return new WaitForSeconds(definition.arcStagger);   // the first strike's sound follows the hit's
                var strikes = new List<Coroutine>();
                foreach (var target in targets)
                {
                    // The hit sphere, when it is isolated itself, is struck where the shot touched it; the rest from its centre.
                    strikes.Add(StartCoroutine(StrikeOne(definition, target == hit ? impact : source, target)));
                    yield return new WaitForSeconds(definition.arcStagger);
                }
                foreach (var strike in strikes) yield return strike;
            }
            ResolveAfterLoss(true, arcClearedSmog);
            StartCoroutine(FinishTurn());
        }

        IEnumerator StrikeOne(SphereDefinition definition, Vector2 from, Vector2Int target)
        {
            PlayArcSound(definition);
            yield return Arc(definition, from, cluster.TransformPoint(BoardRules.Position(target)));
            var lost = new HashSet<Vector2Int>();
            arcClearedSmog |= LoseWithoutReward(new[] { target }, lost);
            LastArced.UnionWith(lost);
        }

        // One crackling arc: a glow with a bright core, its kinks jumping about a straight line (pinned at both ends) for arcSeconds.
        IEnumerator Arc(SphereDefinition definition, Vector2 from, Vector2 to)
        {
            float width = definition.arcWidth * Radius * 2, jitter = definition.arcJitter * Radius * 2;
            var glow = Line("Arc", transform, definition.arcColor, width, 13);
            var core = Line("Arc core", transform, definition.arcCoreColor, width / 3, 14);
            LiveArcs.Add(glow); ArcsDrawn++;
            Vector2 along = to - from, across = along.sqrMagnitude > 1e-6f ? new Vector2(-along.y, along.x).normalized : Vector2.up;
            int points = Mathf.Clamp(Mathf.CeilToInt(along.magnitude / (Radius * .5f)), 4, 48) + 1;
            glow.positionCount = core.positionCount = points;
            for (float t = 0, kink = 0; t < definition.arcSeconds; t += Time.deltaTime, kink -= Time.deltaTime)
            {
                if (kink <= 0)
                {
                    kink = ArcKinkSeconds;
                    for (int i = 0; i < points; i++)
                    {
                        float share = i / (float)(points - 1);
                        var point = from + along * share + across * (Random.Range(-1f, 1f) * jitter * Mathf.Sin(share * Mathf.PI));
                        glow.SetPosition(i, new Vector3(point.x, point.y, -1)); core.SetPosition(i, new Vector3(point.x, point.y, -1.01f));
                    }
                    float flash = Random.Range(.65f, 1);
                    glow.startColor = glow.endColor = definition.arcColor * new Color(1, 1, 1, flash);
                    core.startColor = core.endColor = definition.arcCoreColor * new Color(1, 1, 1, flash);
                }
                yield return null;
            }
            LiveArcs.Remove(glow);
            Destroy(glow.gameObject); Destroy(core.gameObject);
        }
    }
}
