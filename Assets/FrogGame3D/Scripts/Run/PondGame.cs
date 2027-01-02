using UnityEngine;

namespace FroggedUp
{
    /// <summary>Starts the systems of the 3D pond and updates them in a fixed order. Contains no game rules.</summary>
    [DefaultExecutionOrder(-100)]
    public class PondGame : MonoBehaviour
    {
        [Header("Progress")]
        [SerializeField] private ProgressionConfig progression;

        [Header("World")]
        [SerializeField] private Arena arena;
        [SerializeField] private FollowCamera followCamera;
        [SerializeField] private EnemySystem enemies;
        [SerializeField] private SpawnDirector spawner;

        [Header("Hero")]
        [SerializeField] private HeroInput input;
        [SerializeField] private PlayerMotor player;
        [SerializeField] private PlayerHealth health;
        [SerializeField] private SwordAttack sword;
        [SerializeField] private HeroView heroView;
        [SerializeField] private HeroOutfit outfit;

        [Header("Helpers")]
        [SerializeField] private ShotSystem shots;
        [SerializeField] private HelperSquad squad;
        [SerializeField] private PickupSystem pickups;

        [Header("Specials and swarm")]
        [SerializeField] private HeroSpecials specials;
        [SerializeField] private GodSlash godSlash;
        [SerializeField] private SwarmMemory swarm;
        [SerializeField] private SwarmBubbles bubbles;

        [Header("Run")]
        [SerializeField] private RunController run;
        [SerializeField] private BossDirector boss;
        [SerializeField] private ExperienceSystem experience;
        [SerializeField] private LevelUpController levelUps;
        [SerializeField] private CombatFeedback feedback;
        [SerializeField] private RunHud hud;
        [SerializeField] private RunEndPanel runEnd;
        [SerializeField] private RevivePanel revive;
        [SerializeField] private BossBar bossBar;
        [SerializeField] private RunBanner banner;
        [SerializeField] private SwarmChip swarmChip;
        [SerializeField] private SpecialsBar specialsBar;
        [SerializeField] private GodSlashButton godButton;
        [SerializeField] private KillStreak streak;
        [SerializeField] private FrogOffers frogOffers;
        [SerializeField] private DangerOverlay danger;
        [SerializeField] private SettingsPanel pause;

