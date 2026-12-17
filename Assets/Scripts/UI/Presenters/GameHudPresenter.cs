using System;
using VContainer.Unity;
using PocketMatch.Economy;
using PocketMatch.Game;
using PocketMatch.UI.Views;

namespace PocketMatch.UI.Presenters
{
    /// <summary>
    /// Play-scene HUD presenter; binds after session load and keeps moves, wallet, and objectives current.
    /// </summary>
    public class GameHudPresenter : IStartable, IDisposable
    {
        private readonly IGameHudView view;
        private readonly ILevelManager levelManager;
        private readonly IGameSessionService gameSessionService;
        private readonly IEconomyService economyService;

        public GameHudPresenter(
            IGameHudView view,
            ILevelManager levelManager,
            IGameSessionService gameSessionService,
            IEconomyService economyService)
        {
            this.view = view;
            this.levelManager = levelManager;
            this.gameSessionService = gameSessionService;
            this.economyService = economyService;
        }

        public void Start()
        {
            levelManager.LevelLoaded += InitializeAfterLevelLoaded;
            levelManager.VictoryConditionsUpdated += HandleVictoryConditionUpdate;
            levelManager.LevelContinued += OnLevelContinued;
            levelManager.LevelWon += OnLevelWon;
            levelManager.LevelLost += OnLevelLost;
            economyService.BalanceChanged += OnWalletBalanceChanged;

            if (levelManager.Objectives != null)
                InitializeAfterLevelLoaded();
        }

        private void InitializeAfterLevelLoaded()
        {
            view.SetLevelIndex(gameSessionService.ActiveLevelIndex + 1);
            view.InitializeVictoryConditions(levelManager.Objectives, levelManager.MovesRemaining);
            view.ShowVictoryConditions();
            view.SetGameAreaVisible(true);
            UpdateWalletBalance();
            UpdateMoves();
        }

        private void HandleVictoryConditionUpdate()
        {
            UpdateMoves();
            view.UpdateVictoryConditions(levelManager.Objectives, levelManager.MovesRemaining);
        }

        private void OnLevelContinued()
        {
            view.ShowVictoryConditions();
            view.SetGameAreaVisible(true);
            UpdateMoves();
            UpdateWalletBalance();
            view.UpdateVictoryConditions(levelManager.Objectives, levelManager.MovesRemaining);
        }

        private void OnLevelWon()
        {
            view.HideVictoryConditions();
            view.SetGameAreaVisible(false);
        }

        private void OnLevelLost()
        {
            UpdateWalletBalance();
        }

        private void OnWalletBalanceChanged(int balance)
        {
            view.SetWalletBalance(balance);
        }

        private void UpdateMoves()
        {
            view.SetMoves(levelManager.MovesRemaining);
        }

        private void UpdateWalletBalance()
        {
            view.SetWalletBalance(economyService.Balance);
        }

        public void Dispose()
        {
            levelManager.LevelLoaded -= InitializeAfterLevelLoaded;
            levelManager.VictoryConditionsUpdated -= HandleVictoryConditionUpdate;
            levelManager.LevelContinued -= OnLevelContinued;
            levelManager.LevelWon -= OnLevelWon;
            levelManager.LevelLost -= OnLevelLost;
            economyService.BalanceChanged -= OnWalletBalanceChanged;
        }
    }
}
