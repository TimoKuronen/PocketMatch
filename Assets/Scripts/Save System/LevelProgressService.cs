using System;
using UnityEngine;
using VContainer;
using VContainer.Unity;

/// <summary>
/// Advances the unlocked level in <see cref="PlayerData"/> when the frontier level is won, then saves.
/// Replays of earlier levels and wins at the level cap leave progress unchanged.
/// </summary>
public class LevelProgressService : IStartable, IDisposable
{
    private readonly ISaveService saveService;
    private readonly ILevelEvents levelEvents;

    public LevelProgressService(ISaveService saveService, ILevelEvents levelEvents)
    {
        this.saveService = saveService;
        this.levelEvents = levelEvents;
    }

    public void Start()
    {
        levelEvents.LevelCompleted += OnLevelCompleted;
    }

    public void Dispose()
    {
        levelEvents.LevelCompleted -= OnLevelCompleted;
    }

    private void OnLevelCompleted(object sender, LevelCompletedEventArgs e)
    {
        if (e.IsLevelCapReached)
        {
            Debug.Log("[LevelProgress] Level cap reached, not incrementing level index.");
            return;
        }

        var data = saveService.PlayerData;
        if (e.CompletedLevelIndex == data.nextLevelIndex)
        {
            data.nextLevelIndex++;
            Debug.Log($"[LevelProgress] Progress advanced. Next unlocked level: {data.nextLevelIndex + 1}");
        }
        else
        {
            Debug.Log($"[LevelProgress] Replay win on level {e.CompletedLevelIndex + 1}. Progress unchanged.");
        }

        saveService.Save();
    }
}
