using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // Transmute (PowerupDefinition.TransmutesTarget): a lasting Gear. While it lasts, a shot that settles (Place) never stays and
    // never matches: it melts into every sphere it touches, to its transmuteSound, and each becomes the shot's type. Drops of the
    // shot flow toward each of them, shrinking away, while the new sphere spreads over the old one from the side it flows in
    // (meltSeconds). The board is only changed, and the round resolves as one without a match (no erosion: the shot stayed
    // nowhere). Only ordinary ammo melts (SphereDefinition.AmmoEligible): a Laser, Bomb or other power-up shot acts as usual.
    // Every sphere it touches changes except the core: natural spheres (no longer the world's natural sphere: the player's call)
    // and power-up spheres on the board too. A sphere already of its type takes the drop and stays as it is. An infested sphere
    // changes under its alien, which stays; a smogged sphere changes under its smog, which stays (the change happens unseen);
    // frost stays; a snowball becomes a plain sphere. Conjoined copies (the Mirror Shot) melt together into everything they touch.
    public sealed partial class EcoSpherePrototype
    {
        // For the checks: shots melted, spheres changed, and the last melt's changed cells.
        internal int Melts { get; private set; }
        internal int Transmutations { get; private set; }
        internal IReadOnlyCollection<Vector2Int> LastTransmuted => lastTransmuted;
        internal bool Melting { get; private set; }
        readonly List<Vector2Int> lastTransmuted = new List<Vector2Int>();

        PowerupDefinition Transmuting => LastingWith(powerup => powerup.TransmutesTarget);

        // Whether a melting shot flows into the sphere in `cell` (every sphere but the core).
        bool MeltsInto(Vector2Int cell) =>
            board.Cells.TryGetValue(cell, out int current) && current >= 0 && Definition(current).role != SphereRole.Core;
        // Whether it changes that sphere to `type` (not already that plain sphere).
        bool CanTransmute(Vector2Int cell, int type) =>
            MeltsInto(cell) && (board.Cells[cell] != type || board.Snowballs.Contains(cell));

        // Place(): the settled shot (and its copies, `landed`) melts into the spheres it touches; false when it settles as usual.
        bool TryMelt(List<Vector2Int> landed)
        {
            var source = Transmuting;
            int type = loadedType;
            if (!source || type < 0 || !Definition(type).AmmoEligible) return false;
            var targets = new Dictionary<Vector2Int, Vector2Int>();   // each sphere it touches -> the shot flowing into it
            foreach (var cell in landed)
                foreach (var offset in BoardRules.Directions)
                {
                    var next = cell + offset;
                    if (!landed.Contains(next) && !targets.ContainsKey(next) && MeltsInto(next)) targets[next] = cell;
                }
            ready = false;
            StartCoroutine(Melt(source, type, landed, targets));
            return true;
        }

        sealed class MeltFlow
        {
            public Vector2Int cell; public bool changes, unseen;
            public GameObject old, grown, drop; public Vector3 from, entry;
            public readonly List<(Transform part, Vector3 position, Quaternion rotation, Vector3 scale)> riders =
                new List<(Transform, Vector3, Quaternion, Vector3)>();   // the alien (and its marker) carried over to the new sphere
        }

        IEnumerator Melt(PowerupDefinition source, int type, List<Vector2Int> landed, Dictionary<Vector2Int, Vector2Int> targets)
        {
            Melting = true; Melts++; lastTransmuted.Clear();
            if (levelAudio && source.transmuteSound) levelAudio.PlayEffect(source.transmuteSound);
            // The shot leaves the board at once; drops of it flow into each sphere it touches.
            foreach (var cell in landed)
            {
                board.Cells.Remove(cell);
                if (visuals.TryGetValue(cell, out var shot)) { visuals.Remove(cell); Remove(shot); }
            }
            var flows = new List<MeltFlow>();
            foreach (var target in targets)
            {
                var cell = target.Key;
                var flow = new MeltFlow { cell = cell, changes = CanTransmute(cell, type), unseen = board.Smogged.Contains(cell) };
                flow.from = BoardRules.Position(target.Value); flow.entry = Vector3.Lerp(BoardRules.Position(cell), flow.from, .5f);
                visuals.TryGetValue(cell, out flow.old);
                flow.drop = MakeSphere("Melting " + Definition(type).displayName, type, cluster, flow.from);
                if (flow.changes)
                {
                    board.Snowballs.Remove(cell);
                    board.Cells[cell] = type;   // its alien, smog and frost marks stay
                    board.Natural.Remove(cell);   // a natural sphere turned into the shot's type is no longer nature's
                    lastTransmuted.Add(cell);
                    // The alien rides over to the new sphere: held still beside it while the bodies change.
                    if (flow.old && aliens.TryGetValue(cell, out var alien) && alien)
                    {
                        var parts = new List<Transform> { alien.transform };
                        var marker = flow.old.transform.Find("Infestation host marker"); if (marker) parts.Add(marker);
                        foreach (var part in parts)
                        {
                            flow.riders.Add((part, part.localPosition, part.localRotation, part.localScale));
                            part.SetParent(cluster, true);
                        }
                    }
                    if (!flow.unseen)   // under smog the change happens unseen, at the end
                    {
                        flow.grown = MakeBoardSphere(cell, type);
                        flow.grown.transform.localPosition = flow.entry; flow.grown.transform.localScale = Vector3.one * .01f;
                    }
                }
                flows.Add(flow);
            }
            // The spheres are solid bodies, so the new one is kept in front of the old (toward the camera, -z) while it spreads:
            // its face stays ahead of the old one's as the old one is pushed back and shrinks away from the side the drop came in.
            float seconds = source.meltSeconds;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / seconds);
                foreach (var flow in flows)
                {
                    Vector3 centre = BoardRules.Position(flow.cell), away = centre - flow.entry;
                    if (flow.drop)   // the shot's drop runs into the sphere, thinning as it goes
                    {
                        flow.drop.transform.localPosition = Vector3.Lerp(flow.from, flow.entry, Mathf.Min(1, k * 1.6f)) + Vector3.back * Radius;
                        flow.drop.transform.localScale = Vector3.one * Mathf.Max(.01f, (1 - k) * .85f);
                    }
                    if (flow.grown && flow.old)   // consumed: pushed back from the drop's side, shrinking
                    {
                        flow.old.transform.localPosition = centre + away * (k * .6f) + Vector3.forward * (Radius * k);
                        flow.old.transform.localScale = Vector3.one * Mathf.Max(.01f, 1 - k);
                    }
                    if (flow.grown)   // the shot's type spreads over it from that side
                    {
                        float front = Mathf.Min(0, (2 * k - 1) * Radius) - .02f * Radius;
                        flow.grown.transform.localPosition = Vector3.Lerp(flow.entry, centre, k) + Vector3.forward * front;
                        flow.grown.transform.localScale = Vector3.one * Mathf.Max(.01f, k);
                    }
                }
                yield return null;
            }
            foreach (var flow in flows)
            {
                Remove(flow.drop);
                if (!flow.changes) continue;
                Remove(flow.old);   // with it its smog cover, made again below
                if (!flow.grown) flow.grown = MakeBoardSphere(flow.cell, type);
                flow.grown.transform.localPosition = BoardRules.Position(flow.cell); flow.grown.transform.localScale = Vector3.one;
                visuals[flow.cell] = flow.grown;
                foreach (var rider in flow.riders)
                    if (rider.part)
                    {
                        rider.part.SetParent(flow.grown.transform, false);
                        rider.part.localPosition = rider.position; rider.part.localRotation = rider.rotation; rider.part.localScale = rider.scale;
                    }
                if (board.Smogged.Contains(flow.cell) && smog) CoverWithSmog(flow.cell, false);
                if (board.Frosted.Contains(flow.cell)) FrostOverlay(flow.grown);
                Transmutations++;
            }
            Melting = false;
            RefreshFreedGlows();
            ResolveAttached(null, null, false);   // nothing matches: the board is only changed
        }
    }
}
