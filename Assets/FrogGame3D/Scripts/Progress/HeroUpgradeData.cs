using System;
using System.Globalization;
using FrogGame;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>
    /// A permanent upgrade of the main frog. Works like the upgrades of the 2D game: every level costs a fixed factor more than
    /// the one before and adds the same amount.
    /// </summary>
    [CreateAssetMenu(menuName = "Frogged Up 3D/Progress/Hero Upgrade", fileName = "New Hero Upgrade")]
    public class HeroUpgradeData : GameDataAsset
    {
        [Header("Presentation")]
        public Sprite icon;
        public Color color = Color.white;

        [Header("Effect")]
        public RunStat stat;
        [Tooltip("Added at every level. 0.08 = 8%, except for health, which is whole points.")]
        [Min(0)] public float amountPerLevel = 0.05f;
        [Min(1)] public int maximumLevel = 10;

        [Header("Cost in coins")]
        [Tooltip("The player level at which it can first be bought.")]
        [Min(1)] public int requiredLevel = 1;
        [Min(1)] public int baseCost = 100;
        [Tooltip("Cost of each level = base cost x this ^ current level.")]
        [Min(1)] public float costGrowth = 1.3f;

        /// <summary>Price of the level after this one, rounded to a number that is easy to read.</summary>
        /// <param name="factor">From the Master Balance.</param>
        public int GetCost(int level, float factor) => (int)(Math.Ceiling(baseCost * Math.Pow(costGrowth, level) * factor / 5) * 5);
        public float GetBonus(int level) => amountPerLevel * level;

        /// <summary>The value the player sees at a level, including what the frog has without upgrades.</summary>
        public string Format(HeroData hero, int level)
        {
            float bonus = GetBonus(level);
            switch (stat)
            {
                case RunStat.SwordDamage: return Number(hero.swordDamage * (1 + bonus), "0.0");
                case RunStat.MaximumHealth: return Number(hero.maximumHealth + bonus, "0");
                case RunStat.AttackSpeed: return Number((1 + bonus) / hero.swordInterval, "0.00") + "/s";
                case RunStat.MoveSpeed: return Number(hero.moveSpeed * (1 + bonus), "0.0#");
                case RunStat.CriticalChance: return Number((hero.criticalChance + bonus) * 100, "0") + "%";
                default: return "+" + Number(bonus * 100, "0") + "%";
            }
        }

        private static string Number(float value, string format) => value.ToString(format, CultureInfo.InvariantCulture);
    }
}
