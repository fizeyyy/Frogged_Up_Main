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
        [SerializeField] private BossBar bossBar;
        [SerializeField] private RunBanner banner;
        [SerializeField] private SwarmChip swarmChip;
        [SerializeField] private SpecialsBar specialsBar;
        [SerializeField] private GodSlashButton godButton;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            var account = new PlayerAccount(new PondProgress(), progression);
            var stats = new RunStats();
            health.Initialize(stats);
            player.Initialize(input, arena, stats);
            enemies.Initialize(arena, player, health);
            sword.Initialize(enemies, player, stats);
            spawner.Initialize(enemies, player, arena);
            followCamera.Initialize(player.transform);
            pickups.Initialize(enemies, player, arena);
            shots.Initialize(enemies);
            run.Initialize(enemies, health, pickups, boss, account, stats);
            feedback.Initialize(enemies, sword, health, followCamera, squad, pickups, levelUps, boss, run, swarm, godSlash);
            var services = new CombatServices(enemies, shots, feedback, stats);
            squad.Initialize(services, player, arena);
            swarm.Initialize(enemies, squad);
            bubbles.Initialize(enemies);
            var specialContext = new SpecialContext(services, player, heroView, sword, squad);
            specials.Initialize(specialContext);
            godSlash.Initialize(specialContext);
            experience.Initialize(pickups);
            levelUps.Initialize(experience, new CardContext(stats, squad, health, specials), account.IsAvailable);
            outfit.Wear(account);
            feedback.SlashColor = account.GetWorn(CosmeticSlot.Blade).color;
            hud.Initialize(run, health, experience, followCamera.GetComponent<Camera>(), account.GetWorn(CosmeticSlot.Skin).icon);
            runEnd.Initialize(run, boss);
            bossBar.Initialize(boss, followCamera.GetComponent<Camera>());
            banner.Initialize(run, boss, swarm);
            swarmChip.Initialize(swarm);
            specialsBar.Initialize(specials);
            godButton.Initialize(godSlash, run);
            // Last, because everything that reacts to stats and frogs is ready now.
            account.ApplyUpgrades(stats);
            if (account.Leader != null) levelUps.Give(account.Leader.card);
        }

        private void Update()
        {
            if (levelUps.IsOpen) return;
            float deltaTime = Time.deltaTime;
            run.Tick(deltaTime);
            if (health.IsAlive)
            {
                player.Tick(deltaTime);
                if (!godSlash.IsStriking) sword.Tick(deltaTime);
                if (!run.IsOver)
                {
                    specials.Tick(deltaTime);
                    godSlash.Tick(deltaTime);
                    swarm.Tick(deltaTime);
                }
            }
            else heroView.TickDeath(deltaTime);
            squad.Tick(deltaTime, health.IsAlive);
            shots.Tick(deltaTime);
            pickups.Tick(deltaTime);
            spawner.Tick(run.Minutes, !run.IsWon, deltaTime);
            enemies.Tick(deltaTime);
            if (!run.IsOver) levelUps.Tick();
        }

        private void LateUpdate()
        {
            followCamera.Tick(Time.deltaTime);
            hud.Tick(Time.deltaTime);
            bossBar.Tick(Time.deltaTime);
            banner.Tick(Time.deltaTime);
            swarmChip.Tick();
            specialsBar.Tick();
            godButton.Tick();
            bubbles.Draw();
        }
    }
}
