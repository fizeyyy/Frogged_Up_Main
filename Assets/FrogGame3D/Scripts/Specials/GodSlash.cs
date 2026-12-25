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
        [Header("Charge")]
        [Tooltip("Points for the first use. A kill is worth 1.")]
        [SerializeField, Min(1)] private float firstCost = 150f;
        [Tooltip("Every use makes the next one this much more expensive.")]
        [SerializeField, Min(1)] private float costGrowth = 1.5f;
        [SerializeField, Min(0)] private float perWeakKill = 1f;
        [SerializeField, Min(0)] private float perGiant = 40f;

        [Header("Strike")]
        [SerializeField, Min(0.1f)] private float leapSeconds = 0.6f;
        [SerializeField, Min(1)] private float radius = 13f;
        [Tooltip("Share of a giant's full health.")]
        [SerializeField, Range(0, 1)] private float giantDamage = 0.2f;
        [SerializeField] private Color color = new Color(1f, 0.86f, 0.35f);

        private readonly List<Enemy> found = new List<Enemy>();
        private SpecialContext context;
        private float points, strikeLeft;

        private float cost;

        public bool IsStriking => strikeLeft > 0;
        public float Charge => Mathf.Clamp01(points / cost);
        public bool IsReady => points >= cost && !IsStriking;

        public event Action Ready;
        public event Action Used;

        public void Initialize(SpecialContext specialContext)
        {
            context = specialContext;
            cost = firstCost;
            context.Services.Enemies.Killed += enemy =>
            {
                // Its own victims do not count, or one slash would pay for the next.
                if (enemy.LastHit == AttackKind.Divine) return;
                bool ready = IsReady;
                points = Mathf.Min(cost, points + ((enemy.Data.isGiant ? perGiant : 1) + (enemy.DiedByWeakness ? perWeakKill : 0))
                    * context.Services.Stats.Factor(RunStat.GodCharge));
                if (IsReady && !ready) Ready?.Invoke();
            };
        }

        public bool TryUse()
        {
            if (!IsReady) return false;
            points = 0;
            cost *= costGrowth;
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
