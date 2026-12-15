using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // Gear power-ups that copy the cannon's ammo (PowerupDefinition.CopiesAmmo: the Mirror Shot). Loaded from its slot like any
    // power-up (spent from storage, returned by an empty slot or by choosing another power-up), it displaces nothing: the ammo stays
    // in the cannon, drawn as shotCopies smaller copies side by side (cannonCopyScale). A chamber swap still works: the ammo changes
    // and the copies with it. Firing sends the copies out at full size, conjoined (a formation, below); on limited-ammo worlds they
    // are one shot. With a lasting Needle Shot they fly at its smaller size, side by side.
    public sealed partial class EcoSpherePrototype
    {
        // For the checks: the copies drawn in the cannon.
        internal IReadOnlyList<GameObject> CannonCopies => cannonCopies;
        PowerupDefinition LoadedCopier => LoadedRider is PowerupDefinition powerup && powerup.CopiesAmmo ? powerup : null;
        // The loaded power-up when it rides on the cannon's ammo (a copier, or the Seed) rather than replacing it.
        PowerupDefinition LoadedRider => PowerupLoaded && powerupCatalog.Get(loadedPowerup) is PowerupDefinition powerup && powerup.RidesAmmo ? powerup : null;
        // How many conjoined copies of the loaded ammo the shot fires.
        internal int ShotCopies => LoadedCopier ? LoadedCopier.shotCopies : 1;

        // Every frame: the loaded sphere's own body, glow and badge are hidden and its copies drawn in their place, side by side across the
        // aim and touching; as they are its children, they follow it wherever it goes (a ring turn, a swap into a chamber).
        GameObject copiedLoaded;
        int copiedType;
        readonly List<GameObject> cannonCopies = new List<GameObject>();
        readonly List<GameObject> hiddenParts = new List<GameObject>();
        void SyncCannonCopies()
        {
            int copies = ShotCopies;
            var target = copies > 1 && ready ? loaded : null;
            if (target == copiedLoaded && (!target || copiedType == loadedType && cannonCopies.Count == copies)) return;
            RestoreCannonCopies();
            if (!target) return;
            copiedLoaded = target; copiedType = loadedType;
            foreach (Transform part in target.transform)
                if (part.gameObject.activeSelf) { hiddenParts.Add(part.gameObject); part.gameObject.SetActive(false); }
            float scale = LoadedCopier.cannonCopyScale;
            for (int i = 0; i < copies; i++)
            {
                var copy = MakeSphere("Copied " + Definition(loadedType).displayName, loadedType, target.transform,
                    new Vector3((i - (copies - 1) * .5f) * Radius * 2 * scale, 0, 0));
                copy.transform.localScale = Vector3.one * scale;
                cannonCopies.Add(copy);
            }
        }

        void RestoreCannonCopies()
        {
            foreach (var copy in cannonCopies) if (copy) { copy.SetActive(false); Destroy(copy); }
            foreach (var part in hiddenParts) if (part) part.SetActive(true);
            cannonCopies.Clear(); hiddenParts.Clear(); copiedLoaded = null;
        }

        // A shot of several conjoined copies flies as a formation: side by side across the aim, touching, moving as one. Walls,
        // drones and deflectors turn them all, and they keep their places, so a pair is wider than one sphere and meets walls sooner.
        // The copy that touches something first leads: from there it is the shot (projectile), and whatever happens to any shot
        // happens to it (a Bomb exploding, an Arc Beam striking, falling out the bottom). The others wait where they are until that
        // resolves, then fly on the same way as the same type. When it attaches as itself, the others attach beside it in the same
        // moment (SettleFormationBeside), so the conjoined copies match together.
        readonly List<GameObject> formation = new List<GameObject>();
        GameObject formationLeader;
        int formationType;
        // For the checks: formations fired, and copies that flew on after another resolved.
        internal int FormationsFired { get; private set; }
        internal int FormationFollowers { get; private set; }
        internal IReadOnlyList<GameObject> Formation => formation;

        void LaunchFormation(int copies)
        {
            formation.Clear(); formationLeader = projectile;
            if (copies <= 1) return;
            formationType = loadedType;
            Vector3 centre = projectile.transform.position;
            Vector3 across = new Vector2(projectileDirection.y, -projectileDirection.x) * ShotRadius * 2;
            for (int i = 0; i < copies; i++)
            {
                var copy = i == 0 ? projectile : MakeSphere("Copied " + Definition(loadedType).displayName, loadedType, transform, Vector3.zero);
                copy.transform.position = centre + across * (i - (copies - 1) * .5f); copy.transform.localScale = projectile.transform.localScale;
                formation.Add(copy);
            }
            FormationsFired++;
        }

        // The formation copy that meets something first becomes the shot for this stretch; returns its contact.
        ShotContact LeadFormation(ShotContact contact, float remaining, ShotBounds bounds)
        {
            if (formation.Count > 1)
                foreach (var member in formation)
                {
                    if (!member || member == projectile) continue;
                    var other = ProjectileSimulation.Sweep(member.transform.position, projectileDirection, remaining, bounds, collisionSnapshot.Centers, ShotReach, DroneBlockers(ShotRadius), Portals);
                    if (other.Distance < contact.Distance) { contact = other; projectile = member; }
                }
            formationLeader = projectile;
            return contact;
        }

        // The leader has attached as the formation's own sphere: each copy still waiting takes the free cell beside the landed copies
        // nearest to it (as any shot would settle), and leaves the formation. A copy with no free cell beside them flies on as before.
        List<Vector2Int> SettleFormationBeside(List<Vector2Int> landed)
        {
            var settled = new List<Vector2Int>();
            if (formation.Count < 2 || board.Cells[landed[0]] != formationType) return settled;
            var shot = projectile;
            foreach (var member in formation.ToArray())
            {
                if (!member || member == formationLeader) continue;
                projectile = member;
                bool found = false; Vector2Int best = default; float bestDistance = float.PositiveInfinity;
                foreach (var cell in landed)
                    if (TryChooseAttachCell(cell, out var free))
                    {
                        float distance = ((Vector2)cluster.TransformPoint(BoardRules.Position(free)) - (Vector2)member.transform.position).sqrMagnitude;
                        if (distance < bestDistance) { bestDistance = distance; best = free; found = true; }
                    }
                if (!found) continue;
                member.transform.SetParent(cluster, false);
                member.transform.localPosition = BoardRules.Position(best); SettleAtFullSize(member);
                board.Cells.Add(best, formationType); visuals.Add(best, member);
                landed.Add(best); settled.Add(best); formation.Remove(member);
            }
            projectile = shot;
            return settled;
        }

        // Moves the shot and the rest of its formation together.
        void MoveShot(Vector3 delta)
        {
            projectile.transform.position += delta;
            foreach (var member in formation) if (member && member != projectile) member.transform.position += delta;
        }

        // The leader's flight has resolved: the next copy flies on (true), unless the level is over.
        bool ContinueFormation()
        {
            formation.Remove(formationLeader); formation.RemoveAll(member => !member);
            if (formation.Count == 0) return false;
            if (complete || failed) { DropFormation(); return false; }
            projectile = formationLeader = formation[0]; loadedType = formationType;
            if (formation.Count == 1) formation.Clear();   // the last flies alone
            FormationFollowers++;
            status.text = "SHOT IN FLIGHT";
            return true;
        }

        // Copies still waiting are gone (the level ended).
        void DropFormation()
        {
            foreach (var member in formation) if (member && member != formationLeader && member != projectile) Destroy(member);
            formation.Clear();
        }
    }
}
