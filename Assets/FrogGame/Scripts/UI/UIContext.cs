using System;

namespace FrogGame
{
    /// <summary>The systems the UI reads from and sends requests to.</summary>
    public class UIContext
    {
        public GameDatabase Database;
        public GameEvents Events;
        public EconomyManager Economy;
        public UpgradeManager Upgrades;
        public MainFrogUpgrades HeroLevels;
        public RewardManager Rewards;
        public ProgressionManager Progression;
        public ShopManager Shop;
        public FrogManager Frogs;
        public BugSpawner Bugs;
        public OfflineProgressionManager Offline;
        public AudioManager Audio;
        public PondView Pond;
        public TutorialManager Tutorial;
        public GiantBugManager Giants;
        public SwarmManager Swarm;
        public HeroPowers Powers;
        public HypeManager Hype;
        public TapInput Input;
        public StageCelebration Celebration;
        /// <summary>Set by the UI manager.</summary>
        public StageBanner StageBanner;
        /// <summary>Set by the UI manager.</summary>
        public PowerBar PowerBar;
        /// <summary>Set by the UI manager.</summary>
        public HypeView HypeView;
        /// <summary>Set by the UI manager.</summary>
        public SwarmView Announcements;
        public Action ResetProgress;
    }
}
