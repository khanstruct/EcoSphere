using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // Event power-ups, and undoing a shot (PowerupDefinition.rewindsShot: Time Warp).
    // An Event happens when its slot is clicked, after its confirmPrompt (Cancel / Confirm), and is spent from its slot and storage.
    // While a slot holds one that rewinds, every shot is captured as it is fired (ShotSnapshot: each part of the level a shot can
    // change, with how to put it back) and filmed as it plays out (ShotRecording). Used, it plays its sound, every watch's minute
    // hand spins backwards and its hour hand rolls back an hour, and the level goes back to the moment that shot was fired: the
    // board and its marks (aliens, smog, frost, snowballs), each sphere's damage, countdown and facing, the score and elements, the
    // cannon, chambers and power-ups (in the slots and in storage: one the shot earned is taken back, one used since comes back),
    // Depletion's count and the modifiers' turn state. Meanwhile the film plays backwards on the restored spheres: matched spheres
    // reform, breakaways fall back, the cluster turns back and the shot flies back into the cannon. Effects (blasts, beams,
    // bursts) are not reversed, and what chance chose (the next ammo drawn, the Chaos, Smog, Ice Age and Bloom dice) and the
    // Defense Grid's drones, which move in real time, carry on. After one is used, cooldownShots shots must be taken before
    // another can be (so with two or more, time can't be rewound twice in a row).
    public sealed partial class EcoSpherePrototype
    {
        sealed class ShotSnapshot
        {
            public readonly List<Action> restore = new List<Action>();
            public readonly ShotRecording recording = new ShotRecording();
            public readonly Dictionary<int, Vector2Int> cells = new Dictionary<int, Vector2Int>();   // filmed sphere -> the cell it held
            public readonly Dictionary<int, int> copies = new Dictionary<int, int>();   // filmed shot copies (the Mirror Shot's) -> type
            public int shot = -1;   // the sphere fired
            public int cluster = -1;   // the cluster itself, for how far it had turned (Continuous Rotation's rewind spin)
        }
        // Each board sphere's own state, beyond its type.
        struct SphereLook { public int hits, turns, placedTurn, facing; }

        const string HourHandName = "Hour hand", MinuteHandName = "Minute hand";
        const float HourTickSeconds = .3f;   // the hour hand's move after a shot
        ShotSnapshot lastShot;
        int rewindsAllowedFromShot, rewindingSlot = -1;
        float dialHours, dialRewind = -1, dialRewindFrom;
        // For the checks.
        internal int Rewinds { get; private set; }
        internal bool Rewinding => rewindingSlot >= 0;
        internal ShotRecording LastShotRecording => lastShot?.recording;
        internal TutorialPopup ConfirmPopup => levelPopup;

        bool HoldsRewinder
        {
            get
            {
                foreach (var id in slotPowerups) if (id != null && powerupCatalog.Get(id) is PowerupDefinition powerup && powerup && powerup.rewindsShot) return true;
                return false;
            }
        }
        // There is a finished shot to undo, and it isn't one of the shots after the last Time Warp.
        bool CanRewind => lastShot != null && lastShot.recording.Finished && shots >= rewindsAllowedFromShot;
        // A lasting Event can't be started again while it lasts (EcoSphereLasting).
        // A stacking one (Scope) can be used again while it lasts, but not once the targeting is already at its fullest.
        bool EventAvailable(PowerupDefinition powerup) => SuitsLevel(powerup) && (!powerup.rewindsShot || CanRewind) && (!powerup.Lasts || powerup.stacks || !IsLasting(powerup)) &&
            (!powerup.RaisesTargeting || Targeting < TargetingLevel.HighestBuilt);
        // Whether a power-up works on this level's world (PowerupDefinition.unsuitedModifiers: the Wormhole on a Starfall world).
        bool SuitsLevel(PowerupDefinition powerup) => preparedWorld == null || powerup.SuitsWorld(preparedWorld.ModifierDefinitions);

        // TryUsePowerup's Event path: asks first when the Event has a prompt.
        bool TryUseEvent(int slot, PowerupDefinition powerup)
        {
            if (!EventAvailable(powerup)) return false;
            if (string.IsNullOrEmpty(powerup.confirmPrompt)) { UseEvent(slot, powerup); return true; }
            // Its loop plays while it is asked; the click that closes it never reaches the cannon (tutorialResumeFrame).
            void Closed() { tutorialResumeFrame = Time.frameCount; if (levelAudio) levelAudio.Loop(null); }
            LevelPopup.Confirm(powerup.confirmPrompt, () =>
            {
                Closed();
                if (CanUsePowerup && slotPowerups[slot] == powerup.id && EventAvailable(powerup) && RoundAllows(powerup)) UseEvent(slot, powerup);
            }, Closed);
            if (levelAudio) levelAudio.Loop(powerup.promptLoop);
            return true;
        }

        void UseEvent(int slot, PowerupDefinition powerup)
        {
            if (powerup.rewindsShot) StartCoroutine(RewindLastShot(slot, powerup));
            else if (powerup.Lasts) StartLasting(slot, powerup);   // e.g. Stasis
            else UseAtOnce(slot, powerup);   // e.g. Resupply
        }

        // Fire(): the level as this shot leaves, when a slot holds a power-up that could undo it.
        void CaptureShot()
        {
            lastShot = null;
            if (!powerupCatalog || !HoldsRewinder) return;
            var snapshot = new ShotSnapshot();
            foreach (var part in new[] { CaptureBoard(), CaptureLevelCounts(), CaptureCannon(), CaptureDepletion(), CaptureSupernova(), CaptureHive(), CaptureStarfall(), CaptureBloom(), CaptureChaos(), CaptureLasting() })
                if (part != null) snapshot.restore.Add(part);
            foreach (var entry in visuals) if (entry.Value) snapshot.cells[snapshot.recording.Track(entry.Value)] = entry.Key;
            if (loaded) snapshot.shot = snapshot.recording.Track(loaded);
            snapshot.cluster = snapshot.recording.Track(cluster.gameObject);
            snapshot.recording.Sample(0);
            lastShot = snapshot;
        }

        // Fire(), after LaunchFormation: the shot's other copies are filmed too.
        void TrackShotCopies()
        {
            if (lastShot == null) return;
            foreach (var copy in formation)
            {
                if (!copy || lastShot.recording.Track(copy) == lastShot.shot) continue;
                lastShot.copies[lastShot.recording.Track(copy)] = formationType;
            }
        }

        void SampleShotRecording() { if (lastShot != null && !lastShot.recording.Finished) lastShot.recording.Sample(Time.deltaTime); }
        // LoadNext(): the shot has played out.
        void FinishShotRecording() { if (lastShot != null) lastShot.recording.Finish(); }

        IEnumerator RewindLastShot(int slot, PowerupDefinition powerup)
        {
            var snapshot = lastShot; lastShot = null;
            ready = false; rewindingSlot = slot; status.text = "TIME WARP";
            FinishRingTurn(); RestoreCannonCopies();
            if (levelAudio && powerup.useSound) levelAudio.PlayEffect(powerup.useSound);
            dialRewindFrom = Rounds;
            BeginRewindSpin();   // Continuous Rotation: the cluster spins backwards from where it is now
            foreach (var restore in snapshot.restore) restore();
            RewindSpin(0);   // Continuous Rotation: back to where it was, to spin backwards from there

            // The film, backwards, on the restored spheres (and stand-ins for shot copies that have no sphere to come back to).
            var recording = snapshot.recording;
            var actors = new Dictionary<int, GameObject>();
            foreach (var entry in snapshot.cells) if (visuals.TryGetValue(entry.Value, out var sphere)) actors[entry.Key] = sphere;
            if (snapshot.shot >= 0 && loaded) actors[snapshot.shot] = loaded;
            var standIns = new List<GameObject>();
            foreach (var entry in snapshot.copies)
            {
                var copy = MakeSphere("Rewinding " + Definition(entry.Value).displayName, entry.Value, transform, Vector3.zero);
                actors[entry.Key] = copy; standIns.Add(copy);
            }
            var homes = new List<(Transform actor, Transform parent, Vector3 position, Quaternion rotation, Vector3 scale)>();
            foreach (var actor in actors.Values)
            {
                var t = actor.transform; homes.Add((t, t.parent, t.localPosition, t.localRotation, t.localScale));
                t.SetParent(transform, true);
            }
            for (float t = 0; t < powerup.rewindSeconds; t += Time.deltaTime)
            {
                dialRewind = t / powerup.rewindSeconds;
                RewindSpin(dialRewind);
                float at = recording.Duration * (1 - dialRewind);
                var clusterThen = recording.PoseAt(snapshot.cluster, at);
                foreach (var entry in actors)
                {
                    var pose = recording.PoseAt(entry.Key, at);
                    entry.Value.SetActive(pose.present);
                    if (!pose.present) continue;
                    // The cluster's spheres turn with the cluster's rewind spin (Continuous Rotation), not only as filmed.
                    if (snapshot.cells.ContainsKey(entry.Key)) SpinRewoundPose(ref pose.position, ref pose.rotation, clusterThen);
                    var actor = entry.Value.transform;
                    actor.SetPositionAndRotation(pose.position, pose.rotation); actor.localScale = pose.scale;
                }
                yield return null;
            }
            foreach (var home in homes)
            {
                home.actor.gameObject.SetActive(true);
                home.actor.SetParent(home.parent, false);
                home.actor.localPosition = home.position; home.actor.localRotation = home.rotation; home.actor.localScale = home.scale;
            }
            foreach (var standIn in standIns) Destroy(standIn);
            RewindSpin(1);

            // Spent: from its slot and storage (both as they were when the shot was fired, still holding it).
            dialRewind = -1; rewindingSlot = -1;
            if (slotPowerups[slot] == powerup.id) { slotPowerups[slot] = null; GameServices.Profile.SpendPowerup(powerup.id); RefreshPowerupSlots(); }
            rewindsAllowedFromShot = shots + powerup.cooldownShots;
            MarkActivation(false);   // the round it went back to has had its activation (EcoSphereRoundActivation)
            Rewinds++;
            ready = true; status.text = AimStatus;
        }

        // The hands on watch-faced slots: the hour hand an hour on per round (rolling back with a rewind, the minute hand spinning
        // backwards meanwhile), and orbiting bodies a step on per round (EcoSphereOrbit). A power-up that can't be used now is dimmed.
        void UpdatePowerupDials()
        {
            if (!powerupCatalog) return;
            dialHours = dialRewind >= 0 ? Mathf.Lerp(dialRewindFrom, Rounds, dialRewind) : Mathf.MoveTowards(dialHours, Rounds, Time.deltaTime / HourTickSeconds);
            for (int i = 0; i < powerupSpheres.Count && i < slotPowerups.Length; i++)
            {
                var held = powerupSpheres[i];
                var powerup = slotPowerups[i] != null ? powerupCatalog.Get(slotPowerups[i]) : null;
                if (!held || !powerup) continue;
                TintHeld(held, SlotUsable(i, powerup));   // e.g. a Time Warp with no shot to undo, or any once the round's power-up is used
                TurnOrbiter(held, powerup);
                if (!powerup.HasDial) continue;
                var hour = held.transform.Find(HourHandName);
                if (hour) hour.localRotation = Quaternion.Euler(0, 0, -powerup.hourDegreesPerShot * dialHours);
                var minute = held.transform.Find(MinuteHandName);
                if (minute) minute.localRotation = Quaternion.Euler(0, 0, dialRewind >= 0 ? 360 * powerup.rewindMinuteTurns * dialRewind : 0);
            }
        }

        // RefreshPowerupSlots(): a watch face's hands over its icon, turning about the dial's centre.
        void AddDialHands(SpriteRenderer face, PowerupDefinition powerup)
        {
            var size = face.sprite.bounds.size;
            var centre = new Vector3(powerup.handsCenter.x * size.x, powerup.handsCenter.y * size.y, -.01f);
            if (powerup.hourHand) SpritePart(HourHandName, powerup.hourHand, face.transform, centre, powerup.hourHand.bounds.size.x, face.sortingOrder + 1);
            if (powerup.minuteHand) SpritePart(MinuteHandName, powerup.minuteHand, face.transform, centre + new Vector3(0, 0, -.01f), powerup.minuteHand.bounds.size.x, face.sortingOrder + 2);
        }

        // The board, its marks, each sphere's own state, natural-sphere bookkeeping and the cluster's pose. Putting it back rebuilds
        // every sphere from the data (the spheres there now are discarded).
        Action CaptureBoard()
        {
            var cells = new Dictionary<Vector2Int, int>(board.Cells);
            var marks = new List<HashSet<Vector2Int>>();
            foreach (var mark in board.SphereMarks) marks.Add(new HashSet<Vector2Int>(mark));
            var looks = new Dictionary<Vector2Int, SphereLook>();
            foreach (var entry in visuals) if (entry.Value) looks[entry.Key] = LookOf(entry.Value);
            var freed = new HashSet<Vector2Int>(settledFreed);
            var natural = new Dictionary<NaturalSpherePlacement, Vector2Int>(naturalCells);
            var released = new HashSet<int>(releasedNaturalSpheres);
            float spin = spinAngle; var rotation = cluster.rotation; var position = cluster.position;
            return () =>
            {
                foreach (var sphere in visuals.Values) if (sphere) { sphere.SetActive(false); Destroy(sphere); }
                visuals.Clear(); aliens.Clear(); smogCovers.Clear();
                board.Cells.Clear(); foreach (var cell in cells) board.Cells.Add(cell.Key, cell.Value);
                int i = 0; foreach (var mark in board.SphereMarks) { mark.Clear(); mark.UnionWith(marks[i++]); }
                spinAngle = spin; cluster.rotation = rotation; cluster.position = position;
                foreach (var cell in cells)
                {
                    bool snowball = board.Snowballs.Contains(cell.Key);
                    var sphere = snowball ? MakeSnowball(cell.Key) : MakeBoardSphere(cell.Key, cell.Value);
                    visuals.Add(cell.Key, sphere);
                    if (!snowball && looks.TryGetValue(cell.Key, out var look)) ApplyLook(sphere, cell.Value, look);
                }
                foreach (var cell in board.Frosted) if (!board.Snowballs.Contains(cell) && visuals.TryGetValue(cell, out var sphere)) FrostOverlay(sphere);
                if (infestation) foreach (var cell in board.Infested) CreateAlien(cell);
                if (smog) foreach (var cell in board.Smogged) CoverWithSmog(cell, false);
                naturalCells = new Dictionary<NaturalSpherePlacement, Vector2Int>(natural);
                releasedNaturalSpheres.Clear(); releasedNaturalSpheres.UnionWith(released);
                RefreshFreedGlows(); settledFreed = new HashSet<Vector2Int>(freed);
            };
        }

        static SphereLook LookOf(GameObject sphere)
        {
            var look = new SphereLook { hits = SphereDamage.HitsOn(sphere), turns = -1, facing = -1 };
            if (sphere.TryGetComponent<TurnCountdown>(out var countdown)) { look.turns = countdown.turns; look.placedTurn = countdown.placedTurn; }
            if (sphere.TryGetComponent<LaserSphere>(out var laser)) look.facing = laser.directionIndex;
            return look;
        }

        void ApplyLook(GameObject sphere, int type, SphereLook look)
        {
            if (look.hits > 0) { SphereDamage.Restore(sphere, look.hits); ShowDamage(sphere, Definition(type)); }
            if (look.turns >= 0 && sphere.TryGetComponent<TurnCountdown>(out var countdown)) { countdown.turns = look.turns; countdown.placedTurn = look.placedTurn; }
            if (look.facing >= 0 && sphere.TryGetComponent<LaserSphere>(out var laser)) laser.Face(look.facing);
        }

        // The score, elements and the counts behind them.
        Action CaptureLevelCounts()
        {
            int extra = extraRounds;
            int savedScore = score, matched = matchedCount, fired = shots, lostShots = lost, match = lastMatch, release = lastRelease, bounces = ricochets, broken = breakawaySpheres;
            var elements = (double[])totals.Clone();
            var bonuses = new LevelScore(); bonuses.CopyFrom(levelScore);
            var groups = new SortedDictionary<int, int>(matchGroupSizes);
            return () =>
            {
                extraRounds = extra;
                score = savedScore; matchedCount = matched; shots = fired; lost = lostShots; lastMatch = match; lastRelease = release; ricochets = bounces; breakawaySpheres = broken;
                Array.Copy(elements, totals, totals.Length);
                levelScore.CopyFrom(bonuses);
                matchGroupSizes.Clear(); foreach (var entry in groups) matchGroupSizes.Add(entry.Key, entry.Value);
            };
        }

        // The cannon's sphere, the chambers' line, the slots and storage.
        Action CaptureCannon()
        {
            int type = loadedType; var line = new List<int>(ammoRing.Line);
            string powerup = loadedPowerup; int powerupSlot = loadedPowerupSlot;
            var slots = (string[])slotPowerups.Clone(); var held = new List<string>(GameServices.Profile.Powerups);
            int awards = powerupAwards.Count;   // a power-up the shot earned is taken back, from storage and from Results' list
            return () =>
            {
                FinishRingTurn(); RestoreCannonCopies();
                if (loaded) Destroy(loaded);
                foreach (var sphere in chamberSpheres) if (sphere) Destroy(sphere);
                chamberSpheres.Clear();
                ammoRing.Restore(line); loadedType = type; loadedPowerup = powerup; loadedPowerupSlot = powerupSlot;
                slotPowerups = (string[])slots.Clone(); GameServices.Profile.RestorePowerups(held); RefreshPowerupSlots();
                powerupAwards.RemoveRange(awards, powerupAwards.Count - awards);
                loaded = MakeSphere("Loaded " + Definition(type).displayName, type, gun, LoadedLocal);
                for (int i = 0; i < ammoRing.ChamberCount && i < ammoRing.Chambers.Count; i++)
                {
                    var sphere = MakeSphere("Chamber " + Definition(ammoRing.Chambers[i]).displayName, ammoRing.Chambers[i], chamberRoot, SlotLocal(i + 1));
                    sphere.transform.localScale = Vector3.one * SlotScale(i + 1);
                    chamberSpheres.Add(sphere);
                }
            };
        }
    }
}
