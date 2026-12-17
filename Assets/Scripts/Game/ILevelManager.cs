using System;
using PocketMatch.Game.Rules;

namespace PocketMatch.Game
{
    public interface ILevelManager
    {
        int MovesRemaining { get; }
        bool IsLevelEnded { get; }
        /// <summary>Null until the level has loaded.</summary>
        LevelObjectives Objectives { get; }
        event Action LevelLoaded;
        event Action VictoryConditionsUpdated;
        event Action LevelWon;
        event Action LevelLost;
        event Action LevelContinued;
        void GrantExtraMoves(int count);
    }
}
