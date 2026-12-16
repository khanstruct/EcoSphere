using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // Setup's red dots for what the player has gained but not yet clicked: one on each newly owned sphere's tile and each newly
    // stored power-up's tile (ProfileService.IsNewSphere / IsNewPowerup), and one on the Spheres or Powerups tab while any of its
    // tiles shows a dot (a mark with no tile, e.g. a power-up since spent, marks no tab). A mark lasts, across visits to setup,
    // until its own tile is clicked.
    public sealed partial class LevelPrepView
    {
        readonly Dictionary<Image, Image> tileDots = new Dictionary<Image, Image>();   // tile → its dot
        readonly Dictionary<SetupCollectionView, List<Image>> viewDots = new Dictionary<SetupCollectionView, List<Image>>();   // each list's tile dots
        readonly Dictionary<SetupCollectionView, Image> tabDots = new Dictionary<SetupCollectionView, Image>();
        internal bool TileMarked(Image tile) => tileDots.TryGetValue(tile, out var dot) && dot.gameObject.activeSelf;
        internal bool TabMarked(SetupCollectionView view) => tabDots[view].gameObject.activeSelf;
        internal IReadOnlyList<int> SphereTileIds => collectionTypes;
        internal Image SphereTile(int id) { int index = collectionTypes.IndexOf(id); return index >= 0 ? tiles[index] : null; }
        internal int MarkedTileCount { get { int count = 0; foreach (var dot in tileDots.Values) if (dot.gameObject.activeSelf) count++; return count; } }

        static Image NewDot(RectTransform target)
        {
            var catalog = PowerupCatalog.Current;   // the dot's look, shared by spheres and power-ups
            return NoticeDot.Attach(target, catalog.newMarkerSize, catalog.newMarkerColor, catalog.newMarkerInset);
        }

        void BuildNewMarks()
        {
            var profile = GameServices.Profile;
            foreach (var pair in viewTabs) viewDots[pair.Key] = new List<Image>();
            for (int i = 0; i < tiles.Count; i++) { int id = collectionTypes[i]; if (profile.IsNewSphere(id)) MarkTile(SetupCollectionView.Spheres, tiles[i], () => profile.ClearNewSphere(id)); }
            for (int i = 0; i < powerupTiles.Count; i++) { string id = powerupIds[i]; if (profile.IsNewPowerup(id)) MarkTile(SetupCollectionView.Powerups, powerupTiles[i], () => profile.ClearNewPowerup(id)); }
            foreach (var pair in viewTabs) tabDots[pair.Key] = NewDot(pair.Value.image.rectTransform);
            UpdateTabDots();
        }

        // The tile's own click (choosing it) also clears its mark. The tutorial's input shield keeps clicks off the tiles while a
        // lesson is open, so only the click that closed one needs ignoring.
        void MarkTile(SetupCollectionView view, Image tile, Action clear)
        {
            var dot = NewDot(tile.rectTransform); tileDots[tile] = dot; viewDots[view].Add(dot);
            tile.GetComponent<Button>().onClick.AddListener(() =>
            {
                if (Time.frameCount == dialogDismissedFrame || !dot.gameObject.activeSelf) return;
                dot.gameObject.SetActive(false); clear(); UpdateTabDots();
            });
        }

        void UpdateTabDots()
        {
            foreach (var pair in tabDots) pair.Value.gameObject.SetActive(viewDots[pair.Key].Exists(dot => dot.gameObject.activeSelf));
        }
    }
}
