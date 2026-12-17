using UnityEngine;
using VContainer;
using VContainer.Unity;
using PocketMatch.Audio;
using PocketMatch.Backend;
using PocketMatch.Economy;
using PocketMatch.Game.Effects;
using PocketMatch.Game;
using PocketMatch.UI.Presenters;
using PocketMatch.UI.Views;
using PocketMatch.UI;

namespace PocketMatch.DI
{
    public class GameLifetimeScope : LifetimeScope
    {
        protected override void Configure(IContainerBuilder builder)
        {
            builder.Register<IGameSessionService, GameSessionService>(Lifetime.Scoped);
            builder.Register<ILevelManager, LevelManager>(Lifetime.Scoped).As<IStartable>();
            builder.Register<ILevelEarningsService, LevelEarningsService>(Lifetime.Scoped).As<IStartable>();
            builder.Register<ILevelContinueService, LevelContinueService>(Lifetime.Scoped);
            builder.Register<ShopOffer>(resolver => CreateContinueOffer(resolver.Resolve<ITunables>()), Lifetime.Scoped);
            builder.RegisterComponentInHierarchy<VfxCanvasRoot>();
            builder.Register<IEffectService, EffectService>(Lifetime.Singleton).As<IStartable>();
            builder.Register<MenuStackManager>(Lifetime.Scoped);
            builder.Register<LevelNavigation>(Lifetime.Scoped);

            builder.RegisterComponentInHierarchy<UIGameHUD>()
                   .As<IGameHudView>();
            builder.RegisterComponentInHierarchy<PauseSettingsPanel>()
                   .As<IPauseSettingsView>();
            builder.RegisterComponentInHierarchy<WinPanel>()
                   .As<IWinView>();
            builder.RegisterComponentInHierarchy<LosePanel>()
                   .As<ILoseView>();
            builder.RegisterComponentInHierarchy<ConfirmationDialog>();

            builder.Register<BoardEvents>(Lifetime.Scoped).AsSelf().As<IBoardEvents>();
            builder.Register<BoardController>(Lifetime.Scoped).AsSelf().As<IBoardInput, IBoardState>();
            builder.RegisterComponentInHierarchy<BoardShaker>().As<IBoardShaker>();
            builder.RegisterComponentInHierarchy<GridController>();
            builder.RegisterComponentInHierarchy<GridAudioPlayer>();

            builder.Register<GameHudPresenter>(Lifetime.Scoped).As<IStartable>();
            builder.Register<PauseSettingsPresenter>(Lifetime.Scoped).As<IStartable>();
            builder.Register<WinPresenter>(Lifetime.Scoped).As<IStartable>();
            builder.Register<LosePresenter>(Lifetime.Scoped).As<IStartable>();

            builder.RegisterBuildCallback(container =>
            {
                var menuStackManager = container.Resolve<MenuStackManager>();
                menuStackManager.SetBoardState(container.Resolve<IBoardState>());
            });
        }

        // The offer asset is shared, so tunables are applied to a copy.
        private static ShopOffer CreateContinueOffer(ITunables tunables)
        {
            var loaded = Resources.Load<ShopOffer>("ContinueExtraMoves");
            ShopOffer offer;
            if (loaded != null)
            {
                offer = Object.Instantiate(loaded);
            }
            else
            {
                offer = ScriptableObject.CreateInstance<ShopOffer>();
                offer.offerId = "continue_extra_moves";
                offer.rewardType = OfferRewardType.ExtraMoves;
                offer.allowedPayments = new[] { OfferPaymentMethod.Coins, OfferPaymentMethod.RewardedAd };
            }

            offer.coinCost = tunables.ContinueCoinCost;
            offer.rewardAmount = tunables.ContinueExtraMoves;
            return offer;
        }
    }
}
