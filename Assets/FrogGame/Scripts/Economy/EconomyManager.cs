using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrogGame
{
    /// <summary>Owns every currency balance and measures coin income.</summary>
    public class EconomyManager : MonoBehaviour, ISaveable
    {
        private const double MaxAmount = 1e300;

        private readonly Dictionary<CurrencyData, double> balances = new Dictionary<CurrencyData, double>();
        private readonly List<SaveData.Amount> unknownBalances = new List<SaveData.Amount>();
        private GameConfig config;
        private GameDatabase database;
        private GameEvents events;

        private double[] incomeBuckets;
        private int bucketIndex;
        private int bucketsFilled;
        private float bucketTimer;

        public CurrencyData CoinCurrency => config.economy.coins;
        public double Coins => GetBalance(CoinCurrency);
        public double TotalCoinsEarned { get; private set; }
        public double CoinsPerSecond { get; private set; }

        /// <summary>Permanent multiplier from owned collectibles.</summary>
        public double CollectionCoinMultiplier
        {
            get
            {
                double bonus = 0;
                foreach (KeyValuePair<CurrencyData, double> pair in balances)
                    bonus += pair.Key.coinBonusPerUnit * pair.Value;
                return 1 + bonus;
            }
        }

        public void Initialize(GameConfig gameConfig, GameDatabase gameDatabase, GameEvents gameEvents)
        {
            config = gameConfig;
            database = gameDatabase;
            events = gameEvents;
            incomeBuckets = new double[Mathf.Max(2, config.economy.incomeWindowSeconds)];
        }

        /// <summary>A null currency means coins, here and in every other method.</summary>
        public CurrencyData OrCoins(CurrencyData currency) => currency != null ? currency : CoinCurrency;

        public double GetBalance(CurrencyData currency) =>
            balances.TryGetValue(OrCoins(currency), out double amount) ? amount : 0;

        public bool CanAfford(CurrencyData currency, double cost) => GetBalance(currency) >= cost;

        /// <param name="countAsIncome">False for one-off sums that should not affect coins per second.</param>
        public void Add(CurrencyData currency, double amount, bool countAsIncome = true)
        {
            if (!(amount > 0)) return;
            currency = OrCoins(currency);
            SetBalance(currency, GetBalance(currency) + amount, amount);
            if (currency != CoinCurrency) return;
            TotalCoinsEarned = Math.Min(MaxAmount, TotalCoinsEarned + amount);
            if (countAsIncome) incomeBuckets[bucketIndex] += amount;
        }

        public bool TrySpend(CurrencyData currency, double cost)
        {
            currency = OrCoins(currency);
            if (cost < 0 || !CanAfford(currency, cost)) return false;
            SetBalance(currency, GetBalance(currency) - cost, -cost);
            return true;
        }

        /// <summary>Removes up to the given amount.</summary>
        public void Lose(CurrencyData currency, double amount)
        {
            currency = OrCoins(currency);
            double loss = Math.Min(amount, GetBalance(currency));
            if (loss > 0) SetBalance(currency, GetBalance(currency) - loss, -loss);
        }

        private void SetBalance(CurrencyData currency, double value, double change)
        {
            value = Math.Min(MaxAmount, Math.Max(0, value));
            balances[currency] = value;
            events.RaiseCurrencyChanged(currency, value);
            if (currency == CoinCurrency) events.RaiseCoinsChanged(value, change);
        }

        private void Update()
        {
            if (incomeBuckets == null) return;
            bucketTimer += Time.deltaTime;
            if (bucketTimer < 1f) return;
            bucketTimer -= 1f;

            bucketsFilled = Mathf.Min(bucketsFilled + 1, incomeBuckets.Length);
            double sum = 0;
            foreach (double bucket in incomeBuckets) sum += bucket;
            CoinsPerSecond = sum / bucketsFilled;
            bucketIndex = (bucketIndex + 1) % incomeBuckets.Length;
            incomeBuckets[bucketIndex] = 0;
            events.RaiseIncomeChanged(CoinsPerSecond);
        }

        public void CaptureState(SaveData save)
        {
            foreach (KeyValuePair<CurrencyData, double> pair in balances)
                save.currencies.Add(new SaveData.Amount { id = pair.Key.Id, amount = pair.Value });
            save.currencies.AddRange(unknownBalances);
            save.totalCoinsEarned = TotalCoinsEarned;
        }

        public void RestoreState(SaveData save)
        {
            balances.Clear();
            unknownBalances.Clear();
            foreach (CurrencyData currency in database.currencies)
                if (currency != null) balances[currency] = currency.startingAmount;
            balances[CoinCurrency] = config.startingCoins;

            foreach (SaveData.Amount saved in save.currencies)
            {
                CurrencyData currency = database.FindCurrency(saved.id);
                if (currency != null) balances[currency] = saved.amount;
                else unknownBalances.Add(saved); // Keep it in case the asset comes back.
            }
            TotalCoinsEarned = save.totalCoinsEarned;
        }
    }
}
