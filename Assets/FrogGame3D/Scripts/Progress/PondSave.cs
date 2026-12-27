using System;
using System.Collections.Generic;

namespace FroggedUp
{
    /// <summary>Everything the 3D game writes to disk. Add new fields freely: missing ones keep their defaults in old saves.</summary>
    [Serializable]
    public class PondSave
    {
        public const int CurrentVersion = 1;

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

        /// <summary>Days since 1970 when the daily gift was last taken.</summary>
        public int giftDay;

        [Serializable]
        public class Upgrade
        {
            public string id;
            public int level;
        }
    }
}
