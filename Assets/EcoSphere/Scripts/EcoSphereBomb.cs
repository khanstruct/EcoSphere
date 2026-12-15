using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // Bomb-role power-up spheres. Its BlastTrigger says when it goes off: a Bomb the moment it attaches, a Landmine once a later shot
    // lands touching it or an alien lands on it (after its fuse: the fuse sound with its face flashing). Either way it destroys itself
    // and every sphere within its blast range
    // (SphereDefinition.blastRange; never the core): infested spheres (their aliens knocked off), lasers and other power-up spheres
    // included. Blasted spheres are lost like broken or eroded ones (LoseSphere): no points, no elements, no voice. Whatever the
    // blast cuts off from the core then falls away as an ordinary breakaway. The explosion is the sphere's BlastEffect.
    public sealed partial class EcoSpherePrototype
    {
        bool IsBomb(int type) => type >= 0 && Definition(type).role == SphereRole.Bomb && Definition(type).blastTrigger == BlastTrigger.OnAttach;
        bool IsLandmine(Vector2Int cell) => board.Cells.TryGetValue(cell, out int type) && type >= 0 &&
            Definition(type).role == SphereRole.Bomb && Definition(type).blastTrigger == BlastTrigger.WhenTouched;
        bool IsTimeBomb(Vector2Int cell) => board.Cells.TryGetValue(cell, out int type) && type >= 0 &&
            Definition(type).role == SphereRole.Bomb && Definition(type).blastTrigger == BlastTrigger.AfterTurns;

        // A Time Bomb whose countdown ran out (ResolveCountdowns): it explodes by the Bomb's rules, at its own range, and the
        // explosion plays out before the next counting-down sphere acts.
        IEnumerator ExplodeTimeBomb(Vector2Int cell)
        {
            status.text = "TIME BOMB";
            var effect = Definition(board.Cells[cell]).blast;
            Detonate(cell, asShot: false);
            yield return new WaitForSeconds(effect.Duration * .5f);
        }

        // For the checks: landmines set off so far and the fuse flashes shown.
        internal int LandminesTriggered { get; private set; }
        internal int FuseFlashesShown { get; private set; }
        // The last explosion, for the checks: where the bomb attached, the cells it destroyed and its animation.
        internal Vector2Int? LastBlastCell { get; private set; }
        internal readonly HashSet<Vector2Int> LastBlasted = new HashSet<Vector2Int>();
        internal SpriteRenderer LastBlastEffect { get; private set; }

        // Every cell within `range` steps of `center`, the center included.
        static HashSet<Vector2Int> CellsWithin(Vector2Int center, int range)
        {
            var reached = new HashSet<Vector2Int> { center };
            var edge = new List<Vector2Int> { center };
            for (int step = 0; step < range; step++)
            {
                var next = new List<Vector2Int>();
                foreach (var cell in edge) foreach (var direction in BoardRules.Directions) if (reached.Add(cell + direction)) next.Add(cell + direction);
                edge = next;
            }
            return reached;
        }

        // The shot that just attached at `cell` is a bomb: it explodes, then the turn goes on like any shot that made no match.
        void ResolveBlast(Vector2Int cell)
        {
            Detonate(cell);
            StartCoroutine(FinishTurn());
        }

        // The landmines touching `cell` (where a shot just attached), which that shot sets off.
        List<Vector2Int> LandminesTouching(Vector2Int cell)
        {
            var mines = new List<Vector2Int>();
            foreach (var direction in BoardRules.Directions) if (IsLandmine(cell + direction)) mines.Add(cell + direction);
            return mines;
        }

        // A shot landed touching landmines: they go off in place of the shot's own resolution (it's caught in their blast), then
        // the turn goes on.
        IEnumerator ResolveLandmines(List<Vector2Int> mines)
        {
            yield return SetOffLandmines(mines);
            StartCoroutine(FinishTurn());
        }

        // Each landmine's fuse plays together, then each still on the board explodes, by the Bomb's rules.
        IEnumerator SetOffLandmines(List<Vector2Int> mines)
        {
            LandminesTriggered += mines.Count;
            float fuse = 0; var played = new HashSet<AudioClip>(); var flashes = new List<Coroutine>();
            foreach (var mine in mines)
            {
                var definition = Definition(board.Cells[mine]);
                if (!definition.fuseSound) continue;
                if (played.Add(definition.fuseSound) && levelAudio) levelAudio.PlayEffect(definition.fuseSound);
                fuse = Mathf.Max(fuse, definition.fuseSound.length);
                flashes.Add(StartCoroutine(FlashFuse(visuals[mine], definition)));
            }
            if (fuse > 0) yield return new WaitForSeconds(fuse);
            // The flashes end with the fuse; they leave before the blast so the mines dissolve as plain badges.
            foreach (var flash in flashes) StopCoroutine(flash);
            foreach (var mine in mines) if (visuals.TryGetValue(mine, out var sphere)) RemoveFuseFlash(sphere);
            foreach (var mine in mines) if (IsLandmine(mine)) Detonate(mine);
        }

        // The fuse flash shows `fuseFlashes` times, evenly across the fuse sound, over the sphere's icon.
        IEnumerator FlashFuse(GameObject sphere, SphereDefinition definition)
        {
            var icon = sphere ? sphere.GetComponent<SphereAppearance>().icon : null;
            if (!icon || !definition.fuseFlash || definition.fuseFlashes <= 0) yield break;
            var iconRenderer = icon.GetComponent<SpriteRenderer>();
            var flash = new GameObject("Fuse flash").AddComponent<SpriteRenderer>();
            flash.transform.SetParent(icon, false); flash.transform.localPosition = new Vector3(0, 0, -.001f);
            flash.sprite = definition.fuseFlash; flash.sortingOrder = iconRenderer.sortingOrder + 1; flash.gameObject.layer = icon.gameObject.layer;
            flash.transform.localScale = Vector3.one * iconRenderer.sprite.bounds.size.x / definition.fuseFlash.bounds.size.x;
            float beat = definition.fuseSound.length / definition.fuseFlashes;
            for (int i = 0; i < definition.fuseFlashes && flash; i++)
            {
                flash.enabled = true; FuseFlashesShown++;
                yield return new WaitForSeconds(beat * .5f);
                if (flash) flash.enabled = false;
                yield return new WaitForSeconds(beat * .5f);
            }
            if (flash) Destroy(flash.gameObject);
        }

        // Detached first, so nothing gathering the sphere's renderers this frame (its dissolve) finds a flash about to be destroyed.
        static void RemoveFuseFlash(GameObject sphere)
        {
            foreach (var flash in sphere.GetComponentsInChildren<SpriteRenderer>(true))
                if (flash.name == "Fuse flash") { flash.transform.SetParent(null); Destroy(flash.gameObject); }
        }

        // The bomb at `cell` explodes by the Bomb's rules: everything in range but the core is lost, what that cuts off falls away.
        // A blast standing in for a shot's resolution (Bomb, Landmine) lets the smog spread as a missed shot would; a Time Bomb going
        // off at the turn's end doesn't, the shot having already had its turn.
        void Detonate(Vector2Int cell, bool asShot = true)
        {
            var definition = Definition(board.Cells[cell]);
            Vector3 center = visuals[cell].transform.localPosition;
            LastBlastCell = cell;
            bool clearedSmog = LoseWithoutReward(CellsWithin(cell, definition.blastRange), LastBlasted);
            StartCoroutine(PlayBlast(definition.blast, center, definition.blastRange));
            ResolveAfterLoss(asShot, clearedSmog);
        }

        // Destroys the spheres in `cells` (never the core) the way broken or eroded ones go: no points, elements or voice. Blasts and
        // beams share it. `record` collects what was destroyed; true when any of them were under smog.
        bool LoseWithoutReward(IEnumerable<Vector2Int> cells, HashSet<Vector2Int> record)
        {
            record.Clear();
            bool clearedSmog = false;
            foreach (var target in cells)
            {
                if (!board.Cells.TryGetValue(target, out int type) || type < 0 || Definition(type).role == SphereRole.Core) continue;
                clearedSmog |= board.Smogged.Contains(target);
                record.Add(target);
                if (IsSnowball(target)) ShatterSnowball(target); else LoseSphere(target, null);
            }
            return clearedSmog;
        }

        // After spheres were destroyed without reward: what that cut off falls away as an ordinary breakaway (points, elements, voice,
        // power-up), and the shot otherwise counts as one with no match.
        // `matched`: spheres this shot already matched (the Arc Beam matches before its arcs); their points stay in the resolution.
        void ResolveAfterLoss(bool asShot, bool clearedSmog, int matched = 0)
        {
            if (matched == 0) resolutionSpherePoints.Clear();
            lastMatch = matched;
            var released = FallingAfterBreak(); lastRelease = released.Count;
            RecordResolution(matched, lastRelease, shotRicochets);
            BreakAway(released, resolutionSpherePoints);
            if (asShot) SpreadSmog(matched > 0, clearedSmog);   // a blast that clears smog keeps it from spreading, as a cleared cloud does
            if (levelAudio) { levelAudio.Resolve(matched, lastRelease); shotHasElementCallout = levelAudio.AnnounceResolution(resolutionSpherePoints); }
            AwardPowerups(resolutionSpherePoints);
            RefreshFreedGlows();
            complete = BoardCleared;
        }

        // Plays the explosion once on the board, in front of the spheres; the sound may run on after the last frame. It is drawn at
        // its set size for each ring of reach (a range-2 blast twice as wide).
        IEnumerator PlayBlast(BlastEffect effect, Vector3 localCenter, int range, bool withSound = true)
        {
            if (levelAudio && withSound) levelAudio.PlayEffect(effect.sound);
            var frames = effect.Frames;
            var blast = SpritePart("Bomb blast", frames[0], cluster, new Vector3(localCenter.x, localCenter.y, -Radius * 2), effect.diameters * Radius * 2 * range, 20);
            blast.gameObject.layer = cluster.gameObject.layer;
            LastBlastEffect = blast;
            foreach (var frame in frames)
            {
                blast.sprite = frame;
                yield return new WaitForSeconds(1 / effect.framesPerSecond);
            }
            Destroy(blast.gameObject);
        }
    }
}
