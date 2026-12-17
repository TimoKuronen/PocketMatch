using UnityEditor;
using UnityEngine;
using PocketMatch.Diagnostics;
using PocketMatch.Game;
using PocketMatch.SceneLoading;

namespace PocketMatch.Editor.Diagnostics
{
    public class GameInfoPanel : EditorWindow
    {
        bool subscribedToEvents = false;

        [MenuItem("PocketMatch/Debug/Game Info Panel")]
        public static void ShowWindow()
        {
            GetWindow<GameInfoPanel>("Game Info Panel");
        }

        private void OnEnable()
        {
            if (EditorApplication.isPlaying)
                Subscribe();
        }

        private void Subscribe()
        {
            if (subscribedToEvents || !GameScenes.IsGameScene)
                return;

            BoardDebugHooks.BoardUpdated += OnBoardChanged;
            subscribedToEvents = true;
        }

        private void OnGUI()
        {
            GUILayout.Label("Game Info", EditorStyles.boldLabel);

            if (!EditorApplication.isPlaying)
            {
                subscribedToEvents = false;
                return;
            }

            Subscribe();

            if (!GameScenes.IsGameScene)
            {
                return;
            }
            DisplayGameInfo();
        }

        void Update()
        {
            if (!EditorApplication.isPlaying)
                return;

            RefreshTimer();
        }

        float timer;
        private void RefreshTimer()
        {
            timer += Time.deltaTime;
            if (timer > 1)
            {
                timer = 0;
                RepaintGUI();
            }
        }

        void RepaintGUI()
        {
            Repaint();
        }

        private void OnBoardChanged(BoardController board)
        {
            Repaint();
        }

        private void DisplayGameInfo()
        {
            GUILayout.Space(10);

            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("Timescale: ");
            EditorGUILayout.TextField(Time.timeScale.ToString());
            EditorGUILayout.EndHorizontal();

            var gridController = FindFirstObjectByType<GridController>();
            if (gridController == null || gridController.Board?.Context == null)
            {
                return;
            }

            string matchesLeft = gridController.Board.CountPotentialMoves().ToString();

            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("Matches left: ");
            EditorGUILayout.TextField(matchesLeft);
            EditorGUILayout.EndHorizontal();
        }

        private void OnDisable()
        {
            if (!subscribedToEvents)
                return;

            BoardDebugHooks.BoardUpdated -= OnBoardChanged;
            subscribedToEvents = false;
        }
    }
}
