using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace EcoSphere
{
    // Lasting Events and Gear (PowerupDefinition.Lasts): holding the level still (freezesLevel: Stasis), opening wormholes
    // (OpensPortals), raising the targeting (RaisesTargeting: Scope).
    // Used, a lasting Event is spent from storage but stays in its slot on its activeIcon with the turns left drawn over it, one
    // fewer as each turn resolves; when they run out it leaves the slot to its endSound. Different Events can last together; the
    // same one can't be started again while it lasts unless it stacks (Scope, from another slot: each lasts on its own).
    // While one that freezes the level lasts (LevelFrozen) the turn's own activity is skipped (FinishTurn: the rotation or
    // Starfall's descent, Ice Age, Chaos, Frozen Cluster, Bloom, countdown spheres, the Hive), and so are a shot's knock-on effects
    // on the level (smog spreading, erosion); the eclipse stays as it is and counts only the shots that moved the level on
    // (LevelRounds), and drones stop where they are. Shots, matches and breakaways work as usual. Other lasting Events still count down.
    public sealed partial class EcoSpherePrototype
    {
        const string TurnsLeftName = "Turns left";
        sealed class LastingEvent { public PowerupDefinition powerup; public int slot, turns; }
        readonly List<LastingEvent> lasting = new List<LastingEvent>();
        int heldRounds;
        internal bool LevelFrozen => lasting.Exists(entry => entry.powerup.freezesLevel);
        // The lasting Event with this effect, if one is on (e.g. OpensPortals).
        PowerupDefinition LastingWith(Predicate<PowerupDefinition> effect) => lasting.Find(entry => effect(entry.powerup))?.powerup;
        bool IsLasting(PowerupDefinition powerup) => lasting.Exists(entry => entry.powerup == powerup);
        LastingEvent LastingAt(int slot) => lasting.Find(entry => entry.slot == slot);
        // For the checks: the turns left of the Event lasting in a slot (0: none), and the first lasting Event's.
        internal int TurnsLeftIn(int slot) => LastingAt(slot)?.turns ?? 0;
        internal int LastingTurns => lasting.Count > 0 ? lasting[0].turns : 0;
        internal int LastingSlot => lasting.Count > 0 ? lasting[0].slot : -1;
        // Rounds that moved the level on (those passed while it was frozen don't count).
        int LevelRounds => Rounds - heldRounds;
        bool LastingIn(int slot) => LastingAt(slot) != null;

        void StartLasting(int slot, PowerupDefinition powerup)
        {
            if (!GameServices.Profile.SpendPowerup(powerup.id)) return;
            lasting.Add(new LastingEvent { powerup = powerup, slot = slot, turns = powerup.activeTurns });
            MarkActivation(false);
            if (levelAudio && powerup.useSound) levelAudio.PlayEffect(powerup.useSound);
            RefreshPowerupSlots();
        }

        // PassRound(), as the level carries on after a round: `held` when the level was frozen for it.
        void TickLasting(bool held)
        {
            if (held) heldRounds++;
            bool ended = false;
            for (int i = lasting.Count - 1; i >= 0; i--)
            {
                var entry = lasting[i];
                if (--entry.turns > 0) continue;
                lasting.RemoveAt(i); ended = true;
                if (slotPowerups[entry.slot] == entry.powerup.id) slotPowerups[entry.slot] = null;
                if (levelAudio && entry.powerup.endSound) levelAudio.PlayEffect(entry.powerup.endSound);
            }
            if (ended) RefreshPowerupSlots();
        }

        // RefreshPowerupSlots(): what a slot shows changes as its Event starts lasting.
        string SlotLook(int slot, PowerupDefinition powerup) => powerup ? powerup.id + (LastingIn(slot) ? "+lasting" : "") : null;
        Sprite SlotIcon(int slot, PowerupDefinition powerup) => LastingIn(slot) && powerup.activeIcon ? powerup.activeIcon : powerup.icon;

        // RefreshPowerupSlots(): the turns left, upright over the lasting Event's icon.
        void AddTurnsLeft(SpriteRenderer face, int slot, PowerupDefinition powerup)
        {
            var size = face.sprite.bounds.size;
            var go = new GameObject(TurnsLeftName); go.transform.SetParent(face.transform, false);
            go.transform.localPosition = new Vector3(powerup.turnsCenter.x * size.x, powerup.turnsCenter.y * size.y, -.01f);
            var digits = go.AddComponent<TextMeshPro>();
            digits.font = uiFont; digits.fontSize = powerup.turnsSize; digits.fontStyle = FontStyles.Bold;
            digits.alignment = TextAlignmentOptions.Center; digits.textWrappingMode = TextWrappingModes.NoWrap;
            digits.rectTransform.sizeDelta = size; digits.color = powerup.turnsColor;
            digits.sortingOrder = face.sortingOrder + 1;
            digits.text = TurnsLeftIn(slot).ToString();
        }

        void UpdateTurnsLeft()
        {
            foreach (var entry in lasting)
            {
                if (entry.slot >= powerupSpheres.Count || !powerupSpheres[entry.slot]) continue;
                var turns = powerupSpheres[entry.slot].transform.Find(TurnsLeftName);
                if (turns && turns.TryGetComponent<TextMeshPro>(out var digits)) digits.text = entry.turns.ToString();
            }
        }

        // Time Warp: the lasting Events and the rounds held as a shot is fired, and putting them back.
        Action CaptureLasting()
        {
            LastingEvent Copy(LastingEvent entry) => new LastingEvent { powerup = entry.powerup, slot = entry.slot, turns = entry.turns };
            var saved = lasting.ConvertAll(Copy);
            int held = heldRounds;
            return () => { lasting.Clear(); lasting.AddRange(saved.ConvertAll(Copy)); heldRounds = held; RefreshPowerupSlots(); };
        }
    }
}
