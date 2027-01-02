using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>GOLDEN FROG. A weak lick that turns every bug around the hit to gold. Golden bugs drop more coins, whoever kills them.</summary>
    public class GoldenTongueAttack : TongueAttack
    {
        [Header("Gold")]
        [SerializeField, Min(0)] private float goldRadius = 1.8f;
        [SerializeField] private Color ringColor = new Color(1f, 0.85f, 0.25f);

        private readonly List<Enemy> around = new List<Enemy>();

        protected override int ExtraChains => 0;
        protected override float DamageFactor => 1;
        public override float SpeedFactor => Services.Stats.Factor(RunStat.GoldenSpeed);

        protected override void BeforeHit(Enemy enemy)
        {
            float radius = goldRadius * Services.Stats.Factor(RunStat.Area);
            Services.Enemies.Find(enemy.Position, radius, around);
            foreach (Enemy other in around) other.Gild();
            Services.Feedback.ShowRing(enemy.Position, radius, ringColor, 8);
        }
    }
}
