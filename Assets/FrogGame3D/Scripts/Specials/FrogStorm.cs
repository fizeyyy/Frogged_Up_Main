using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace FroggedUp
{
    /// <summary>Every helper frog leaps high into the swarm, crashes down on a bug and hops back.</summary>
    public class FrogStorm : AutoSpecial
    {
        [Header("Frog Storm")]
        [SerializeField, Min(0)] private float damage = 22f;
        [SerializeField, Min(0)] private float damagePerLevel = 0.3f;
        [SerializeField, Min(0.1f)] private float radius = 2.3f;
        [SerializeField, Min(0)] private float knockback = 12f;
        [Tooltip("How far from the hero frogs look for bugs.")]
        [SerializeField, Min(1)] private float range = 8f;
        [Tooltip("Seconds between two frogs.")]
        [SerializeField, Min(0)] private float stagger = 0.07f;
        [SerializeField] private Color color = new Color(0.6f, 1f, 0.4f);

        private readonly List<Enemy> targets = new List<Enemy>();
        private readonly List<Enemy> found = new List<Enemy>();
        private Action<Vector3> land;

        public override SpecialKind Kind => SpecialKind.FrogStorm;

        protected override bool TryFire()
        {
            if (Context.Squad.Frogs.Count == 0) return false;
            Context.Services.Enemies.Find(Context.Player.Position, range, targets);
            if (targets.Count == 0) return false;
            land ??= Land;
            // Evenly over the bugs in reach, starting anywhere, so frogs do not all land on the same one.
            int offset = Random.Range(0, targets.Count), count = Context.Squad.Frogs.Count;
            for (int i = 0; i < count; i++)
            {
                Enemy target = targets[(offset + i * Mathf.Max(1, targets.Count / count)) % targets.Count];
                Context.Squad.Frogs[i].Crash(target.Position, i * stagger, land);
            }
            return true;
        }

        private void Land(Vector3 position)
        {
            RunStats stats = Context.Services.Stats;
            float reach = radius * stats.Factor(RunStat.Area);
            Context.Services.Feedback.ShowExplosion(position, reach, color);
            Context.Services.Enemies.Find(position, reach, found);
            foreach (Enemy enemy in found)
                Context.Services.Enemies.Damage(enemy, new DamageInfo
                {
                    kind = AttackKind.Explosion, amount = damage * Growth(damagePerLevel) * stats.Factor(RunStat.FrogDamage),
                    direction = enemy.Position - position, knockback = knockback * stats.Factor(RunStat.Knockback)
                });
        }
    }
}
