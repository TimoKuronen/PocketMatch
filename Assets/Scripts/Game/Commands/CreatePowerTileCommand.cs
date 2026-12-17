using DG.Tweening;
using System;
using System.Collections.Generic;
using UnityEngine;
using System.Threading;
using Cysharp.Threading.Tasks;
using PocketMatch.Game.Rules;

namespace PocketMatch.Game.Commands
{
    public class CreatePowerTileCommand : ICommand
    {
        private readonly List<List<Vector2Int>> matchGroups;
        private readonly GridContext context;
        private readonly MatchFinder matchFinder;
        private readonly Action<TileData> onCreated;
        private readonly Vector2Int? lastMovedTilePosition;

        public CreatePowerTileCommand(
            List<List<Vector2Int>> matchGroups,
            GridContext context,
            MatchFinder matchFinder,
            Action<TileData> onCreated,
            Vector2Int? lastMovedTilePosition = null)
        {
            this.matchGroups = matchGroups;
            this.context = context;
            this.matchFinder = matchFinder;
            this.onCreated = onCreated;
            this.lastMovedTilePosition = lastMovedTilePosition;
        }

        public async UniTask ExecuteAsync(CancellationToken cancellationToken)
        {
            foreach (var group in matchGroups)
            {
                MatchShape shape = matchFinder.DetermineMatchShape(group, context.Data);

                if (shape == MatchShape.None)
                    continue;

                Vector2Int origin = DeterminePowerTilePosition(group);
                TileData baseData = context.Data[origin.x, origin.y];

                if (baseData == null)
                    continue;

                TilePower power = PowerForShape(shape);

                if (power == TilePower.None)
                    continue;

                var newData = new TileData(baseData.Type, origin, power);
                onCreated(newData);
                context.Data[origin.x, origin.y] = newData;

                if (context.Views[origin.x, origin.y] != null)
                {
                    context.Views[origin.x, origin.y].Init(newData);
                    context.Views[origin.x, origin.y].transform.DOPunchScale(Vector3.one * 0.25f, 0.2f);
                }
            }

            await context.Timing.NextFrameAsync(cancellationToken);
        }

        public static TilePower PowerForShape(MatchShape shape)
        {
            return shape switch
            {
                MatchShape.FourVertical => TilePower.RowClearer,
                MatchShape.FourHorizontal => TilePower.ColumnClearer,
                MatchShape.TOrL => TilePower.Bomb,
                MatchShape.FiveLine => TilePower.Rainbow,
                _ => TilePower.None
            };
        }

        private Vector2Int DeterminePowerTilePosition(List<Vector2Int> group)
        {
            // If player moved a tile and it's part of this match group, use that position
            if (lastMovedTilePosition.HasValue && group.Contains(lastMovedTilePosition.Value))
            {
                return lastMovedTilePosition.Value;
            }

            int count = group.Count;
            int middleIndex;

            if (count == 5)
            {
                middleIndex = 2;
            }
            else
            {
                middleIndex = count / 2;
            }

            return group[middleIndex];
        }
    }
}
