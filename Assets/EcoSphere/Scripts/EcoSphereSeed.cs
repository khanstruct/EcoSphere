using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // The Seed (PowerupDefinition.GrowsRoots): an Ammo power-up that rides on the cannon's ammo (RidesAmmo) instead of replacing it.
    // While it is loaded, its roots overlay wraps the loaded sphere and leaves with the shot. When the seeded shot attaches beside
    // another sphere, roots grow from it along RootRules' path, one sphere per rootSecondsPerStep: each sphere they convert is slowly
    // taken over by the seed's type, growing in from the side the roots came from. Smog over a converted sphere is released (it is
    // revealed); frost stays on it. The core, infested spheres, snowballs, natural spheres and power-up spheres are never converted.
    // Its loop plays while the roots grow and stops the moment they stop; then the shot's matches resolve as usual.
    public sealed partial class EcoSpherePrototype
    {
        const string RootsName = "Roots";
        // For the checks: roots grown, the last roots' path, and the spheres they converted.
        internal int RootsGrown { get; private set; }
        internal int RootConversions { get; private set; }
        internal IReadOnlyList<RootStep> LastRoots { get; private set; } = new List<RootStep>();
        internal bool RootsGrowing { get; private set; }
        internal GameObject LoadedRoots => loadedRoots;

        PowerupDefinition LoadedSeed => LoadedRider is PowerupDefinition powerup && powerup.GrowsRoots ? powerup : null;

        // Every frame: the roots overlay sits on the loaded sphere while a Seed is loaded.
        GameObject rootedLoaded, loadedRoots;
        void SyncSeedRoots()
        {
            var seed = LoadedSeed;
            var target = seed && ready ? loaded : null;
            if (target == rootedLoaded && (!target || loadedRoots)) return;
            Remove(loadedRoots);
            rootedLoaded = target; loadedRoots = target ? RootsOverlay(seed, target.transform, Vector3.zero).gameObject : null;
        }

        // Firing: a loaded Seed's roots go with the shot.
        PowerupDefinition sownSeed;
        GameObject seededShot, shotRoots;
        void SowSeed()
        {
            sownSeed = LoadedSeed; seededShot = sownSeed ? loaded : null; shotRoots = sownSeed ? loadedRoots : null;
            if (!sownSeed) Remove(loadedRoots);
            rootedLoaded = loadedRoots = null;
        }

        // The Seed riding on the shot just attached at `cell`, if it is the seeded shot.
        PowerupDefinition TakeSeed(Vector2Int cell)
        {
            var seed = sownSeed && seededShot && visuals.TryGetValue(cell, out var visual) && visual == seededShot ? sownSeed : null;
            sownSeed = null; seededShot = null;
            if (!seed) DropRoots();
            return seed;
        }

        // The seeded shot's roots are gone without growing (or have finished).
        void DropRoots()
        {
            Remove(shotRoots); shotRoots = null;
        }

        // Roots grow from the attached seed shot; false if they have nowhere to grow (the shot resolves at once).
        bool GrowRoots(PowerupDefinition seed, Vector2Int start, HashSet<Vector2Int> cleansedInfestation, bool clearedSmog)
        {
            int type = board.Cells[start];
            var steps = RootRules.Plan(board, start, type, seed.rootConversions, seed.rootAttraction, cell => CanTakeRoot(cell, type));
            if (!steps.Exists(step => step.Converts)) return false;
            ready = false;
            StartCoroutine(GrowingRoots(seed, start, type, steps, cleansedInfestation, clearedSmog));
            return true;
        }

        // Whether the Seed may convert the sphere in `cell` to `type`.
        bool CanTakeRoot(Vector2Int cell, int type) =>
            board.Cells.TryGetValue(cell, out int current) && current >= 0 && current != type && Definition(current).Matchable &&
            !board.Infested.Contains(cell) && !board.Snowballs.Contains(cell) && !IsNaturalPlacement(cell, current);

        IEnumerator GrowingRoots(PowerupDefinition seed, Vector2Int start, int type, List<RootStep> steps, HashSet<Vector2Int> cleansedInfestation, bool clearedSmog)
        {
            RootsGrowing = true; RootsGrown++; LastRoots = steps;
            if (levelAudio && seed.rootsLoop) levelAudio.Loop(seed.rootsLoop);
            var overlays = new List<GameObject>();
            var from = start;
            foreach (var step in steps)
            {
                if (!visuals.TryGetValue(step.Cell, out var old) || !old) break;
                var roots = RootsOverlay(seed, cluster, BoardRules.Position(step.Cell)); overlays.Add(roots.gameObject);   // on the cell, not the sphere: it stays while the sphere changes
                if (step.Converts) yield return Convert(step.Cell, from, type, seed, roots);
                else yield return Fade(roots, seed.rootSecondsPerStep);
                from = step.Cell;
            }
            if (levelAudio && seed.rootsLoop && levelAudio.Looping == seed.rootsLoop) levelAudio.Loop(null);   // stops with the roots
            foreach (var overlay in overlays) Remove(overlay);
            DropRoots();
            RootsGrowing = false;
            RefreshFreedGlows();
            ResolveAttached(start, cleansedInfestation, clearedSmog);
        }

        // The sphere in `cell` is taken over by `type`: the new sphere grows over it from the side the roots come in.
        IEnumerator Convert(Vector2Int cell, Vector2Int from, int type, PowerupDefinition seed, SpriteRenderer roots)
        {
            ReleaseSmog(cell);   // smog-covered spheres are revealed
            var old = visuals[cell];
            board.Cells[cell] = type;
            Vector3 centre = BoardRules.Position(cell);
            Vector3 entry = Vector3.Lerp(centre, (Vector3)BoardRules.Position(from), .5f);
            var grown = MakeSphere(Definition(type).displayName + " " + cell, type, cluster, entry);
            visuals[cell] = grown;
            if (board.Frosted.Contains(cell)) FrostOverlay(grown);
            Vector3 front = new Vector3(0, 0, -.05f * VisualScale);
            float seconds = seed.rootSecondsPerStep;
            for (float t = 0; t < seconds && grown; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / seconds);
                grown.transform.localPosition = Vector3.Lerp(entry, centre, k) + front * (1 - k);
                grown.transform.localScale = Vector3.one * Mathf.Max(.01f, k);
                SetAlpha(roots, k);
                yield return null;
            }
            if (grown) { grown.transform.localPosition = centre; grown.transform.localScale = Vector3.one; }
            SetAlpha(roots, 1);
            if (old) Destroy(old);
            RootConversions++;
        }

        IEnumerator Fade(SpriteRenderer roots, float seconds)
        {
            for (float t = 0; t < seconds && roots; t += Time.deltaTime) { SetAlpha(roots, t / seconds); yield return null; }
            SetAlpha(roots, 1);
        }

        // Hidden at once, so nothing gathering the sphere's parts this frame (a match dissolving) finds it, and destroyed.
        static void Remove(GameObject overlay)
        {
            if (!overlay) return;
            overlay.SetActive(false); Destroy(overlay);
        }

        static void SetAlpha(SpriteRenderer renderer, float alpha)
        {
            if (!renderer) return;
            var color = renderer.color; color.a = alpha; renderer.color = color;
        }

        SpriteRenderer RootsOverlay(PowerupDefinition seed, Transform parent, Vector3 centre) =>
            SpritePart(RootsName, seed.rootsOverlay, parent, centre + new Vector3(0, 0, -.5f * VisualScale), Radius * 2 * seed.rootsOverlayDiameters, 7);
    }
}
