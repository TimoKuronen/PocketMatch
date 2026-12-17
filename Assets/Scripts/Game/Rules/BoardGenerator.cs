using System;
using System.Collections.Generic;

namespace PocketMatch.Game.Rules
{
    /// <summary>Arranges tile colors so a board starts with no matches and at least one move.</summary>
    public static class BoardGenerator
    {
        /// <summary>Gives every normal tile a new color. False when no playable board came up within the attempts.</summary>
        public static bool RandomizeUntilPlayable(
            TileData[,] grid,
            MatchFinder matchFinder,
            Func<TileType> nextTileType,
            int maxAttempts = 200)
        {
            var tiles = NormalTiles(grid);

            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                foreach (var tile in tiles)
                    tile.Type = nextTileType();

                if (IsPlayable(grid, matchFinder))
                    return true;
            }

            return false;
        }

        /// <summary>Permutes the colors already on the board. False when the last arrangement is not playable.</summary>
        public static bool ShuffleUntilPlayable(
            TileData[,] grid,
            MatchFinder matchFinder,
            System.Random rng = null,
            int maxAttempts = 150)
        {
            var tiles = NormalTiles(grid);

            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                for (int i = tiles.Count - 1; i > 0; i--)
                {
                    int j = rng?.Next(0, i + 1) ?? UnityEngine.Random.Range(0, i + 1);
                    (tiles[i].Type, tiles[j].Type) = (tiles[j].Type, tiles[i].Type);
                }

                if (IsPlayable(grid, matchFinder))
                    return true;
            }

            return false;
        }

        private static bool IsPlayable(TileData[,] grid, MatchFinder matchFinder)
        {
            return matchFinder.GetMatchGroups(grid).Count == 0 && PotentialMoves.Exists(grid);
        }

        private static List<TileData> NormalTiles(TileData[,] grid)
        {
            var tiles = new List<TileData>();

            foreach (var tile in grid)
            {
                if (tile != null && tile.State == TileState.Normal)
                    tiles.Add(tile);
            }

            return tiles;
        }
    }
}
