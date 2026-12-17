using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using Cysharp.Threading.Tasks;
using PocketMatch.Game.Effects;

namespace PocketMatch.Game.Commands
{
    /// <summary>
    /// Destroys tiles in timed waves: each wave plays a mini explosion and starts shrink,
    /// covering all waves within the spread duration before grid data is cleared.
    /// </summary>
    public class StaggeredDestroyCommand : DestroyCommandBase
    {
        private readonly List<List<Vector2Int>> waves;
        private readonly List<Vector2Int> positions = new();
        private readonly StaggerTiming stagger;

        public StaggeredDestroyCommand(List<List<Vector2Int>> waves, GridContext context, StaggerTiming stagger)
            : base(context)
        {
            this.waves = waves;
            this.stagger = stagger;

            var seen = new HashSet<Vector2Int>();
            foreach (var wave in waves)
            {
                foreach (var pos in wave)
                {
                    if (seen.Add(pos))
                        positions.Add(pos);
                }
            }
        }

        protected override IReadOnlyList<Vector2Int> Positions => positions;

        protected override async UniTask AnimateAsync(HashSet<Vector2Int> cleared, CancellationToken cancellationToken)
        {
            float interval = waves.Count <= 1 ? 0f : stagger.SpreadDuration / (waves.Count - 1);

            for (int i = 0; i < waves.Count; i++)
            {
                if (i > 0 && interval > 0f)
                    await context.Timing.DelayAsync(interval, cancellationToken);

                foreach (var pos in waves[i])
                {
                    if (!cleared.Contains(pos))
                        continue;

                    PlayExplosion(pos);
                    Shrink(pos, stagger.DestroyDuration);
                }
            }

            await context.Timing.DelayAsync(stagger.DestroyDuration, cancellationToken);
        }

        private void PlayExplosion(Vector2Int pos)
        {
            if (context.EffectService == null)
                return;

            float scale = Random.Range(stagger.ScaleJitterMin, stagger.ScaleJitterMax);
            context.EffectService.PlayEffect(EffectKeys.MiniExplosion, context.GetWorldPosition(pos), default, scale);
        }
    }
}
