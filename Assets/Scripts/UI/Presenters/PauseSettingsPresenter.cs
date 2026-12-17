using System;
using VContainer.Unity;
using PocketMatch.Audio;
using PocketMatch.UI.Views;

namespace PocketMatch.UI.Presenters
{
    /// <summary>Pause overlay: toggled from the HUD settings button, with volume, retry, and main-menu actions.</summary>
    public class PauseSettingsPresenter : IStartable, IDisposable
    {
        private readonly IPauseSettingsView view;
        private readonly IGameHudView hudView;
        private readonly MenuStackManager menuStackManager;
        private readonly IAudioService audioService;
        private readonly LevelNavigation navigation;

        public PauseSettingsPresenter(
            IPauseSettingsView view,
            IGameHudView hudView,
            MenuStackManager menuStackManager,
            IAudioService audioService,
            LevelNavigation navigation)
        {
            this.view = view;
            this.hudView = hudView;
            this.menuStackManager = menuStackManager;
            this.audioService = audioService;
            this.navigation = navigation;
        }

        public void Start()
        {
            hudView.SettingsClicked += OnHudSettingsClicked;
            view.MenuOpened += OnSettingsOpened;
            view.CloseClicked += OnCloseClicked;
            view.RetryClicked += navigation.ConfirmRestart;
            view.MenuClicked += OnMenuClicked;
            view.SfxVolumeChanged += OnSfxVolumeChanged;
        }

        private void OnHudSettingsClicked()
        {
            if (menuStackManager.HasMenuOfType(MenuType.PauseMenu))
            {
                menuStackManager.PopMenuOfType(MenuType.PauseMenu);
                return;
            }

            if (menuStackManager.CanOpenMenu())
                menuStackManager.PushMenu(view);
        }

        private void OnSettingsOpened()
        {
            view.SetSfxVolume(audioService.SfxVolume);
        }

        private void OnCloseClicked()
        {
            menuStackManager.PopMenu();
        }

        private void OnMenuClicked() => navigation.ConfirmMainMenu();

        private void OnSfxVolumeChanged(float value)
        {
            audioService.SfxVolume = value;
        }

        public void Dispose()
        {
            hudView.SettingsClicked -= OnHudSettingsClicked;
            view.MenuOpened -= OnSettingsOpened;
            view.CloseClicked -= OnCloseClicked;
            view.RetryClicked -= navigation.ConfirmRestart;
            view.MenuClicked -= OnMenuClicked;
            view.SfxVolumeChanged -= OnSfxVolumeChanged;
        }
    }
}
