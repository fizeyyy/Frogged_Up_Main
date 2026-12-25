using UnityEngine;

namespace FroggedUp
{
    /// <summary>SPEED FROG. Throws a shuriken that flies through several bugs in a line.</summary>
    public class ShurikenAttack : HelperAttack
    {
        [SerializeField] private Projectile projectile;
        [SerializeField, Min(1)] private float speed = 16f;
        [Tooltip("How far a shuriken flies.")]
        [SerializeField, Min(1)] private float flightRange = 12f;
        [Tooltip("Bugs hit by one shuriken.")]
        [SerializeField, Min(1)] private int pierce = 3;
        [SerializeField, Min(0)] private float knockback = 2f;
        [Tooltip("Degrees between shurikens when several are thrown at once.")]
        [SerializeField, Min(0)] private float spread = 14f;

        public override void Begin(Enemy target)
        {
            Vector3 from = Frog.MouthPosition;
            RunStats stats = Services.Stats;
            var hit = new DamageInfo
            {
                kind = AttackKind.Shuriken, amount = Frog.Damage * stats.Factor(RunStat.ShurikenDamage),
                knockback = knockback * stats.Factor(RunStat.Knockback)
            };
            int count = 1 + Mathf.RoundToInt(stats.Bonus(RunStat.ShurikenCount));
            for (int i = 0; i < count; i++)
            {
                // 0, 1, -1, 2, -2: the first one always flies at the target.
                int step = (i + 1) / 2 * (i % 2 == 1 ? 1 : -1);
                Vector3 direction = Quaternion.Euler(0, step * spread, 0) * (target.Position - from);
                Services.Shots.Fire(projectile, from, direction, speed, flightRange, pierce, hit);
            }
            Services.Feedback.PlayThrow();
        }
    }
}
