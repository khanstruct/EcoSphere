using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // The shot's size in flight (PowerupDefinition.shotScale: the Needle Shot). While a lasting power-up shrinks the shot, the
    // loaded sphere is shown at that size in the cannon and flies at it: walls, drones and spheres meet its smaller body, so it slips
    // through openings a full-size shot would catch on and settles deeper inside them, back at full size. The aim and the full
    // targeting line trace the same smaller body (ShotReach), so they still show where it goes. A power-up may also bring its own
    // firing sound (shootSound) in place of the cannon's, and an overlay (shotOverlay: the Needle Shot's needle on a ring, Transmute's
    // ring of glowing channels, drawn with its shotOverlayMaterial) over the loaded sphere and over the shot in flight. One that faces
    // the heading (overlayFacesHeading) points along the aim in the cannon and in flight turns to face the way the shot moves
    // (overlayTurnDegrees a second), so after a bounce the needle swings round; the others stay upright. Each lasting power-up with
    // an overlay draws its own, so the needle and Transmute's ring show together. The overlay follows its
    // sphere rather than being part of it, so the Mirror Shot's copies, the Seed's roots and Time Warp's recordings never see it; a
    // shot taking its cell leaves it behind.
    public sealed partial class EcoSpherePrototype
    {
        // How fast the loaded sphere grows or shrinks to the shot's size, in sizes per second.
        const float LoadedResizeSpeed = 3f;

        // The shot's size as a fraction of a sphere's: the smallest among the lasting power-ups (1: full size).
        internal float ShotScale
        {
            get
            {
                float scale = 1;
                foreach (var entry in lasting) scale = Mathf.Min(scale, entry.powerup.shotScale);
                return scale;
            }
        }
        internal float ShotRadius => Radius * ShotScale;
        // How near the shot's centre comes to a sphere's centre as they touch.
        float ShotReach => Radius + ShotRadius;

        // The firing sound of a lasting power-up, if one brings its own (null: the cannon's).
        AudioClip ShotSound
        {
            get
            {
                foreach (var entry in lasting) if (entry.powerup.shootSound) return entry.powerup.shootSound;
                return null;
            }
        }

        // Each frame while the chambers are still: the loaded sphere eases to the shot's size (the Needle Shot starting or ending).
        void FitLoadedToShot()
        {
            if (!loaded || ringTurn != null) return;
            float scale = Mathf.MoveTowards(loaded.transform.localScale.x, ShotScale, LoadedResizeSpeed * Time.deltaTime);
            loaded.transform.localScale = Vector3.one * scale;
        }

        // A shot taking its cell is a sphere of the cluster again, at full size, without the shot's overlay.
        void SettleAtFullSize(GameObject sphere)
        {
            if (!sphere) return;
            sphere.transform.localScale = Vector3.one;
            ClearAmmoGlow(sphere);   // Amplify, Suppress, Siphon: its own glow again
            ClearMotes(sphere);   // the Magnetic Shot's dots
            overlayGone.Clear();
            foreach (var key in shotOverlays.Keys) if (key.sphere == sphere) overlayGone.Add(key);
            foreach (var key in overlayGone) { var overlay = shotOverlays[key]; if (overlay) Destroy(overlay.gameObject); shotOverlays.Remove(key); }
        }

        const int ShotOverlayOrder = 8;
        // Each sphere's overlays, one per lasting power-up that brings one.
        readonly Dictionary<(GameObject sphere, PowerupDefinition source), SpriteRenderer> shotOverlays = new Dictionary<(GameObject, PowerupDefinition), SpriteRenderer>();
        readonly List<GameObject> overlayTargets = new List<GameObject>();
        readonly List<PowerupDefinition> overlaySources = new List<PowerupDefinition>();
        readonly List<(GameObject sphere, PowerupDefinition source)> overlayGone = new List<(GameObject, PowerupDefinition)>();
        // For the checks: an overlay drawn over a sphere (the loaded one, or a shot in flight), the given power-up's or the first.
        internal SpriteRenderer ShotOverlayOn(GameObject sphere, PowerupDefinition source = null)
        {
            if (!sphere) return null;
            foreach (var entry in shotOverlays) if (entry.Key.sphere == sphere && (!source || entry.Key.source == source)) return entry.Value;
            return null;
        }
        // For the checks: the spheres wearing an overlay.
        internal IEnumerable<GameObject> OverlaidSpheres { get { foreach (var key in shotOverlays.Keys) yield return key.sphere; } }

        // Each frame, after the shot moves: each lasting power-up's overlay over the loaded sphere and every shot in flight.
        void SyncShotOverlays()
        {
            overlaySources.Clear();
            foreach (var entry in lasting) if (entry.powerup.shotOverlay && !overlaySources.Contains(entry.powerup)) overlaySources.Add(entry.powerup);
            overlayTargets.Clear();
            if (overlaySources.Count > 0)
            {
                if (projectile) overlayTargets.Add(projectile);
                foreach (var member in formation) if (member && !overlayTargets.Contains(member)) overlayTargets.Add(member);
                if (loaded && !overlayTargets.Contains(loaded)) overlayTargets.Add(loaded);
            }
            overlayGone.Clear();
            foreach (var entry in shotOverlays)
                if (!entry.Key.sphere || !overlayTargets.Contains(entry.Key.sphere) || !overlaySources.Contains(entry.Key.source) || !entry.Value) overlayGone.Add(entry.Key);
            foreach (var key in overlayGone) { var overlay = shotOverlays[key]; if (overlay) Destroy(overlay.gameObject); shotOverlays.Remove(key); }
            for (int s = 0; s < overlaySources.Count; s++)
            {
                var source = overlaySources[s];
                foreach (var sphere in overlayTargets)
                {
                    bool fresh = !shotOverlays.TryGetValue((sphere, source), out var overlay);
                    if (fresh)
                    {
                        shotOverlays[(sphere, source)] = overlay = SpritePart("Shot overlay", source.shotOverlay, transform, Vector3.zero, 1, ShotOverlayOrder + s);
                        if (source.shotOverlayMaterial) overlay.sharedMaterial = source.shotOverlayMaterial;
                    }
                    var target = sphere.transform;
                    overlay.transform.position = target.position + Vector3.back * (target.lossyScale.x * Radius + .05f + .01f * s);   // in front of the sphere
                    float width = target.lossyScale.x * Radius * 2 * source.shotOverlayDiameters;
                    overlay.transform.localScale = Vector3.one * width / (overlay.sprite.bounds.size.x * transform.lossyScale.x);
                    if (!source.overlayFacesHeading) { overlay.transform.rotation = Quaternion.identity; continue; }
                    // In the cannon it points along the aim; in flight it turns toward the shot's heading.
                    bool flying = sphere != loaded;
                    var facing = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.up, flying ? projectileDirection : direction));
                    overlay.transform.rotation = fresh || !flying ? facing : Quaternion.RotateTowards(overlay.transform.rotation, facing, source.overlayTurnDegrees * Time.deltaTime);
                }
            }
        }
    }
}
