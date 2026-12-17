using System;
using VContainer;
using VContainer.Unity;
using PocketMatch.Game.Rules;
using PocketMatch.Game;

namespace PocketMatch.Economy
{
    public class LevelEarningsService : ILevelEarningsService, IStartable, IDisposable
    {
        private readonly EventScoring eventScoring = new EventScoring();
        private int collectedScore;
        private IBoardEvents boardEvents;
        private ILevelEvents levelEvents;

        public LevelEarningsService(IBoardEvents boardEvents, ILevelEvents levelEvents)
        {
            this.boardEvents = boardEvents;
            this.levelEvents = levelEvents;
        }

        public void Start()
        {
            boardEvents.PowerTileCreated += OnPowerTileCreated;
            levelEvents.LevelStarted += OnLevelStarted;
        }

        private void OnLevelStarted(object sender, LevelStartedEventArgs e)
        {
            collectedScore = 0;
        }

        private void OnPowerTileCreated(TileData tilePowerType)
        {
            switch (tilePowerType.Power)
            {
                case TilePower.Bomb:
                    collectedScore += eventScoring.pointsForBomb;
                    break;
                case TilePower.RowClearer:
                case TilePower.ColumnClearer:
                    collectedScore += eventScoring.pointsForLineDestroyer;
                    break;
                case TilePower.Rainbow:
                    collectedScore += eventScoring.pointsForRainbow;
                    break;
            }
        }

        public LevelEarningsResult GetLevelEarnings(int movesRemaining)
        {
            int bonus = Math.Max(0, movesRemaining) * eventScoring.pointsPerUnusedMovement;
            return new LevelEarningsResult(collectedScore, bonus);
        }

        public void Dispose()
        {
            boardEvents.PowerTileCreated -= OnPowerTileCreated;
            levelEvents.LevelStarted -= OnLevelStarted;
        }
    }

    public class EventScoring
    {
        public int pointsForLineDestroyer = 1;
        public int pointsForBomb = 2;
        public int pointsForRainbow = 3;
        public int pointsPerUnusedMovement = 4;
    }
}
