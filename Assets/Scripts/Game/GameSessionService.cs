using Cysharp.Threading.Tasks;
using System;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using VContainer;
using PocketMatch.Game.Rules;
using PocketMatch.Save;

namespace PocketMatch.Game
{
    public class GameSessionService : IGameSessionService, IDisposable
    {
        private ISaveService saveService;
        private ILevelRequest levelRequest;
        private AsyncOperationHandle<MapData>? currentHandle;
        private int totalLevels;

        public MapData CurrentMapData { get; private set; }
        public int ActiveLevelIndex { get; private set; } = -1;
        public bool IsLevelCapReached { get; private set; }
        public bool IsSessionLoaded { get; private set; }

        public event Action SessionLoaded;

        public GameSessionService(ISaveService saveService, ILevelRequest levelRequest)
        {
            this.levelRequest = levelRequest;
            this.saveService = saveService;
            InitializeAsync().Forget();
        }

        private async UniTaskVoid InitializeAsync()
        {
            try
            {
                await LoadTotalLevelsAsync();
                await LoadCurrentLevelDataAsync();
            }
            catch (Exception e)
            {
                Debug.LogError($"[GameSessionService] Initialization failed: {e}");
            }
        }

        public async UniTask LoadTotalLevelsAsync()
        {
            totalLevels = await LevelCatalog.GetTotalLevelsAsync();
        }

        public async UniTask LoadCurrentLevelDataAsync()
        {
            // release any previously loaded level to avoid memory buildup
            if (currentHandle.HasValue)
            {
                Addressables.Release(currentHandle.Value);
                currentHandle = null;
            }

            int levelIndex = levelRequest.Consume() ?? saveService.PlayerData.nextLevelIndex;

            string address = LevelCatalog.GetAddress(levelIndex);

            try
            {
                currentHandle = Addressables.LoadAssetAsync<MapData>(address);
                CurrentMapData = await currentHandle.Value.Task;

                int levelNumber = levelIndex + 1;
                IsLevelCapReached = levelNumber >= totalLevels;
                ActiveLevelIndex = levelIndex;
                IsSessionLoaded = true;
                SessionLoaded?.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogError($"[GameSessionService] Failed to load MapData ({address}): {e}");
            }
        }

        public void Dispose()
        {
            if (currentHandle.HasValue)
            {
                Addressables.Release(currentHandle.Value);
                currentHandle = null;
            }
        }
    }
}
