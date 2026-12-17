using UnityEngine;
using PocketMatch.Game.Rules;

namespace PocketMatch.Game.TilePowers
{
    public interface ITilePowerBehavior
    {
        void Apply(Vector2Int origin, GridContext context, TileType matchedWithTile);
    }
}
