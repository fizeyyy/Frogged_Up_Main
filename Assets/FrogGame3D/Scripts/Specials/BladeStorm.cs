using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>The hero whirls around and cuts everything nearby in several waves. Moves along with the hero.</summary>
    public class BladeStorm : AutoSpecial
    {
        [Header("Blade Storm")]
        [SerializeField, Min(1)] private int waves = 8;
        [SerializeField, Min(0.02f)] private float interval = 0.2f;
        [Tooltip("Reach compared with a normal swing.")]
        [SerializeField, Min(0.1f)] private float reach = 1.35f;
        [Tooltip("Damage of each wave compared with a normal swing.")]
        [SerializeField, Min(0)] private float damage = 0.7f;
        [SerializeField, Min(0)] private float knockback = 5f;
        [SerializeField, Min(0)] private float damagePerLevel = 0.25f;
        [SerializeField, Min(0)] private float reachPerLevel = 0.08f;
        [SerializeField] private Color color = new Color(0.6f, 0.95f, 1f);

        private readonly List<Enemy> found = new List<Enemy>();
        private int wavesLeft;
        private float timer;

        public override SpecialKind Kind => SpecialKind.BladeStorm;
        protected override bool IsActive => wavesLeft > 0;
        private float Radius => Context.Sword.Range * reach * Growth(reachPerLevel);

        protected override bool TryFire()
        {
            if (Context.Services.Enemies.FindNearest(Context.Player.Position, Radius) == null) return false;
            wavesLeft = Mathf.RoundToInt(waves * Context.Services.Stats.Factor(RunStat.StormDuration));
            timer = 0;
            Context.View.Spin(wavesLeft * interval);
            return true;
        }

        protected override void TickActive(float deltaTime)
        {
            timer -= deltaTime;
            if (timer > 0) return;
            timer += interval;
            wavesLeft--;
            RunStats stats = Context.Services.Stats;
            Vector3 center = Context.Player.Position;
            Context.Services.Feedback.ShowSlash(center, Quaternion.Euler(0, wavesLeft * 137, 0), Radius, 300, color);
            Context.Services.Enemies.Find(center, Radius, found);
            foreach (Enemy enemy in found)
                Context.Services.Enemies.Damage(enemy, new DamageInfo
                {
                    kind = AttackKind.Sword, amount = Context.Sword.Damage * damage * Growth(damagePerLevel),
                    direction = enemy.Position - center, knockback = knockback * stats.Factor(RunStat.Knockback)
                });
        }
    }
}
