using VContainer;
using VContainer.Unity;

public class BootstrapLifetimeScope : LifetimeScope
{
    protected override void Configure(IContainerBuilder builder)
    {
        builder.Register<ILevelEvents, LevelEvents>(Lifetime.Singleton);
        builder.Register<ILevelRequest, LevelRequest>(Lifetime.Singleton);
        builder.Register<ISceneLoader, SceneLoader>(Lifetime.Singleton);
        builder.Register<ISaveService, SaveService>(Lifetime.Singleton).
            As<IStartable>();
        builder.Register<IEconomyService, EconomyService>(Lifetime.Singleton).
            As<IStartable>();
        builder.Register<IAnalyticsService, AnalyticsService>(Lifetime.Singleton).
            As<IStartable>();

        builder.Register<IAudioService, AudioService>(Lifetime.Singleton);
        builder.Register<IAdsService, AdsService>(Lifetime.Singleton);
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
        UnityEngine.Debug.Log("BootstrapLifetimeScope Awake");
        DontDestroyOnLoad(this.gameObject);
        base.Awake();
    }
}
