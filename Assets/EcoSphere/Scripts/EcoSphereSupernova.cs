using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // Supernova in play (definition: SupernovaModifierDefinition). Each fired shot that ends its turn with no match (power-up
    // spheres never count) raises the core's stage by one: the core jolts (harder each stage, then keeps trembling), new cracks
    // spread across it (drawn in code, wider and hotter each stage) and the rumble plays. At the last stage the core explodes:
    // the blast, every remaining sphere flung outward off the screen, and the level is lost.
    public sealed partial class EcoSpherePrototype
    {
        SupernovaModifierDefinition supernova;
        bool supernovaShot;   // the shot in flight counts if it makes no match
        float supernovaJolt = -100;   // when the last jolt began
        Transform crackRoot;
        readonly List<Vector3[]> cracks = new List<Vector3[]>();
        internal int SupernovaStage { get; private set; }
        internal int SupernovaCracks => cracks.Count;
        internal bool SupernovaExploded { get; private set; }
        internal int SupernovaFlung { get; private set; }
        internal Vector3 CoreShake { get; private set; }
        internal SupernovaModifierDefinition Supernova => supernova;
        GameObject CoreVisual => coreSphere;

        void ApplySupernova()
        {
            if (preparedWorld == null || starfall) return;
            foreach (var modifier in preparedWorld.ModifierDefinitions) if (modifier is SupernovaModifierDefinition definition) supernova = definition;
            if (!supernova) return;
            supernova.Validate();
            StartCoroutine(SupernovaTremble());
        }

        // Fire(): whether this shot can raise the stage (power-up spheres never do).
        void MarkSupernovaShot() => supernovaShot = supernova && !IsPowerupAmmo(loadedType);

        // PassRound(): a counted shot that made no match raises the stage; the last stage explodes and loses the level.
        IEnumerator SupernovaTurn(bool matched)
        {
            bool counts = supernovaShot && !matched; supernovaShot = false;
            if (!supernova || !counts || failed || SupernovaExploded) yield break;
            SupernovaStage++;
            supernovaJolt = Time.time;
            if (SupernovaStage >= supernova.unmatchedShotsToExplode) { yield return Explode(); yield break; }
            if (levelAudio) levelAudio.PlayEffect(supernova.rumbleSound);
            status.text = "THE CORE IS UNSTABLE";
            AddCracks(SupernovaStage);
            ShowCracks();
        }

        // The core shakes: a constant tremble growing with the stage, plus a jolt after each unmatched shot that eases out.
        IEnumerator SupernovaTremble()
        {
            float seed = (preparedWorld.seed & 1023) * .37f;
            while (supernova && !SupernovaExploded)
            {
                var core = CoreVisual;
                if (core && SupernovaStage > 0)
                {
                    float since = Time.time - supernovaJolt;
                    float jolt = since < supernova.shakeSeconds ? supernova.shakePerStage * SupernovaStage * Mathf.Pow(1 - since / supernova.shakeSeconds, 2) : 0;
                    float amount = (supernova.tremblePerStage * SupernovaStage + jolt) * Radius;
                    float t = Time.time * supernova.shakeFrequency;
                    CoreShake = new Vector3(Mathf.PerlinNoise(t, seed) * 2 - 1, Mathf.PerlinNoise(seed, t) * 2 - 1, 0) * amount;
                    core.transform.localPosition = CoreShake;   // the core sits at the cluster's centre
                }
                yield return null;
            }
        }

        // Cracks for one stage, from the world seed so the same level cracks the same way (and Time Warp can redraw them).
        // A crack starts near the centre or branches off an earlier one, then zig-zags outward to near the rim.
        void AddCracks(int stage)
        {
            var random = new System.Random(preparedWorld.seed ^ 0x5e9a ^ (stage * 7919));
            float rim = Radius * .93f;
            for (int i = 0; i < supernova.cracksPerStage; i++)
            {
                Vector2 start, heading;
                if (cracks.Count > 0 && random.NextDouble() < supernova.branchChance)
                {
                    var parent = cracks[random.Next(cracks.Count)];
                    start = parent[Mathf.Clamp(1 + random.Next(parent.Length - 2), 0, parent.Length - 1)];
                    float turn = (float)(30 + random.NextDouble() * 30) * (random.Next(2) == 0 ? -1 : 1);
                    heading = Quaternion.Euler(0, 0, turn) * (start.sqrMagnitude > 1e-6f ? start.normalized : Vector2.up);
                }
                else
                {
                    float angle = (float)(random.NextDouble() * Mathf.PI * 2);
                    start = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (float)(random.NextDouble() * Radius * .2f);
                    heading = new Vector2(Mathf.Cos(angle + .4f), Mathf.Sin(angle + .4f));
                }
                var points = new List<Vector3> { start };
                float step = Mathf.Max(Radius * .08f, (rim - start.magnitude) / supernova.crackSegments);
                var at = start;
                for (int s = 0; s < supernova.crackSegments * 2 && at.magnitude < rim; s++)
                {
                    var outward = at.sqrMagnitude > 1e-6f ? at.normalized : heading;
                    heading = ((Vector2)(Quaternion.Euler(0, 0, (float)((random.NextDouble() * 2 - 1) * supernova.crackJag)) * Vector2.Lerp(heading, outward, .35f))).normalized;
                    at += heading * step * (float)(.8 + random.NextDouble() * .4);
                    if (at.magnitude > rim) at = at.normalized * rim;
                    points.Add(at);
                }
                if (points.Count >= 2) cracks.Add(points.ToArray());
            }
        }

        // Draws every crack on the core, each a dark edge with molten light inside, both sized and colored for the stage.
        void ShowCracks()
        {
            if (crackRoot) Destroy(crackRoot.gameObject);
            var core = CoreVisual;
            if (!core || cracks.Count == 0) return;
            crackRoot = new GameObject("Supernova cracks").transform;
            crackRoot.SetParent(core.transform, false);
            crackRoot.localPosition = new Vector3(0, 0, -.5f * VisualScale);   // over the core's face and its icon
            float width = supernova.WidthAt(SupernovaStage) * Radius;
            var taper = new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, .3f));
            foreach (var crack in cracks)
            {
                var edge = Line("Crack edge", crackRoot, supernova.crackEdgeColor, width * 1.8f, 6);
                var glow = Line("Crack glow", crackRoot, supernova.GlowAt(SupernovaStage), width, 7);
                foreach (var line in new[] { edge, glow })
                {
                    line.positionCount = crack.Length; line.SetPositions(crack); line.widthCurve = taper;
                    line.numCapVertices = 2; line.numCornerVertices = 2; line.gameObject.layer = core.layer;
                }
                edge.widthMultiplier = width * 1.8f; glow.widthMultiplier = width;
            }
        }

        // The core explodes: the blast, every sphere flung outward off the screen, and the level is lost.
        IEnumerator Explode()
        {
            SupernovaExploded = true;
            var core = CoreVisual;
            Vector3 center = core ? core.transform.position : cluster.position;
            if (supernova.explosion)
            {
                int range = Mathf.Max(1, Mathf.RoundToInt(supernova.explosionDiameters / Mathf.Max(.01f, supernova.explosion.diameters)));
                StartCoroutine(PlayBlast(supernova.explosion, cluster.InverseTransformPoint(center), range, withSound: false));
            }
            if (crackRoot) Destroy(crackRoot.gameObject);
            if (core) core.SetActive(false);   // blown apart (kept, hidden, as Starfall hides it: other code still refers to it)
            if (halo) halo.gameObject.SetActive(false);
            FailLevel(supernova.failMessage, supernova.explosionSound);   // the supernova sound, then Creation Failed
            var random = new System.Random(preparedWorld.seed ^ 0x6e0f);
            foreach (var entry in visuals)
            {
                if (!entry.Value) continue;
                var sphere = entry.Value.transform;
                Vector2 away = sphere.position - center;
                if (away.sqrMagnitude < 1e-6f) away = Random.insideUnitCircle;
                float speed = Mathf.Lerp(supernova.flingSpeed.x, supernova.flingSpeed.y, (float)random.NextDouble());
                float spin = ((float)random.NextDouble() * 2 - 1) * supernova.flingSpin;
                sphere.SetParent(transform, true);
                StartCoroutine(Fling(sphere.gameObject, away.normalized * speed, spin));
                SupernovaFlung++;
            }
            visuals.Clear(); board.Cells.Clear();
            foreach (var marks in board.SphereMarks) marks.Clear();
            yield return null;
        }

        IEnumerator Fling(GameObject sphere, Vector2 velocity, float spin)
        {
            for (float t = 0; t < supernova.flingSeconds && sphere; t += Time.deltaTime)
            {
                sphere.transform.position += (Vector3)(velocity * Time.deltaTime);
                sphere.transform.Rotate(0, 0, spin * Time.deltaTime, Space.World);
                yield return null;
            }
            if (sphere) Destroy(sphere);
        }

        // Time Warp: the stage as a shot is fired, and putting it back (the cracks redrawn for that stage).
        System.Action CaptureSupernova()
        {
            if (!supernova) return null;
            int stage = SupernovaStage;
            return () =>
            {
                SupernovaStage = stage; supernovaShot = false; cracks.Clear();
                for (int s = 1; s <= stage; s++) AddCracks(s);
                ShowCracks();
            };
        }
    }
}
