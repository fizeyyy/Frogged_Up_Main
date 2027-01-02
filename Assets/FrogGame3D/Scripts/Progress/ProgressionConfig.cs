using System;
using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>A title for the main frog. Reached by buying enough upgrades of any kind.</summary>
    [Serializable]
    public class HeroRank
    {
        public string title;
        [Tooltip("Upgrade levels bought in total.")]
        [Min(0)] public int upgrades;
        [Tooltip("The model of the frog from this rank on.")]
        public HeroLook look;
        [Tooltip("Paid once, when the rank is reached.")]
        [Min(0)] public int diamonds;
    }

    /// <summary>What one day pays.</summary>
    [Serializable]
    public class DailyReward
    {
        [Min(0)] public int coins;
        [Min(0)] public int diamonds;
    }

    /// <summary>Everything about permanent progress: what can be owned, and how players earn levels, coins and diamonds.</summary>
    [CreateAssetMenu(menuName = "Frogged Up 3D/Progress/Progression Config", fileName = "Progression")]
    public class ProgressionConfig : ScriptableObject
    {
        [Header("Content (in the order it is shown)")]
        [Tooltip("Helper frogs and abilities.")]
        public List<UnlockData> unlocks = new List<UnlockData>();
        public List<HeroUpgradeData> upgrades = new List<HeroUpgradeData>();
        public List<HeroRank> ranks = new List<HeroRank>();
        public List<CosmeticData> cosmetics = new List<CosmeticData>();
        public List<OfferData> offers = new List<OfferData>();
        [Tooltip("One entry for every day. After the last one it starts again. The window in the menu has 7 places.")]
        public List<DailyReward> dailyRewards = new List<DailyReward>();
        [Tooltip("Values without upgrades, for the upgrade screen.")]
        public HeroData hero;
        public Sprite coinIcon;
        public Sprite diamondIcon;

        [Tooltip("The first battles of a new player. Empty = new players start with the normal game.")]
        public OnboardingConfig onboarding;

        [Tooltip("The dials for the whole game. Its inspector shows everything on one page.")]
        public PondBalance balance;

        [Tooltip("Empty = the game has no ads.")]
        public AdConfig ads;

        [Header("Loadout")]
        [Tooltip("One entry for every slot: the player level that opens it.")]
        public int[] frogSlots = { 1, 1, 1, 9 };
        public int[] abilitySlots = { 1, 1, 12 };

        [Header("Player level")]
        [Tooltip("Experience for level 2.")]
        [Min(1)] public int firstLevel = 60;
        [Tooltip("Every further level needs this much more than the one before.")]
        [Min(0)] public int levelGrowth = 40;
        [Min(1)] public int maximumLevel = 50;
        [Tooltip("Coins for reaching a level = this + the next value x the level.")]
        [Min(0)] public int levelCoins = 100;
        [Min(0)] public int levelCoinsGrowth = 25;
        [Min(0)] public int levelDiamonds = 10;
        [Tooltip("Paid instead at every fifth level.")]
        [Min(0)] public int fifthLevelDiamonds = 30;

        [Header("Experience for a run")]
        [Min(0)] public float experiencePerKill = 0.2f;
        [Tooltip("For taking all of the boss's health. Paid in part when the run is lost.")]
        [Min(0)] public int bossExperience = 60;
        [Min(0)] public int winExperience = 100;

        [Header("Diamonds for a win")]
        [Min(0)] public int firstWinDiamonds = 25;
        [Tooltip("For beating a boss that was beaten before.")]
        [Min(0)] public int repeatWinDiamonds = 6;

        [Header("Saves from before player levels")]
        [Tooltip("For every boss that was already beaten, on top of the diamonds of a first win.")]
        [Min(0)] public int oldWinExperience = 220;
        [Min(0)] public int oldWinCoins = 300;

        /// <summary>Experience from this level to the next one.</summary>
        public int GetNeeded(int level) => firstLevel + levelGrowth * (level - 1);

        /// <summary>All experience it takes to reach a level.</summary>
        public int GetTotalExperience(int level)
        {
            int total = 0;
            for (int i = 1; i < Mathf.Min(level, maximumLevel); i++) total += GetNeeded(i);
            return total;
        }

        public int GetLevelCoins(int level) => levelCoins + levelCoinsGrowth * level;
        public int GetLevelDiamonds(int level) => level % 5 == 0 ? fifthLevelDiamonds : levelDiamonds;

        public Sprite GetIcon(Currency currency) => currency == Currency.Coins ? coinIcon : diamondIcon;
    }
}
