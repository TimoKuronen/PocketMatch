using PocketMatch.Backend;
using PocketMatch.Game;
using PocketMatch.Localization;
using PocketMatch.Monetization;
using PocketMatch.SceneLoading;
using PocketMatch.UI.Views;

namespace PocketMatch.UI.Presenters
{
    /// <summary>
    /// Leaving a level from an overlay: restart, next level, and the confirmed return to the main menu.
    /// Interstitials gate the loads that follow a win when tunables allow them.
    /// </summary>
    public class LevelNavigation
    {
        private readonly MenuStackManager menuStackManager;
        private readonly ConfirmationDialog confirmationDialog;
        private readonly ILocalizationService localization;
        private readonly IGameSessionService gameSessionService;
        private readonly ILevelRequest levelRequest;
        private readonly ISceneLoader sceneLoader;
        private readonly IAdsService adsService;
        private readonly ITunables tunables;

        public LevelNavigation(
            MenuStackManager menuStackManager,
            ConfirmationDialog confirmationDialog,
            ILocalizationService localization,
            IGameSessionService gameSessionService,
            ILevelRequest levelRequest,
            ISceneLoader sceneLoader,
            IAdsService adsService,
            ITunables tunables)
        {
            this.menuStackManager = menuStackManager;
            this.confirmationDialog = confirmationDialog;
            this.localization = localization;
            this.gameSessionService = gameSessionService;
            this.levelRequest = levelRequest;
            this.sceneLoader = sceneLoader;
            this.adsService = adsService;
            this.tunables = tunables;
        }

        /// <summary>Reloads the active level at once.</summary>
        public void Restart()
        {
            RequestActiveLevel();
            menuStackManager.ClearStack();
            sceneLoader.Restart();
        }

        /// <summary>Asks first, then reloads the active level.</summary>
        public void ConfirmRestart()
        {
            Confirm(LocalizationKeys.PauseConfirmRetry, Restart);
        }

        /// <summary>Asks first, then loads the main menu, behind an interstitial when <paramref name="afterWin"/> is set.</summary>
        public void ConfirmMainMenu(bool afterWin = false)
        {
            Confirm(LocalizationKeys.CommonConfirmMainMenu, () =>
            {
                menuStackManager.ClearStack();
                LoadScene(GameScene.MainMenu, afterWin);
            });
        }

        public void LoadNextLevel()
        {
            menuStackManager.PopMenu();
            levelRequest.Request(gameSessionService.ActiveLevelIndex + 1);
            LoadScene(GameScene.PlayScene, true);
        }

        private void RequestActiveLevel()
        {
            if (gameSessionService.ActiveLevelIndex >= 0)
                levelRequest.Request(gameSessionService.ActiveLevelIndex);
        }

        private void Confirm(string messageKey, System.Action onConfirmed)
        {
            if (!menuStackManager.CanOpenMenu())
                return;

            confirmationDialog.Setup(localization.Get(messageKey), onConfirmed);
            menuStackManager.PushMenu(confirmationDialog);
        }

        private void LoadScene(GameScene scene, bool withInterstitial)
        {
            if (withInterstitial && tunables.InterstitialsEnabled)
                sceneLoader.ShowInterstitialThenContinue(adsService, scene);
            else
                sceneLoader.Load(scene);
        }
    }
}
