using System;

namespace PocketMatch.Game
{
    /// <summary>Level lifecycle (start, win, fail), published by the play scene and heard by app-wide services.</summary>
    public interface ILevelEvents
    {
        event EventHandler<LevelCompletedEventArgs> LevelCompleted;
        event EventHandler<LevelFailedEventArgs> LevelFailed;
        event EventHandler<LevelStartedEventArgs> LevelStarted;

        void RaiseLevelCompleted(LevelCompletedEventArgs args);
        void RaiseLevelFailed(LevelFailedEventArgs args);
        void RaiseLevelStarted(LevelStartedEventArgs args);
    }
}
