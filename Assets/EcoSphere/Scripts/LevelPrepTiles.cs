using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace EcoSphere
{
    // Setup's collection (spheres, or power-ups) as described rows: each tile shows its turning sphere (or icon) on the left, and
    // its name above its description on the right, the description wrapping to as many lines as it needs. One column; two side
    // by side once the list is wide enough for each description to keep a readable line of about 400 px (TwoColumnWidth: an
    // ultrawide screen; a 16:9 screen keeps one wide column). The name leaves room for the chosen check in the upper-right
    // corner; the description below it runs the tile's full text width. Rows grow to fit their text, and
    // the two tiles sharing a row in two columns take the taller one's height so the columns line up.
    public sealed partial class LevelPrepView
    {
        const float TileGap = 10, TilePicture = 120, TileInset = 30, TileTextGap = 18, TileCheck = 48, TileCheckInset = 38;
        const float TileNameHeight = 36, TileNameGap = 2, TileMinHeight = 160, TileListTop = 12, TwoColumnWidth = 1180;
        const int TileNameSize = 26, TileDescriptionSize = 19;
        // The collection tile showing this sphere (or power-up); null when it isn't listed.
        internal UnityEngine.UI.Image TileFor(int type) { int index = collectionTypes.IndexOf(type); return index >= 0 && index < tiles.Count ? tiles[index] : null; }
        static readonly Color TileDescriptionColor = new Color(.78f, .81f, .86f);
        const string TileDescriptionName = "Description", TileElementsName = "Elements";
        const float TileElementsHeight = 28, TileElementsGap = 4; const int TileElementsSize = 18;
        static readonly Color TileElementsColor = new Color(1, .85f, .55f);

        // BuildCollection / BuildPowerupCollection: the name and description beside a tile's picture (placed by LayoutCollectionTiles).
        // `elements`: a sphere's contribution line (SphereCatalog.ContributionLine), one line under the description; empty: none.
        void DescribeTile(Transform tile, string description, string elements = "")
        {
            var name = tile.Find("Name").GetComponent<TMP_Text>();
            name.fontSize = TileNameSize; name.alignment = TextAlignmentOptions.BottomLeft;
            name.textWrappingMode = TextWrappingModes.NoWrap; name.overflowMode = TextOverflowModes.Ellipsis;
            var text = Text(TileDescriptionName, tile, description, TileDescriptionSize, new Vector2(300, 60), Vector2.zero);
            text.alignment = TextAlignmentOptions.TopLeft; text.color = TileDescriptionColor;
            text.textWrappingMode = TextWrappingModes.Normal; text.overflowMode = TextOverflowModes.Overflow;
            if (string.IsNullOrEmpty(elements)) return;
            var line = Text(TileElementsName, tile, elements, TileElementsSize, new Vector2(300, TileElementsHeight), Vector2.zero);
            line.alignment = TextAlignmentOptions.TopLeft; line.color = TileElementsColor;
            line.textWrappingMode = TextWrappingModes.NoWrap; line.overflowMode = TextOverflowModes.Ellipsis;
        }
        static float ElementsLine(Transform tile) => tile.Find(TileElementsName) ? TileElementsGap + TileElementsHeight : 0;

        internal int TileColumns { get; private set; }

        // Reflow: the shown tiles in the collection list `width` wide; returns the list's height.
        float LayoutCollectionTiles(RectTransform content, float width)
        {
            var shown = ActiveTiles;
            int columns = TileColumns = width >= TwoColumnWidth ? 2 : 1;
            float tileWidth = (width - (columns - 1) * TileGap) / columns;
            float textLeft = TileInset + TilePicture + TileTextGap, textWidth = tileWidth - textLeft - TileInset, nameWidth = textWidth - TileCheck;
            // Each tile's height from its description at this width; a row takes its tallest.
            var heights = new List<float>();
            foreach (int index in visibleTileIndices)
            {
                var description = shown[index].transform.Find(TileDescriptionName).GetComponent<TMP_Text>();
                float textHeight = Mathf.Ceil(description.GetPreferredValues(description.text, textWidth, 0).y);
                heights.Add(Mathf.Max(TileMinHeight, TileInset * 2 + TileNameHeight + TileNameGap + textHeight + ElementsLine(shown[index].transform)));
            }
            float top = -TileListTop;
            for (int row = 0; row * columns < visibleTileIndices.Count; row++)
            {
                float rowHeight = 0;
                for (int c = 0; c < columns && row * columns + c < heights.Count; c++) rowHeight = Mathf.Max(rowHeight, heights[row * columns + c]);
                for (int c = 0; c < columns && row * columns + c < heights.Count; c++)
                {
                    var rect = shown[visibleTileIndices[row * columns + c]].rectTransform;
                    rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
                    rect.sizeDelta = new Vector2(tileWidth, rowHeight);
                    rect.anchoredPosition = new Vector2(-width * .5f + tileWidth * .5f + c * (tileWidth + TileGap), top - rowHeight * .5f);
                    float left = -tileWidth * .5f, upper = rowHeight * .5f, textX = left + textLeft + textWidth * .5f, nameX = left + textLeft + nameWidth * .5f;
                    ScreenLayout.Place((RectTransform)rect.Find("Midnight backing"), rect.sizeDelta - new Vector2(42, 42), Vector2.zero);
                    ScreenLayout.Place((RectTransform)rect.Find("Rotating sphere"), Vector2.one * TilePicture, new Vector2(left + TileInset + TilePicture * .5f, 0));
                    var name = (RectTransform)rect.Find("Name");
                    ScreenLayout.Place(name, new Vector2(nameWidth, TileNameHeight), new Vector2(nameX, upper - TileInset - TileNameHeight * .5f));
                    var description = (RectTransform)rect.Find(TileDescriptionName);
                    float elements = ElementsLine(rect);
                    float descriptionTop = upper - TileInset - TileNameHeight - TileNameGap, descriptionHeight = rowHeight - TileInset * 2 - TileNameHeight - TileNameGap - elements;
                    ScreenLayout.Place(description, new Vector2(textWidth, descriptionHeight), new Vector2(textX, descriptionTop - descriptionHeight * .5f));
                    // The elements line sits on the tile's lower text edge, under however much the description took.
                    if (elements > 0) ScreenLayout.Place((RectTransform)rect.Find(TileElementsName), new Vector2(textWidth, TileElementsHeight),
                        new Vector2(textX, -upper + TileInset + TileElementsHeight * .5f));
                    ScreenLayout.Place((RectTransform)rect.Find("Selected check"), Vector2.one * TileCheck, new Vector2(tileWidth * .5f - TileCheckInset, upper - TileCheckInset));
                }
                top -= rowHeight + TileGap;
            }
            return -top;
        }

        // Checks: in every shown tile the name, description and picture keep to their own places inside the tile, and the
        // description fits its box.
        internal void ExpectTilesDescribed()
        {
            var shown = ActiveTiles;
            foreach (int index in visibleTileIndices)
            {
                var tile = shown[index].rectTransform;
                var picture = (RectTransform)tile.Find("Rotating sphere"); var name = (RectTransform)tile.Find("Name");
                var description = tile.Find(TileDescriptionName).GetComponent<TMP_Text>(); var text = description.rectTransform;
                description.ForceMeshUpdate();
                string label = tile.name;
                if (string.IsNullOrWhiteSpace(description.text)) throw new System.Exception("Prep tiles: " + label + " shows no description");
                if (description.isTextOverflowing || description.textBounds.min.y < text.rect.yMin - .5f) throw new System.Exception("Prep tiles: " + label + "'s description overflows its box");
                float pictureRight = picture.anchoredPosition.x + picture.sizeDelta.x * .5f;
                if (name.anchoredPosition.x - name.sizeDelta.x * .5f < pictureRight || text.anchoredPosition.x - text.sizeDelta.x * .5f < pictureRight)
                    throw new System.Exception("Prep tiles: " + label + "'s text overlaps its picture");
                if (name.anchoredPosition.y - name.sizeDelta.y * .5f < text.anchoredPosition.y + text.sizeDelta.y * .5f - .5f)
                    throw new System.Exception("Prep tiles: " + label + "'s name overlaps its description");
                if (text.anchoredPosition.y - text.sizeDelta.y * .5f < -tile.sizeDelta.y * .5f || picture.sizeDelta.y > tile.sizeDelta.y)
                    throw new System.Exception("Prep tiles: " + label + " spills out of its tile");
                var elements = tile.Find(TileElementsName);
                if (elements)
                {
                    var line = elements.GetComponent<TMP_Text>(); var box = line.rectTransform; line.ForceMeshUpdate();
                    if (box.anchoredPosition.y + box.sizeDelta.y * .5f > text.anchoredPosition.y - text.sizeDelta.y * .5f + .5f)
                        throw new System.Exception("Prep tiles: " + label + "'s elements line overlaps its description");
                    if (box.anchoredPosition.y - box.sizeDelta.y * .5f < -tile.sizeDelta.y * .5f || line.text.Contains("Null") || line.isTextTruncated)
                        throw new System.Exception("Prep tiles: " + label + "'s elements line doesn't fit, or lists Null: " + line.text);
                }
            }
        }
    }
}
