using UnityEngine;

namespace PocketMatch.Game.Rules
{
    /// <summary>
    /// Moves open to the player on a stable board: every power tile, plus every adjacent swap of two normal tiles
    /// that lines up three or more.
    /// </summary>
    public static class PotentialMoves
    {
        private const int RunLength = 3;

        public static bool Exists(TileData[,] grid) => Count(grid, 1) > 0;

        /// <param name="stopAt">Counting ends once this many moves are found.</param>
        public static int Count(TileData[,] grid, int stopAt = int.MaxValue)
        {
            int width = grid.GetLength(0);
            int height = grid.GetLength(1);
            int count = 0;

            foreach (var tile in grid)
            {
                if (tile != null && tile.Power != TilePower.None && ++count >= stopAt)
                    return count;
            }

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (x + 1 < width && SwapFormsRun(grid, new Vector2Int(x, y), new Vector2Int(x + 1, y)) && ++count >= stopAt)
                        return count;

                    if (y + 1 < height && SwapFormsRun(grid, new Vector2Int(x, y), new Vector2Int(x, y + 1)) && ++count >= stopAt)
                        return count;
                }
            }

            return count;
        }

        // Exchanges the two colors in place and restores them before returning.
        private static bool SwapFormsRun(TileData[,] grid, Vector2Int first, Vector2Int second)
        {
            var a = grid[first.x, first.y];
            var b = grid[second.x, second.y];

            if (!IsNormal(a) || !IsNormal(b) || a.Type == b.Type)
                return false;

            (a.Type, b.Type) = (b.Type, a.Type);
            bool formsRun = IsInRun(grid, first) || IsInRun(grid, second);
            (a.Type, b.Type) = (b.Type, a.Type);

            return formsRun;
        }

        private static bool IsInRun(TileData[,] grid, Vector2Int pos)
        {
            return 1 + Matching(grid, pos, Vector2Int.left) + Matching(grid, pos, Vector2Int.right) >= RunLength
                || 1 + Matching(grid, pos, Vector2Int.down) + Matching(grid, pos, Vector2Int.up) >= RunLength;
        }

        private static int Matching(TileData[,] grid, Vector2Int from, Vector2Int step)
        {
            var type = grid[from.x, from.y].Type;
            int count = 0;

            for (var pos = from + step;
                 GridHelperMethods.IsInBounds(grid.GetLength(0), grid.GetLength(1), pos);
                 pos += step)
            {
                var tile = grid[pos.x, pos.y];
                if (!IsNormal(tile) || tile.Type != type)
                    break;

                count++;
            }

            return count;
        }

        private static bool IsNormal(TileData tile) => tile != null && tile.State == TileState.Normal;
    }
}
