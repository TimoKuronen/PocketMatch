public interface IBoardState
{
    bool IsBoardInitialized { get; }

    /// <summary>True while matches, gravity, or power resolution is in flight; menus should stay closed.</summary>
    bool IsProcessingTiles { get; }
}
