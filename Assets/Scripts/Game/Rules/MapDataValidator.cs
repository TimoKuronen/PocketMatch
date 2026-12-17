using System.Collections.Generic;

namespace PocketMatch.Game.Rules
{
    /// <summary>Checks that a level can be loaded and played to completion.</summary>
    public static class MapDataValidator
    {
        private const int MinSize = 3;
        private const int MinColors = 3;

        public static List<string> Validate(MapData map)
        {
            var errors = new List<string>();

            if (map.width < MinSize || map.height < MinSize)
                errors.Add($"Board is {map.width}x{map.height}; both sides need at least {MinSize} cells.");

            if (map.tiles == null || map.tiles.Length != map.width * map.height)
            {
                errors.Add($"Tile count {map.tiles?.Length ?? 0} does not match the {map.width}x{map.height} board.");
                return errors;
            }

            if (map.AllowedTileColors == null || map.AllowedTileColors.Length < MinColors)
                errors.Add($"At least {MinColors} tile colors are required.");

            if (map.VictoryConditions == null || map.VictoryConditions.MoveLimit <= 0)
                errors.Add("Move limit must be greater than zero.");

            AddUnreachableCells(map, errors);
            return errors;
        }

        /// <summary>
        /// A cell that empties must be able to receive a tile again, either falling from the spawner or sliding in
        /// diagonally when its own column is obstructed above. Obstacles count as present, their state at level start.
        /// </summary>
        private static void AddUnreachableCells(MapData map, List<string> errors)
        {
            var reachable = new bool[map.width, map.height];

            for (int y = map.height - 1; y >= 0; y--)
            {
                for (int x = 0; x < map.width; x++)
                {
                    if (IsObstacle(map, x, y))
                        continue;

                    reachable[x, y] = y == map.height - 1
                        || reachable[x, y + 1]
                        || (IsColumnObstructedAbove(map, x, y)
                            && (IsReachable(reachable, x - 1, y + 1) || IsReachable(reachable, x + 1, y + 1)));

                    if (!reachable[x, y])
                        errors.Add($"Cell ({x}, {y}) can never be refilled.");
                }
            }
        }

        private static bool IsReachable(bool[,] reachable, int x, int y)
        {
            return x >= 0 && x < reachable.GetLength(0) && reachable[x, y];
        }

        private static bool IsColumnObstructedAbove(MapData map, int x, int y)
        {
            for (int above = y + 1; above < map.height; above++)
            {
                if (IsObstacle(map, x, above))
                    return true;
            }

            return false;
        }

        private static bool IsObstacle(MapData map, int x, int y)
        {
            var tile = map.GetTile(x, y);
            return tile.isBlocked || tile.isDestroyable;
        }
    }
}
