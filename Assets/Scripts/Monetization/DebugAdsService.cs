using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace PocketMatch.Monetization
{
    /// <summary>
    /// Editor and development-build <see cref="IAdsService"/>: routes each call to the simulated service while the
    /// simulation switch (<see cref="AdsDebugConfig.IsSimulating"/>) is on, and to the LevelPlay <see cref="AdsService"/> otherwise.
    /// Release builds register <see cref="AdsService"/> directly.
    /// </summary>
    public sealed class DebugAdsService : IAdsService
    {
        private readonly IAdsService real;
        private readonly IAdsService simulated;
        private readonly Func<bool> isSimulating;

        public event Action InterstitialAdClosed;

        public DebugAdsService(IAdsService real, IAdsService simulated, Func<bool> isSimulating)
        {
            this.real = real;
            this.simulated = simulated;
            this.isSimulating = isSimulating;
            real.InterstitialAdClosed += RaiseInterstitialClosed;
            simulated.InterstitialAdClosed += RaiseInterstitialClosed;
        }

        private IAdsService Active => isSimulating() ? simulated : real;

        public bool IsInitialized => real.IsInitialized;
        public bool InterstitialAdReady => Active.InterstitialAdReady;
        public bool InterstitialAdCompleted => Active.InterstitialAdCompleted;
        public bool IsRewardedAdAvailable => Active.IsRewardedAdAvailable;

        public void ShowBannerAd() => Active.ShowBannerAd();

        public void HideBannerAd()
        {
            if (isSimulating())
                simulated.HideBannerAd();

            real.HideBannerAd();
        }

        public void ShowInterstitialAd() => Active.ShowInterstitialAd();

        public void ForceMarkAdComplete()
        {
            simulated.ForceMarkAdComplete();
            real.ForceMarkAdComplete();
        }

        public UniTask<RewardedAdResult> ShowRewardedAdAsync(CancellationToken cancellationToken = default) =>
            Active.ShowRewardedAdAsync(cancellationToken);

        public string Describe() => real.Describe();

        public void RecreateAds() => real.RecreateAds();

        private void RaiseInterstitialClosed() => InterstitialAdClosed?.Invoke();
    }
}
