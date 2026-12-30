using System;
using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>How far a new player has come. The save file stores the number, so the order must not change.</summary>
    public enum OnboardingStep
    {
        /// <summary>Starts without showing the menu and teaches the controls.</summary>
        FirstBattle,
        /// <summary>The menu only allows Battle, which starts the second easy boss.</summary>
        SecondBattle,
        /// <summary>The menu leads to a new frog or ability until it is bought.</summary>
        BuyUnlock,
        /// <summary>The menu leads to a new outfit until it is bought.</summary>
        Customize,
        /// <summary>The menu only allows Battle, which starts the normal game.</summary>
        FinalBattle,
        Done
    }

    /// <summary>What the first battle teaches. Saved one by one, so nothing is explained twice.</summary>
    [Flags]
    public enum BattleLesson { None = 0, Move = 1, LevelUp = 2, SupportFrog = 4, Special = 8, GodSlash = 16 }

    /// <summary>The cards of one level-up. Missing ones are dealt as usual.</summary>
    [Serializable]
    public class PlannedOffer
    {
        [Tooltip("The hero level that is reached. The first level-up reaches 2.")]
        [Min(2)] public int heroLevel = 2;
        public List<RunCard> cards = new List<RunCard>();
    }

    /// <summary>An easy battle with its own boss, bugs, time limit and reward. The levels of the normal game are not affected.</summary>
    [Serializable]
    public class OnboardingBattle
    {
        public EnemyData boss;
        public SpawnConfig spawns;
        [Tooltip("Explains the controls. The boss waits until the hero has its frog and its special attack.")]
        public bool teaches;

        [Header("Strength")]
        [Min(0.1f)] public float bugHealth = 1;
        [Min(0)] public float bugDamage = 0.25f;
        [Tooltip("The hero never falls below this share of its health. 0 = can lose.")]
        [Range(0, 1)] public float heroFloor;

        [Header("Time limit in seconds of fighting")]
        [Tooltip("From here on the boss tires, however well the player fights.")]
        [Min(1)] public float tiresAfter = 75;
        [Tooltip("The boss falls at the latest now.")]
        [Min(2)] public float maximumSeconds = 100;

        [Header("God Slash")]
        [Tooltip("Points for the first use. A kill is worth 1.")]
        [Min(1)] public float godSlashCost = 30;
        [Tooltip("Share of the boss's full health.")]
        [Range(0, 1)] public float godSlashDamage = 0.3f;

        [Header("Level-ups")]
        public List<PlannedOffer> offers = new List<PlannedOffer>();

        [Header("Reward for the win, on top of collected coins")]
        [Min(0)] public int coins;
        [Min(0)] public int diamonds;
        [Min(0)] public int experience;
        [Tooltip("Gives more experience if needed to reach this player level.")]
        [Min(1)] public int playerLevel = 2;
    }

    /// <summary>The way of a new player into the game.</summary>
    [CreateAssetMenu(menuName = "Frogged Up 3D/Progress/Onboarding", fileName = "Onboarding")]
    public class OnboardingConfig : ScriptableObject
    {
        public OnboardingBattle firstBattle = new OnboardingBattle();
        public OnboardingBattle secondBattle = new OnboardingBattle();
        [Tooltip("Bought after the second battle. Its level and price must be reachable with the rewards above.")]
        public UnlockData unlock;
        [Tooltip("Bought afterwards.")]
        public CosmeticData cosmetic;
    }
}
