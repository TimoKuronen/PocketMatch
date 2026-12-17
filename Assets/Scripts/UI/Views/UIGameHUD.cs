using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;
using PocketMatch.Game.Rules;
using PocketMatch.Localization;

namespace PocketMatch.UI.Views
{
    /// <summary>
    /// HUD component for gameplay - displays game information (moves, coins, victory conditions).
    /// </summary>
    public class UIGameHUD : MonoBehaviour, IGameHudView, IDisposable
    {
        [SerializeField] private TileIconCollection tileIconCollection;
        [SerializeField] private VictoryConditionUI victoryConditionPrefab;
        [SerializeField] private Transform victoryConditionsContainer;
        [SerializeField] private TextMeshProUGUI movesText;
        [SerializeField] private TextMeshProUGUI coinCountText;
        [SerializeField] private TextMeshProUGUI currentLevelText;
        [SerializeField] private Button settingsButton;
        [SerializeField] private GameObject gameAreaRoot;

        private readonly List<VictoryConditionUI> victoryConditions = new List<VictoryConditionUI>();
        private readonly StringBuilder sb = new StringBuilder(32);
        private ILocalizationService localization;
        private int cachedMoves;
        private int cachedBalance;
        private int cachedLevelIndex;
        private bool hasMoves;
        private bool hasBalance;
        private bool hasLevelIndex;

        public event Action SettingsClicked;

        [Inject]
        public void Construct(ILocalizationService localization)
        {
            this.localization = localization;
            localization.LocaleChanged += OnLocaleChanged;
        }

        public void Start()
        {
            settingsButton.onClick.AddListener(() => SettingsClicked?.Invoke());
        }

        public void Dispose()
        {
            settingsButton.onClick.RemoveAllListeners();
            if (localization != null)
                localization.LocaleChanged -= OnLocaleChanged;
        }

        public void SetMoves(int moves)
        {
            cachedMoves = moves;
            hasMoves = true;
            UpdateMovesText(moves);
        }

        public void SetWalletBalance(int balance)
        {
            if (coinCountText == null)
                return;

            cachedBalance = balance;
            hasBalance = true;

            if (localization == null || !localization.IsReady)
            {
                sb.Clear();
                sb.Append("x ");
                sb.Append(balance);
                coinCountText.text = sb.ToString();
                return;
            }

            coinCountText.text = localization.Get(LocalizationKeys.CommonCoinBalance, balance);
        }

        public void SetLevelIndex(int levelIndex)
        {
            cachedLevelIndex = levelIndex;
            hasLevelIndex = true;
            UpdatePuzzleIndexText(levelIndex);
        }

        public void InitializeVictoryConditions(LevelObjectives objectives, int moves)
        {
            foreach (var existing in victoryConditionsContainer.GetComponentsInChildren<VictoryConditionUI>())
            {
                Destroy(existing.gameObject);
            }
            this.victoryConditions.Clear();

            UpdateMovesText(moves);

            foreach (var goal in objectives.ColorGoals)
            {
                CreateColorMatchCondition(goal.TileColor, goal.TileCount);
            }

            if (objectives.DestroyablesRemaining > 0)
            {
                CreateDestroyableTileCondition(objectives.DestroyablesRemaining);
            }
        }

        public void UpdateVictoryConditions(LevelObjectives objectives, int movesRemaining)
        {
            UpdateMovesText(movesRemaining);
            foreach (var ui in victoryConditionsContainer.GetComponentsInChildren<VictoryConditionUI>())
            {
                if (ui.ConditionType == ConditionType.ColorMatch)
                {
                    foreach (var condition in objectives.ColorGoals)
                    {
                        if (ui.TileType == condition.TileColor)
                        {
                            ui.UpdateUI(condition.TileCount);
                            break;
                        }
                    }
                }
                else if (ui.ConditionType == ConditionType.DestroyableTiles)
                {
                    ui.UpdateUI(objectives.DestroyablesRemaining);
                }
            }
        }

        public void HideVictoryConditions()
        {
            HideAllVictoryConditions();
            if (movesText != null)
                movesText.gameObject.SetActive(false);
        }

        public void ShowVictoryConditions()
        {
            if (movesText != null)
                movesText.gameObject.SetActive(true);

            foreach (var item in victoryConditions)
            {
                if (item != null)
                    item.gameObject.SetActive(true);
            }
        }

        public void SetGameAreaVisible(bool isVisible)
        {
            if (gameAreaRoot != null)
                gameAreaRoot.SetActive(isVisible);
        }

        private void OnLocaleChanged()
        {
            if (hasMoves)
                UpdateMovesText(cachedMoves);
            if (hasBalance)
                SetWalletBalance(cachedBalance);
            if (hasLevelIndex)
                UpdatePuzzleIndexText(cachedLevelIndex);
        }

        private void UpdatePuzzleIndexText(int levelIndex)
        {
            if (localization == null || !localization.IsReady)
            {
                sb.Clear();
                sb.Append("Puzzle #");
                sb.Append(levelIndex);
                currentLevelText.text = sb.ToString();
                return;
            }

            currentLevelText.text = localization.Get(LocalizationKeys.HudPuzzleIndex, levelIndex);
        }

        private void UpdateMovesText(int moves)
        {
            cachedMoves = moves;
            hasMoves = true;

            if (localization == null || !localization.IsReady)
            {
                sb.Clear();
                sb.Append("Moves: ");
                sb.Append(moves);
                movesText.text = sb.ToString();
                return;
            }

            movesText.text = localization.Get(LocalizationKeys.HudMoves, moves);
        }

        private void HideAllVictoryConditions()
        {
            foreach (var item in victoryConditions)
            {
                item.gameObject.SetActive(false);
            }
        }

        private void CreateColorMatchCondition(TileType tileColor, int tileCount)
        {
            var victoryCondition = Instantiate(victoryConditionPrefab, victoryConditionsContainer);
            victoryCondition.Init(
                tileCount,
                tileIconCollection.GetIcon(tileColor, TilePower.None, TileState.Normal),
                tileColor,
                ConditionType.ColorMatch);
            victoryConditions.Add(victoryCondition);
        }

        private void CreateDestroyableTileCondition(int destroyableTileCount)
        {
            var victoryCondition = Instantiate(victoryConditionPrefab, victoryConditionsContainer);
            victoryCondition.Init(
                destroyableTileCount,
                tileIconCollection.GetIcon(TileType.Red, TilePower.None, TileState.Destroyable),
                TileType.Red,
                ConditionType.DestroyableTiles);
            victoryConditions.Add(victoryCondition);
        }
    }
}
