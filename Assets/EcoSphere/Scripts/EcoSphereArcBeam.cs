using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // Arc-role power-up spheres (SphereDefinition.StrikesIsolated: the Arc Beam). When the shot hits, it settles into the cell beside
    // it and takes the type of the one touching sphere it was heading at most directly (MorphRules, as the Morph chooses): unlike the
    // Prismatic Shot it matches only that type. Its match resolves as for any shot of that type (points and elements included), and
    // then the shot is destroyed whether or not it matched. Erratic arcs then leap from where it was to every isolated sphere of that
    // type (ArcRules), nearest first, each to the arc sound; each struck sphere is lost when its arc ends, without reward
    // (LoseWithoutReward, as blasts and beams). What the match and the arcs cut off falls away as one ordinary breakaway. With no
    // type to take (only the core or power-ups touching) or no isolated kin, the shot fizzles with one spark. The electricity sounds
    // once as it hits, then once for each sphere struck.
    public sealed partial class EcoSpherePrototype
    {
        bool StrikesIsolated(int type) => type >= 0 && Definition(type).StrikesIsolated;
        // For the checks: the last Arc shot's hit sphere and the spheres it destroyed, arcs drawn and sounds played, and the arcs showing.
        internal Vector2Int? LastArcHit { get; private set; }
        // The type the last Arc shot took (-1: none), where it settled, and how many spheres its match removed (itself included).
        internal int LastArcType { get; private set; } = -1;
        internal Vector2Int? LastArcLanding { get; private set; }
        internal int LastArcMatch { get; private set; }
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
            ArcShots++; LastArcHit = hit; LastArced.Clear(); arcClearedSmog = false;
            LastArcType = -1; LastArcLanding = null; LastArcMatch = 0;
            resolutionSpherePoints.Clear(); lastMatch = 0;
            Vector2 heading = cluster.InverseTransformDirection(projectileDirection);
            Vector2 source = cluster.TransformPoint(BoardRules.Position(hit));
            int type;
            bool settles = TryChooseAttachCell(hit, out var landing);   // from the shot's position, before it leaves the flight
            var shot = projectile; projectile = null;
            if (settles && MorphRules.Choose(board, landing, heading, out _, out type))
            {
                // It settles as that type and matches as any shot of it would, then is destroyed once the match has resolved.
                shot.transform.SetParent(cluster, false); shot.transform.localPosition = BoardRules.Position(landing);
                board.Cells.Add(landing, type); visuals.Add(landing, shot);
                LastArcType = type; LastArcLanding = landing;
                var matches = board.MatchFrom(landing);
                if (matches.Count > 0)
                {
                    lastMatch = LastArcMatch = matches.Count; matchedCount += matches.Count;
                    RemoveCells(matches, ElementScoring.MatchRate(matches.Count), matchOrigin: landing, voicePoints: resolutionSpherePoints);
                }
                if (visuals.TryGetValue(landing, out var still) && still == shot) { visuals.Remove(landing); board.Cells.Remove(landing); Destroy(shot); }
                // Arcs leap from the sphere it hit, or from where the shot was once its match took that sphere too.
                impact = cluster.TransformPoint(BoardRules.Position(landing));
                if (!board.Cells.ContainsKey(hit)) source = impact;
            }
            else
            {
                if (shot) Destroy(shot);   // nowhere to settle, or nothing touching with a type: spent on impact
                if (ArcRules.TargetType(board, hit, out type)) LastArcType = type;
            }
            var targets = new List<Vector2Int>(type >= 0 ? ArcRules.Isolated(board, type) : new HashSet<Vector2Int>());
            targets.Sort((a, b) => Distance(a).CompareTo(Distance(b)));
            float Distance(Vector2Int cell) => ((Vector2)cluster.TransformPoint(BoardRules.Position(cell)) - source).sqrMagnitude;
            PlayArcSound(definition);   // the hit
            if (targets.Count == 0 && lastMatch == 0)
            {
                ArcFizzles++;
                yield return Arc(definition, impact, source);
            }
            else if (targets.Count > 0)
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
            ResolveAfterLoss(true, arcClearedSmog, lastMatch);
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
