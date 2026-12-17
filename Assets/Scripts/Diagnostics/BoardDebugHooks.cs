using System;
using PocketMatch.Game;

namespace PocketMatch.Diagnostics
{
    /// <summary>
    /// Runtime hooks raised by game code. Editor assembly subscribes and handles logging.
    /// No-op in player builds when nothing is subscribed.
    /// </summary>
    public static class BoardDebugHooks
    {
        public static event Action<BoardController> BoardInitialized;
        public static event Action<BoardController> BoardUpdated;
        public static event Action<BoardController> BoardShuffled;

        public static void NotifyBoardInitialized(BoardController board) => BoardInitialized?.Invoke(board);

        public static void NotifyBoardUpdated(BoardController board) => BoardUpdated?.Invoke(board);

        public static void NotifyBoardShuffled(BoardController board) => BoardShuffled?.Invoke(board);
    }
}
