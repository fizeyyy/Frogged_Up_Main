using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrogGame
{
    /// <summary>The gameplay values upgrades can change. Append new entries; never renumber.</summary>
    public enum StatType
    {
        ManualDamage = 0,
        CoinMultiplier = 1,
        FrogAttackSpeed = 2,
        FrogDamage = 3,
        FrogLifespan = 4,
        BugReward = 5,
        SpawnRate = 6,
        FrogSlots = 7,
        FrogRange = 8,
        OfflineIncome = 9,
        SpecialRewardChance = 10,
        HeroPower = 11,
        EnergyGain = 12
    }

    /// <summary>The dock tab an upgrade is sold in. Append new entries; never renumber.</summary>
    public enum UpgradeTab { Tapping = 0, Frogs = 1, Treasures = 2 }

    /// <summary>New abilities that upgrades unlock at certain levels. Append new entries; never renumber.</summary>
    public enum UpgradePerk
    {
        None = 0,
        [Tooltip("Swings also hit bugs next to the target.")] Cleave = 1,
        [Tooltip("Every swing sends out a flying slash.")] BladeWave = 2,
        [Tooltip("Some swings deal four times the damage.")] CriticalSwing = 3,
        [Tooltip("Every fourth attack of a frog deals triple damage.")] PowerLick = 4,
        [Tooltip("Frog hits push bugs back up.")] Knockback = 5,
        [Tooltip("Frogs sometimes attack again at once.")] DoubleLick = 6,
        [Tooltip("Flung frogs are not dizzy after landing.")] IronStomach = 7,
        [Tooltip("Each frog survives its first death.")] SecondWind = 8,
        [Tooltip("Every frog's hit jumps to one more bug.")] ChainAll = 9,
        [Tooltip("Some bugs arrive already turned to gold.")] GoldenSwarm = 10,
        [Tooltip("Fling combos pay twice as much extra.")] ComboCash = 11,
        [Tooltip("50% more energy.")] EnergyRush = 12,
        [Tooltip("Blade Storm lasts twice as long.")] LongStorm = 13
    }

    [Serializable]
    public class UpgradeMilestone
    {
        [Min(1)] public int level = 3;
        public UpgradePerk perk;
        public string title;
        [Tooltip("What it does, in a few words.")]
        public string text;
    }

    public enum StatOperation
    {
        [Tooltip("Adds effectPerLevel to the base value.")]
        AddFlat,
        [Tooltip("Adds effectPerLevel as a percentage. 0.1 = +10% per level.")]
        AddPercent,
        [Tooltip("Multiplies by effectPerLevel every level. 1.1 = x1.1, x1.21, ...")]
        Multiply
    }

    [CreateAssetMenu(menuName = "Game Data/Upgrade", fileName = "New Upgrade", order = 3)]
    public class UpgradeData : GameDataAsset
    {
        [Header("Presentation")]
        public Sprite icon;
        [Tooltip("The tab this upgrade is listed in.")]
        public UpgradeTab tab;
        [Tooltip("Lower numbers are listed first in the shop.")]
        public int sortOrder;

        [Header("Cost")]
        [Tooltip("The upgrade cannot be bought before this stage.")]
        [Min(1)] public int unlockStage = 1;
        [Tooltip("Currency spent. Empty = coins.")]
        public CurrencyData costCurrency;
        [Min(0)] public double baseCost = 50;
        [Tooltip("Cost of each level = base cost x this ^ current level.")]
        [Min(1)] public double costMultiplier = 1.5;

        [Header("Effect")]
        [Tooltip("Which gameplay value this upgrade changes.")]
        public StatType stat;
        public StatOperation operation = StatOperation.AddPercent;
        public double effectPerLevel = 0.1;
        [Tooltip("0 = unlimited. Frog slot upgrades are also limited by the maximum slots in GameConfig.")]
        [Min(0)] public int maximumLevel;

        [Header("New Abilities")]
        [Tooltip("Lowest level first.")]
        public List<UpgradeMilestone> milestones = new List<UpgradeMilestone>();

        /// <summary>The next ability this upgrade unlocks, or null.</summary>
        public UpgradeMilestone GetNextMilestone(int level)
        {
            foreach (UpgradeMilestone milestone in milestones)
                if (milestone.level > level) return milestone;
            return null;
        }

        public double GetCost(int level) => Math.Min(1e300, Math.Ceiling(baseCost * Math.Pow(costMultiplier, level)));

        /// <summary>Total effect at a level, in the units of the chosen operation.</summary>
        public double GetEffect(int level) =>
            operation == StatOperation.Multiply ? Math.Pow(effectPerLevel, level) : effectPerLevel * level;

        public string FormatEffect(int level) => Format(GetEffect(level));

        /// <summary>What buying more levels adds.</summary>
        public string FormatGain(int level, int levels) => Format(operation == StatOperation.Multiply
            ? Math.Pow(effectPerLevel, levels) : GetEffect(level + levels) - GetEffect(level));

        private string Format(double effect)
        {
            switch (operation)
            {
                case StatOperation.AddPercent: return "+" + NumberFormatter.Format(effect * 100) + "%";
                case StatOperation.Multiply: return "x" + NumberFormatter.Format(effect);
                default: return "+" + NumberFormatter.Format(effect);
            }
        }
    }
}
