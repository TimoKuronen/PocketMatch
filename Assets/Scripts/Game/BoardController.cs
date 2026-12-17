using DG.Tweening;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using Cysharp.Threading.Tasks;
using PocketMatch.Diagnostics;
using PocketMatch.Game.Commands;
using PocketMatch.Game.Rules;
using PocketMatch.UI.Views;

namespace PocketMatch.Game
{
    /// <summary>
    /// Turns player actions into board changes: swap validation, power triggers, the match cycle, and the shuffle
    /// when no moves are left.
    /// </summary>
    public class BoardController : IBoardInput
    #if UNITY_EDITOR
        , IBoardEditorInput
    #endif
    {
        private const float SwapCheckDelay = 0.2f;

        private readonly BoardEvents events;
        private MatchResolver matchResolver;
        private CancellationToken cancellationToken;
        private Vector2Int? lastMovedTilePosition;

        public GridContext Context { get; private set; }
        public MatchFinder MatchFinder { get; private set; }
        public bool IsBoardInitialized { get; private set; }
        public bool IsProcessingTiles { get; private set; }
        public bool InputBlocked { get; set; }

        public BoardController(BoardEvents events)
        {
            this.events = events;
        }

        public void Initialize(GridContext context, Func<TileType> nextTileType, CancellationToken cancellationToken)
        {
            Context = context;
            this.cancellationToken = cancellationToken;
            MatchFinder = new MatchFinder(context.Width, context.Height);

            context.TileDestroyed += events.RaiseTileDestroyed;
            context.BatchDestroyed += events.RaiseTilesDestroyed;
            context.SpecialTileTriggered += events.RaiseSpecialTileTriggered;

            matchResolver = new MatchResolver(context, MatchFinder, nextTileType);
            matchResolver.TileDropped += events.RaiseTileDrop;
            matchResolver.MatchesDestroying += events.RaiseTileSwapped;
            matchResolver.PowerTileCreated += events.RaisePowerTileCreated;
        }

        /// <summary>Announces the finished starting board.</summary>
        public void MarkReady()
        {
            events.RaiseBoardUpdated(Context.Data);
            BoardDebugHooks.NotifyBoardInitialized(this);
            IsBoardInitialized = true;
        }

        public void TrySwapTiles(Vector2Int origin, Vector2Int dir)
        {
            Vector2Int target = origin + dir;

            if (Context == null || IsProcessingTiles || InputBlocked || !Context.IsInside(target))
                return;

            var tileA = Context.Data[origin.x, origin.y];
            var tileB = Context.Data[target.x, target.y];

            if (tileA == null || tileB == null || tileB.State != TileState.Normal)
                return;

            var viewA = Context.Views[origin.x, origin.y];
            var viewB = Context.Views[target.x, target.y];

            Vector2 origPosA = viewA.RectTransform.anchoredPosition;
            Vector2 origPosB = viewB.RectTransform.anchoredPosition;

            IsProcessingTiles = true;
            Context.CommandInvoker.AddCommand(new SwapCommand(viewA, viewB, origPosA, origPosB));
            Context.CommandInvoker.ExecuteAll();

            var revert = new SwapCommand(viewA, viewB, origPosB, origPosA, Ease.OutBack);
            CheckSwapAsync(origin, target, revert).Forget();
        }

        public void AttemptPowerTrigger(TileView tileView)
        {
            if (tileView == null || tileView.Data == null || IsProcessingTiles || InputBlocked)
                return;

            if (tileView.Data.Power == TilePower.None)
            {
                events.RaiseTileSwapError();
                return;
            }

            IsProcessingTiles = true;
            events.RaiseActionTaken();
            ResolvePowersAsync(new List<(TileData, TileType)> { (tileView.Data, TileType.None) }).Forget();
        }

    #if UNITY_EDITOR
        public void DestroyTargetTile(Vector2Int origin)
        {
            events.RaiseTileSwapped();
            Context.CommandInvoker.AddCommand(new DestroyCommand(new[] { origin }, Context));
            Context.CommandInvoker.ExecuteAll();
            MatchCycleAsync().Forget();
        }

        public async UniTask ForceShuffleAsync()
        {
            await ShuffleAsync();
            await MatchCycleAsync();
        }
    #endif

        public int CountPotentialMoves() => PotentialMoves.Count(Context.Data);

        /// <summary>Runs match detection and resolution until the board is stable and has a move left.</summary>
        public async UniTask MatchCycleAsync()
        {
            while (true)
            {
                IsProcessingTiles = true;

                try
                {
                    await matchResolver.ResolveAsync(lastMovedTilePosition, cancellationToken);
                }
                finally
                {
                    lastMovedTilePosition = null;
                    IsProcessingTiles = false;
                }

                events.RaiseBoardUpdated(Context.Data);
                BoardDebugHooks.NotifyBoardUpdated(this);

                if (PotentialMoves.Exists(Context.Data))
                    return;

                Debug.Log("No moves left, shuffling.");
                await ShuffleAsync();
            }
        }

        // Input stays locked through the shuffle; the match cycle that follows releases it.
        private async UniTask ShuffleAsync()
        {
            IsProcessingTiles = true;

            try
            {
                events.RaiseBoardShuffle();
                BoardDebugHooks.NotifyBoardShuffled(this);
                await BoardShuffler.ShuffleAsync(Context, MatchFinder, cancellationToken);
            }
            catch
            {
                IsProcessingTiles = false;
                throw;
            }
        }

        private async UniTask CheckSwapAsync(Vector2Int origin, Vector2Int target, SwapCommand revert)
        {
            events.RaiseTileMoved();

            await Context.Timing.DelayAsync(SwapCheckDelay, cancellationToken);

            var tileA = Context.Data[origin.x, origin.y];
            var tileB = Context.Data[target.x, target.y];

            if (tileA.Power != TilePower.None || tileB.Power != TilePower.None)
            {
                SwapTiles(origin, target);
                events.RaiseActionTaken();

                var powers = new List<(TileData, TileType)>(2);
                if (tileA.Power != TilePower.None)
                    powers.Add((tileA, tileB.Type));

                if (tileB.Power != TilePower.None)
                    powers.Add((tileB, tileA.Type));

                ResolvePowersAsync(powers).Forget();
                return;
            }

            var swapped = (TileData[,])Context.Data.Clone();
            swapped[origin.x, origin.y] = tileB;
            swapped[target.x, target.y] = tileA;

            if (MatchFinder.GetMatchGroups(swapped).Count > 0)
            {
                SwapTiles(origin, target);
                lastMovedTilePosition = target;
                MatchCycleAsync().Forget();
                events.RaiseActionTaken();
                return;
            }

            events.RaiseTileSwapError();
            await revert.ExecuteAsync(cancellationToken);
            IsProcessingTiles = false;
        }

        private void SwapTiles(Vector2Int origin, Vector2Int target)
        {
            var tileA = Context.Data[origin.x, origin.y];
            var tileB = Context.Data[target.x, target.y];
            var viewA = Context.Views[origin.x, origin.y];
            var viewB = Context.Views[target.x, target.y];

            Context.Data[origin.x, origin.y] = tileB;
            Context.Data[target.x, target.y] = tileA;
            Context.Views[origin.x, origin.y] = viewB;
            Context.Views[target.x, target.y] = viewA;

            BoardViewSync.UpdateTilePosition(tileA, viewA, target);
            BoardViewSync.UpdateTilePosition(tileB, viewB, origin);
        }

        /// <summary>
        /// Triggers every given power first, then resolves the board once, so simultaneous powers never run
        /// two match cycles on the same board.
        /// </summary>
        private async UniTask ResolvePowersAsync(List<(TileData tile, TileType matchedWith)> powers)
        {
            IsProcessingTiles = true;

            try
            {
                foreach (var (tile, matchedWith) in powers)
                    Context.TriggerTilePower(tile.GridPosition, matchedWith);

                await matchResolver.DrainCommandsAsync(cancellationToken);

                Context.CommandInvoker.AddCommand(matchResolver.CreateGravityCommand());
                await matchResolver.DrainCommandsAsync(cancellationToken);
            }
            catch
            {
                IsProcessingTiles = false;
                throw;
            }

            await MatchCycleAsync();
        }
    }
}
