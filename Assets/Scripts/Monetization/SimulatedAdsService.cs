using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using PocketMatch.Diagnostics;

namespace PocketMatch.Monetization
{
    /// <summary>
    /// Ad outcomes produced locally instead of by the network, so scene flow, the lose-screen continue, and the
    /// banner slot can be checked without fill. Interstitials complete on the spot and rewarded results follow
    /// <see cref="AdsDebugConfig.SimulatedRewardedResult"/>.
    /// </summary>
    public sealed class SimulatedAdsService : IAdsService
    {
        private const string InterstitialFormat = "interstitial";
        private const string InterstitialPlacement = "interstitial";
        private const string RewardedFormat = "rewarded";
        private const string RewardedPlacement = "lose_continue";
        // Keeps an "ad is playing" window open, like a real show.
        private const float RewardedPlayingSeconds = 1f;

        private readonly AdsAnalytics analytics;
        private readonly AdsLogger log;

        public event Action InterstitialAdClosed;

        public bool IsInitialized => true;
        public bool InterstitialAdReady => true;
        public bool InterstitialAdCompleted { get; private set; }
        public bool IsRewardedAdAvailable => true;

        public SimulatedAdsService(AdsAnalytics analytics, AdsLogger log)
        {
            this.analytics = analytics;
            this.log = log;
        }

        public void ShowBannerAd()
        {
            log.Verbose("Simulating banner display.");
            AdsDebugConfig.RaiseSimulatedBanner(true);
        }

        public void HideBannerAd() => AdsDebugConfig.RaiseSimulatedBanner(false);

        public void ShowInterstitialAd()
        {
            log.Verbose("Simulating interstitial completion.");
            AdsDebugConfig.RaiseSimulatedInterstitial();
            InterstitialAdCompleted = true;
            analytics.Watched(InterstitialFormat, InterstitialPlacement, "simulated");
            InterstitialAdClosed?.Invoke();
        }

        public void ForceMarkAdComplete() => InterstitialAdCompleted = true;

        public async UniTask<RewardedAdResult> ShowRewardedAdAsync(CancellationToken cancellationToken = default)
        {
            var result = AdsDebugConfig.SimulatedRewardedResult;
            log.Verbose($"Simulating rewarded result: {result}.");

            await UniTask.Delay(TimeSpan.FromSeconds(RewardedPlayingSeconds), DelayType.Realtime, cancellationToken: cancellationToken);

            if (result == RewardedAdResult.Unavailable)
                log.Warn("Rewarded ad unavailable: simulated");
            else
                analytics.Watched(RewardedFormat, RewardedPlacement, result == RewardedAdResult.Rewarded ? "simulated_rewarded" : "simulated_dismissed");

            return result;
        }

        public string Describe() => $"Simulated(rewarded={AdsDebugConfig.SimulatedRewardedResult})";

        public void RecreateAds()
        {
        }
    }
}
