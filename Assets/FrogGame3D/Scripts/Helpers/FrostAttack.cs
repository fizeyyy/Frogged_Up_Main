using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>MAGIC FROG. Sends an orb that freezes everything around it. Frozen bugs stand still and take more damage.</summary>
    public class FrostAttack : HelperAttack, IShotReceiver
    {
        [SerializeField] private LobbedShot orb;
        [SerializeField, Min(0.05f)] private float flightSeconds = 0.32f;
        [SerializeField, Min(0)] private float flightHeight = 0.7f;
        [SerializeField, Min(0.1f)] private float frostRadius = 2.2f;
        [SerializeField, Min(0)] private float frostSeconds = 2.2f;
        [SerializeField] private Color ringColor = new Color(0.55f, 0.9f, 1f);

        private readonly List<Enemy> found = new List<Enemy>();

        public override void Begin(Enemy target)
        {
            Services.Shots.Lob(orb, Frog.MouthPosition, target.Position, flightSeconds, flightHeight, this);
            Services.Feedback.PlayThrow();
        }

        public void HandleLanding(Vector3 position)
        {
            float radius = frostRadius * Services.Stats.Factor(RunStat.Area), seconds = frostSeconds * Services.Stats.Factor(RunStat.FreezeDuration);
            Services.Feedback.ShowRing(position, radius, ringColor, 14);
            Services.Feedback.PlayFreeze();
            Services.Enemies.Find(position, radius, found);
            foreach (Enemy enemy in found)
            {
                // Hurt first: the bonus damage is meant for the others.
                Services.Enemies.Damage(enemy, new DamageInfo { kind = AttackKind.Frost, amount = Frog.Damage });
                enemy.Freeze(seconds);
            }
        }
    }
}
