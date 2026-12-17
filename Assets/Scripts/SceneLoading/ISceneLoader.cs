using PocketMatch.Monetization;

namespace PocketMatch.SceneLoading
{
    /// <summary>Moves between scenes by way of the loader scene.</summary>
    public interface ISceneLoader
    {
        /// <summary>Progress of the running load from 0 to 1.</summary>
        float LoadingProgress { get; }

        void Load(GameScene nextScene);
        void Restart();
        void ShowInterstitialThenContinue(IAdsService adsService, GameScene nextScene);

        /// <summary>Loads the pending scene, or the first one at app start, once the loader scene is up.</summary>
        void ContinueFromLoaderScene();
    }
}
