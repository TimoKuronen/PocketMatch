
namespace PocketMatch.Game
{
    public interface IBoardState
    {
        bool IsBoardInitialized { get; }

        /// <summary>True while matches, gravity, or power resolution is in flight; menus should stay closed.</summary>
        bool IsProcessingTiles { get; }

        /// <summary>Set while a menu overlay is open; tiles ignore player input until it clears.</summary>
        bool InputBlocked { get; set; }
    }
}
