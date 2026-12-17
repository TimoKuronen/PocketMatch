using UnityEngine;
using VContainer;
using VContainer.Unity;
using PocketMatch.UI.Presenters;
using PocketMatch.UI.Views;
using PocketMatch.UI;

namespace PocketMatch.DI
{
    [DefaultExecutionOrder(100)]
    public class MenuLifetimeScope : LifetimeScope
    {
        protected override void Configure(IContainerBuilder builder)
        {
            builder.Register<MenuStackManager>(Lifetime.Scoped);

            builder.RegisterComponentInHierarchy<MainMenuPanel>()
                   .As<IMainMenuView>();
            builder.RegisterComponentInHierarchy<MainMenuSettingsPanel>()
                   .As<IMainMenuSettingsView>();
            builder.RegisterComponentInHierarchy<ConfirmationDialog>();
            builder.RegisterComponentInHierarchy<LevelSelectPanel>()
                   .As<ILevelSelectView>();

            builder.Register<MainMenuPresenter>(Lifetime.Scoped).As<IStartable>();
            builder.Register<MainMenuSettingsPresenter>(Lifetime.Scoped).As<IStartable>();
            builder.Register<LevelSelectPresenter>(Lifetime.Scoped).As<IStartable>();
            builder.Register<AnalyticsConsentPresenter>(Lifetime.Scoped).As<IStartable>();
        }
    }
}
