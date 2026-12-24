using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrogGame
{
    /// <summary>One form of the main frog: its price, its strength and its look.</summary>
    [Serializable]
    public class MainFrogLevel
    {
        [Tooltip("Name of this form, shown to the player.")]
        public string title;
        [Tooltip("This level cannot be bought before this stage. Not used by the first level.")]
        [Min(1)] public int unlockStage = 1;
        [Tooltip("Price of reaching this level from the one before. Not used by the first level.")]
        [Min(0)] public double cost;
        [Tooltip("Tap damage compared with level 1, on top of all other upgrades.")]
        [Min(0)] public double damageMultiplier = 1;
        [Tooltip("The main frog's health compared with level 1, on top of all other upgrades.")]
        [Min(0.01f)] public float healthMultiplier = 1;
        public Sprite[] idleFrames;
        public Sprite[] attackFrames;

        public Sprite Icon => idleFrames != null && idleFrames.Length > 0 ? idleFrames[0] : null;
        public string FormatBonus() =>
            $"Damage x{NumberFormatter.Format(damageMultiplier)}, health x{NumberFormatter.Format(healthMultiplier)}";
    }

    /// <summary>Every level of the main frog, starting with level 1. The number of entries is the maximum level.</summary>
    [CreateAssetMenu(menuName = "Game Data/Config/Main Frog Levels", fileName = "MainFrogLevels", order = 25)]
    public class MainFrogLevels : ScriptableObject
    {
        [Tooltip("Currency spent. Empty = coins.")]
        public CurrencyData costCurrency;
        public List<MainFrogLevel> levels = new List<MainFrogLevel>();
    }
}
