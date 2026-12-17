using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using PocketMatch.UI.Views;

namespace PocketMatch.Game
{
    public class BoardTiming : IBoardTiming
    {
        public UniTask DelayAsync(float seconds, CancellationToken cancellationToken)
        {
            return UniTask.Delay(TimeSpan.FromSeconds(seconds), cancellationToken: cancellationToken);
        }

        public UniTask NextFrameAsync(CancellationToken cancellationToken)
        {
            return UniTask.Yield(PlayerLoopTiming.Update, cancellationToken);
        }

        public UniTask WaitForTilesAsync(TileView[,] views, CancellationToken cancellationToken)
        {
            return UniTask.WaitUntil(() => !AnyTileTweening(views), cancellationToken: cancellationToken);
        }

        private static bool AnyTileTweening(TileView[,] views)
        {
            foreach (var view in views)
            {
                if (view != null && DOTween.IsTweening(view.transform))
                    return true;
            }

            return false;
        }
    }
}
