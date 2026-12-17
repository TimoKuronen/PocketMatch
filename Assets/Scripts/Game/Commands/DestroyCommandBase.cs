using DG.Tweening;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using PocketMatch.Game.Rules;

namespace PocketMatch.Game.Commands
{
    /// <summary>
    /// Destroys a set of tiles: collect chain powers, animate, clear grid data, then trigger the powers.
    /// </summary>
    public abstract class DestroyCommandBase : ICommand
    {
        protected readonly GridContext context;

        protected DestroyCommandBase(GridContext context)
        {
            this.context = context;
        }

        protected abstract IReadOnlyList<Vector2Int> Positions { get; }

        /// <param name="cleared">The positions that leave the board; only these are animated.</param>
        protected abstract UniTask AnimateAsync(HashSet<Vector2Int> cleared, CancellationToken cancellationToken);

        public async UniTask ExecuteAsync(CancellationToken cancellationToken)
        {
            var powers = new List<(TileData tile, Vector3 worldPosition)>();
            var cleared = new HashSet<Vector2Int>();

            foreach (var pos in Positions)
            {
                var data = context.Data[pos.x, pos.y];
                if (data != null &&
                    data.State != TileState.Blocked &&
                    data.State != TileState.Destroyable &&
                    data.Power != TilePower.None)
                {
                    // The world position is read while the view still exists.
                    powers.Add((data, context.GetWorldPosition(pos)));
                }

                if (GridHelperMethods.IsCleared(data))
                    cleared.Add(pos);
            }

            if (cleared.Count > 0)
                context.RaiseBatchDestroyed();

            await AnimateAsync(cleared, cancellationToken);

            foreach (var pos in Positions)
                Clear(pos);

            foreach (var (tile, worldPosition) in powers)
                context.TriggerPower(tile, TileType.None, worldPosition);
        }

        protected void Shrink(Vector2Int pos, float duration)
        {
            var view = context.Views[pos.x, pos.y];
            if (view == null)
                return;

            view.transform.DOKill();
            view.transform.DOScale(Vector3.zero, duration).SetEase(Ease.InBack);
        }

        // Blocked, empty, and still-alive destroyable tiles are not cleared and must not count as destroyed.
        private void Clear(Vector2Int pos)
        {
            var data = context.Data[pos.x, pos.y];
            if (!GridHelperMethods.IsCleared(data))
                return;

            context.RaiseTileDestroyed(data);
            context.Data[pos.x, pos.y] = GridHelperMethods.CreateEmptyTile(pos);

            var view = context.Views[pos.x, pos.y];
            if (view == null)
                return;

            context.Pool.Release(view);
            context.Views[pos.x, pos.y] = null;
        }
    }
}
