using System.Collections.Generic;
using UnityEngine;

namespace FrogGame
{
    /// <summary>Turns bug kills into rewards and runs temporary coin multipliers.</summary>
    public class RewardManager : MonoBehaviour, ISaveable
    {
        public class ActiveBuff
        {
            public RewardData reward;
            public float secondsLeft;
        }

        private readonly List<ActiveBuff> buffs = new List<ActiveBuff>();
        private GameConfig config;
        private GameDatabase database;
        private GameEvents events;
        private EconomyManager economy;
        private UpgradeManager upgrades;

        public IReadOnlyList<ActiveBuff> Buffs => buffs;

        public double BuffMultiplier
        {
            get
            {
                double result = 1;
                foreach (ActiveBuff buff in buffs) result *= buff.reward.coinMultiplier;
                return result;
            }
        }

        /// <summary>Multiplier on every coin reward, without temporary buffs.</summary>
        public double PermanentCoinMultiplier =>
            config.globalCoinMultiplier * upgrades.GetStat(StatType.CoinMultiplier, 1) * economy.CollectionCoinMultiplier;

        public void Initialize(GameConfig gameConfig, GameDatabase gameDatabase, GameEvents gameEvents,
            EconomyManager economyManager, UpgradeManager upgradeManager)
        {
            config = gameConfig;
            database = gameDatabase;
            events = gameEvents;
            economy = economyManager;
            upgrades = upgradeManager;
            events.OnBugKilled += HandleBugKilled;
        }

        /// <summary>Coins for killing a bug, without temporary buffs.</summary>
        public double GetBugCoins(BugData bug, double difficultyMultiplier, FrogData frog) =>
            upgrades.GetStat(StatType.BugReward, bug.baseCoinReward) * difficultyMultiplier
            * PermanentCoinMultiplier * (frog != null ? frog.coinRewardMultiplier : 1);

        private void HandleBugKilled(BugKillInfo info)
        {
            FrogData frogData = info.frog != null ? info.frog.Data : null;
            double coins = GetBugCoins(info.data, info.rewardMultiplier, frogData) * BuffMultiplier;
            if (info.frog != null) info.frog.RegisterKill(coins);
            if (coins > 0)
            {
                economy.Add(economy.CoinCurrency, coins);
                events.RaiseRewardReceived(new RewardResult
                    { currency = economy.CoinCurrency, amount = coins, position = info.position });
            }

            double coinScale = info.rewardMultiplier * PermanentCoinMultiplier * BuffMultiplier
                               * (frogData != null ? frogData.coinRewardMultiplier : 1);
            foreach (RewardEntry entry in info.data.rewards) RollEntry(entry, info.position, coinScale);

            if (frogData == null) return;
            foreach (FrogAbility ability in frogData.abilities)
                if (ability.type == FrogAbilityType.BonusReward) RollEntry(ability.bonusReward, info.position, coinScale);
        }

        private void RollEntry(RewardEntry entry, Vector3 position, double coinScale)
        {
            if (entry == null || entry.reward == null) return;
            double chance = upgrades.GetStat(StatType.SpecialRewardChance, entry.probability);
            if (Random.value < chance) Grant(entry.reward, entry.RollQuantity(), position, coinScale);
        }

        public void Grant(RewardData reward, double quantity, Vector3 position, double coinScale = 1)
        {
            if (reward == null || quantity <= 0) return;
            if (reward.kind == RewardKind.TemporaryCoinMultiplier)
            {
                AddBuff(reward, (float)quantity);
            }
            else
            {
                if (reward.currency == null)
                {
                    Debug.LogWarning($"Reward '{reward.name}' has no currency assigned.", reward);
                    return;
                }
                if (reward.affectedByCoinMultipliers) quantity *= coinScale;
                economy.Add(reward.currency, quantity);
            }

            events.RaiseRewardReceived(new RewardResult
                { reward = reward, currency = reward.currency, amount = quantity, position = position });
        }

        /// <summary>Receiving the same buff again refreshes it; different buffs multiply together.</summary>
        private void AddBuff(RewardData reward, float seconds)
        {
            ActiveBuff existing = buffs.Find(b => b.reward == reward);
            if (existing != null) existing.secondsLeft = Mathf.Max(existing.secondsLeft, seconds);
            else buffs.Add(new ActiveBuff { reward = reward, secondsLeft = seconds });
        }

        private void Update()
        {
            for (int i = buffs.Count - 1; i >= 0; i--)
            {
                buffs[i].secondsLeft -= Time.deltaTime;
                if (buffs[i].secondsLeft <= 0) buffs.RemoveAt(i);
            }
        }

        public void CaptureState(SaveData save)
        {
            foreach (ActiveBuff buff in buffs)
                save.buffs.Add(new SaveData.Buff { rewardId = buff.reward.Id, secondsLeft = buff.secondsLeft });
        }

        public void RestoreState(SaveData save)
        {
            buffs.Clear();
            foreach (SaveData.Buff saved in save.buffs)
            {
                RewardData reward = database.FindReward(saved.rewardId);
                if (reward != null) AddBuff(reward, saved.secondsLeft);
            }
        }
    }
}
