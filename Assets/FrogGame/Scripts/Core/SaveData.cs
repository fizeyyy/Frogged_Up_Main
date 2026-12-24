using System;
using System.Collections.Generic;

namespace FrogGame
{
    /// <summary>Everything written to disk. Add new fields freely: missing ones keep their defaults in old saves.</summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public long lastPlayedUnixSeconds;
        public double pendingOfflineCoins;

        public List<Amount> currencies = new List<Amount>();
        public double totalCoinsEarned;

        public List<Level> upgrades = new List<Level>();
        public List<Frog> frogs = new List<Frog>();
        public int unlockedFrogSlots;
        public List<Buff> buffs = new List<Buff>();

        public double totalBugsEaten;
        public double bugsKilledByTaps;
        public double playTimeSeconds;
        public int highestStage;
        /// <summary>Bit per finished TutorialStep.</summary>
        public int tutorialSteps;
        public int giantsDefeated;
        /// <summary>Starts at 1. 0 in saves from before the main frog had levels.</summary>
        public int mainFrogLevel;
        /// <summary>Share of its health that the main frog has left. Saved, so that restarting the game does not heal it.</summary>
        public float mainFrogHealth;

        [Serializable] public class Amount { public string id; public double amount; }
        [Serializable] public class Level { public string id; public int level; }
        [Serializable] public class Buff { public string rewardId; public float secondsLeft; }

        [Serializable]
        public class Frog
        {
            public string id;
            public int slot;
            public float lifeFraction;
            public double bugsEaten;
            public double coinsEarned;
            // Stats at save time, for reference: live stats are recalculated from data and upgrades.
            public double damage;
            public float attackInterval;
            public float maximumLifespan;
        }
    }

    /// <summary>Implemented by systems that own part of the save.</summary>
    public interface ISaveable
    {
        void CaptureState(SaveData save);
        void RestoreState(SaveData save);
    }
}
