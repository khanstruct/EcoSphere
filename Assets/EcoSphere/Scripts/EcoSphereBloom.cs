using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // Bloom in play (definition: BloomModifierDefinition; rules: BloomRules). After the cluster turns on a blooming shot, six
    // petals slide out of the core one after another, each pushing its wedge outward; new spheres appear beneath them, then the
    // petals fall away like leaves. Nothing matches; a sphere a seam cuts off falls as a breakaway. The game-over check that
    // follows catches spheres pushed into the edges.
    public sealed partial class EcoSpherePrototype
    {
        // Petals start behind the core and finish in front of the new spheres (local depth in the cluster).
        const float PetalStartDepth = .45f, PetalEndDepth = -.6f, FallingPetalDepth = -1.2f;
        const int PetalSortingOrder = 7;
        BloomModifierDefinition bloom;
        System.Random bloomRandom;
        int shotsSinceBloom, growingPetals;
        readonly List<SpriteRenderer> fallingPetals = new List<SpriteRenderer>();
        internal int Blooms { get; private set; }
        internal float LastBloomSeconds { get; private set; }   // measured, from the sound starting to the last petal out
        internal int[] LastPetalOrder { get; private set; }
        internal readonly List<float> LastPetalStarts = new List<float>();   // when each petal (in order) started growing, from the sound
        internal IReadOnlyList<SpriteRenderer> FallingPetals => fallingPetals;
        internal Dictionary<Vector2Int, int> LastBloomBefore { get; private set; }   // the board as the last bloom began
        internal int LastBloomScoreBefore { get; private set; }
        internal int LastBloomReleased { get; private set; }   // spheres the last bloom's seams cut off

        void ApplyBloom()
        {
            if (preparedWorld == null) return;
            foreach (var modifier in preparedWorld.ModifierDefinitions) if (modifier is BloomModifierDefinition definition) bloom = definition;
            if (!bloom) return;
            bloom.Validate(); bloomRandom = new System.Random(preparedWorld.seed ^ 0xb100);
        }

        // Time Warp: the shots toward the next bloom as a shot is fired, and putting them back.
        System.Action CaptureBloom()
        {
            if (!bloom) return null;
            int since = shotsSinceBloom;
            return () => shotsSinceBloom = since;
        }

        IEnumerator BloomTurn()
        {
            if (!bloom || ++shotsSinceBloom < bloom.shotsPerBloom) yield break;
            shotsSinceBloom = 0;
            yield return Bloom();
        }

        IEnumerator Bloom()
        {
            status.text = "BLOOMING";
            LastBloomBefore = new Dictionary<Vector2Int, int>(board.Cells); LastBloomScoreBefore = score;
            var moves = BloomRules.Push(board.Cells.Keys);
            var from = new Dictionary<Vector2Int, Vector2Int>(); foreach (var move in moves) from[move.Value] = move.Key;
            board.MoveSpheres(moves); RemapSphereObjects(moves);
            var order = BloomRules.PetalOrder(cluster.eulerAngles.z, bloom.firstPetalDegrees); LastPetalOrder = order;
            float started = Time.time; LastPetalStarts.Clear();
            if (levelAudio) levelAudio.PlayEffect(bloom.growSound);
            var petals = new List<SpriteRenderer>();
            for (int n = 0; n < order.Length; n++)
            {
                int wedge = order[n];
                var wedgeSpheres = new List<(Transform sphere, Vector2Int from, Vector2Int to)>();
                foreach (var entry in from)
                    if (BloomRules.Wedge(entry.Value) == wedge && visuals.TryGetValue(entry.Key, out var sphere) && sphere) wedgeSpheres.Add((sphere.transform, entry.Value, entry.Key));
                var petal = SpritePart("Bloom petal " + (n + 1), bloom.petal, cluster, new Vector3(0, 0, PetalStartDepth), Radius * 2 * bloom.petalSize, PetalSortingOrder);
                petal.transform.localRotation = Quaternion.Euler(0, 0, wedge * 60 - 90);   // the stem toward the core
                petals.Add(petal);
                StartCoroutine(GrowPetal(petal, BoardRules.Directions[wedge], wedgeSpheres, started + n * bloom.PetalStagger, started));
            }
            while (growingPetals > 0) yield return null;
            LastBloomSeconds = Time.time - started;
            // New spheres of the types still in play grow beneath the petals. They never make a match here.
            var types = new List<int>(new HashSet<int>(ElementTypes())); if (types.Count == 0) types.AddRange(activeSphereTypes); types.Sort();
            foreach (var direction in BoardRules.Directions)
            {
                int type = types[bloomRandom.Next(types.Count)];
                board.Cells[direction] = type;
                visuals[direction] = MakeSphere(Definition(type).displayName + " " + direction, type, cluster, BoardRules.Position(direction));
            }
            // A sphere held only across a seam is cut off by it and falls away as a breakaway, as anything a laser frees does.
            var loose = FallingAfterBreak(); LastBloomReleased = loose.Count;
            if (loose.Count > 0) BreakAway(loose);
            foreach (var sphere in visuals) if (sphere.Value) sphere.Value.name = Definition(board.Cells[sphere.Key]).displayName + " " + sphere.Key;
            RefreshFreedGlows();
            Blooms++;
            foreach (var petal in petals) StartCoroutine(FallPetal(petal));
        }

        // One petal slides out from behind the core to its ring-1 cell, pushing its wedge one cell outward as it goes.
        IEnumerator GrowPetal(SpriteRenderer petal, Vector2Int direction, List<(Transform sphere, Vector2Int from, Vector2Int to)> wedge, float begins, float started)
        {
            growingPetals++;
            try
            {
                while (Time.time < begins) yield return null;
                LastPetalStarts.Add(Time.time - started);
                Vector3 full = petal.transform.localScale; Vector2 end = BoardRules.Position(direction);
                float seconds = bloom.PetalGrowSeconds;
                for (float t = 0; ; t += Time.deltaTime)
                {
                    float p = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / seconds));
                    if (petal)
                    {
                        petal.transform.localPosition = new Vector3(end.x * p, end.y * p, Mathf.Lerp(PetalStartDepth, PetalEndDepth, Mathf.Clamp01(p * 2 - .5f)));
                        petal.transform.localScale = full * Mathf.Lerp(.35f, 1, p);
                    }
                    foreach (var (sphere, from, to) in wedge)
                        if (sphere) { var a = BoardRules.Position(from); var b = BoardRules.Position(to); var point = Vector2.Lerp(a, b, p); sphere.localPosition = new Vector3(point.x, point.y, sphere.localPosition.z); }
                    if (t >= seconds) break;
                    yield return null;
                }
            }
            finally { growingPetals--; }
        }

        // A petal falls away like a leaf: drifting down, swaying side to side and rocking with the sway, fading before it lands.
        IEnumerator FallPetal(SpriteRenderer petal)
        {
            if (!petal) yield break;
            fallingPetals.Add(petal);
            var t0 = petal.transform; t0.SetParent(transform, true);
            Vector3 start = t0.position; start.z = FallingPetalDepth;
            float baseAngle = t0.eulerAngles.z, phase = Random.Range(0, Mathf.PI * 2), speed = bloom.fallSpeed * Random.Range(.8f, 1.2f);
            var color = petal.color;
            for (float t = 0; t < bloom.fallSeconds && petal; t += Time.deltaTime)
            {
                float sway = Mathf.Sin(phase + t * bloom.swayRate * Mathf.PI * 2);
                t0.position = start + new Vector3(sway * bloom.swayDistance, -speed * t, 0);
                t0.rotation = Quaternion.Euler(0, 0, baseAngle + sway * bloom.rockDegrees);
                color.a = 1 - Mathf.Clamp01((t / bloom.fallSeconds - bloom.fadeFrom) / (1 - bloom.fadeFrom));
                petal.color = color;
                yield return null;
            }
            fallingPetals.Remove(petal);
            if (petal) Destroy(petal.gameObject);
        }
    }
}
