using System;
using PocketMatch.Game.Rules;

namespace PocketMatch.Game
{
    /// <summary>Exists before the board does, so listeners can subscribe at scene start.</summary>
    public class BoardEvents : IBoardEvents
    {
        public event Action TileDropped;
        public event Action ActionTaken;
        public event Action TileMoved;
        public event Action TileSwapped;
        public event Action TileSwapFailed;
        public event Action<TileData> TileDestroyed;
        public event Action TilesDestroyed;
        public event Action<TileData[,]> BoardUpdated;
        public event Action<TileData> PowerTileCreated;
        public event Action<TileData> SpecialTileTriggered;
        public event Action BoardShuffled;

        public void RaiseTileDrop() => TileDropped?.Invoke();
        public void RaiseActionTaken() => ActionTaken?.Invoke();
        public void RaiseTileMoved() => TileMoved?.Invoke();
        public void RaiseTileSwapped() => TileSwapped?.Invoke();
        public void RaiseTileSwapError() => TileSwapFailed?.Invoke();
        public void RaiseTileDestroyed(TileData tile) => TileDestroyed?.Invoke(tile);
        public void RaiseTilesDestroyed() => TilesDestroyed?.Invoke();
        public void RaiseBoardUpdated(TileData[,] grid) => BoardUpdated?.Invoke(grid);
        public void RaisePowerTileCreated(TileData tile) => PowerTileCreated?.Invoke(tile);
        public void RaiseSpecialTileTriggered(TileData tile) => SpecialTileTriggered?.Invoke(tile);
        public void RaiseBoardShuffle() => BoardShuffled?.Invoke();
    }
}
