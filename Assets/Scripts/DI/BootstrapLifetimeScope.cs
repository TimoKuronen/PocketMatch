using VContainer;
using VContainer.Unity;
using PocketMatch.Analytics;
using PocketMatch.Audio;
using PocketMatch.Backend;
using PocketMatch.Diagnostics;
using PocketMatch.Economy;
using PocketMatch.Game;
using PocketMatch.Localization;
using PocketMatch.Monetization;
using PocketMatch.Save;
using PocketMatch.SceneLoading;

namespace PocketMatch.DI
{
    public class BootstrapLifetimeScope : LifetimeScope
    {
        protected override void Configure(IContainerBuilder builder)
        {
            builder.Register<ILevelEvents, LevelEvents>(Lifetime.Singleton);
            builder.Register<ILevelRequest, LevelRequest>(Lifetime.Singleton);
            builder.Register<ISceneLoader, SceneLoader>(Lifetime.Singleton);
            builder.Register<ISaveService, SaveService>(Lifetime.Singleton);
            builder.Register<LevelProgressService>(Lifetime.Singleton).
                AsImplementedInterfaces();
            builder.Register<IEconomyService, EconomyService>(Lifetime.Singleton).
                As<IStartable>();
            builder.Register<IAnalyticsService, AnalyticsService>(Lifetime.Singleton).
                As<IStartable>();

            builder.Register<IAudioService, AudioService>(Lifetime.Singleton);
    #if UNITY_EDITOR || DEVELOPMENT_BUILD
            builder.Register<AdsService>(Lifetime.Singleton);
            builder.Register(resolver =>
            {
                var log = new AdsLogger(true);
                return new SimulatedAdsService(new AdsAnalytics(resolver.Resolve<IAnalyticsService>(), log), log);
            }, Lifetime.Singleton);
            builder.Register<IAdsService>(
                resolver => new DebugAdsService(
                    resolver.Resolve<AdsService>(),
                    resolver.Resolve<SimulatedAdsService>(),
                    () => AdsDebugConfig.IsSimulating),
                Lifetime.Singleton);
    #else
            builder.Register<IAdsService, AdsService>(Lifetime.Singleton);
    #endif
            builder.Register<ILocalizationService, LocalizationService>(Lifetime.Singleton).
                As<IStartable>();
            builder.Register<ICloudSaveProvider, UgsCloudSaveProvider>(Lifetime.Singleton);
            builder.Register<IAnalyticsTransport, UgsAnalyticsTransport>(Lifetime.Singleton);
            builder.Register<IAnalyticsConsent, AnalyticsConsent>(Lifetime.Singleton);
            builder.Register<IUgsInitializer, UgsInitializer>(Lifetime.Singleton);
            builder.Register<ITunables, UgsTunables>(Lifetime.Singleton).
                As<IStartable>();

    #if UNITY_EDITOR || DEVELOPMENT_BUILD
            builder.Register<IDebugToolsService, DebugToolsService>(Lifetime.Singleton).
                As<IStartable>();
            builder.RegisterComponentInHierarchy<DebugToolsBootstrap>();
    #else
            builder.Register<IDebugToolsService, NullDebugToolsService>(Lifetime.Singleton);
    #endif
            builder.RegisterComponentInHierarchy<CloudSaveBootstrap>();
        }

        private new void Awake()
        {
            DontDestroyOnLoad(this.gameObject);
            base.Awake();
        }
    }
}
