using UnityEngine;

namespace FroggedUp
{
    /// <summary>A scream that hurts everywhere except right beside the boss: the one attack to run towards.</summary>
    public class ShriekMove : BossMove
    {
        [Tooltip("Nothing happens closer to the boss than this.")]
        [SerializeField, Min(0)] private float safeRadius = 3.6f;
        [SerializeField, Min(1)] private float radius = 10f;

        private float age;

        public override void Begin(int phase) => age = 0;

        public override MoveResult Tick(float deltaTime)
        {
            age += deltaTime;
            float progress = age / warning;
            Self.Tilt = -20 * Mathf.Clamp01(progress * 3) + Mathf.Sin(age * 60) * 3 * progress;
            GetMark(0).ShowRing(Self.Position, safeRadius, radius, progress);
            if (progress < 1) return MoveResult.Running;
            HideMarks();
            Brain.Report(BossAction.Shriek, Self.Position, radius);
            float distance = ToHero.magnitude;
            if (distance > safeRadius && distance <= radius) Brain.Hit(damage, ToHero.normalized * 7);
            return MoveResult.Done;
        }
    }
}
