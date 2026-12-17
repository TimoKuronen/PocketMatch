using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Cysharp.Threading.Tasks;
using PocketMatch.Diagnostics;
using PocketMatch.Monetization;

namespace PocketMatch.SceneLoading
{
    public class SceneLoader : ISceneLoader
    {
        private AsyncOperation loadingAsyncOperation;
        private bool isLoading;
        private GameScene? targetScene;
        private IAdsService pendingAdService;

        public float LoadingProgress => loadingAsyncOperation?.progress ?? 1f;

    #if UNITY_EDITOR
        /// <summary>SessionState key the editor start-scene hook writes the scene open when play mode was entered.</summary>
        public const string EditorStartSceneKey = "PocketMatch.EditorStartScene";

        private static string EditorStartingScene => UnityEditor.SessionState.GetString(EditorStartSceneKey, string.Empty);
    #endif

        public void Load(GameScene nextScene)
        {
            if (isLoading)
                return;

            targetScene = nextScene;

            SceneManager.LoadScene(GameScene.Loader.ToString(), LoadSceneMode.Single);
        }

        public void ContinueFromLoaderScene()
        {
            ContinueLoadFromLoaderWithOptionalAdAsync().Forget();
        }

        public void Restart()
        {
            Load(GameScenes.Current);
        }

        public void ShowInterstitialThenContinue(IAdsService adsService, GameScene nextScene)
        {
            if (isLoading)
                return;

            pendingAdService = adsService;
            Load(nextScene);
        }

        private async UniTask LoadSceneAsync(GameScene targetScene, float delay)
        {
            string targetName = targetScene.ToString();
            isLoading = true;

            try
            {
                while (SceneManager.GetActiveScene().name != GameScene.Loader.ToString())
                    await UniTask.Yield();

                // Ensure the loader scene is visible for at least the specified delay,
                // even if the target scene loads very quickly.
                if (delay > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(delay), DelayType.Realtime);

                if (!Application.CanStreamedLevelBeLoaded(targetName))
                    return;

                Scene existing = SceneManager.GetSceneByName(targetName);
                if (existing.IsValid() && existing.isLoaded)
                {
                    var unloadExistingOp = SceneManager.UnloadSceneAsync(existing);
                    if (unloadExistingOp != null)
                    {
                        await unloadExistingOp.ToUniTask();
                    }
                }

                loadingAsyncOperation = SceneManager.LoadSceneAsync(targetName, LoadSceneMode.Additive);
                loadingAsyncOperation.allowSceneActivation = true;

                if (loadingAsyncOperation != null)
                {
                    await loadingAsyncOperation.ToUniTask();
                }

                Scene loadedScene = SceneManager.GetSceneByName(targetName);
                if (loadedScene.IsValid() && loadedScene.isLoaded)
                    SceneManager.SetActiveScene(loadedScene);

                var unloadLoaderOp = SceneManager.UnloadSceneAsync(GameScene.Loader.ToString());
                if (unloadLoaderOp != null)
                {
                    await unloadLoaderOp.ToUniTask();
                }
            }
            finally
            {
                loadingAsyncOperation = null;
                isLoading = false;
            }
        }

    #if !UNITY_EDITOR
        private static async UniTask WaitWithTimeoutAsync(Func<bool> condition, float timeoutSeconds)
        {
            float elapsed = 0f;

            while (!condition() && elapsed < timeoutSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                await UniTask.Yield();
            }
        }
    #endif

        private async UniTask ContinueLoadFromLoaderWithOptionalAdAsync()
        {
    #if UNITY_EDITOR
            if (!targetScene.HasValue)
            {
                if (!Enum.TryParse(EditorStartingScene, out GameScene parsed))
                    parsed = GameScene.MainMenu;
                targetScene = parsed == GameScene.Loader ? GameScene.MainMenu : parsed;
            }
    #else
            if (!targetScene.HasValue)
                targetScene = GameScene.MainMenu;
    #endif
            if (AdsDebugConfig.SkipInterstitials)
                pendingAdService = null;

            if (pendingAdService != null)
            {
    #if UNITY_EDITOR
                // The simulated ads service completes in the Editor, so there is nothing to wait for.
                pendingAdService.ShowInterstitialAd();
    #else
                const float waitInitTimeout = 3f;
                const float waitReadyTimeout = 6f;
                // Guards against a close callback that never fires; video ads can run well past half a minute.
                const float waitDoneTimeout = 90f;

                var adService = pendingAdService;
                await WaitWithTimeoutAsync(() => adService.IsInitialized, waitInitTimeout);

                if (adService.IsInitialized)
                    await WaitWithTimeoutAsync(() => adService.InterstitialAdReady, waitReadyTimeout);

                bool canShow = adService.IsInitialized && adService.InterstitialAdReady;

                // Also called when no ad can show, so the ads service logs the reason and requests a load.
                adService.ShowInterstitialAd();

                if (canShow)
                {
                    await WaitWithTimeoutAsync(() => adService.InterstitialAdCompleted, waitDoneTimeout);

                    if (!adService.InterstitialAdCompleted)
                        adService.ForceMarkAdComplete();
                }
    #endif

                pendingAdService = null;
            }

            // Ensure the loader scene is visible for at least half a second
            await LoadSceneAsync(targetScene.Value, 0.5f);
        }
    }
}
