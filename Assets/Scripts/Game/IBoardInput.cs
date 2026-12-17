using UnityEngine;
using PocketMatch.UI.Views;

namespace PocketMatch.Game
{
    /// <summary>Player actions on the board.</summary>
    public interface IBoardInput : IBoardState
    {
        void TrySwapTiles(Vector2Int origin, Vector2Int dir);
        void AttemptPowerTrigger(TileView tileView);
    }
}
