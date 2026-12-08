using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // Portals (PowerupDefinition.OpensPortals: the Wormhole). While such an Event lasts, two linked portals face down in the play area:
    // one a little above the cannon (lowerPortalLift), wide enough to aim slightly left or right into and narrow enough to shoot
    // around, and one at the top (upperPortalDrop), above the cluster. A shot whose centre crosses either from below, within its
    // opening, leaves the other from below at the same offset, heading down (ShotPortal; the aim line follows it through), to the
    // portal's passSound. Each is drawn tilted away (portalTiltDegrees) so it is seen at a slant facing down, spinning on its own face
    // (the lower one the other way, lowerPortalCounterSpins).
    // They open as the Event starts and close when it ends; a portal is never in the way otherwise.
    public sealed partial class EcoSpherePrototype
    {
        const float PortalCloseSeconds = .35f;
        readonly List<ShotPortal> portals = new List<ShotPortal>();
        readonly List<Transform> portalVisuals = new List<Transform>();
        readonly List<Transform> closingPortals = new List<Transform>();
        PowerupDefinition openPortals;
        float portalForming;   // 0 as the portals appear, 1 once they have formed
        // For the checks: the portals open now (null: none), their drawn parts, and the shots passed through one.
        internal IReadOnlyList<ShotPortal> Portals => openPortals ? portals : null;
        internal IReadOnlyList<Transform> PortalVisuals => portalVisuals;
        internal int PortalPasses { get; private set; }

        // Every frame: the portals open while an Event that opens them lasts, and spin.
        void SyncPortals()
        {
            var wormhole = LastingWith(powerup => powerup.OpensPortals);
            if (wormhole != openPortals) { ClosePortals(); if (wormhole) OpenPortals(wormhole); }
            if (openPortals) portalForming = Mathf.MoveTowards(portalForming, 1, Time.deltaTime / openPortals.portalFormSeconds);
            for (int i = 0; i < portalVisuals.Count; i++) SpinPortal(portalVisuals[i], openPortals, portalForming, i == 0 && openPortals && openPortals.lowerPortalCounterSpins ? -1 : 1);
            for (int i = closingPortals.Count - 1; i >= 0; i--)
            {
                var visual = closingPortals[i];
                if (!visual) { closingPortals.RemoveAt(i); continue; }
                float scale = Mathf.MoveTowards(visual.localScale.x, 0, Time.deltaTime / PortalCloseSeconds);
                visual.localScale = Vector3.one * scale;
                if (scale <= 0) { Destroy(visual.gameObject); closingPortals.RemoveAt(i); }
            }
        }

        void OpenPortals(PowerupDefinition wormhole)
        {
            openPortals = wormhole; portalForming = 0;
            float diameter = Radius * 2, half = diameter * wormhole.portalDiameters * wormhole.portalOpening * .5f;
            float lower = GameplayGeometry.CannonBase.y + GameplayGeometry.CannonBodyLift + diameter * wormhole.lowerPortalLift;
            float upper = Top - diameter * wormhole.upperPortalDrop;
            portals.Clear();
            portals.Add(new ShotPortal(new Vector2(gun.position.x, lower), half, 1));
            portals.Add(new ShotPortal(new Vector2(GameplayGeometry.ClusterCenter.x, upper), half, 0));
            foreach (var portal in portals) portalVisuals.Add(MakePortal(wormhole, portal.Center));
        }

        void ClosePortals()
        {
            foreach (var visual in portalVisuals) if (visual) closingPortals.Add(visual);
            portalVisuals.Clear(); portals.Clear(); openPortals = null;
        }

        // A portal: tilted away about its width so it faces down at a slant, its face spinning within the tilt.
        Transform MakePortal(PowerupDefinition wormhole, Vector2 center)
        {
            var root = new GameObject("Wormhole portal").transform;
            root.SetParent(transform, false);
            root.position = new Vector3(center.x, center.y, -1.5f);   // in front of the spheres, behind the aim line
            root.localScale = Vector3.zero;
            var tilt = new GameObject("Tilt").transform; tilt.SetParent(root, false);
            tilt.localRotation = Quaternion.Euler(-wormhole.portalTiltDegrees, 0, 0);
            var face = SpritePart("Spinning face", wormhole.portal, tilt, Vector3.zero, Radius * 2 * wormhole.portalDiameters, 20);
            face.gameObject.layer = root.gameObject.layer;
            return root;
        }

        // `direction` 1 clockwise, -1 the other way (the lower portal, lowerPortalCounterSpins). Forming, a portal grows out of its
        // centre point, overshooting a little before it settles, and swirls in by portalFormSwirlDegrees on top of its spin.
        void SpinPortal(Transform visual, PowerupDefinition wormhole, float forming, float direction)
        {
            if (!visual || !wormhole) return;
            visual.localScale = Vector3.one * GrowOut(forming);
            float swirl = wormhole.portalFormSwirlDegrees * (1 - Mathf.SmoothStep(0, 1, forming));
            var face = visual.GetChild(0).GetChild(0);
            face.localRotation = Quaternion.Euler(0, 0, -direction * (wormhole.portalSpinDegrees * Time.time + swirl));
        }

        // Grows smoothly from a point (slow, then quick, then easing) to a little past full size, then settles back: 0 at the start, 1 at the end.
        static float GrowOut(float t)
        {
            const float grow = .8f, overshoot = 1.08f;
            return t < grow ? overshoot * Mathf.SmoothStep(0, 1, t / grow) : Mathf.SmoothStep(overshoot, 1, (t - grow) / (1 - grow));
        }

        // AdvanceStraight(): the shot (and any conjoined copies, mirrored with it) crossed portal `index` at its current position.
        void PassThroughPortal(int index)
        {
            Vector2 entry = projectile.transform.position, heading = projectileDirection;
            Vector2 exit = ShotPortal.Through(portals, index, entry, ref heading);
            var members = formation.Count > 1 ? formation : new List<GameObject> { projectile };
            foreach (var member in members)
            {
                if (!member) continue;
                Vector2 offset = (Vector2)member.transform.position - entry;
                member.transform.position = new Vector3(exit.x + offset.x, exit.y - offset.y, member.transform.position.z);
            }
            projectileDirection = heading.normalized;
            PortalPasses++;
            if (levelAudio && openPortals.passSound) levelAudio.PlayEffect(openPortals.passSound);
        }
    }
}
