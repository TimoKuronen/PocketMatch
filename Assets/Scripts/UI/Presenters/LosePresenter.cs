using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using VContainer.Unity;
using PocketMatch.Economy;
using PocketMatch.Game;
using PocketMatch.Localization;
using PocketMatch.UI.Views;

namespace PocketMatch.UI.Presenters
{
    public class LosePresenter : IStartable, IDisposable
    {
        private readonly ILoseView view;
        private readonly MenuStackManager menuStackManager;
        private readonly ILevelManager levelManager;
        private readonly ILevelContinueService levelContinueService;
        private readonly IEconomyService economyService;
        private readonly ILocalizationService localization;
        private readonly LevelNavigation navigation;
        private readonly CancellationTokenSource disposeCts = new();

        public LosePresenter(
            ILoseView view,
            MenuStackManager menuStackManager,
            ILevelManager levelManager,
            ILevelContinueService levelContinueService,
            IEconomyService economyService,
            ILocalizationService localization,
            LevelNavigation navigation)
        {
            this.view = view;
            this.menuStackManager = menuStackManager;
            this.levelManager = levelManager;
            this.levelContinueService = levelContinueService;
            this.economyService = economyService;
            this.localization = localization;
            this.navigation = navigation;
        }

        public void Start()
        {
            view.RestartClicked += navigation.Restart;
            view.MainMenuClicked += OnMainMenuClicked;
            view.ContinueWithCoinsClicked += OnContinueWithCoinsClicked;
            view.ContinueWithAdClicked += OnContinueWithAdClicked;
            view.MenuOpened += RefreshContinueOptions;
            levelManager.LevelLost += OnLevelLost;
            economyService.BalanceChanged += OnBalanceChanged;
            localization.LocaleChanged += OnLocaleChanged;
        }

        private void OnLevelLost()
        {
            menuStackManager.PushMenu(view);
        }

        private void OnLocaleChanged()
        {
            if (!view.IsOpen)
                return;

            RefreshContinueOptions();
        }

        private void RefreshContinueOptions()
        {
            view.SetWalletBalance(economyService.Balance);
            view.SetContinueWithCoinsAvailable(levelContinueService.CanContinueWithCoins);
            view.SetContinueWithAdAvailable(levelContinueService.CanContinueWithAd);
        }

        private void OnBalanceChanged(int balance)
        {
            view.SetWalletBalance(balance);
            view.SetContinueWithCoinsAvailable(levelContinueService.CanContinueWithCoins);
        }

        private void OnContinueWithCoinsClicked()
        {
            if (!levelContinueService.TryContinueWithCoins())
                return;

            view.SetWalletBalance(economyService.Balance);
            menuStackManager.PopMenu();
        }

        private void OnContinueWithAdClicked()
        {
            ContinueWithAdAsync().Forget();
        }

        private async UniTaskVoid ContinueWithAdAsync()
        {
            if (!levelContinueService.CanContinueWithAd)
                return;

            view.SetContinueWithCoinsAvailable(false);
            view.SetContinueWithAdAvailable(false);

            AdContinueResult result;
            try
            {
                result = await levelContinueService.TryContinueWithAdAsync(disposeCts.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (result == AdContinueResult.Continued)
            {
                menuStackManager.PopMenu();
                return;
            }

            RefreshContinueOptions();

            // No ad to show (no fill / not ready): keep the ad option off for this lose screen.
            if (result == AdContinueResult.Unavailable)
                view.SetContinueWithAdAvailable(false);
        }

        private void OnMainMenuClicked() => navigation.ConfirmMainMenu();

        public void Dispose()
        {
            view.RestartClicked -= navigation.Restart;
            view.MainMenuClicked -= OnMainMenuClicked;
            view.ContinueWithCoinsClicked -= OnContinueWithCoinsClicked;
            view.ContinueWithAdClicked -= OnContinueWithAdClicked;
            view.MenuOpened -= RefreshContinueOptions;
            levelManager.LevelLost -= OnLevelLost;
            economyService.BalanceChanged -= OnBalanceChanged;
            localization.LocaleChanged -= OnLocaleChanged;

            disposeCts.Cancel();
            disposeCts.Dispose();
        }
    }
}
