using DG.Tweening;
using System;
using System.Collections.Generic;
using UnityEngine;
using System.Threading;
using Cysharp.Threading.Tasks;
using PocketMatch.Game.Rules;
using PocketMatch.UI.Views;

namespace PocketMatch.Game.Commands
{
    public class GravityCommand : ICommand
    {
        private const float stepDuration = 0.20f;

        private readonly TileData[,] gridData;
        private readonly TileView[,] gridViews;
        private readonly int width, height;
        private readonly Func<Vector2Int, Vector2> GridToUIPos;
        private readonly Func<int, int, TileView> CreateTileAt;
        private readonly Action onTileDrop;
        private readonly IBoardTiming timing;
        private readonly Func<TileType> nextTileType;

        public GravityCommand(
            GridContext context,
            Func<int, int, TileView> createFn,
            Func<TileType> nextTileType,
            Action onTileDrop = null)
        {
            gridData = context.Data;
            gridViews = context.Views;
            width = context.Width;
            height = context.Height;
            GridToUIPos = context.ToUiPosition;
            timing = context.Timing;
            CreateTileAt = createFn;
            this.nextTileType = nextTileType;
            this.onTileDrop = onTileDrop;
        }

        public async UniTask ExecuteAsync(CancellationToken cancellationToken)
        {
            bool boardChanged;
            do
            {
                boardChanged = false;
                List<Tweener> tweens = new();

                for (int y = 1; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        if (GridHelperMethods.IsMovable(gridData, x, y, width, height) && GridHelperMethods.IsCellEmpty(gridData, x, y - 1, width, height))
                        {
                            MoveTile(new Vector2Int(x, y), new Vector2Int(x, y - 1), tweens);
                            boardChanged = true;
                        }
                    }
                }

                if (!boardChanged)
                {
                    for (int x = 0; x < width; x++)
                    {
                        if (GridHelperMethods.IsCellEmpty(gridData, x, height - 1, width, height) && !IsPathToSpawnerBlocked(x, height - 1))
                        {
                            SpawnTile(x, height - 1, tweens);
                            boardChanged = true;
                        }
                    }
                }

                if (!boardChanged)
                {
                    for (int y = height - 1; y >= 0; y--)
                    {
                        for (int x = 0; x < width; x++)
                        {
                            if (!GridHelperMethods.IsMovable(gridData, x, y, width, height)) continue;

                            if (TryWaterfallSlide(x, y, tweens))
                            {
                                boardChanged = true;
                                goto EndStep;
                            }
                        }
                    }
                }

            EndStep:
                if (boardChanged)
                {
                    // One row per frame; the longer move tweens overlap into a continuous fall.
                    await timing.NextFrameAsync(cancellationToken);
                    onTileDrop?.Invoke();
                }

            } while (boardChanged);
        }

        /// <summary>
        /// Attempts to slide a tile diagonally down-left or down-right when its column is blocked from above.
        /// Only slides if the target position is empty and permanently blocked from spawners.
        /// </summary>
        private bool TryWaterfallSlide(int x, int y, List<Tweener> tweens)
        {
            int[] sideOffsets = { -1, 1 };
            foreach (int dx in sideOffsets)
            {
                int tx = x + dx;
                int ty = y - 1;

                if (GridHelperMethods.IsInBounds(width, height, tx, ty) && GridHelperMethods.IsCellEmpty(gridData, tx, ty, width, height))
                {
                    if (IsPathToSpawnerBlocked(tx, ty))
                    {
                        MoveTile(new Vector2Int(x, y), new Vector2Int(tx, ty), tweens);
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// Checks if the column above position (x,y) is permanently blocked, preventing tiles from spawning at the top.
        /// Returns true if any blocked or intact destroyable tile exists above.
        /// </summary>
        private bool IsPathToSpawnerBlocked(int x, int y)
        {
            for (int checkY = y + 1; checkY < height; checkY++)
            {
                var d = gridData[x, checkY];
                if (d != null && (d.State == TileState.Blocked || (d is DestroyableTileData dd && !dd.IsDestroyed)))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Spawns a new tile at the top of the column (x, height) and animates it down to position (x, y).
        /// </summary>
        private void SpawnTile(int x, int y, List<Tweener> tweens)
        {
            if (gridData[x, y] == null)
            {
                gridData[x, y] = new TileData(nextTileType(), new Vector2Int(x, y), TilePower.None, TileState.Empty);
            }

            var view = CreateTileAt(x, y);
            if (view == null) return;

            var rect = view.RectTransform;
            rect.anchoredPosition = GridToUIPos(new Vector2Int(x, height));
            tweens.Add(rect.DOAnchorPos(GridToUIPos(new Vector2Int(x, y)), stepDuration).SetEase(Ease.OutCubic));
        }

        /// <summary>
        /// Moves tile data and view from one grid position to another, clears the old position, and animates the movement.
        /// </summary>
        private void MoveTile(Vector2Int from, Vector2Int to, List<Tweener> tweens)
        {
            var data = gridData[from.x, from.y];
            var view = gridViews[from.x, from.y];

            gridData[to.x, to.y] = data;
            gridViews[to.x, to.y] = view;

            gridData[from.x, from.y] = GridHelperMethods.CreateEmptyTile(from);
            gridViews[from.x, from.y] = null;

            BoardViewSync.UpdateTilePosition(data, view, to);

            var rect = view.RectTransform;
            tweens.Add(rect.DOAnchorPos(GridToUIPos(to), stepDuration).SetEase(Ease.OutCubic));
        }
    }
}
