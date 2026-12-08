using System;
using TMPro;
using UnityEngine;

namespace EcoSphere
{
    // Lasting Events (PowerupDefinition.Lasts) and holding the level still (freezesLevel: Stasis).
    // Used, a lasting Event is spent from storage but stays in its slot on its activeIcon with the turns left drawn over it, one
    // fewer as each turn resolves; when they run out it leaves the slot to its endSound. One lasts at a time.
    // While one that freezes the level lasts (LevelFrozen) the turn's own activity is skipped (FinishTurn: the rotation or
    // Starfall's descent, Ice Age, Chaos, Frozen Cluster, Bloom, countdown spheres, the Hive), and so are a shot's knock-on effects
    // on the level (smog spreading, erosion); the eclipse stays as it is and counts only the shots that moved the level on
    // (LevelRounds), and drones stop where they are. Shots, matches and breakaways work as usual.
    public sealed partial class EcoSpherePrototype
    {
        const string TurnsLeftName = "Turns left";
        PowerupDefinition lastingEvent;
        int lastingSlot = -1, lastingTurns, heldRounds;
        internal bool LevelFrozen => lastingEvent && lastingEvent.freezesLevel;
        // For the checks.
        internal int LastingTurns => lastingEvent ? lastingTurns : 0;
        internal int LastingSlot => lastingEvent ? lastingSlot : -1;
        // Rounds that moved the level on (those passed while it was frozen don't count).
        int LevelRounds => Rounds - heldRounds;
        bool LastingIn(int slot) => lastingEvent && slot == lastingSlot;

        void StartLasting(int slot, PowerupDefinition powerup)
        {
            if (!GameServices.Profile.SpendPowerup(powerup.id)) return;
            lastingEvent = powerup; lastingSlot = slot; lastingTurns = powerup.activeTurns;
            if (levelAudio && powerup.useSound) levelAudio.PlayEffect(powerup.useSound);
            RefreshPowerupSlots();
        }

        // PassRound(), as the level carries on after a round: `held` when the level was frozen for it.
        void TickLasting(bool held)
        {
            if (held) heldRounds++;
            if (!lastingEvent || --lastingTurns > 0) return;
            var ended = lastingEvent; lastingEvent = null;
            if (slotPowerups[lastingSlot] == ended.id) slotPowerups[lastingSlot] = null;
            lastingSlot = -1;
            if (levelAudio && ended.endSound) levelAudio.PlayEffect(ended.endSound);
            RefreshPowerupSlots();
        }

        // RefreshPowerupSlots(): what a slot shows changes as its Event starts lasting.
        string SlotLook(int slot, PowerupDefinition powerup) => powerup ? powerup.id + (LastingIn(slot) ? "+lasting" : "") : null;
        Sprite SlotIcon(int slot, PowerupDefinition powerup) => LastingIn(slot) && powerup.activeIcon ? powerup.activeIcon : powerup.icon;

        // RefreshPowerupSlots(): the turns left, upright over the lasting Event's icon.
        void AddTurnsLeft(SpriteRenderer face, PowerupDefinition powerup)
        {
            var size = face.sprite.bounds.size;
            var go = new GameObject(TurnsLeftName); go.transform.SetParent(face.transform, false);
            go.transform.localPosition = new Vector3(powerup.turnsCenter.x * size.x, powerup.turnsCenter.y * size.y, -.01f);
            var digits = go.AddComponent<TextMeshPro>();
            digits.font = uiFont; digits.fontSize = powerup.turnsSize; digits.fontStyle = FontStyles.Bold;
            digits.alignment = TextAlignmentOptions.Center; digits.textWrappingMode = TextWrappingModes.NoWrap;
            digits.rectTransform.sizeDelta = size; digits.color = powerup.turnsColor;
            digits.sortingOrder = face.sortingOrder + 1;
            digits.text = lastingTurns.ToString();
        }

        void UpdateTurnsLeft()
        {
            if (!lastingEvent || lastingSlot >= powerupSpheres.Count || !powerupSpheres[lastingSlot]) return;
            var turns = powerupSpheres[lastingSlot].transform.Find(TurnsLeftName);
            if (turns && turns.TryGetComponent<TextMeshPro>(out var digits)) digits.text = lastingTurns.ToString();
        }

        // Time Warp: the lasting Event and the rounds held as a shot is fired, and putting them back.
        Action CaptureLasting()
        {
            var powerup = lastingEvent; int slot = lastingSlot, turns = lastingTurns, held = heldRounds;
            return () => { lastingEvent = powerup; lastingSlot = slot; lastingTurns = turns; heldRounds = held; RefreshPowerupSlots(); };
        }
    }
}
