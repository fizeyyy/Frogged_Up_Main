using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>A shout that throws bugs back and makes every helper frog attack much faster for a while.</summary>
    public class WarCry : AutoSpecial
    {
        [Header("War Cry")]
        [SerializeField, Min(0.1f)] private float seconds = 5f;
        [Tooltip("Attack speed of the helper frogs. 2 = twice as fast.")]
        [SerializeField, Min(1)] private float speed = 2f;
        [SerializeField, Min(0)] private float speedPerLevel = 0.25f;
        [SerializeField, Min(0)] private float secondsPerLevel = 0.5f;
        [SerializeField, Min(0)] private float pushRadius = 5f;
        [SerializeField, Min(0)] private float push = 14f;
        [SerializeField] private Color color = new Color(1f, 0.4f, 0.35f);

        private readonly List<Enemy> found = new List<Enemy>();
        private float left, sparkTimer;

        public override SpecialKind Kind => SpecialKind.WarCry;
        protected override bool IsActive => left > 0;

        protected override bool TryFire()
        {
            EnemySystem enemies = Context.Services.Enemies;
            if (Context.Squad.Frogs.Count == 0 || enemies.FindNearest(Context.Player.Position, 7) == null) return false;
            left = seconds + secondsPerLevel * (Level - 1);
            Context.Squad.AttackBoost = speed + speedPerLevel * (Level - 1);
            Context.Services.Feedback.ShowShout(Context.Player.Position, pushRadius, color);
            enemies.Find(Context.Player.Position, pushRadius, found);
            foreach (Enemy enemy in found) enemy.Push((enemy.Position - Context.Player.Position).normalized * push);
            return true;
        }

        protected override void TickActive(float deltaTime)
        {
            left -= deltaTime;
            if (left <= 0)
            {
                Context.Squad.AttackBoost = 1;
                return;
            }
            sparkTimer -= deltaTime;
            if (sparkTimer > 0) return;
            sparkTimer = 0.25f;
            foreach (HelperFrog frog in Context.Squad.Frogs) Context.Services.Feedback.ShowSparks(frog.transform.position + Vector3.up * 1.2f, color, 2);
        }
    }
}
