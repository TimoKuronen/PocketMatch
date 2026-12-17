using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Unity.Services.LevelPlay;
using UnityEngine;
using PocketMatch.Diagnostics;

namespace PocketMatch.Monetization
{
    /// <summary>Owns LevelPlay SDK init: offline wait, one-time event subscription, and retry after failure.</summary>
    public sealed class LevelPlaySdkInitializer : IDisposable
    {
        private const float StartDelaySeconds = 0.5f;
        private const float OfflineRecheckSeconds = 3f;
        private const float InitRetryDelaySeconds = 5f;

        private readonly string appKey;
        private readonly AdsLogger log;
        private readonly CancellationToken token;

        private bool started;

        public bool IsInitialized { get; private set; }

        public event Action Initialized;

        public LevelPlaySdkInitializer(string appKey, AdsLogger log, CancellationToken token)
        {
            this.appKey = appKey;
            this.log = log;
            this.token = token;
        }

        public void Start()
        {
            if (started)
                return;

            started = true;
            StartAsync().Forget();
        }

        private async UniTask StartAsync()
        {
            // Gives Unity Services a moment to come up before touching the SDK.
            await UniTask.Delay(TimeSpan.FromSeconds(StartDelaySeconds), cancellationToken: token);

            await WaitForConnectionAsync();

            log.Verbose($"Initializing LevelPlay. Platform={Application.platform}, Bundle={Application.identifier}");

            // The test suite is only available when this flag is set before init; never enabled in release builds.
            if (DebugTools.IsEnabled)
                LevelPlay.SetMetaData("is_test_suite", "enable");

            if (DebugTools.IsEnabled)
                LevelPlay.ValidateIntegration();

            LevelPlay.OnInitSuccess += OnInitSuccess;
            LevelPlay.OnInitFailed += OnInitFailed;
            TryInit();
        }

        private async UniTask WaitForConnectionAsync()
        {
            if (Application.internetReachability != NetworkReachability.NotReachable)
                return;

            log.Warn($"No internet connection. Rechecking every {OfflineRecheckSeconds:0}s.");

            while (Application.internetReachability == NetworkReachability.NotReachable)
                await UniTask.Delay(TimeSpan.FromSeconds(OfflineRecheckSeconds), DelayType.Realtime, cancellationToken: token);
        }

        private void TryInit()
        {
            try
            {
                LevelPlay.Init(appKey);
            }
            catch (Exception e)
            {
                log.Error($"LevelPlay.Init threw: {e}");
            }
        }

        private void OnInitSuccess(LevelPlayConfiguration configuration)
        {
            IsInitialized = true;
            log.Info("LevelPlay initialized.");
            log.Verbose($"Configuration: {configuration}");
            Initialized?.Invoke();
        }

        private void OnInitFailed(LevelPlayInitError error)
        {
            log.Warn($"LevelPlay init failed: {error}");

            if (!IsInitialized)
                RetryInitAsync().Forget();
        }

        private async UniTask RetryInitAsync()
        {
            log.Verbose($"Scheduling init retry in {InitRetryDelaySeconds:0}s.");
            await UniTask.Delay(TimeSpan.FromSeconds(InitRetryDelaySeconds), cancellationToken: token);

            await WaitForConnectionAsync();

            if (!IsInitialized)
                TryInit();
        }

        public void Dispose()
        {
            LevelPlay.OnInitSuccess -= OnInitSuccess;
            LevelPlay.OnInitFailed -= OnInitFailed;
        }
    }
}
