using UnityEngine;
using UnityEngine.SceneManagement;

namespace FrogGame
{
    /// <summary>Starts every system in order and handles application pause and quit. Contains no game rules.</summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private GameConfig config;
        [SerializeField] private GameDatabase database;

        [Header("Systems")]
        [SerializeField] private GameEvents events;
        [SerializeField] private EconomyManager economy;
        [SerializeField] private UpgradeManager upgrades;
        [SerializeField] private MainFrogUpgrades heroLevels;
        [SerializeField] private RewardManager rewards;
        [SerializeField] private ProgressionManager progression;
        [SerializeField] private ShopManager shop;
        [SerializeField] private OfflineProgressionManager offline;
        [SerializeField] private SaveManager saves;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private TutorialManager tutorial;

        [Header("World")]
        [SerializeField] private PondView pond;
        [SerializeField] private BugSpawner bugs;
        [SerializeField] private GiantBugManager giants;
        [SerializeField] private SwarmManager swarm;
        [SerializeField] private FrogManager frogs;
        [SerializeField] private MainFrog mainFrog;
        [SerializeField] private VfxManager vfx;
        [SerializeField] private CombatEffects effects;
        [SerializeField] private HeroPowers powers;
        [SerializeField] private HypeManager hype;
        [SerializeField] private StageCelebration celebration;
        [SerializeField] private UpgradeFeedback upgradeFeedback;
        [SerializeField] private TapInput input;

        [Header("UI")]
        [SerializeField] private UIManager ui;

        private long pausedAt;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            pond.Initialize();
            economy.Initialize(config, database, events);
            upgrades.Initialize(config, database, events, economy, progression);
            progression.Initialize(config, events);
            rewards.Initialize(config, database, events, economy, upgrades);
            heroLevels.Initialize(events, economy, progression);
            bugs.Initialize(config, database, events, upgrades, heroLevels, progression, pond, swarm);
            effects.Initialize(bugs, pond, upgrades);
            frogs.Initialize(config, database, events, upgrades, bugs, pond, effects);
            mainFrog.Initialize(bugs, pond, upgrades, heroLevels, effects, events, config.balance);
            bugs.SetPrey(frogs, mainFrog);
            powers.Initialize(config.balance, progression, events, bugs, frogs, mainFrog, upgrades, effects, pond);
            swarm.Initialize(config.balance, progression, events, frogs);
            giants.Initialize(config.balance, events, bugs, progression, pond, mainFrog);
            shop.Initialize(config, events, economy, progression, frogs);
            offline.Initialize(config, database, events, economy, upgrades, rewards, progression, frogs, bugs);
            vfx.Initialize(events, pond);
            hype.Initialize(config.balance, events, frogs, vfx);
            celebration.Initialize(events, progression, bugs, mainFrog, effects, vfx, pond);
            upgradeFeedback.Initialize(events, vfx, frogs, mainFrog, heroLevels, effects, pond);
            audioManager.Initialize(events);
            input.Initialize(pond, bugs, frogs, mainFrog, events);
            tutorial.Initialize(database, events, progression, shop, upgrades, frogs, giants, powers, hype);
            // Restored in this order: frogs need the upgrades to be loaded first.
            saves.Initialize(config, events, economy, upgrades, heroLevels, progression, rewards, frogs, mainFrog, offline, giants, tutorial);
        }

        private void Start()
        {
            SaveData save = saves.LoadAll();
            ui.Initialize(new UIContext
            {
                Database = database, Events = events, Economy = economy, Upgrades = upgrades, HeroLevels = heroLevels, Rewards = rewards,
                Progression = progression, Shop = shop, Frogs = frogs, Bugs = bugs, Offline = offline, Audio = audioManager, Pond = pond,
                Tutorial = tutorial, Giants = giants, Swarm = swarm, Powers = powers, Hype = hype, Input = input, Celebration = celebration,
                ResetProgress = ResetProgress
            });
            if (save != null) offline.ProcessAbsence(SaveManager.UnixNow - save.lastPlayedUnixSeconds);
        }

        private void Update()
        {
            progression.Tick(Time.deltaTime);
            swarm.Tick(Time.deltaTime);
            powers.Tick(Time.deltaTime);
            hype.Tick(Time.deltaTime);
            bugs.Tick(Time.deltaTime);
            giants.Tick(Time.deltaTime);
        }

        private void ResetProgress()
        {
            saves.DeleteAndStop();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                saves.SaveNow();
                pausedAt = SaveManager.UnixNow;
            }
            else if (pausedAt > 0)
            {
                // Mobile systems freeze the game in the background, so this counts as offline time.
                offline.ProcessAbsence(SaveManager.UnixNow - pausedAt);
                pausedAt = 0;
            }
        }

        private void OnApplicationQuit() => saves.SaveNow();
    }
}
