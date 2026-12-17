using PocketMatch.Game.Rules;
using UnityEngine;
using PocketMatch.UI.Views;

namespace PocketMatch.Game
{
    /// <summary>Keeps a tile's data and its view on the same grid position.</summary>
    public static class BoardViewSync
    {
        public static void UpdateTilePosition(TileData data, TileView view, Vector2Int newPosition)
        {
            data.GridPosition = newPosition;
            if (view.Data != null)
                view.Data.GridPosition = newPosition;
        }
    }
}
