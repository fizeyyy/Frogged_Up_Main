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
        /// <summary>The win over it completes the first round of bosses.</summary>
        public bool IsLastLevel => PondLevel == config.LevelCount;
        /// <summary>The easy battle of a new player, or null in the normal game.</summary>
        public OnboardingBattle Battle { get; private set; }
        /// <summary>The boss stays away for now.</summary>
        public bool HoldsBoss { get; set; }
        /// <summary>The time stands still.</summary>
        public bool HoldsTime { get; set; }
        public bool IsOver { get; private set; }
        public bool IsWon { get; private set; }
        /// <summary>The hero is down, but may still get up again.</summary>
        public bool IsFallen { get; private set; }
        /// <summary>Every run has at most one revival.</summary>
        public bool WasRevived { get; private set; }
        /// <summary>The player saw the offer to get up and said no.</summary>
        public bool GaveUp { get; private set; }
        public bool HasSurrendered { get; private set; }
        /// <summary>Whether a revival can be offered right now. Null = never.</summary>
        public Func<bool> CanRevive { get; set; }
        /// <summary>What the run paid. Set before Lost or Won is raised.</summary>
        public RunReward Reward { get; private set; }

        /// <summary>Followed by Revive, GiveUp or Won.</summary>
        public event Action Fell;
        public event Action Lost;
        public event Action Won;

        private PondBalance Balance => account.Config.balance;

        public void Initialize(EnemySystem enemySystem, PlayerHealth health, PickupSystem pickups, BossDirector bossDirector, PlayerAccount playerAccount,
            RunStats runStats)
        {
            Battle = playerAccount.OnboardingBattle;
            enemies = enemySystem;
            boss = bossDirector;
            hero = health;
            account = playerAccount;
            stats = runStats;
            PondLevel = account.PondLevel;
            boss.Initialize();
            // Paid at once, because the run is over before its coins could be collected.
            boss.Defeated += enemy => AddCoins(enemy.CoinReward);
            pickups.CoinsCollected += amount => { if (!IsOver && !boss.IsDefeated) AddCoins(amount); };
            enemies.Killed += _ => { if (!IsOver) Kills++; };
            if (Battle != null) health.Floor = Battle.heroFloor;
            health.Died += () =>
            {
                // Falling together with the boss still counts as a win.
                if (IsOver || boss.IsDefeated) return;
                if (Battle == null && !WasRevived && CanRevive != null && CanRevive())
                {
                    IsFallen = true;
                    Fell?.Invoke();
                }
                else Lose();
            };
            UpdateStrength();
        }

        private void Lose()
        {
            IsOver = true;
            Pay();
            Lost?.Invoke();
        }

        /// <summary>The hero gets up, and the bugs around it are thrown back.</summary>
        public void Revive(AdConfig ads)
        {
            if (!IsFallen) return;
            IsFallen = false;
            WasRevived = true;
            foreach (Enemy enemy in enemies.Active)
            {
                Vector3 away = enemy.Position - hero.transform.position;
                if (away.magnitude < ads.reviveRadius) enemy.Push(away.normalized * ads.revivePush);
            }
            hero.Revive(ads.reviveHealth, ads.reviveShield);
        }

        public void GiveUp()
        {
            if (!IsFallen) return;
            IsFallen = false;
            GaveUp = true;
            if (boss.IsDefeated) Win();
            else Lose();
        }

        /// <summary>The player leaves the battle. Counts as lost, but pays what was collected.</summary>
        public void Surrender()
        {
            if (IsOver || IsFallen) return;
            GaveUp = HasSurrendered = true;
            Lose();
        }

        public void Tick(float deltaTime)
        {
            if (IsOver || HoldsTime || IsFallen && !boss.IsDefeated) return;
            if (boss.Boss == null && !HoldsBoss)
            {
                if (Battle != null) boss.Begin(Battle.boss, hero.transform.position, 1, 1);
                else boss.Begin(config.GetBoss(PondLevel), hero.transform.position, Balance.GetBossHealth(config, PondLevel), Balance.GetBossDamage(config, PondLevel), config.GetRound(PondLevel));
            }
            Seconds += deltaTime;
            UpdateStrength();
            if (Battle != null && boss.Boss != null && !boss.IsDefeated) KeepTimeLimit();
            if (boss.IsDefeated) Win();
        }

        /// <summary>The boss of an easy battle gets weaker towards the end, so the battle never drags on.</summary>
        private void KeepTimeLimit()
        {
            Enemy enemy = boss.Boss;
            enemy.Tire(1 - Mathf.InverseLerp(Battle.tiresAfter, Battle.maximumSeconds, Seconds));
            if (Seconds < Battle.maximumSeconds || enemy.HealthFloor > 0) return;
            enemies.Damage(enemy, new DamageInfo { kind = AttackKind.Divine, amount = enemy.Health + 1, direction = enemy.Position - hero.transform.position });
        }

        /// <summary>Parts of a coin are kept until they add up to a whole one.</summary>
        private void AddCoins(int amount)
        {
            coinsLeft += amount * stats.Factor(RunStat.CoinGain) * Balance.coins;
            int whole = Mathf.FloorToInt(coinsLeft + 0.001f);
            coinsLeft -= whole;
            Coins += whole;
        }

        /// <summary>Spends gold collected in this battle. What is left is paid at the end. Returns false when there is not enough.</summary>
        public bool TrySpend(int amount)
        {
            if (IsOver || amount < 0 || Coins < amount) return false;
            Coins -= amount;
            return true;
        }

        /// <summary>Saved at once, so leaving on the result screen still counts.</summary>
        private void Pay()
        {
            var result = new RunResult
            {
                won = IsWon, pondLevel = PondLevel, kills = Kills, coins = Coins, bossDamage = IsWon ? 1 : boss.Boss != null ? 1 - boss.HealthShare : 0
            };
            Reward = Battle != null ? account.CompleteOnboardingBattle(result) : account.CompleteRun(result);
        }

        private void UpdateStrength()
        {
            if (Battle != null)
            {
                enemies.HealthFactor = Battle.bugHealth;
                enemies.DamageFactor = Battle.bugDamage;
                return;
            }
            enemies.HealthFactor = Balance.GetBugHealth(config, PondLevel, Minutes);
            enemies.DamageFactor = Balance.GetBugDamage(config, PondLevel, Minutes);
            enemies.SpeedFactor = Balance.bugSpeed;
        }

        private void Win()
        {
            IsFallen = false;
            IsOver = IsWon = true;
            Pay();
            enemies.Clear();
            Won?.Invoke();
        }
    }
}
