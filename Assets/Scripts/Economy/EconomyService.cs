using System;
using UnityEngine;
using VContainer;
using VContainer.Unity;
using PocketMatch.Game;
using PocketMatch.Save;

namespace PocketMatch.Economy
{
    public class EconomyService : IEconomyService, IStartable, IDisposable
    {
        private readonly ISaveService saveService;
        private readonly ILevelEvents levelEvents;

        public int Balance => saveService.PlayerData.coins;

        public event Action<int> BalanceChanged;
        public event Action<CoinsSpentEventArgs> CoinsSpent;

        public EconomyService(ISaveService saveService, ILevelEvents levelEvents)
        {
            this.levelEvents = levelEvents;
            this.saveService = saveService;
        }

        public void Start()
        {
            levelEvents.LevelCompleted += OnLevelCompleted;
            saveService.PlayerDataReplaced += OnPlayerDataReplaced;
        }

        private void OnPlayerDataReplaced()
        {
            BalanceChanged?.Invoke(Balance);
        }

        private void OnLevelCompleted(object sender, LevelCompletedEventArgs e)
        {
            if (e.TotalScore <= 0)
                return;

            AddCoins(e.TotalScore, "level_complete");
        }

        public bool CanAfford(int amount) => amount >= 0 && Balance >= amount;

        public bool TrySpendCoins(int amount, string reason, out int newBalance)
        {
            newBalance = Balance;

            if (amount <= 0)
            {
                Debug.LogWarning("[EconomyService] Spend amount must be positive.");
                return false;
            }

            if (!CanAfford(amount))
                return false;

            saveService.PlayerData.coins -= amount;
            newBalance = saveService.PlayerData.coins;
            saveService.Save();

            CoinsSpent?.Invoke(new CoinsSpentEventArgs(amount, reason));
            BalanceChanged?.Invoke(newBalance);
            return true;
        }

        public void AddCoins(int amount, string source)
        {
            if (amount <= 0)
                return;

            saveService.PlayerData.coins += amount;
            saveService.Save();
            BalanceChanged?.Invoke(saveService.PlayerData.coins);
        }

        public void SetBalance(int balance)
        {
            saveService.PlayerData.coins = Mathf.Max(0, balance);
            saveService.Save();
            BalanceChanged?.Invoke(saveService.PlayerData.coins);
        }

        public void Dispose()
        {
            levelEvents.LevelCompleted -= OnLevelCompleted;
            saveService.PlayerDataReplaced -= OnPlayerDataReplaced;
        }
    }
}
