using System;
using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>
    /// The one attack the player triggers. Kills charge it, and every use makes the next one need more. The hero leaps,
    /// time stands still for the bugs, and a single slash clears the screen. Giants survive, but lose a share of their health.
    /// </summary>
    public class GodSlash : MonoBehaviour
    {

        [Header("Strike")]
        [SerializeField, Min(0.1f)] private float leapSeconds = 0.6f;
        [SerializeField] private Color color = new Color(1f, 0.86f, 0.35f);

        private readonly List<Enemy> found = new List<Enemy>();
        private SpecialContext context;
        private float points, strikeLeft;

        private float cost;
        private float? specialDamage;

        private GodSlashBalance Balance => context.Balance.godSlash;

        public bool IsStriking => strikeLeft > 0;
        public float Charge => Mathf.Clamp01(points / cost);
        public bool IsReady => points >= cost && !IsStriking;

        /// <summary>The charge stops here. Below 1 it cannot become ready.</summary>
        public float ChargeLimit { get; set; } = 1;

        public event Action Ready;
        public event Action Used;

        public void Initialize(SpecialContext specialContext)
        {
            context = specialContext;
            cost = Balance.firstCost;
            context.Services.Enemies.Killed += enemy =>
            {
                // Its own victims do not count, or one slash would pay for the next.
                if (enemy.LastHit == AttackKind.Divine) return;
                AddPoints(((enemy.Data.isGiant ? Balance.perGiant : 1) + (enemy.DiedByWeakness ? Balance.perWeakKill : 0)) * context.Services.Stats.Factor(RunStat.GodCharge));
            };
        }

        /// <summary>Replaces the values of the normal game for this run.</summary>
        public void Configure(float newCost, float newGiantDamage)
        {
            cost = newCost;
            specialDamage = newGiantDamage;
        }

        /// <param name="share">1 = a full charge.</param>
        public void AddCharge(float share) => AddPoints(share * cost);

        private void AddPoints(float amount)
        {
            bool ready = IsReady;
            points = Mathf.Max(points, Mathf.Min(cost * ChargeLimit, points + amount));
            if (IsReady && !ready) Ready?.Invoke();
        }

        public bool TryUse()
        {
            if (!IsReady) return false;
            points = 0;
            cost *= Balance.costGrowth;
            strikeLeft = leapSeconds;
            context.Services.Enemies.Hold(leapSeconds + 0.15f);
            context.View.Leap(leapSeconds);
            Used?.Invoke();
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (!IsStriking) return;
            strikeLeft -= deltaTime;
            if (strikeLeft <= 0) Strike();
        }

        private void Strike()
        {
            EnemySystem enemies = context.Services.Enemies;
            Vector3 center = context.Player.Position;
            float radius = Balance.radius, giantDamage = specialDamage ?? Balance.giantDamage;
            context.Services.Feedback.ShowGodSlash(center, radius, color);
            enemies.Find(center, radius, found);
            foreach (Enemy enemy in found)
                enemies.Damage(enemy, new DamageInfo
                {
                    kind = AttackKind.Divine, amount = enemy.Data.isGiant ? enemy.MaximumHealth * giantDamage : enemy.Health + 1,
                    direction = enemy.Position - center, knockback = 14
                });
        }
    }
}
