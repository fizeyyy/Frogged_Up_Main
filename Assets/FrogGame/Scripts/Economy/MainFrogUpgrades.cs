using System;
using UnityEngine;

namespace FrogGame
{
    /// <summary>Holds the main frog's level and sells the next one.</summary>
    public class MainFrogUpgrades : MonoBehaviour, ISaveable
    {
        [SerializeField] private MainFrogLevels data;

        private GameEvents events;
        private EconomyManager economy;
        private ProgressionManager progression;

        /// <summary>The current level, starting at 1.</summary>
        public int Level { get; private set; } = 1;
        public int MaximumLevel => data.levels.Count;
        public bool IsMaxed => Level >= MaximumLevel;
        public MainFrogLevel Current => data.levels[Level - 1];
        /// <summary>The level for sale, or null at the maximum.</summary>
        public MainFrogLevel Next => IsMaxed ? null : data.levels[Level];
        public CurrencyData Currency => economy.OrCoins(data.costCurrency);
        public bool IsNextUnlocked => !IsMaxed && progression.HighestStage >= Next.unlockStage;
        public bool CanUpgrade => IsNextUnlocked && economy.CanAfford(Currency, Next.cost);

        public void Initialize(GameEvents gameEvents, EconomyManager economyManager, ProgressionManager progressionManager)
        {
            events = gameEvents;
            economy = economyManager;
            progression = progressionManager;
        }

        public bool TryUpgrade()
        {
            if (!CanUpgrade || !economy.TrySpend(Currency, Next.cost)) return false;
            Level++;
            events.RaiseMainFrogUpgraded(Level);
            return true;
        }

        /// <summary>The level that becomes available in a stage, or 0.</summary>
        public int GetLevelUnlockedAt(int stage)
        {
            for (int i = 1; i < data.levels.Count; i++)
                if (data.levels[i].unlockStage == stage) return i + 1;
            return 0;
        }

        public MainFrogLevel GetLevel(int level) => data.levels[level - 1];

        public void CaptureState(SaveData save) => save.mainFrogLevel = Level;
        // Saves from before this existed hold 0.
        public void RestoreState(SaveData save) => Level = Math.Max(1, Math.Min(MaximumLevel, save.mainFrogLevel));
    }
}
