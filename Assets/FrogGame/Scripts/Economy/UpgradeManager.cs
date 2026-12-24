using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrogGame
{
    /// <summary>Holds upgrade levels, sells upgrades and applies them to gameplay values.</summary>
    public class UpgradeManager : MonoBehaviour, ISaveable
    {
        private readonly Dictionary<UpgradeData, int> levels = new Dictionary<UpgradeData, int>();
        private readonly HashSet<UpgradePerk> perks = new HashSet<UpgradePerk>();
        private GameConfig config;
        private GameDatabase database;
        private GameEvents events;
        private EconomyManager economy;
        private ProgressionManager progression;

        public void Initialize(GameConfig gameConfig, GameDatabase gameDatabase, GameEvents gameEvents, EconomyManager economyManager,
            ProgressionManager progressionManager)
        {
            config = gameConfig;
            database = gameDatabase;
            events = gameEvents;
            economy = economyManager;
            progression = progressionManager;
        }

        public int GetLevel(UpgradeData upgrade) =>
            upgrade != null && levels.TryGetValue(upgrade, out int level) ? level : 0;

        /// <summary>Price of the next levels together.</summary>
        public double GetCost(UpgradeData upgrade, int count = 1)
        {
            int level = GetLevel(upgrade);
            double cost = 0;
            for (int i = 0; i < count; i++) cost += GetLevelCost(upgrade, level + i);
            return cost;
        }

        private double GetLevelCost(UpgradeData upgrade, int level) =>
            Math.Ceiling(upgrade.GetCost(level) * config.economy.upgradeCostMultiplier);

        /// <summary>Levels a purchase of this size would really give. An amount of 0 means as many as can be paid for, at least 1.</summary>
        public int GetBulkLevels(UpgradeData upgrade, int amount)
        {
            int left = GetLevelsLeft(upgrade);
            if (amount > 0) return Math.Min(amount, left);

            const int limit = 1000;
            int level = GetLevel(upgrade), count = 0;
            double cost = 0;
            while (count < Math.Min(left, limit))
            {
                cost += GetLevelCost(upgrade, level + count);
                if (!economy.CanAfford(upgrade.costCurrency, cost)) break;
                count++;
            }
            return Math.Max(count, Math.Min(1, left));
        }

        private int GetLevelsLeft(UpgradeData upgrade)
        {
            if (IsMaxed(upgrade)) return 0;
            int left = upgrade.maximumLevel > 0 ? upgrade.maximumLevel - GetLevel(upgrade) : int.MaxValue;
            if (upgrade.stat != StatType.FrogSlots) return left;
            // Never sell more frog spots than fit on the dock.
            int slots = config.maximumFrogSlots - UnlockedSlots;
            return upgrade.operation == StatOperation.AddFlat && upgrade.effectPerLevel > 0
                ? Math.Min(left, (int)Math.Ceiling(slots / upgrade.effectPerLevel)) : 1;
        }

        public bool IsMaxed(UpgradeData upgrade)
        {
            if (upgrade.maximumLevel > 0 && GetLevel(upgrade) >= upgrade.maximumLevel) return true;
            return upgrade.stat == StatType.FrogSlots && UnlockedSlots >= config.maximumFrogSlots;
        }

        public bool IsUnlocked(UpgradeData upgrade) => progression.HighestStage >= upgrade.unlockStage;

        public bool CanPurchase(UpgradeData upgrade) =>
            IsUnlocked(upgrade) && !IsMaxed(upgrade) && economy.CanAfford(upgrade.costCurrency, GetCost(upgrade));

        public bool TryPurchase(UpgradeData upgrade, int count = 1)
        {
            if (upgrade == null || !IsUnlocked(upgrade) || count < 1 || count > GetLevelsLeft(upgrade)) return false;
            if (!economy.TrySpend(upgrade.costCurrency, GetCost(upgrade, count))) return false;
            int level = GetLevel(upgrade) + count;
            levels[upgrade] = level;
            RefreshPerks();
            events.RaiseUpgradePurchased(upgrade, level);
            foreach (UpgradeMilestone milestone in upgrade.milestones)
                if (milestone.level <= level && milestone.level > level - count) events.RaisePerkUnlocked(upgrade, milestone);
            return true;
        }

        public bool HasPerk(UpgradePerk perk) => perks.Contains(perk);

        private void RefreshPerks()
        {
            perks.Clear();
            foreach (KeyValuePair<UpgradeData, int> pair in levels)
                foreach (UpgradeMilestone milestone in pair.Key.milestones)
                    if (pair.Value >= milestone.level) perks.Add(milestone.perk);
        }

        public int UnlockedSlots => (int)Math.Max(1,
            Math.Min(config.maximumFrogSlots, GetStat(StatType.FrogSlots, config.startingFrogSlots)));

        /// <summary>Applies every upgrade of a stat: (base + flat) x (1 + percent) x multipliers.</summary>
        public double GetStat(StatType stat, double baseValue)
        {
            double flat = 0, percent = 0, multiplier = 1;
            foreach (KeyValuePair<UpgradeData, int> pair in levels)
            {
                if (pair.Key.stat != stat || pair.Value <= 0) continue;
                double effect = pair.Key.GetEffect(pair.Value);
                switch (pair.Key.operation)
                {
                    case StatOperation.AddFlat: flat += effect; break;
                    case StatOperation.AddPercent: percent += effect; break;
                    default: multiplier *= effect; break;
                }
            }
            return (baseValue + flat) * (1 + percent) * multiplier;
        }

        public void CaptureState(SaveData save)
        {
            foreach (KeyValuePair<UpgradeData, int> pair in levels)
                save.upgrades.Add(new SaveData.Level { id = pair.Key.Id, level = pair.Value });
            save.unlockedFrogSlots = UnlockedSlots;
        }

        public void RestoreState(SaveData save)
        {
            levels.Clear();
            foreach (SaveData.Level saved in save.upgrades)
            {
                UpgradeData upgrade = database.FindUpgrade(saved.id);
                if (upgrade != null) levels[upgrade] = saved.level;
            }
            RefreshPerks();
        }
    }
}
