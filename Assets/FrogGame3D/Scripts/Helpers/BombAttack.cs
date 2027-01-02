using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>RAGE FROG. Lobs a bomb into the thickest crowd. Slow, but it hurts everything around and throws it back.</summary>
    public class BombAttack : HelperAttack, IShotReceiver
    {
        [SerializeField] private LobbedShot bomb;
        [SerializeField, Min(0.05f)] private float flightSeconds = 0.55f;
        [SerializeField, Min(0)] private float flightHeight = 3f;
        [SerializeField, Min(0.1f)] private float explosionRadius = 2.4f;
        [SerializeField, Min(0)] private float knockback = 16f;
        [SerializeField] private Color ringColor = new Color(1f, 0.5f, 0.15f);

        private readonly List<Enemy> found = new List<Enemy>();

        public override void Begin(Enemy target)
        {
            // Aims a little ahead, because the bomb takes a moment to arrive.
            Vector3 lead = target.transform.forward * (target.Speed * flightSeconds * 0.7f);
            Services.Shots.Lob(bomb, Frog.MouthPosition, target.Position + (target.IsFrozen ? Vector3.zero : lead), flightSeconds, flightHeight, this);
            Services.Feedback.PlayThrow();
        }

        public void HandleLanding(Vector3 position)
        {
            float radius = explosionRadius * Services.Stats.Factor(RunStat.Area), push = knockback * Services.Stats.Factor(RunStat.Knockback);
            Services.Feedback.ShowExplosion(position, radius, ringColor);
            Services.Enemies.Find(position, radius, found);
            foreach (Enemy enemy in found)
            {
                Vector3 away = enemy.Position - position;
                away.y = 0;
                Services.Enemies.Damage(enemy, new DamageInfo
                {
                    kind = AttackKind.Explosion, amount = Frog.Damage * Services.Stats.Factor(RunStat.BombDamage),
                    direction = away.sqrMagnitude > 0.001f ? away : Vector3.forward, knockback = push
                });
            }
        }
    }
}
