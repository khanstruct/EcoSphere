using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // Starfall's rows on the shared hex grid: row r of the level is grid row FirstRow + r (rows count upward, so waiting rows sit
    // above the visible ones), each with StarfallModifierDefinition.Columns cells and every other row shifted half a cell.
    // FirstRow keeps every reachable cell far from the cluster's core cell and its neighbours, which the rest of the game reserves.
    public static class StarfallLayout
    {
        public const int FirstRow = 24;
        public static Vector2Int Cell(int gridRow, int column) => new Vector2Int(column - gridRow / 2, gridRow);
        public static int Column(Vector2Int cell) => cell.x + cell.y / 2;
        public static bool InColumns(Vector2Int cell) { int column = Column(cell); return column >= 0 && column < StarfallModifierDefinition.Columns; }
        // The cluster's x so the rows sit centred in the playfield (a row spans its columns plus the half-cell shift).
        public static float CenterOffset => -((StarfallModifierDefinition.Columns - 1) * GameplayGeometry.CellSpacing + GameplayGeometry.CellSpacing * .5f) * .5f;

        public static List<Vector2Int> Row(int gridRow)
        {
            var cells = new List<Vector2Int>();
            for (int column = 0; column < StarfallModifierDefinition.Columns; column++) cells.Add(Cell(gridRow, column));
            return cells;
        }

        // Fills every row with the procedural cluster rules (equal shares, patches, merges) and splits them: the visible rows go on
        // the board, the waiting rows are returned lowest first.
        public static List<List<KeyValuePair<Vector2Int, int>>> Populate(BoardRules board, StarfallModifierDefinition starfall, IReadOnlyList<int> types,
            int seed, float clustering, ClusterGroupSettings groups)
        {
            var cells = new List<Vector2Int>();
            int rows = starfall.visibleRows + starfall.waitingRows;
            for (int row = 0; row < rows; row++) cells.AddRange(Row(FirstRow + row));
            ProceduralCluster.Populate(board, types, cells, seed, clustering, groups);
            var waiting = new List<List<KeyValuePair<Vector2Int, int>>>();
            for (int row = starfall.visibleRows; row < rows; row++)
            {
                var entries = new List<KeyValuePair<Vector2Int, int>>();
                foreach (var cell in Row(FirstRow + row)) { entries.Add(new KeyValuePair<Vector2Int, int>(cell, board.Cells[cell])); board.Cells.Remove(cell); }
                waiting.Add(entries);
            }
            return waiting;
        }

        // A natural sphere's place on Starfall rows: its world's cell is for the rotating cluster, so each takes a seeded visible
        // cell instead (never two on one cell).
        public static Dictionary<NaturalSpherePlacement, Vector2Int> NaturalCells(IReadOnlyList<NaturalSpherePlacement> naturals, IEnumerable<Vector2Int> visible, int seed)
        {
            var pool = new List<Vector2Int>(visible);
            pool.Sort((a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
            var random = new System.Random(seed ^ 0x57a2);
            var cells = new Dictionary<NaturalSpherePlacement, Vector2Int>();
            foreach (var natural in naturals)
            {
                if (pool.Count == 0) break;
                int index = random.Next(pool.Count); cells[natural] = pool[index]; pool.RemoveAt(index);
            }
            return cells;
        }
    }
}
