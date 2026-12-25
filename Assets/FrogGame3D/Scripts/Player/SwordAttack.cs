using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace FroggedUp
{
    /// <summary>Swings the sword by itself at the closest bug in reach and hits everything inside the arc.</summary>
    public class SwordAttack : MonoBehaviour
    {
        [SerializeField] private HeroData data;
        [SerializeField] private HeroView view;
        [Tooltip("Seconds from the start of a swing until it hits.")]
        [SerializeField, Min(0)] private float strikeDelay = 0.08f;

        private readonly List<Enemy> found = new List<Enemy>();
        private EnemySystem enemies;
        private PlayerMotor motor;
        private RunStats stats;
        private Vector3 aim;
        private float cooldown, strikeLeft, side = 1;
        private bool swinging;

        public float Range => data.swordRange * stats.Factor(RunStat.SwordRange);
        public float Arc => data.swordArc;
        /// <summary>Of a normal hit.</summary>
        public float Damage => data.swordDamage * stats.Factor(RunStat.SwordDamage);

        /// <summary>The sword comes down. Arguments: where, the direction, and 1 or -1 for the side it started from.</summary>
        public event Action<Vector3, Quaternion, float> Swung;

        public void Initialize(EnemySystem enemySystem, PlayerMotor playerMotor, RunStats runStats)
        {
            stats = runStats;
            enemies = enemySystem;
            motor = playerMotor;
        }

        public void Tick(float deltaTime)
        {
            cooldown -= deltaTime;
            if (swinging)
            {
                strikeLeft -= deltaTime;
                if (strikeLeft <= 0) Strike();
                return;
            }
            if (cooldown > 0) return;
            Enemy target = enemies.FindNearest(motor.Position, Range);
            if (target == null) return;

            aim = target.Position - motor.Position;
            aim.y = 0;
            swinging = true;
            strikeLeft = strikeDelay;
            cooldown = data.swordInterval / stats.Factor(RunStat.AttackSpeed);
            side = -side;
            motor.Face(aim, 0.3f);
            view.Swing(side);
        }

        private void Strike()
        {
            swinging = false;
            Quaternion rotation = Quaternion.LookRotation(aim);
            Swung?.Invoke(motor.Position, rotation, side);
            float damage = Damage, knockback = data.swordKnockback * stats.Factor(RunStat.Knockback),
                criticalChance = data.criticalChance + stats.Bonus(RunStat.CriticalChance);
            enemies.Find(motor.Position, Range, found);
            foreach (Enemy enemy in found)
            {
                Vector3 offset = enemy.Position - motor.Position;
                offset.y = 0;
                // A body counts as hit as soon as the arc touches its edge.
                float slack = Mathf.Asin(Mathf.Clamp01(enemy.Data.bodyRadius / Mathf.Max(0.01f, offset.magnitude))) * Mathf.Rad2Deg;
                if (Vector3.Angle(aim, offset) > Arc / 2 + slack) continue;
                bool critical = Random.value < criticalChance;
                enemies.Damage(enemy, new DamageInfo
                {
                    kind = AttackKind.Sword, amount = damage * (critical ? data.criticalMultiplier : 1), critical = critical,
                    direction = offset, knockback = knockback
                });
            }
        }
    }
}
