using System;

/// <summary>What happens on the board, for HUD, audio, scoring, and level rules.</summary>
public interface IBoardEvents
{
    event Action TileDrop;
    event Action ActionTaken;
    event Action TileMoved;
    event Action TileSwapped;
    event Action TileSwapError;
    event Action<TileData> TileDestroyed;
    event Action TilesDestroyed;
    event Action<TileData[,]> BoardUpdated;
    event Action<TileData> PowerTileCreated;
    event Action<TileData> SpecialTileTriggered;
    event Action OnBoardShuffle;
}
