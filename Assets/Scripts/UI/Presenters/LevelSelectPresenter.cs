using Cysharp.Threading.Tasks;
using System;
using VContainer.Unity;
using PocketMatch.Game;
using PocketMatch.Monetization;
using PocketMatch.Save;
using PocketMatch.SceneLoading;
using PocketMatch.UI.Views;

namespace PocketMatch.UI.Presenters
{
    /// <summary>
    /// Level-select MVP presenter; refreshes the grid when the view requests display, then loads play on selection.
    /// </summary>
    public class LevelSelectPresenter : IStartable, IDisposable
    {
        private readonly ILevelSelectView view;
        private readonly ISaveService saveService;
        private readonly MenuStackManager menuStackManager;
        private readonly IAdsService adsService;
        private readonly ILevelRequest levelRequest;
        private readonly ISceneLoader sceneLoader;

        public LevelSelectPresenter(
            ILevelSelectView view,
            ISaveService saveService,
            MenuStackManager menuStackManager,
            IAdsService adsService,
            ILevelRequest levelRequest,
            ISceneLoader sceneLoader)
        {
            this.levelRequest = levelRequest;
            this.sceneLoader = sceneLoader;
            this.view = view;
            this.saveService = saveService;
            this.menuStackManager = menuStackManager;
            this.adsService = adsService;
        }

        public void Start()
        {
            view.BackClicked += OnBackClicked;
            view.LevelSelected += OnLevelSelected;
            view.DisplayRequested += OnDisplayRequested;
        }

        private void OnDisplayRequested()
        {
            RefreshLevelsAsync().Forget();
        }

        private async UniTaskVoid RefreshLevelsAsync()
        {
            int totalLevels = await LevelCatalog.GetTotalLevelsAsync();
            if (totalLevels <= 0)
            {
                UnityEngine.Debug.LogWarning("[LevelSelectPresenter] No levels found.");
                return;
            }

            int unlockedThroughIndex = saveService.PlayerData.nextLevelIndex;
            view.BindLevels(totalLevels, unlockedThroughIndex, unlockedThroughIndex);
        }

        private void OnBackClicked()
        {
            menuStackManager.PopMenu();
        }

        private void OnLevelSelected(int levelIndex)
        {
            if (levelIndex > saveService.PlayerData.nextLevelIndex)
                return;

            levelRequest.Request(levelIndex);
            menuStackManager.ClearStack();
            adsService.HideBannerAd();
            sceneLoader.Load(GameScene.PlayScene);
        }

        public void Dispose()
        {
            view.BackClicked -= OnBackClicked;
            view.LevelSelected -= OnLevelSelected;
            view.DisplayRequested -= OnDisplayRequested;
        }
    }
}
