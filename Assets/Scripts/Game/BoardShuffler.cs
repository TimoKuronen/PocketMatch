using DG.Tweening;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using Cysharp.Threading.Tasks;
using PocketMatch.Game.Rules;
using PocketMatch.UI.Views;

namespace PocketMatch.Game
{
    /// <summary>Rearranges a board that has no moves left and animates the change.</summary>
    public static class BoardShuffler
    {
        private const float MoveDuration = 0.3f;
        private const int YoyoLoops = 2;
        private const float SettleDelay = 0.05f;
        private const float Jitter = 30f;

        public static async UniTask ShuffleAsync(GridContext context, MatchFinder matchFinder, CancellationToken cancellationToken)
        {
            var views = new List<TileView>();
            for (int x = 0; x < context.Width; x++)
            {
                for (int y = 0; y < context.Height; y++)
                {
                    var tile = context.Data[x, y];
                    if (tile != null && tile.State == TileState.Normal)
                        views.Add(context.Views[x, y]);
                }
            }

            if (!BoardGenerator.ShuffleUntilPlayable(context.Data, matchFinder))
                Debug.LogWarning("Could not shuffle to a board with no matches and a possible move. Using the last arrangement.");

            foreach (var view in views)
            {
                var rect = view.RectTransform;
                rect.DOKill();

                var offset = new Vector2(Random.Range(-Jitter, Jitter), Random.Range(-Jitter, Jitter));
                rect.DOAnchorPos(rect.anchoredPosition + offset, MoveDuration)
                    .SetEase(Ease.InOutQuad)
                    .SetLoops(YoyoLoops, LoopType.Yoyo);
            }

            await context.Timing.DelayAsync(MoveDuration * YoyoLoops, cancellationToken);

            foreach (var view in views)
            {
                view.RectTransform.DOKill();
                view.Init(view.Data);
            }

            await context.Timing.DelayAsync(SettleDelay, cancellationToken);
        }
    }
}