        [Header("New players")]
        [SerializeField] private BattleGuide guide;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            var account = new PlayerAccount(new PondProgress(), progression);
            OnboardingBattle battle = account.OnboardingBattle;
            AdService ads = AdService.Get(progression.ads);
            // On a phone the menu does this, because it may ask a question. The Editor can also start right here.
            if (Application.isEditor && account.Onboarding == OnboardingStep.Done) ads.Begin();
            ads.StartRun();
            var stats = new RunStats();
            health.Initialize(stats);
            player.Initialize(input, arena, stats);
            enemies.Initialize(arena, player, health);
            sword.Initialize(enemies, player, stats);
            PondBalance balance = progression.balance;
            spawner.Initialize(enemies, player, arena, battle == null ? balance.bugCount : 1, battle?.spawns);
            followCamera.Initialize(player.transform);
            pickups.Initialize(enemies, player, arena);
            shots.Initialize(enemies);
            run.Initialize(enemies, health, pickups, boss, account, stats);
            feedback.Initialize(enemies, sword, health, followCamera, squad, pickups, levelUps, boss, run, swarm, godSlash);
            var services = new CombatServices(enemies, shots, feedback, stats);
            squad.Initialize(services, player, arena);
            swarm.Initialize(balance.swarm, enemies, squad);
            bubbles.Initialize(enemies);
            var specialContext = new SpecialContext(services, player, heroView, sword, squad, balance);
            specials.Initialize(specialContext);
            godSlash.Initialize(specialContext);
            experience.Initialize(balance.heroLevels, pickups);
            levelUps.Initialize(experience, new CardContext(stats, squad, health, specials), account.IsAvailable);
            // The tutorial battles teach enough without it.
            FrogTraining training = battle == null ? new FrogTraining(balance.frogLevels, frog => squad.Count(frog) > 0, run.TrySpend) : null;
            if (training != null)
            {
                squad.UseTraining(training);
                levelUps.Deck.Training = training;
                training.LeveledUp += data =>
                {
                    foreach (HelperFrog frog in squad.Frogs)
                        if (frog.Data == data) feedback.ShowFrogLevel(frog.transform.position);
                };
            }
            frogOffers.Initialize(training, run, feedback);
            outfit.Wear(account);
            hud.HatHeight = outfit.HatHeight;
            feedback.SlashColor = account.GetWorn(CosmeticSlot.Blade).color;
            hud.Initialize(run, health, experience, followCamera.GetComponent<Camera>(), account.GetWorn(CosmeticSlot.Skin).icon);
            run.CanRevive = () => ads.HasRewarded;
            revive.Initialize(run, boss, ads, progression.ads);
            runEnd.Initialize(run, boss, account, ads);
            bossBar.Initialize(boss, followCamera.GetComponent<Camera>());
            banner.Initialize(run, boss, swarm);
            swarmChip.Initialize(swarm);
            specialsBar.Initialize(specials);
            godButton.Initialize(godSlash, run);
            streak.Initialize(enemies, godSlash);
            danger.Initialize(health);
            pause.Initialize();
            pause.CanOpen = () => !run.IsOver && !run.IsFallen && !levelUps.IsOpen && !guide.IsPausing && !revive.IsOpen && Time.timeScale > 0;
            pause.LeftBattle += run.Surrender;
            if (battle != null)
            {
                pause.HideLeave();
                godSlash.Configure(battle.godSlashCost, battle.godSlashDamage);
                levelUps.Plan = battle.offers;
            }
            guide.Initialize(account, input, player, enemies, squad, boss);
            // Last, because everything that reacts to stats and frogs is ready now.
            account.ApplyUpgrades(stats);
            if (account.Leader != null && !guide.BringsFrog) levelUps.Give(account.Leader.card);
        }

        private void Update()
        {
            if (SettingsPanel.BackPressed)
            {
                if (pause.IsOpen) pause.Close();
                else pause.Open();
            }
            if (levelUps.IsOpen || guide.IsPausing || revive.IsOpen || pause.IsOpen || run.HasSurrendered) return;
            feedback.TickTime(Time.unscaledDeltaTime);
            float deltaTime = Time.deltaTime * feedback.TimeFactor;
            run.Tick(deltaTime);
            if (health.IsAlive)
            {
                player.Tick(deltaTime);
                if (!godSlash.IsStriking) sword.Tick(deltaTime);
                if (!run.IsOver)
                {
                    specials.Tick(deltaTime);
                    godSlash.Tick(deltaTime);
                    // Bubbles come later, when the player knows the rest.
                    if (run.Battle == null) swarm.Tick(deltaTime);
                }
            }
            else heroView.TickDeath(deltaTime);
            squad.Tick(deltaTime, health.IsAlive);
            shots.Tick(deltaTime);
            pickups.Tick(deltaTime);
            spawner.Tick(run.Minutes, !run.IsWon && !run.HoldsTime, deltaTime);
            enemies.Tick(deltaTime);
            if (!run.IsOver) levelUps.Tick();
        }

        /// <summary>A call or another app interrupts the battle. Coming back must not be the end of the frog.</summary>
        private void OnApplicationPause(bool paused)
        {
            if (paused) pause.Open();
        }

        private void LateUpdate()
        {
            followCamera.Tick(Time.deltaTime);
            hud.Tick(Time.deltaTime);
            bossBar.Tick(Time.deltaTime);
            streak.Tick(Time.deltaTime);
            danger.Tick(Time.deltaTime);
            banner.Tick(Time.deltaTime);
            swarmChip.Tick();
            specialsBar.Tick();
            godButton.Tick();
            frogOffers.Tick();
            bubbles.Draw();
        }
    }
}
