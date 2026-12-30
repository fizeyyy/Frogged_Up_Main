using System;
using System.Collections.Generic;

namespace FroggedUp
{
    /// <summary>Everything the 3D game writes to disk. Add new fields freely: missing ones keep their defaults in old saves.</summary>
    [Serializable]
    public class PondSave
    {
        public const int CurrentVersion = 2;

        /// <summary>0 for new games and for saves from before player levels. PlayerAccount brings them up to date.</summary>
        public int version;
        /// <summary>The boss to fight next, starting at 1.</summary>
        public int level = 1;
        /// <summary>The highest boss ever beaten. Later wins against it pay less.</summary>
        public int bossesBeaten;

        /// <summary>All experience ever earned. The player level follows from it.</summary>
        public int experience;
        public int coins;
        public int diamonds;

        /// <summary>IDs of bought frogs, abilities and cosmetics. Things owned from the beginning are not listed.</summary>
        public List<string> owned = new List<string>();
        public List<Upgrade> upgrades = new List<Upgrade>();

        /// <summary>IDs of the equipped helper frogs. The first one starts every run beside the hero.</summary>
        public List<string> frogs = new List<string>();
        public List<string> abilities = new List<string>();
        /// <summary>IDs of worn cosmetics, by CosmeticSlot.</summary>
        public List<string> outfit = new List<string>();

        /// <summary>Progress of a new player. Saves from before the onboarding skip it.</summary>
        public OnboardingStep onboarding;
        public BattleLesson lessons;

        /// <summary>Days since 1970 of the ads below.</summary>
        public int adDay;
        /// <summary>IDs of the offers taken for ads on that day, once for every ad.</summary>
        public List<string> adOffers = new List<string>();

        /// <summary>Days since 1970 of the first day in the week of daily rewards. 0 = nothing was collected yet.</summary>
        public int dailyStart;
        /// <summary>The collected days of that week, starting at 0.</summary>
        public List<int> dailyTaken = new List<int>();

        /// <summary>The store's IDs of the latest delivered payments, so none is delivered twice.</summary>
        public List<string> payments = new List<string>();

        /// <summary>Whether anything was ever earned or bought.</summary>
        public bool HasProgress => level > 1 || bossesBeaten > 0 || experience > 0 || coins > 0 || diamonds > 0 || owned.Count > 0 || upgrades.Count > 0;

        [Serializable]
        public class Upgrade
        {
            public string id;
            public int level;
        }
    }
}
