using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrogGame
{
    /// <summary>Calculates what the frogs earned while the game was closed. Pure maths, no simulation.</summary>
    public class OfflineProgressionManager : MonoBehaviour, ISaveable
    {
        private GameConfig config;
        private GameDatabase database;
        private GameEvents events;
        private EconomyManager economy;
        private UpgradeManager upgrades;
        private RewardManager rewards;
        private ProgressionManager progression;
        private FrogManager frogs;
        private BugSpawner spawner;

        /// <summary>Earnings waiting to be collected. Saved, so quitting before collecting loses nothing.</summary>
        public double PendingCoins { get; private set; }

        public void Initialize(GameConfig gameConfig, GameDatabase gameDatabase, GameEvents gameEvents, EconomyManager economyManager,
            UpgradeManager upgradeManager, RewardManager rewardManager, ProgressionManager progressionManager,
            FrogManager frogManager, BugSpawner bugSpawner)
        {
            config = gameConfig;
            database = gameDatabase;
            events = gameEvents;
            economy = economyManager;
            upgrades = upgradeManager;
            rewards = rewardManager;
            progression = progressionManager;
            frogs = frogManager;
            spawner = bugSpawner;
        }

        public void ProcessAbsence(double secondsAway)
        {
            double counted = 0;
            int lost = 0;
            // A clock moved backwards gives a negative duration and earns nothing.
            if (secondsAway >= config.minimumOfflineSeconds)
            {
                counted = Math.Min(secondsAway, config.maximumOfflineHours * 3600.0);
                double share = Math.Min(1, upgrades.GetStat(StatType.OfflineIncome, config.offlineEarningPercentage));
                PendingCoins += Math.Floor(CalculateEarnings(counted) * share);
                lost = AgeFrogs(counted);
            }
            if (PendingCoins >= 1)
                events.RaiseOfflineEarnings(new OfflineReport
                    { coins = PendingCoins, secondsAway = Math.Max(0, secondsAway), secondsCounted = counted, frogsLost = lost });
        }

        public void CollectPending()
        {
            double coins = PendingCoins;
            PendingCoins = 0;
            economy.Add(economy.CoinCurrency, coins, false);
        }

        /// <summary>Estimated coins per second from the current frogs alone.</summary>
        public double EstimateProductionRate() => EstimateRate(frogs.LivingFrogs);

        /// <summary>Income over a period, dropping each frog from the moment it would die.</summary>
        private double CalculateEarnings(double seconds)
        {
            if (config.offlineAgingRate <= 0) return EstimateRate(frogs.LivingFrogs) * seconds;

            var working = new List<FrogController>(frogs.LivingFrogs);
            working.Sort((a, b) => a.RemainingLifespan.CompareTo(b.RemainingLifespan));
            double total = 0, elapsed = 0;
            while (working.Count > 0 && elapsed < seconds)
            {
                double until = Math.Min(seconds, working[0].RemainingLifespan / config.offlineAgingRate);
                total += EstimateRate(working) * Math.Max(0, until - elapsed);
                elapsed = Math.Max(elapsed, until);
                working.RemoveAt(0);
            }
            return total;
        }

        private int AgeFrogs(double seconds)
        {
            if (config.offlineAgingRate <= 0) return 0;
            int lost = 0;
            foreach (FrogController frog in new List<FrogController>(frogs.LivingFrogs))
            {
                frog.LoseLifespan((float)(seconds * config.offlineAgingRate));
                if (!frog.IsAlive) lost++;
            }
            return lost;
        }

        /// <summary>
        /// Every frog's average time per kill gives its kill rate. Together the frogs cannot eat
        /// more bugs than appear, so the total is capped by the spawn rate.
        /// </summary>
        private double EstimateRate(IReadOnlyList<FrogController> working)
        {
            int stage = progression.Stage;
            double totalWeight = 0;
            foreach (BugData bug in database.bugs) totalWeight += SpawnTable.GetWeight(bug, stage);
            if (totalWeight <= 0) return 0;

            double killsPerSecond = 0, coinsPerSecond = 0;
            foreach (FrogController frog in working)
            {
                double secondsPerKill = 0, coinsPerKill = 0;
                foreach (BugData bug in database.bugs)
                {
                    double chance = SpawnTable.GetWeight(bug, stage) / totalWeight;
                    if (chance <= 0) continue;
                    double damage = frog.Damage * BugController.GetArmorFactor(bug);
                    double hits = damage > 0 ? Math.Ceiling(bug.health * progression.HealthMultiplier / damage) : 1e9;
                    secondsPerKill += chance * hits * frog.AverageAttackCycle;
                    coinsPerKill += chance * rewards.GetBugCoins(bug, progression.RewardMultiplier, frog.Data);
                }
                double rate = 1 / Math.Max(secondsPerKill, 1e-6);
                killsPerSecond += rate;
                coinsPerSecond += rate * coinsPerKill;
            }

            if (killsPerSecond <= 0) return 0;
            double bugsPerSecond = 1 / spawner.CurrentInterval;
            return coinsPerSecond * Math.Min(1, bugsPerSecond / killsPerSecond);
        }

        public void CaptureState(SaveData save) => save.pendingOfflineCoins = PendingCoins;
        public void RestoreState(SaveData save) => PendingCoins = save.pendingOfflineCoins;
    }
}
