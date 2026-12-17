using System;

namespace PocketMatch.Game
{
    public class LevelEvents : ILevelEvents
    {
        public event EventHandler<LevelCompletedEventArgs> LevelCompleted;
        public event EventHandler<LevelFailedEventArgs> LevelFailed;
        public event EventHandler<LevelStartedEventArgs> LevelStarted;

        public void RaiseLevelCompleted(LevelCompletedEventArgs args) => LevelCompleted?.Invoke(this, args);
        public void RaiseLevelFailed(LevelFailedEventArgs args) => LevelFailed?.Invoke(this, args);
        public void RaiseLevelStarted(LevelStartedEventArgs args) => LevelStarted?.Invoke(this, args);
    }
}
