using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // Setup's power-ups, chosen the way spheres are. The collection panel's View Powerups list shows one tile per stored power-up
    // type (with how many are stored). Clicking a tile puts it in the first empty power-up slot, or takes it out if it is already
    // in one; clicking a filled slot empties it, and later slots move up, like the chosen spheres. Clicking an empty slot opens the
    // power-up list. Begin hands the assignment to the level (GameSession.PrepareLoadout); nothing is spent until one is fired.
    public sealed partial class LevelPrepView
    {
        readonly List<Image> powerupSlotFrames = new List<Image>();
        readonly List<Image> powerupTiles = new List<Image>();
        readonly List<string> powerupIds = new List<string>();
        string[] assignedPowerups = new string[0];
        RectTransform powerupList;
        internal IReadOnlyList<Image> PowerupSlotFrames => powerupSlotFrames;
        internal IReadOnlyList<string> AssignedPowerups => assignedPowerups;
        internal IReadOnlyList<Image> PowerupTiles => powerupTiles;
        internal IReadOnlyList<string> PowerupTileIds => powerupIds;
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
                int slot = i; button.onClick.AddListener(() => ClickPowerupSlot(slot));
                powerupSlotFrames.Add(frameImage);
            }
        }

        // The power-up list: every stored type, alphabetical, built hidden under the collection viewport beside the sphere list.
        void BuildPowerupCollection(RectTransform viewport)
        {
            powerupList = Rect("Powerup list", viewport, new Vector2(510, 755), Vector2.zero);
            powerupList.anchorMin = powerupList.anchorMax = new Vector2(.5f, 1); powerupList.pivot = new Vector2(.5f, 1);
            var catalog = PowerupCatalog.Current;
            foreach (var powerup in catalog.powerups) if (GameServices.Profile.PowerupCount(powerup.id) > 0) powerupIds.Add(powerup.id);
            powerupIds.Sort((a, b) => string.Compare(catalog.Get(a).displayName, catalog.Get(b).displayName, System.StringComparison.OrdinalIgnoreCase));
            foreach (string id in powerupIds)
            {
                var powerup = catalog.Get(id);
                var tile = Frame(powerup.displayName, powerupList, new Vector2(245, 260), Vector2.zero);
                tile.rectTransform.anchorMin = tile.rectTransform.anchorMax = new Vector2(.5f, 1);
                tile.color = new Color(1, 1, 1, .35f); powerupTiles.Add(tile);
                // Same parts as a sphere tile, so the panel lays both out alike: an ammo power-up shows its turning sphere, others their icon.
                var picture = Rect("Rotating sphere", tile.transform, new Vector2(185, 185), new Vector2(0, 20));
                if (powerup.ammo) Preview(picture, powerup.ammo.id);
                else { var icon = picture.gameObject.AddComponent<Image>(); icon.sprite = powerup.icon; icon.preserveAspect = true; icon.raycastTarget = false; }
                Text("Name", tile.transform, powerup.displayName + "  ×" + GameServices.Profile.PowerupCount(id), 27, new Vector2(210, 50), new Vector2(0, -85));
                tile.raycastTarget = true; var button = tile.gameObject.AddComponent<Button>(); button.targetGraphic = tile;
                ButtonClickSound.Attach(button); button.transition = Selectable.Transition.None;
                string chosen = id; button.onClick.AddListener(() => TogglePowerup(chosen));
                var check = Image("Selected check", tile.transform, selectedCheck, new Vector2(56, 56), Vector2.zero);
                check.gameObject.SetActive(false);
            }
            var note = Text("Collection note", powerupList, powerupIds.Count == 0 ? "No power-ups stored yet" : "More power-ups await discovery", 22, new Vector2(480, 80), Vector2.zero);
            note.rectTransform.anchorMin = note.rectTransform.anchorMax = new Vector2(.5f, 1);
            note.color = new Color(.6f, .66f, .74f);
            powerupList.gameObject.SetActive(false);
        }

        // Clicking a tile chooses the power-up, or removes it if it is already in a slot.
        public void TogglePowerup(string id)
        {
            if (SetupInputBlocked) return;
            int slot = System.Array.IndexOf(assignedPowerups, id);
            if (slot >= 0) RemovePowerup(slot); else AddPowerup(id);
        }

        // Puts a stored power-up in the first empty slot.
        public void AddPowerup(string id)
        {
            if (SetupInputBlocked || !powerupIds.Contains(id) || System.Array.IndexOf(assignedPowerups, id) >= 0) return;
            int slot = System.Array.IndexOf(assignedPowerups, null);
            if (slot < 0) return;
            assignedPowerups[slot] = id; Refresh();
        }

        // Empties a slot; the slots after it move up so the chosen power-ups stay together from the first slot.
        public void RemovePowerup(int slot)
        {
            if (SetupInputBlocked || slot < 0 || slot >= assignedPowerups.Length || assignedPowerups[slot] == null) return;
            for (int i = slot; i < assignedPowerups.Length - 1; i++) assignedPowerups[i] = assignedPowerups[i + 1];
            assignedPowerups[assignedPowerups.Length - 1] = null;
            Refresh();
        }

        void ClickPowerupSlot(int slot)
        {
            if (SetupInputBlocked || slot < 0 || slot >= assignedPowerups.Length) return;
            if (assignedPowerups[slot] != null) RemovePowerup(slot); else ShowCollection(SetupCollectionView.Powerups);
        }

        // The slot frames (green when filled, with the power-up's sphere or icon) and the tiles' chosen state. Part of Refresh.
        void RefreshPowerups()
        {
            var catalog = PowerupCatalog.Current;
            for (int i = 0; i < powerupSlotFrames.Count; i++)
            {
                var slot = powerupSlotFrames[i].rectTransform;
                var old = slot.Find("Assigned power-up");
                if (old) { old.gameObject.SetActive(false); old.SetParent(null, false); Destroy(old.gameObject); }
                var powerup = assignedPowerups[i] != null ? catalog.Get(assignedPowerups[i]) : null;
                powerupSlotFrames[i].sprite = powerup ? catalog.fullSlot : catalog.emptySlot;
                if (!powerup) continue;
                var picture = Rect("Assigned power-up", slot, slot.sizeDelta * .62f, Vector2.zero);
                if (powerup.ammo) Preview(picture, powerup.ammo.id);
                else { var icon = picture.gameObject.AddComponent<Image>(); icon.sprite = powerup.icon; icon.preserveAspect = true; icon.raycastTarget = false; }
            }
            for (int i = 0; i < powerupTiles.Count; i++)
            {
                bool chosen = System.Array.IndexOf(assignedPowerups, powerupIds[i]) >= 0;
                powerupTiles[i].color = new Color(1, 1, 1, chosen ? 1 : .35f);
                powerupTiles[i].transform.Find("Selected check").gameObject.SetActive(chosen);
            }
        }

        // The power-up row along the loadout panel's bottom; returns the top of the space it uses so the sphere slots take the rest.
        // Wide panels put the heading beside the frames on one line to leave the chosen spheres more height; narrow ones stack it above.
        float LayoutPowerupSlots(Transform loadout, float width, float height, bool wide)
        {
            float bandBottom = -height * .5f + (wide ? 34 : 45);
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
