using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // Spheres that erupt on a miss (SphereDefinition.missEruption; Volcano: Lava). After a shot that makes no match, each kind of
    // erupting sphere on the board puts one of its eruption spheres beside a random one of its spheres: in a random cell next
    // to it, empty or holding another sphere (replaced), never one touching the core. What erupts is natural (BoardRules.Natural):
    // never offered as ammo, kept out of Chaos, Seed and the other effects natural spheres sit out, and discovered when released,
    // exactly like a world's natural placements.
    public sealed partial class EcoSpherePrototype
    {
        const int EruptionStreamSalt = 0x0e5017;
        System.Random eruptionRandom;
        // For the checks.
        internal int EruptionCount { get; private set; }
        internal (Vector2Int from, Vector2Int to)? LastEruption { get; private set; }

        // A shot of `shotType` made no match: every kind of erupting sphere erupts once. Like erosion, only an ordinary element
        // shot counts as a miss (a power-up shot doesn't), and nothing erupts while the board is frozen (Stasis).
        void EruptAfterMiss(int shotType)
        {
            ForgetEmptyNatural();
            if (LevelFrozen || shotType < 0 || !Definition(shotType).Matchable) return;
            var sources = new Dictionary<SphereDefinition, List<Vector2Int>>();
            foreach (var cell in board.Cells)
            {
                if (cell.Value < 0 || !board.CanMatch(cell.Key)) continue;   // infested or snowballed spheres don't erupt
                var definition = Definition(cell.Value);
                if (!definition.EruptsOnMiss) continue;
                if (!sources.TryGetValue(definition, out var list)) sources[definition] = list = new List<Vector2Int>();
                list.Add(cell.Key);
            }
            if (sources.Count == 0) return;
            eruptionRandom ??= new System.Random((preparedWorld != null ? preparedWorld.seed : 0) ^ EruptionStreamSalt);
            foreach (var kind in sources)
            {
                var choices = new List<(Vector2Int from, Vector2Int to)>();
                kind.Value.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));   // a stable order for the seeded pick
                foreach (var source in kind.Value)
                    foreach (var direction in BoardRules.Directions)
                        if (CanEruptInto(source + direction, kind.Key)) choices.Add((source, source + direction));
                if (choices.Count == 0) continue;
                var (from, to) = choices[eruptionRandom.Next(choices.Count)];
                Erupt(from, to, kind.Key);
            }
            RefreshFreedGlows();
        }

        // An empty cell, or one holding a sphere the eruption may replace: never one touching the core (as no natural sphere may),
        // nor another erupting sphere, one already of the eruption's kind, a snowball or a natural sphere.
        bool CanEruptInto(Vector2Int cell, SphereDefinition kind)
        {
            if (NaturalOccurrence.TouchesCore(cell)) return false;
            if (!board.Cells.TryGetValue(cell, out int type)) return true;
            if (type < 0 || board.Snowballs.Contains(cell) || IsNaturalPlacement(cell, type)) return false;
            var definition = Definition(type);
            return type != kind.missEruption.id && !definition.EruptsOnMiss;
        }

        void Erupt(Vector2Int from, Vector2Int cell, SphereDefinition kind)
        {
            var erupted = kind.missEruption;
            GameObject replaced = null;
            if (board.Cells.ContainsKey(cell))
            {
                // What rode on the replaced sphere goes with it.
                if (board.Infested.Contains(cell)) KnockOffAlien(cell, false);
                ReleaseSmog(cell);
                IceAgeRules.Release(board, cell);
                visuals.TryGetValue(cell, out replaced);
            }
            board.Cells[cell] = erupted.id;
            board.Natural.Add(cell);
            var sphere = MakeSphere(erupted.displayName + " " + cell, erupted.id, cluster, BoardRules.Position(from));
            visuals[cell] = sphere;
            visuals.TryGetValue(from, out var source);
            StartCoroutine(EruptionFlow(sphere, replaced, source, from, cell, kind));
            if (levelAudio && kind.eruptSound) levelAudio.PlayEffect(kind.eruptSound);
            EruptionCount++; LastEruption = (from, cell);
        }

        // The erupted sphere swells out of its source into its cell, over whatever it replaces, which goes once it is covered.
        // The source vibrates meanwhile (eruptShake), easing off as the eruption ends, and settles back on its cell.
        IEnumerator EruptionFlow(GameObject sphere, GameObject replaced, GameObject source, Vector2Int from, Vector2Int cell, SphereDefinition kind)
        {
            float seconds = kind.eruptSeconds, shake = kind.eruptShake * Radius * 2, rate = kind.eruptShakeRate * Mathf.PI * 2;
            Vector3 start = BoardRules.Position(from), end = BoardRules.Position(cell), front = new Vector3(0, 0, -.05f * VisualScale);
            Shaking.Add(source);
            for (float t = 0; t < seconds && sphere; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / seconds);
                sphere.transform.localPosition = Vector3.Lerp(start, end, k) + front * (1 - k);
                sphere.transform.localScale = Vector3.one * Mathf.Max(.01f, k);
                // Two unrelated rates across x and y, so it rattles rather than swaying along a line.
                if (source && SourceStill(source, from))
                    source.transform.localPosition = start + new Vector3(Mathf.Sin(t * rate), Mathf.Sin(t * rate * 1.37f + 1.1f), 0) * shake * (1 - k * k);
                yield return null;
            }
            if (sphere) { sphere.transform.localPosition = end; sphere.transform.localScale = Vector3.one; }
            if (source && SourceStill(source, from)) source.transform.localPosition = start;
            Shaking.Remove(source);
            if (replaced) Remove(replaced);
        }
        // Whether the erupting sphere still sits in its cell (a later shot may have matched it away or Chaos moved it).
        bool SourceStill(GameObject source, Vector2Int from) => visuals.TryGetValue(from, out var now) && now == source;
        // For the checks: erupting spheres vibrating now.
        internal readonly HashSet<GameObject> Shaking = new HashSet<GameObject>();

        // A natural mark stays with its sphere wherever it moves; once the sphere is gone the mark must not pass to whatever
        // later fills its cell. Called before each shot and after each miss.
        void ForgetEmptyNatural() => board.Natural.RemoveWhere(cell => !board.Cells.ContainsKey(cell));
    }
}
