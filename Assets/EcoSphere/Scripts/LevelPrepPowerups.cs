using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // Setup's power-ups, chosen the way spheres are. The collection panel's View Powerups list shows one tile per stored power-up
    // type (with how many are stored). A level may hold several copies of one power-up, up to how many are stored: clicking a tile
    // puts another copy in the first empty slot, and once no more can go in (every copy chosen, or no slot free) the next click
    // takes all its copies out. Clicking a filled slot empties it, and later slots move up, like the chosen spheres. Clicking an
    // empty slot opens the power-up list. Begin hands the assignment to the level (GameSession.PrepareLoadout); nothing is spent
    // until one is fired.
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
        // Red dots on View Powerups and on the power-ups stored since the player last looked (ProfileService.NewPowerups). Opening
        // the power-up list counts as looking, so the marks are cleared from the profile then and leaving the screen keeps them
        // cleared; the dots stay in sight until a marked power-up is clicked or the list is switched back to spheres.
        readonly List<Image> newDots = new List<Image>();
        internal IReadOnlyList<Image> NewPowerupDots => newDots;
        internal bool NewPowerupDotsShown => newDots.Exists(dot => dot.gameObject.activeSelf);

        void AddNewDot(RectTransform target)
        {
            var catalog = PowerupCatalog.Current;
            newDots.Add(NoticeDot.Attach(target, catalog.newMarkerSize, catalog.newMarkerColor, catalog.newMarkerInset));
        }

        void HideNewDots() { foreach (var dot in newDots) dot.gameObject.SetActive(false); }

        // Called as the collection switches lists.
        void NoteCollectionShown(SetupCollectionView view)
        {
            if (view == SetupCollectionView.Powerups) GameServices.Profile.ClearNewPowerups();
            else HideNewDots();
        }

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
                else PowerupIcon(picture, powerup);
                Text("Name", tile.transform, powerup.displayName + "  ×" + GameServices.Profile.PowerupCount(id), 27, new Vector2(210, 50), new Vector2(0, -85));
                DescribeTile(tile.transform, powerup.Description);   // beside its picture (LevelPrepTiles)
                tile.raycastTarget = true; var button = tile.gameObject.AddComponent<Button>(); button.targetGraphic = tile;
                ButtonClickSound.Attach(button); button.transition = Selectable.Transition.None;
                string chosen = id; button.onClick.AddListener(() => TogglePowerup(chosen));
                var check = Image("Selected check", tile.transform, selectedCheck, new Vector2(56, 56), Vector2.zero);
                // How many copies are chosen, beside the check; shown once more than one is.
                var count = Text(ChosenCountName, check.transform, "", 30, new Vector2(70, 40), new Vector2(-62, 0));
                count.alignment = TextAlignmentOptions.Right; count.fontStyle = FontStyles.Bold;
                check.gameObject.SetActive(false);
                if (GameServices.Profile.IsNewPowerup(id)) AddNewDot(tile.rectTransform);
            }
            var note = Text("Collection note", powerupList, powerupIds.Count == 0 ? "No power-ups stored yet" : "More power-ups await discovery", 22, new Vector2(480, 80), Vector2.zero);
            note.rectTransform.anchorMin = note.rectTransform.anchorMax = new Vector2(.5f, 1);
            note.color = new Color(.6f, .66f, .74f);
            powerupList.gameObject.SetActive(false);
        }

        const string ChosenCountName = "Chosen count";

        // A power-up without a sphere shows its icon, with any watch hands over it at 12 (the Time Warp) and any orbiting body behind
        // it as before a round (Orbit), as in its level slot.
        static void PowerupIcon(RectTransform picture, PowerupDefinition powerup)
        {
            float iconScale = Mathf.Min(picture.sizeDelta.x / powerup.icon.rect.width, picture.sizeDelta.y / powerup.icon.rect.height);
            var holder = picture.gameObject;
            if (powerup.orbiter)
            {
                var body = new GameObject("Orbiter", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                body.transform.SetParent(picture, false); body.sprite = powerup.orbiter; body.preserveAspect = true; body.raycastTarget = false;
                body.rectTransform.sizeDelta = powerup.icon.rect.size * iconScale * powerup.orbiterScale;
                body.rectTransform.anchoredPosition = Vector2.Scale(powerup.orbiterCenter, powerup.icon.rect.size) * iconScale;
                body.rectTransform.localRotation = Quaternion.Euler(0, 0, -powerup.orbiterStartDegrees);
                holder = new GameObject("Icon", typeof(RectTransform));   // the icon in front of it
                var rect = (RectTransform)holder.transform; rect.SetParent(picture, false); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            }
            var icon = holder.AddComponent<Image>(); icon.sprite = powerup.icon; icon.preserveAspect = true; icon.raycastTarget = false;
            foreach (var (name, hand) in new[] { ("Hour hand", powerup.hourHand), ("Minute hand", powerup.minuteHand) })
            {
                if (!hand) continue;
                var part = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                part.transform.SetParent(picture, false); part.sprite = hand; part.preserveAspect = true; part.raycastTarget = false;
                var rect = part.rectTransform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
                // Same canvas as the icon: scaled alike, the hub moved onto the dial's centre.
                float scale = Mathf.Min(picture.sizeDelta.x / powerup.icon.rect.width, picture.sizeDelta.y / powerup.icon.rect.height);
                rect.anchoredPosition = Vector2.Scale(powerup.handsCenter, powerup.icon.rect.size) * scale;
                rect.sizeDelta = Vector2.zero; rect.localScale = Vector3.one * hand.rect.width / powerup.icon.rect.width;
            }
        }

        // How many copies of this power-up are in the slots.
        public int ChosenCount(string id)
        {
            int count = 0;
            foreach (string assigned in assignedPowerups) if (assigned == id) count++;
            return count;
        }

        bool CanAddPowerup(string id) => powerupIds.Contains(id) && System.Array.IndexOf(assignedPowerups, null) >= 0 && ChosenCount(id) < GameServices.Profile.PowerupCount(id);

        // Clicking a tile chooses another copy of the power-up; when no more can go in, it takes all its copies out.
        public void TogglePowerup(string id)
        {
            if (SetupInputBlocked) return;
            int index = powerupIds.IndexOf(id);
            if (index >= 0 && powerupTiles[index].transform.Find(NoticeDot.Name)) HideNewDots();   // a marked power-up clicked
            if (CanAddPowerup(id)) AddPowerup(id); else RemoveAllPowerups(id);
        }

        // Puts another stored copy of a power-up in the first empty slot.
        public void AddPowerup(string id)
        {
            if (SetupInputBlocked || !CanAddPowerup(id)) return;
            assignedPowerups[System.Array.IndexOf(assignedPowerups, null)] = id; Refresh();
        }

        // Takes every chosen copy of a power-up out; the rest move up.
        public void RemoveAllPowerups(string id)
        {
            if (SetupInputBlocked || ChosenCount(id) == 0) return;
            var kept = new List<string>();
            foreach (string assigned in assignedPowerups) if (assigned != null && assigned != id) kept.Add(assigned);
            for (int i = 0; i < assignedPowerups.Length; i++) assignedPowerups[i] = i < kept.Count ? kept[i] : null;
            Refresh();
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
                else PowerupIcon(picture, powerup);
            }
            for (int i = 0; i < powerupTiles.Count; i++)
            {
                int chosen = ChosenCount(powerupIds[i]);
                powerupTiles[i].color = new Color(1, 1, 1, chosen > 0 ? 1 : .35f);
                var check = powerupTiles[i].transform.Find("Selected check");
                check.gameObject.SetActive(chosen > 0);
                check.Find(ChosenCountName).GetComponent<TMP_Text>().text = chosen > 1 ? "×" + chosen : "";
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
