using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using UnityEngine;
using VContainer.Unity;
using PocketMatch.Diagnostics;
using PocketMatch.Economy;
using PocketMatch.Localization;
using PocketMatch.Monetization;
using PocketMatch.Save;
using PocketMatch.UI.Views;

namespace PocketMatch.UI.Presenters
{
    /// <summary>
    /// Main-menu MVP presenter; settings opens as a toggle, and the banner ad waits for ad SDK readiness.
    /// </summary>
    public class MainMenuPresenter : IStartable, IDisposable
    {
        // Lets the SDK settle after init before the banner is requested.
        private const float BannerSettleSeconds = 0.5f;

        private readonly IMainMenuView view;
        private readonly IEconomyService economyService;
        private readonly IAdsService adsService;
        private readonly MenuStackManager menuStackManager;
        private readonly ILevelSelectView levelSelectView;
        private readonly IMainMenuSettingsView settingsView;
        private readonly ILocalizationService localization;
        private readonly ISaveService saveService;
        private readonly CancellationTokenSource disposeCts = new();

        public MainMenuPresenter(
            IMainMenuView view,
            IEconomyService economyService,
            IAdsService adsService,
            MenuStackManager menuStackManager,
            ILevelSelectView levelSelectView,
            IMainMenuSettingsView settingsView,
            ILocalizationService localization,
            ISaveService saveService)
        {
            this.view = view;
            this.economyService = economyService;
            this.adsService = adsService;
            this.menuStackManager = menuStackManager;
            this.levelSelectView = levelSelectView;
            this.settingsView = settingsView;
            this.localization = localization;
            this.saveService = saveService;
        }

        public void Start()
        {
            view.PlayClicked += OnPlayClicked;
            view.SettingsClicked += OnSettingsClicked;
            economyService.BalanceChanged += OnBalanceChanged;
            localization.LocaleChanged += OnLocaleChanged;
            saveService.CloudSyncStatusChanged += OnCloudSyncStatusChanged;

            InitializeView();
            ShowBannerWhenReadyAsync().Forget();
        }

        private void InitializeView()
        {
            if (!localization.IsReady)
                return;

            view.SetCoinCount(economyService.Balance);
            RefreshFooter();
        }

        private void OnLocaleChanged()
        {
            if (!localization.IsReady)
                return;

            RefreshFooter();
            view.SetCoinCount(economyService.Balance);
        }

        private void OnCloudSyncStatusChanged()
        {
            if (!localization.IsReady)
                return;

            RefreshFooter();
        }

        private void RefreshFooter()
        {
            string version = localization.Get(
                LocalizationKeys.CommonVersionBuild,
                Application.version,
                BuildInfo.AndroidVersionCode);
            if (saveService.CloudSyncStatus == CloudSyncStatus.Disabled)
            {
                view.SetVersion(version);
                return;
            }

            string cloud = localization.Get(CloudSyncStatusLabels.ToKey(saveService.CloudSyncStatus));
            view.SetVersion(localization.Get(LocalizationKeys.CommonSettingsFooter, version, cloud));
        }

        private async UniTaskVoid ShowBannerWhenReadyAsync()
        {
            var token = disposeCts.Token;

            bool cancelled = await UniTask.WaitUntil(() => adsService.IsInitialized, cancellationToken: token)
                .SuppressCancellationThrow();
            if (cancelled)
                return;

            cancelled = await UniTask.Delay(TimeSpan.FromSeconds(BannerSettleSeconds), cancellationToken: token)
                .SuppressCancellationThrow();
            if (cancelled)
                return;

            adsService.ShowBannerAd();
        }

        private void OnPlayClicked()
        {
            menuStackManager.PushMenu(levelSelectView);
        }

        private void OnSettingsClicked()
        {
            if (menuStackManager.HasMenuOfType(MenuType.SettingsMenu))
            {
                menuStackManager.PopMenuOfType(MenuType.SettingsMenu);
                return;
            }

            menuStackManager.PushMenu(settingsView);
        }

        private void OnBalanceChanged(int balance)
        {
            if (!localization.IsReady)
                return;

            view.SetCoinCount(balance);
        }

        public void Dispose()
        {
            view.PlayClicked -= OnPlayClicked;
            view.SettingsClicked -= OnSettingsClicked;
            economyService.BalanceChanged -= OnBalanceChanged;
            localization.LocaleChanged -= OnLocaleChanged;
            saveService.CloudSyncStatusChanged -= OnCloudSyncStatusChanged;

            disposeCts.Cancel();
            disposeCts.Dispose();
        }
    }
}
