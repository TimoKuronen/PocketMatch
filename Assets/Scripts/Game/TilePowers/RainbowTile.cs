using System.Collections.Generic;
using UnityEngine;
using PocketMatch.Game.Rules;

namespace PocketMatch.Game.TilePowers
{
    public class RainbowTile : ITilePowerBehavior
    {
        public void Apply(Vector2Int origin, GridContext context, TileType matchedWithTile)
        {
            TileType targetType = matchedWithTile == TileType.None
                ? GetMostCommonType(context.Data, context.Width, context.Height)
                : matchedWithTile;

            var toDestroy = new List<Vector2Int>();

            for (int x = 0; x < context.Width; x++)
            {
                for (int y = 0; y < context.Height; y++)
                {
                    var data = context.Data[x, y];
                    if (data != null && data.State == TileState.Normal && data.Type == targetType)
                    {
                        toDestroy.Add(new Vector2Int(x, y));
                    }
                }
            }

            toDestroy.Add(origin);

            context.EnqueueStaggeredDestroy(toDestroy, origin, lineAxis: null);
        }

        public static TileType GetMostCommonType(TileData[,] data, int width, int height)
        {
            var counter = new Dictionary<TileType, int>();

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    var tile = data[x, y];
                    if (tile != null)
                    {
                        if (tile.State != TileState.Normal)
                            continue;

                        if (counter.TryGetValue(tile.Type, out int count))
                            counter[tile.Type] = count + 1;
                        else
                            counter[tile.Type] = 1;
                    }
                }
            }

            TileType mostCommon = TileType.Red;
            int maxCount = 0;
            foreach (var kvp in counter)
            {
                if (kvp.Value > maxCount)
                {
                    maxCount = kvp.Value;
                    mostCommon = kvp.Key;
                }
            }
            return mostCommon;
        }
    }
}
