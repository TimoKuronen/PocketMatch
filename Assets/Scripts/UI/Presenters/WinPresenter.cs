using System;
using VContainer.Unity;
using PocketMatch.Economy;
using PocketMatch.Game;
using PocketMatch.UI.Views;

namespace PocketMatch.UI.Presenters
{
    public class WinPresenter : IStartable, IDisposable
    {
        private readonly IWinView view;
        private readonly MenuStackManager menuStackManager;
        private readonly ILevelEarningsService levelEarningsService;
        private readonly ILevelManager levelManager;
        private readonly IGameSessionService gameSessionService;
        private readonly LevelNavigation navigation;

        public WinPresenter(
            IWinView view,
            MenuStackManager menuStackManager,
            ILevelEarningsService levelEarningsService,
            ILevelManager levelManager,
            IGameSessionService gameSessionService,
            LevelNavigation navigation)
        {
            this.view = view;
            this.menuStackManager = menuStackManager;
            this.levelEarningsService = levelEarningsService;
            this.levelManager = levelManager;
            this.gameSessionService = gameSessionService;
            this.navigation = navigation;
        }

        public void Start()
        {
            view.NextLevelClicked += navigation.LoadNextLevel;
            view.MainMenuClicked += OnMainMenuClicked;
            levelManager.LevelWon += OnLevelWon;
        }

        private void OnLevelWon()
        {
            var earnings = levelEarningsService.GetLevelEarnings(levelManager.MovesRemaining).Total;
            view.SetEarnedCoins(earnings);
            view.SetNextLevelButtonVisible(!gameSessionService.IsLevelCapReached);
            menuStackManager.PushMenu(view);
        }

        private void OnMainMenuClicked() => navigation.ConfirmMainMenu(afterWin: true);

        public void Dispose()
        {
            view.NextLevelClicked -= navigation.LoadNextLevel;
            view.MainMenuClicked -= OnMainMenuClicked;
            levelManager.LevelWon -= OnLevelWon;
        }
    }
}
