using System;
using System.Threading;
using UnityEngine;
using VContainer;
using VContainer.Unity;
using Cysharp.Threading.Tasks;
using PocketMatch.Backend;
using PocketMatch.Diagnostics;
using PocketMatch.Economy;
using PocketMatch.Game.Rules;

namespace PocketMatch.Game
{
    public class LevelManager : ILevelManager, IDebugLevelTarget, IDisposable, IStartable
    {
        public int MovesRemaining { get; private set; }
        public bool IsLevelEnded { get; private set; }
        public LevelObjectives Objectives { get; private set; }
        public event Action LevelLoaded;
        public event Action VictoryConditionsUpdated;
        public event Action LevelWon;
        public event Action LevelLost;
        public event Action LevelContinued;
        public int GameTimeInSeconds { get; private set; }

        private IGameSessionService gameSessionService;
        private IBoardEvents boardEvents;
        private IBoardState boardState;
        private ILevelEvents levelEvents;
        private ILevelEarningsService levelEarningsService;
        private IDebugToolsService debugToolsService;
        private ITunables tunables;
        private int moveLimit;
        private int movesGranted;
        private readonly CancellationTokenSource cts = new();

        public LevelManager(
            IGameSessionService gameSessionService,
            IBoardEvents boardEvents,
            IBoardState boardState,
            ILevelEvents levelEvents,
            ILevelEarningsService levelEarningsService,
            IDebugToolsService debugToolsService,
            ITunables tunables)
        {
            this.gameSessionService = gameSessionService;
            this.boardEvents = boardEvents;
            this.boardState = boardState;
            this.levelEvents = levelEvents;
            this.levelEarningsService = levelEarningsService;
            this.debugToolsService = debugToolsService;
            this.tunables = tunables;
        }

        public void Start()
        {
            GameTimerAsync().Forget();
            gameSessionService.SessionLoaded += OnSessionLoaded;

            if (gameSessionService.IsSessionLoaded)
                OnSessionLoaded();
        }

        public void Dispose()
        {
            gameSessionService.SessionLoaded -= OnSessionLoaded;
            boardEvents.ActionTaken -= OnActionTaken;
            boardEvents.BoardUpdated -= CheckVictoryConditions;
            boardEvents.TileDestroyed -= OnTileDestroyed;

            debugToolsService?.UnregisterLevelTarget(this);

            if (!cts.IsCancellationRequested)
                cts.Cancel();

            cts.Dispose();
        }

        private async UniTaskVoid GameTimerAsync()
        {
            var token = cts.Token;
            GameTimeInSeconds = 0;

            while (true)
            {
                await UniTask.Delay(TimeSpan.FromSeconds(1f), cancellationToken: token);
                GameTimeInSeconds++;
            }
        }

        private void OnSessionLoaded()
        {
            var sourceMapData = gameSessionService.CurrentMapData;
            if (sourceMapData == null)
            {
                Debug.LogError("MapData not assigned.");
                return;
            }

            moveLimit = gameSessionService.ActiveLevelIndex == 0
                ? tunables.Level1MoveLimit
                : sourceMapData.VictoryConditions.MoveLimit;

            MovesRemaining = moveLimit;
            movesGranted = 0;
            IsLevelEnded = false;
            Objectives = new LevelObjectives(sourceMapData.VictoryConditions);
            LevelLoaded?.Invoke();

            WaitForGridInitializationAsync().Forget();
        }

        private async UniTask WaitForGridInitializationAsync()
        {
            var token = cts.Token;
            await UniTask.WaitUntil(() => boardState.IsBoardInitialized, cancellationToken: token);

            SubscribeToEvents();

            levelEvents.RaiseLevelStarted(new LevelStartedEventArgs(
                gameSessionService.CurrentMapData.GetLevelName(),
                gameSessionService.ActiveLevelIndex,
                moveLimit));
        }

        private void SubscribeToEvents()
        {
            boardEvents.ActionTaken += OnActionTaken;
            boardEvents.BoardUpdated += CheckVictoryConditions;
            boardEvents.TileDestroyed += OnTileDestroyed;

            debugToolsService?.RegisterLevelTarget(this);
        }

        private void OnTileDestroyed(TileData data)
        {
            Objectives.RegisterTileDestroyed(data);
            VictoryConditionsUpdated?.Invoke();
        }

        private void CheckVictoryConditions(TileData[,] obj)
        {
            if (IsLevelEnded)
                return;

            if (!Objectives.AreMet)
            {
                if (MovesRemaining <= 0)
                    HandleLoss();
            }
            else
            {
                HandleWin();
            }
        }

        private void OnActionTaken()
        {
            if (IsLevelEnded)
                return;

            MovesRemaining--;
            VictoryConditionsUpdated?.Invoke();
        }

        public void GrantExtraMoves(int count)
        {
            if (count <= 0 || !IsLevelEnded)
                return;

            MovesRemaining += count;
            movesGranted += count;
            IsLevelEnded = false;
            VictoryConditionsUpdated?.Invoke();
            LevelContinued?.Invoke();
        }

        public void ForceWin()
        {
            HandleWin();
        }

        public void ForceLose()
        {
            HandleLoss();
        }

        private void HandleWin()
        {
            if (IsLevelEnded)
                return;

            IsLevelEnded = true;

            int movesSpent = moveLimit + movesGranted - MovesRemaining;
            int totalEarnings = levelEarningsService.GetLevelEarnings(MovesRemaining).Total;

            levelEvents.RaiseLevelCompleted(new LevelCompletedEventArgs(
                gameSessionService.CurrentMapData.GetLevelName(),
                MovesRemaining,
                movesSpent,
                totalEarnings,
                GameTimeInSeconds,
                gameSessionService.IsLevelCapReached,
                gameSessionService.ActiveLevelIndex));

            LevelWon?.Invoke();
        }

        private void HandleLoss()
        {
            if (IsLevelEnded)
                return;

            IsLevelEnded = true;

            levelEvents.RaiseLevelFailed(new LevelFailedEventArgs(
                gameSessionService.CurrentMapData.GetLevelName(),
                GameTimeInSeconds));

            LevelLost?.Invoke();
        }
    }
}
