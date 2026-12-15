using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // The Magnetic Shot (PowerupDefinition.ownTypePull): a lasting Gear, one shot. While it lasts, every sphere of the shot's own
    // type on the board pulls the shot as a Gravity sphere does: it joins the one shot field (FieldFor), so the shot in flight,
    // the aim line and the full targeting line all bend with it. Larger connected groups pull harder per sphere, and infested
    // spheres pull nothing, as for Gravity. Pale dots keep appearing around the loaded sphere (and the shot in flight) and are
    // drawn into its centre (moteColor, MagneticMotes), and its activeLoop (powerup-hum) loops while it lasts.
    public sealed partial class EcoSpherePrototype
    {
        readonly Dictionary<Vector2Int, int> pullGroups = new Dictionary<Vector2Int, int>();

        // FieldFor: each lasting pull adds a source at every sphere of the shot's type.
        void AddOwnTypePull(int shotType)
        {
            if (shotType < 0) return;
            foreach (var entry in lasting)
            {
                var pull = entry.powerup;
                if (!pull.PullsToOwnType) continue;
                pullGroups.Clear();
                foreach (var cell in board.Cells)
                {
                    if (cell.Value != shotType || IsHazarded(cell.Key)) continue;
                    if (!pullGroups.TryGetValue(cell.Key, out int group))
                    {
                        var members = board.MatchFrom(cell.Key, wildcards: false); group = Mathf.Max(1, members.Count);
                        foreach (var member in members) pullGroups[member] = group;
                    }
                    shotField.Add(cluster.TransformPoint(BoardRules.Position(cell.Key)), pull.ownTypePull * (1 + pull.ownTypePullGroupBonus * (group - 1)),
                        pull.ownTypePullRange, Radius * 2);
                }
            }
        }

        readonly Dictionary<GameObject, MagneticMotes> motes = new Dictionary<GameObject, MagneticMotes>();
        readonly List<GameObject> moteTargets = new List<GameObject>(), motesGone = new List<GameObject>();
        AudioClip humming;   // the loop this started, so it stops only its own
        // For the checks: the dots around a sphere, if any.
        internal MagneticMotes MotesOn(GameObject sphere) => sphere && motes.TryGetValue(sphere, out var dots) ? dots : null;

        // Each frame: the dots on the loaded sphere and every shot in flight, and the lasting power-up's loop.
        void SyncMagnetism()
        {
            var source = LastingWith(powerup => powerup.GathersMotes);
            moteTargets.Clear();
            if (source)
            {
                if (projectile) moteTargets.Add(projectile);
                foreach (var member in formation) if (member && !moteTargets.Contains(member)) moteTargets.Add(member);
                if (loaded && !moteTargets.Contains(loaded)) moteTargets.Add(loaded);
            }
            motesGone.Clear();
            foreach (var entry in motes) if (!entry.Key || !entry.Value || !moteTargets.Contains(entry.Key) || entry.Value.Source != source) motesGone.Add(entry.Key);
            foreach (var sphere in motesGone) ClearMotes(sphere);
            foreach (var sphere in moteTargets)
                if (!motes.ContainsKey(sphere)) motes[sphere] = MagneticMotes.Create(sphere.transform, source, Radius, ShotOverlayOrder - 1);

            var loop = LastingWith(powerup => powerup.activeLoop)?.activeLoop;
            if (loop == humming || !levelAudio) return;
            if (loop) levelAudio.Loop(loop);
            else if (levelAudio.Looping == humming) levelAudio.Loop(null);
            humming = loop;
        }

        void ClearMotes(GameObject sphere)
        {
            if (!motes.TryGetValue(sphere, out var dots)) return;
            motes.Remove(sphere);
            if (dots) Remove(dots.gameObject);   // hidden at once, like the glow
        }
    }
}
