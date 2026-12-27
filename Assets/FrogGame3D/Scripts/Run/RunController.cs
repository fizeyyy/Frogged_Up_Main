using System;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Keeps the time and score of one run, makes bugs stronger over time and decides how the run ends.</summary>
    public class RunController : MonoBehaviour
    {
        [SerializeField] private RunConfig config;

        private EnemySystem enemies;
        private BossDirector boss;
        private PlayerHealth hero;
        private PlayerAccount account;
        private RunStats stats;
        private float coinsLeft;

        public float Seconds { get; private set; }
        public float Minutes => Seconds / 60;
        public int Kills { get; private set; }
        public int Coins { get; private set; }
        public int PondLevel { get; private set; }
        public bool IsLastLevel => PondLevel >= config.LevelCount;
        public bool IsOver { get; private set; }
        public bool IsWon { get; private set; }
        /// <summary>What the run paid. Set before Lost or Won is raised.</summary>
        public RunReward Reward { get; private set; }

        public event Action Lost;
        public event Action Won;

        private float PondHealth => 1 + config.healthPerPond * (PondLevel - 1);
        private float PondDamage => 1 + config.damagePerPond * (PondLevel - 1);

        public void Initialize(EnemySystem enemySystem, PlayerHealth health, PickupSystem pickups, BossDirector bossDirector, PlayerAccount playerAccount,
            RunStats runStats)
        {
            enemies = enemySystem;
            boss = bossDirector;
            hero = health;
            account = playerAccount;
            stats = runStats;
            PondLevel = account.GetPondLevel(config.LevelCount);
            boss.Initialize();
            // Paid at once, because the run is over before its coins could be collected.
            boss.Defeated += enemy => AddCoins(enemy.CoinReward);
            pickups.CoinsCollected += amount => { if (!IsOver && !boss.IsDefeated) AddCoins(amount); };
            enemies.Killed += _ => { if (!IsOver) Kills++; };
            health.Died += () =>
            {
                // Falling together with the boss still counts as a win.
                if (IsOver || boss.IsDefeated) return;
                IsOver = true;
                Pay();
                Lost?.Invoke();
            };
            UpdateStrength();
        }

        public void Tick(float deltaTime)
        {
            if (IsOver) return;
            if (boss.Boss == null) boss.Begin(config.bosses[PondLevel - 1], hero.transform.position, PondHealth, PondDamage);
            Seconds += deltaTime;
            UpdateStrength();
            if (boss.IsDefeated) Win();
        }

        /// <summary>Parts of a coin are kept until they add up to a whole one.</summary>
        private void AddCoins(int amount)
        {
            coinsLeft += amount * stats.Factor(RunStat.CoinGain);
            int whole = Mathf.FloorToInt(coinsLeft + 0.001f);
            coinsLeft -= whole;
            Coins += whole;
        }

        /// <summary>Saved at once, so leaving on the result screen still counts.</summary>
        private void Pay() => Reward = account.CompleteRun(new RunResult
        {
            won = IsWon, pondLevel = PondLevel, kills = Kills, coins = Coins, bossDamage = IsWon ? 1 : boss.Boss != null ? 1 - boss.HealthShare : 0
        }, config.LevelCount);

        private void UpdateStrength()
        {
            enemies.HealthFactor = config.health.Evaluate(Minutes) * PondHealth;
            enemies.DamageFactor = config.damage.Evaluate(Minutes) * PondDamage;
        }

        private void Win()
        {
            IsOver = IsWon = true;
            Pay();
            enemies.Clear();
            Won?.Invoke();
        }
    }
}
