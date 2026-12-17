using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PocketMatch.Game.Rules
{
    public class MatchFinder
    {
        private readonly int width;
        private readonly int height;

        public MatchFinder(int width, int height)
        {
            this.width = width;
            this.height = height;
        }

        public List<List<Vector2Int>> GetMatchGroups(TileData[,] grid)
        {
            var matches = new List<MatchGroup>();
            for (int y = 0; y < height; y++)
            {
                int x = 0;
                while (x < width - 2)
                {
                    if (!IsMatchableTile(grid[x, y]))
                    {
                        x++;
                        continue;
                    }

                    TileType type = grid[x, y].Type;
                    int matchLen = 1;

                    for (int i = x + 1; i < width && IsMatchableTile(grid[i, y]) && grid[i, y].Type == type; i++)
                    {
                        matchLen++;
                    }

                    if (matchLen >= 3)
                    {
                        var group = new MatchGroup(type);
                        for (int i = x; i < x + matchLen; i++)
                            group.Positions.Add(new Vector2Int(i, y));

                        matches.Add(group);
                        x += matchLen;
                    }
                    else
                    {
                        x++;
                    }
                }
            }

            for (int x = 0; x < width; x++)
            {
                int y = 0;
                while (y < height - 2)
                {
                    if (!IsMatchableTile(grid[x, y]))
                    {
                        y++;
                        continue;
                    }

                    TileType type = grid[x, y].Type;
                    int matchLen = 1;

                    for (int i = y + 1; i < height && IsMatchableTile(grid[x, i]) && grid[x, i].Type == type; i++)
                    {
                        matchLen++;
                    }

                    if (matchLen >= 3)
                    {
                        var group = new MatchGroup(type);
                        for (int i = y; i < y + matchLen; i++)
                            group.Positions.Add(new Vector2Int(x, i));

                        matches.Add(group);
                        y += matchLen;
                    }
                    else
                    {
                        y++;
                    }
                }
            }

            return MergeIntersectingGroups(matches);
        }

        public MatchShape DetermineMatchShape(List<Vector2Int> match, TileData[,] gridData)
        {
            if (match.Count >= 5)
            {
                bool sameY = match.All(p => p.y == match[0].y);
                bool sameX = match.All(p => p.x == match[0].x);

                if (sameY || sameX)
                    return MatchShape.FiveLine;
                else
                    return MatchShape.TOrL;
            }
            if (match.Count == 4)
            {
                bool sameY = match.All(p => p.y == match[0].y);
                bool sameX = match.All(p => p.x == match[0].x);

                if (sameX)
                    return MatchShape.FourVertical;
                if (sameY)
                    return MatchShape.FourHorizontal;
            }
            if (match.Count == 3)
            {
                return MatchShape.ThreeLine;
            }

            Debug.LogWarning($"No match shape for a group of {match.Count} tiles.");
            return MatchShape.None;
        }

        /// <summary>
        /// Joins runs that share a tile (L, T and cross shapes). Runs that only touch stay separate matches.
        /// </summary>
        private static List<List<Vector2Int>> MergeIntersectingGroups(List<MatchGroup> runs)
        {
            var merged = new List<MatchGroup>();

            foreach (var run in runs)
            {
                MatchGroup target = null;

                for (int i = 0; i < merged.Count; i++)
                {
                    var existing = merged[i];
                    if (!SharesTile(existing.Positions, run.Positions))
                        continue;

                    if (target == null)
                    {
                        target = existing;
                        AddMissing(target.Positions, run.Positions);
                    }
                    else
                    {
                        // The run bridges two groups that were separate until now.
                        AddMissing(target.Positions, existing.Positions);
                        merged.RemoveAt(i--);
                    }
                }

                if (target == null)
                    merged.Add(run);
            }

            return merged.Select(g => g.Positions).ToList();
        }

        private static bool SharesTile(List<Vector2Int> first, List<Vector2Int> second)
        {
            foreach (var pos in second)
            {
                if (first.Contains(pos))
                    return true;
            }

            return false;
        }

        private static void AddMissing(List<Vector2Int> target, List<Vector2Int> source)
        {
            foreach (var pos in source)
            {
                if (!target.Contains(pos))
                    target.Add(pos);
            }
        }

        private bool IsMatchableTile(TileData tileData)
        {
            return tileData != null && tileData.State == TileState.Normal;
        }
    }
}
