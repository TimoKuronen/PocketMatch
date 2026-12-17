using System.Threading;
using Cysharp.Threading.Tasks;
using PocketMatch.UI.Views;

namespace PocketMatch.Game
{
    /// <summary>Waits that pace board commands against their animations.</summary>
    public interface IBoardTiming
    {
        UniTask DelayAsync(float seconds, CancellationToken cancellationToken);
        UniTask NextFrameAsync(CancellationToken cancellationToken);

        /// <summary>Completes once no tile on the board is still tweening.</summary>
        UniTask WaitForTilesAsync(TileView[,] views, CancellationToken cancellationToken);
    }
}
