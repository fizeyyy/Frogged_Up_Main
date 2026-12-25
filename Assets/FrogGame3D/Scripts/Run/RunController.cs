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
        private PondProgress progress;

        public float Seconds { get; private set; }
        public float Minutes => Seconds / 60;
        public int Kills { get; private set; }
        public int Coins { get; private set; }
        public int PondLevel { get; private set; }
        public bool IsLastLevel => PondLevel >= config.LevelCount;
        public bool IsOver { get; private set; }
        public bool IsWon { get; private set; }

        public event Action Lost;
        public event Action Won;

        private float PondHealth => 1 + config.healthPerPond * (PondLevel - 1);
        private float PondDamage => 1 + config.damagePerPond * (PondLevel - 1);

        public void Initialize(EnemySystem enemySystem, PlayerHealth health, PickupSystem pickups, BossDirector bossDirector, PondProgress pondProgress)
        {
            enemies = enemySystem;
            boss = bossDirector;
            hero = health;
            progress = pondProgress;
            PondLevel = progress.GetLevel(config.LevelCount);
            boss.Initialize();
            // Paid at once, because the run is over before its coins could be collected.
            boss.Defeated += enemy => Coins += enemy.CoinReward;
            pickups.CoinsCollected += amount => { if (!IsOver && !boss.IsDefeated) Coins += amount; };
            enemies.Killed += _ => { if (!IsOver) Kills++; };
            health.Died += () =>
            {
                // Falling together with the boss still counts as a win.
                if (IsOver || boss.IsDefeated) return;
                IsOver = true;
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

        private void UpdateStrength()
        {
            enemies.HealthFactor = config.health.Evaluate(Minutes) * PondHealth;
            enemies.DamageFactor = config.damage.Evaluate(Minutes) * PondDamage;
        }

        private void Win()
        {
            IsOver = IsWon = true;
            // Saved at once, so leaving on the result screen still counts.
            if (!IsLastLevel) progress.SetLevel(PondLevel + 1);
            enemies.Clear();
            Won?.Invoke();
        }
    }
}
