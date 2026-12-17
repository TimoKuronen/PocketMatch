using System;
using UnityEngine.SceneManagement;

namespace PocketMatch.SceneLoading
{
    public enum GameScene
    {
        Empty,
        MainMenu,
        Loader,
        PlayScene
    }

    /// <summary>Questions about the scene Unity has active.</summary>
    public static class GameScenes
    {
        public static GameScene Current =>
            Enum.TryParse(SceneManager.GetActiveScene().name, out GameScene result) ? result : default;

        public static bool IsGameScene => Current > GameScene.Loader;
    }
}
