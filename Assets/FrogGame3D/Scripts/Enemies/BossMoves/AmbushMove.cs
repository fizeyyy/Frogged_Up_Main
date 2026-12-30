using UnityEngine;

namespace FroggedUp
{
    /// <summary>Digs itself in, follows the hero under the ground and bursts out below. Stuck for a while when the last try misses.</summary>
    public class AmbushMove : BossMove
    {
        private enum Step { Dig, Follow, Burst }

        [Tooltip("Tries in each phase.")]
        [SerializeField] private int[] strikes = { 1, 2, 3 };
        [SerializeField, Min(0.1f)] private float digSeconds = 0.5f;
        [Tooltip("Seconds the mark follows the hero before it stops. The warning comes after that.")]
        [SerializeField, Min(0)] private float followSeconds = 1f;
        [Tooltip("Speed of the mark. Faster than the hero, or running straight on would always be enough.")]
        [SerializeField, Min(1)] private float followSpeed = 9f;
        [SerializeField, Min(0.5f)] private float radius = 2.7f;
        [SerializeField, Min(0)] private float push = 9f;
        [SerializeField, Min(0.1f)] private float burstSeconds = 0.4f;
        [SerializeField, Min(1)] private float depth = 4.5f;

        private Step step;
        private float age, dustLeft;
        private int left;
        private bool hasHit;

        public override bool IsAway => step == Step.Follow || step == Step.Dig && age > digSeconds / 2;
        // Nothing reaches it under the ground.
        public override float GetDamageFactor(AttackKind kind) => step == Step.Follow ? 0 : 1;

        public override void Begin(int phase)
        {
            left = At(strikes, phase);
            Enter(Step.Dig);
            Brain.Report(BossAction.Burrow, Self.Position, Self.Data.bodyRadius * 1.6f);
        }

        public override MoveResult Tick(float deltaTime)
        {
            age += deltaTime;
            switch (step)
            {
                case Step.Dig:
                    Self.Tilt = 25 * age / digSeconds;
                    Self.Lift = -depth * Mathf.Clamp01(age / digSeconds);
                    if (age < digSeconds) break;
                    Self.IsHidden = true;
                    Enter(Step.Follow);
                    break;
                case Step.Follow:
                    Self.Lift = -depth;
                    if (age < followSeconds) Brain.MoveTo(Vector3.MoveTowards(Self.Position, World.Player.Position, followSpeed * deltaTime));
                    dustLeft -= deltaTime;
                    if (dustLeft <= 0)
                    {
                        dustLeft = 0.12f;
                        Brain.Report(BossAction.Dust, Self.Position, radius);
                    }
                    GetMark(0).ShowCircle(Self.Position, radius, age / (followSeconds + warning));
                    if (age >= followSeconds + warning) Burst();
                    break;
                case Step.Burst:
                    float t = Mathf.Clamp01(age / burstSeconds);
                    Self.Lift = Mathf.Sin(t * Mathf.PI) * 2.2f;
                    Self.Tilt = Mathf.Lerp(-35, 0, t);
                    if (t < 1) break;
                    if (left <= 0 || !World.Health.IsAlive) return hasHit ? MoveResult.Done : MoveResult.Tired;
                    Enter(Step.Dig);
                    Brain.Report(BossAction.Burrow, Self.Position, Self.Data.bodyRadius * 1.6f);
                    break;
            }
            return MoveResult.Running;
        }

        private void Burst()
        {
            HideMarks();
            Self.IsHidden = false;
            left--;
            hasHit = ToHero.magnitude <= radius;
            Brain.Report(BossAction.Burst, Self.Position, radius);
            if (hasHit) Brain.Hit(damage, (ToHero.sqrMagnitude > 0.01f ? ToHero.normalized : Vector3.back) * push);
            Enter(Step.Burst);
        }

        private void Enter(Step next)
        {
            step = next;
            age = 0;
        }

        public override void Clear()
        {
            base.Clear();
            step = Step.Burst;
            if (Self != null) Self.IsHidden = false;
        }
    }
}
