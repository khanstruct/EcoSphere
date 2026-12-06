using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // Setup's power-up slots: one frame per slot the player owns (ProfileService.PowerupSlots), under the chosen spheres. Clicking
    // a slot opens a picker of stored power-ups (with how many are still free to assign) and "Empty". Begin hands the assignment
    // to the level (GameSession.PrepareLoadout); nothing is spent until a power-up is fired.
    public sealed partial class LevelPrepView
    {
        readonly List<Image> powerupSlotFrames = new List<Image>();
        string[] assignedPowerups = new string[0];
        RectTransform powerupPicker, pickerList;
        TMP_Text pickerHeading;
        int pickingSlot = -1;
        internal IReadOnlyList<Image> PowerupSlotFrames => powerupSlotFrames;
        internal IReadOnlyList<string> AssignedPowerups => assignedPowerups;
        internal bool PowerupPickerOpen => powerupPicker && powerupPicker.gameObject.activeSelf;
        internal RectTransform PowerupPickerList => pickerList;
        internal Camera PrepCamera => view;

        void BuildPowerupSlots(Transform loadout)
        {
            var catalog = PowerupCatalog.Current;
            Text("Power-up heading", loadout, "Power-ups", 24, new Vector2(245, 34), Vector2.zero);
            int slots = GameServices.Profile.PowerupSlots();
            assignedPowerups = new string[slots];
            for (int i = 0; i < slots; i++)
            {
                var frameImage = Image("Power-up slot " + (i + 1), loadout, catalog.emptySlot, new Vector2(90, 90), Vector2.zero);
                frameImage.raycastTarget = true;
                var button = frameImage.gameObject.AddComponent<Button>(); button.targetGraphic = frameImage; button.transition = Selectable.Transition.None;
                ButtonClickSound.Attach(button);
                int slot = i; button.onClick.AddListener(() => OpenPowerupPicker(slot));
                powerupSlotFrames.Add(frameImage);
            }
            RefreshPowerupSlots();
        }

        // How many of a power-up are stored and not already assigned to another slot.
        int FreePowerups(string id, int exceptSlot)
        {
            int free = GameServices.Profile.PowerupCount(id);
            for (int i = 0; i < assignedPowerups.Length; i++) if (i != exceptSlot && assignedPowerups[i] == id) free--;
            return free;
        }

        void RefreshPowerupSlots()
        {
            var catalog = PowerupCatalog.Current;
            for (int i = 0; i < powerupSlotFrames.Count; i++)
            {
                var slot = powerupSlotFrames[i].rectTransform;
                var old = slot.Find("Assigned power-up");
                if (old) { old.gameObject.SetActive(false); old.SetParent(null, false); Destroy(old.gameObject); }
                var powerup = assignedPowerups[i] != null ? catalog.Get(assignedPowerups[i]) : null;
                powerupSlotFrames[i].sprite = powerup ? catalog.fullSlot : catalog.emptySlot;
                if (powerup) Preview(Rect("Assigned power-up", slot, slot.sizeDelta * .62f, Vector2.zero), powerup.ammo.id);
            }
        }

        public void OpenPowerupPicker(int slot)
        {
            if (SetupInputBlocked || slot < 0 || slot >= assignedPowerups.Length) return;
            pickingSlot = slot;
            if (!powerupPicker) BuildPowerupPicker();
            foreach (Transform option in pickerList) Destroy(option.gameObject);
            pickerList.DetachChildren();
            pickerHeading.text = "Power-up slot " + (slot + 1);
            var catalog = PowerupCatalog.Current; int row = 0;
            foreach (var powerup in catalog.powerups)
            {
                int free = FreePowerups(powerup.id, slot);
                if (free <= 0) continue;
                var option = PickerOption(powerup.displayName + "  ×" + free, row++, () => AssignPowerup(powerup.id));
                option.name = "Pick " + powerup.id;
                Preview(Rect("Power-up sphere", option.transform, new Vector2(70, 70), new Vector2(-200, 0)), powerup.ammo.id);
            }
            if (row == 0)
            {
                var none = Text("No power-ups", pickerList, "No power-ups stored yet", 24, new Vector2(500, 60), new Vector2(0, -45 - 90 * row++));
                none.rectTransform.anchorMin = none.rectTransform.anchorMax = new Vector2(.5f, 1);
            }
            PickerOption("Empty slot", row++, () => AssignPowerup(null)).name = "Pick empty";
            PickerOption("Cancel", row++, ClosePowerupPicker).name = "Cancel";
            powerupPicker.gameObject.SetActive(true); powerupPicker.SetAsLastSibling();
            LayoutPowerupPicker(row);
        }

        void AssignPowerup(string id)
        {
            if (pickingSlot < 0) return;
            if (id == null || FreePowerups(id, pickingSlot) > 0) assignedPowerups[pickingSlot] = id;
            ClosePowerupPicker(); RefreshPowerupSlots();
        }
        void ClosePowerupPicker() { pickingSlot = -1; if (powerupPicker) powerupPicker.gameObject.SetActive(false); }

        void BuildPowerupPicker()
        {
            powerupPicker = Rect("Power-up picker", layoutCanvas.transform, Vector2.zero, Vector2.zero);
            powerupPicker.anchorMin = Vector2.zero; powerupPicker.anchorMax = Vector2.one; powerupPicker.offsetMin = powerupPicker.offsetMax = Vector2.zero;
            var shield = powerupPicker.gameObject.AddComponent<Image>(); shield.color = new Color(0, .005f, .015f, .8f); shield.raycastTarget = true;
            var panel = Frame("Picker panel", powerupPicker, new Vector2(600, 400), Vector2.zero);
            pickerHeading = Text("Picker heading", panel.transform, "", 30, new Vector2(520, 50), Vector2.zero);
            pickerList = Rect("Picker options", panel.transform, new Vector2(520, 300), Vector2.zero);
        }

        Button PickerOption(string label, int row, UnityEngine.Events.UnityAction onClick)
        {
            var option = Frame("Option", pickerList, new Vector2(520, 80), new Vector2(0, -45 - 90 * row));
            option.rectTransform.anchorMin = option.rectTransform.anchorMax = new Vector2(.5f, 1);
            option.raycastTarget = true;
            var text = Text("Label", option.transform, label, 26, new Vector2(380, 60), new Vector2(40, 0));
            var button = option.gameObject.AddComponent<Button>(); button.targetGraphic = option;
            ButtonClickSound.Attach(button); button.onClick.AddListener(onClick);
            return button;
        }

        void LayoutPowerupPicker(int rows)
        {
            var panel = (RectTransform)powerupPicker.Find("Picker panel");
            float height = 130 + rows * 90;
            panel.sizeDelta = new Vector2(600, height);
            ((RectTransform)panel.Find("Midnight backing")).sizeDelta = panel.sizeDelta - Vector2.one * 42;
            ScreenLayout.Place(pickerHeading.rectTransform, new Vector2(520, 50), new Vector2(0, height * .5f - 55));
            ScreenLayout.Place(pickerList, new Vector2(520, rows * 90), new Vector2(0, -25));
        }

        // Places the heading and slot frames in the loadout panel's bottom band (above the selection count).
        // The power-up row along the loadout panel's bottom; returns the top of the space it uses so the sphere slots take the rest.
        // Wide panels put the heading beside the frames on one line to leave the chosen spheres more height; narrow ones stack it above.
        float LayoutPowerupSlots(Transform loadout, float width, float height, bool wide)
        {
            float bandBottom = -height * .5f + (wide ? 62 : 95);
            int slots = powerupSlotFrames.Count;
            var heading = (RectTransform)loadout.Find("Power-up heading");
            float headingWidth = wide ? 140 : width - 35, rowWidth = wide ? width - 60 - headingWidth : width - 50;
            float size = Mathf.Min(wide ? 70 : 96, rowWidth / Mathf.Max(1, slots) - 6);
            float rowSpan = slots * (size + 6) - 6;
            float rowLeft = wide ? -(headingWidth + 12 + rowSpan) * .5f + headingWidth + 12 : -rowSpan * .5f;   // wide: heading and frames centred as one group
            if (wide) ScreenLayout.Place(heading, new Vector2(headingWidth, 34), new Vector2(rowLeft - 12 - headingWidth * .5f, bandBottom + size * .5f));
            else ScreenLayout.Place(heading, new Vector2(headingWidth, 34), new Vector2(0, bandBottom + size + 30));
            for (int i = 0; i < slots; i++)
            {
                var slot = powerupSlotFrames[i].rectTransform;
                ScreenLayout.Place(slot, Vector2.one * size, new Vector2(rowLeft + size * .5f + i * (size + 6), bandBottom + size * .5f));
                var assigned = slot.Find("Assigned power-up") as RectTransform;
                if (assigned) assigned.sizeDelta = slot.sizeDelta * .62f;
            }
            return bandBottom + size + (wide ? 8 : 50);
        }
    }
}
