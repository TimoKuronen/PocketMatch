using System.Collections.Generic;
using UnityEngine;
using PocketMatch.Diagnostics;
using PocketMatch.Game;

namespace PocketMatch.Editor.Diagnostics
{
    /// <summary>
    /// Editor-only board debug logging. Subscribes to BoardDebugHooks at editor load.
    /// </summary>
    public static class BoardDebugService
    {
        public static void OnBoardInitialized(BoardController board) => Record(board, "BoardInitialized");

        public static void OnBoardUpdated(BoardController board) => Record(board, "BoardUpdated");

        public static void OnBoardShuffled(BoardController board) => Record(board, "BoardShuffled");

        private static void Record(BoardController board, string eventType)
        {
            if (!BoardDebugConfig.IsEnabled || board?.Context == null)
                return;

            var context = board.Context;
            BoardDebugLogger.Instance.LogBoard(eventType, context.Data, context.Width, context.Height);

            if (!BoardInvariants.CheckNoColumnHoles(context.Data, context.Width, context.Height, out var msg, out List<Vector2Int> offenders))
            {
                var extra = new Dictionary<string, string>
                {
                    { "reason", msg },
                    { "offenders", string.Join(";", offenders) },
                    { "source", eventType }
                };
                BoardDebugLogger.Instance.LogBoard("Anomaly_ColumnHoles", context.Data, context.Width, context.Height, extra);
                Debug.LogWarning($"[BoardDebugService] {msg} (from {eventType})");
            }
        }
    }
}
