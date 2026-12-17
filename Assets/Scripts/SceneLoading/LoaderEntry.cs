using VContainer;
using VContainer.Unity;

namespace PocketMatch.SceneLoading
{
    /// <summary>Scope of the loader scene: fills the progress bar and starts the pending load.</summary>
    public class LoaderEntry : LifetimeScope
    {
        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterComponentInHierarchy<LoadingProgressBar>();
        }

        private void Start()
        {
            Container.Resolve<ISceneLoader>().ContinueFromLoaderScene();
        }
    }
}
