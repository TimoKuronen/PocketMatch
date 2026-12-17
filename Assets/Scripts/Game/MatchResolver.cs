using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using PocketMatch.Game.Commands;
using PocketMatch.Game.Rules;
using PocketMatch.UI.Views;

namespace PocketMatch.Game
{
    /// <summary>
    /// Runs a board to a stable state: gravity and refill, match detection, power tile creation, destruction,
    /// and any destroy commands queued by triggered powers.
    /// </summary>
    public class MatchResolver
    {
        private readonly GridContext context;
        private readonly MatchFinder matchFinder;
        private readonly Func<TileType> nextTileType;

        public event Action TileDropped;
        public event Action MatchesDestroying;
        public event Action<TileData> PowerTileCreated;

        public MatchResolver(
            GridContext context,
            MatchFinder matchFinder,
            Func<TileType> nextTileType)
        {
            this.context = context;
            this.matchFinder = matchFinder;
            this.nextTileType = nextTileType;
        }

        /// <param name="movedTile">Target of the player's swap; a power tile formed by the first matches spawns there.</param>
        public async UniTask ResolveAsync(Vector2Int? movedTile, CancellationToken cancellationToken)
        {
            int cycleCount = 0;
            bool changed;

            do
            {
                changed = false;

                await CreateGravityCommand().ExecuteAsync(cancellationToken);
                await context.Timing.WaitForTilesAsync(context.Views, cancellationToken);

                if (HasEmptySlots())
                {
                    changed = true;
                    cycleCount++;
                    continue;
                }

                var matchGroups = matchFinder.GetMatchGroups(context.Data);
                if (matchGroups.Count > 0)
                {
                    changed = true;

                    // Only the first cycle is player-initiated; cascades have no moved tile.
                    await DestroyMatchesAsync(matchGroups, cycleCount == 0 ? movedTile : null, cancellationToken);
                }

                cycleCount++;

            } while (changed);
        }

        public GravityCommand CreateGravityCommand()
        {
            return new GravityCommand(context, CreateTileAt, nextTileType, () => TileDropped?.Invoke());
        }

        /// <summary>Executes every queued command and waits for the board to settle.</summary>
        public async UniTask DrainCommandsAsync(CancellationToken cancellationToken)
        {
            context.CommandInvoker.ExecuteAll();

            while (!context.CommandInvoker.IsEmpty())
                await context.Timing.NextFrameAsync(cancellationToken);

            await context.Timing.WaitForTilesAsync(context.Views, cancellationToken);
        }

        private async UniTask DestroyMatchesAsync(
            List<List<Vector2Int>> matchGroups,
            Vector2Int? movedTile,
            CancellationToken cancellationToken)
        {
            var destroyedNeighbours = AdjacentDamageProcessor.GetAdjacentDestroyables(matchGroups, context.Data);
            var powerTilePositions = new HashSet<Vector2Int>();

            var createPowerTiles = new CreatePowerTileCommand(
                matchGroups, context, matchFinder,
                tile =>
                {
                    powerTilePositions.Add(tile.GridPosition);
                    PowerTileCreated?.Invoke(tile);
                },
                movedTile);

            await createPowerTiles.ExecuteAsync(cancellationToken);

            var positions = new List<Vector2Int>(matchGroups.Count * 3 + destroyedNeighbours.Count);
            var seen = new HashSet<Vector2Int>();

            foreach (var group in matchGroups)
            {
                foreach (var pos in group)
                {
                    if (!powerTilePositions.Contains(pos) && seen.Add(pos))
                        positions.Add(pos);
                }
            }

            foreach (var pos in destroyedNeighbours)
            {
                if (seen.Add(pos))
                    positions.Add(pos);
            }

            MatchesDestroying?.Invoke();
            await new DestroyCommand(positions, context).ExecuteAsync(cancellationToken);

            // Powers inside the matched tiles queue their own destroy commands; resolve them before gravity.
            await DrainCommandsAsync(cancellationToken);
        }

        private TileView CreateTileAt(int x, int y)
        {
            var data = context.Data[x, y];
            if (data == null)
            {
                Debug.LogError($"Attempted to create tile at ({x}, {y}) but gridData is null.");
                return null;
            }

            data.State = TileState.Normal;
            data.Type = nextTileType();

            var view = context.Pool.GetForState(TileState.Normal);
            view.ViewKind = TileState.Normal;
            view.transform.localScale = Vector3.one;
            view.Init(data);
            view.gameObject.name = $"Tile_{x}_{y}";

            context.Views[x, y] = view;
            return view;
        }

        private bool HasEmptySlots()
        {
            foreach (var data in context.Data)
            {
                if (data == null || data.State == TileState.Empty)
                    return true;
            }

            return false;
        }
    }
}
