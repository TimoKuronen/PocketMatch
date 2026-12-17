using System;

namespace PocketMatch.Economy
{
    public interface IEconomyService
    {
        int Balance { get; }

        bool CanAfford(int amount);
        bool TrySpendCoins(int amount, string reason, out int newBalance);
        void AddCoins(int amount, string source);
        void SetBalance(int balance);

        event Action<int> BalanceChanged;
        event Action<CoinsSpentEventArgs> CoinsSpent;
    }

    public class CoinsSpentEventArgs : EventArgs
    {
        public int Amount { get; }
        public string Reason { get; }

        public CoinsSpentEventArgs(int amount, string reason)
        {
            Amount = amount;
            Reason = reason;
        }
    }
}
