using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using Cysharp.Threading.Tasks;

namespace PocketMatch.Game.Commands
{
    /// <summary>Destroys all tiles at once.</summary>
    public class DestroyCommand : DestroyCommandBase
    {
        private const float MatchDuration = 0.2f;
        private const float PowerDuration = 0.4f;

        private readonly IReadOnlyList<Vector2Int> positions;
        private readonly float duration;

        public DestroyCommand(IReadOnlyList<Vector2Int> positions, GridContext context, bool isFromPowerTile = false)
            : base(context)
        {
            this.positions = positions;
            duration = isFromPowerTile ? PowerDuration : MatchDuration;
        }

        protected override IReadOnlyList<Vector2Int> Positions => positions;

        protected override async UniTask AnimateAsync(HashSet<Vector2Int> cleared, CancellationToken cancellationToken)
        {
            foreach (var pos in cleared)
                Shrink(pos, duration);

            await context.Timing.DelayAsync(duration, cancellationToken);
        }
    }
}
