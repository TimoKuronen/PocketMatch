using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using PocketMatch.Analytics;
using PocketMatch.Monetization;

namespace PocketMatch.Tests
{
    /// <summary>
    /// Edit Mode coverage for the ad routing used in the Editor and development builds: each call goes to the simulated
    /// or the LevelPlay service depending on the simulation switch, and simulated shows complete on the spot.
    /// </summary>
    public class DebugAdsServiceTest
    {
        private FakeAds real;
        private FakeAds simulated;
        private bool simulating;
        private DebugAdsService service;

        [SetUp]
        public void SetUp()
        {
            real = new FakeAds();
            simulated = new FakeAds();
            simulating = true;
            service = new DebugAdsService(real, simulated, () => simulating);
        }

        [Test]
        public void Simulating_RoutesShowsToTheSimulatedService()
        {
            service.ShowInterstitialAd();
            service.ShowBannerAd();

            Assert.AreEqual(1, simulated.InterstitialShows);
            Assert.AreEqual(1, simulated.BannerShows);
            Assert.AreEqual(0, real.InterstitialShows);
            Assert.AreEqual(0, real.BannerShows);
        }

        [Test]
        public void NotSimulating_RoutesShowsToTheRealService()
        {
            simulating = false;

            service.ShowInterstitialAd();
            service.ShowBannerAd();

            Assert.AreEqual(1, real.InterstitialShows);
            Assert.AreEqual(1, real.BannerShows);
            Assert.AreEqual(0, simulated.InterstitialShows);
        }

        [Test]
        public void HideBanner_AlwaysReachesTheRealService_AndTheSimulatedOneWhileSimulating()
        {
            service.HideBannerAd();
            Assert.AreEqual(1, real.BannerHides);
            Assert.AreEqual(1, simulated.BannerHides);

            simulating = false;
            service.HideBannerAd();
            Assert.AreEqual(2, real.BannerHides);
            Assert.AreEqual(1, simulated.BannerHides);
        }

        [Test]
        public void State_FollowsTheActiveService_ExceptInitialization()
        {
            real.IsInitialized = true;
            simulated.IsInitialized = false;
            simulated.InterstitialAdReady = true;
            real.InterstitialAdReady = false;

            Assert.IsTrue(service.InterstitialAdReady);
            Assert.IsTrue(service.IsInitialized, "Initialization is the real SDK's state");

            simulating = false;
            Assert.IsFalse(service.InterstitialAdReady);
        }

        [Test]
        public void InterstitialClosed_FromEitherService_IsRaised()
        {
            int closed = 0;
            service.InterstitialAdClosed += () => closed++;

            real.RaiseClosed();
            simulated.RaiseClosed();

            Assert.AreEqual(2, closed);
        }

        [Test]
        public void ForceMarkComplete_ReachesBothServices()
        {
            service.ForceMarkAdComplete();

            Assert.AreEqual(1, real.ForcedCompletes);
            Assert.AreEqual(1, simulated.ForcedCompletes);
        }

        [Test]
        public void SimulatedInterstitial_CompletesImmediately_AndLogsAnImpression()
        {
            var analytics = new RecordingAnalytics();
            var simulatedService = new SimulatedAdsService(new AdsAnalytics(analytics, new AdsLogger(false)), new AdsLogger(false));
            int closed = 0;
            simulatedService.InterstitialAdClosed += () => closed++;

            simulatedService.ShowInterstitialAd();

            Assert.IsTrue(simulatedService.InterstitialAdCompleted);
            Assert.AreEqual(1, closed);
            CollectionAssert.AreEqual(new[] { AnalyticsEvents.AdImpression }, analytics.Events);
        }

        private sealed class RecordingAnalytics : IAnalyticsService
        {
            public List<string> Events { get; } = new List<string>();

            public void LogEvent(string eventName, Dictionary<string, object> parameters = null) => Events.Add(eventName);
        }

        private sealed class FakeAds : IAdsService
        {
            public int InterstitialShows { get; private set; }
            public int BannerShows { get; private set; }
            public int BannerHides { get; private set; }
            public int ForcedCompletes { get; private set; }

            public bool IsInitialized { get; set; }
            public bool InterstitialAdReady { get; set; }
            public bool InterstitialAdCompleted => false;
            public bool IsRewardedAdAvailable => false;

            public event Action InterstitialAdClosed;

            public void ShowInterstitialAd() => InterstitialShows++;
            public void ShowBannerAd() => BannerShows++;
            public void HideBannerAd() => BannerHides++;
            public void ForceMarkAdComplete() => ForcedCompletes++;
            public void RaiseClosed() => InterstitialAdClosed?.Invoke();

            public UniTask<RewardedAdResult> ShowRewardedAdAsync(CancellationToken cancellationToken = default) =>
                UniTask.FromResult(RewardedAdResult.Unavailable);

            public string Describe() => "fake";
            public void RecreateAds() { }
        }
    }
}
