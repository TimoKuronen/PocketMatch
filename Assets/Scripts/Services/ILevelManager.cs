using System;

public interface ILevelManager
{
    int MovesRemaining { get; }
    bool IsLevelEnded { get; }
    /// <summary>Null until the level has loaded.</summary>
    LevelObjectives Objectives { get; }
    event Action LevelLoaded;
    event Action OnVictoryConditionsUpdated;
    event Action OnLevelWon;
    event Action OnLevelLost;
    event Action OnLevelContinued;
    void GrantExtraMoves(int count);
}
