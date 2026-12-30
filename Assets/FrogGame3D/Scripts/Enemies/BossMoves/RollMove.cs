using UnityEngine;

namespace FroggedUp
{
    /// <summary>Curls up and rolls after the hero. Fast but clumsy: it can be tricked with sharp turns, and is dizzy afterwards.</summary>
    public class RollMove : BossMove
    {
        [Tooltip("Seconds of rolling in each phase.")]
        [SerializeField] private float[] seconds = { 3f, 4f, 5f };
        [Tooltip("Faster than the hero.")]
        [SerializeField, Min(1)] private float speed = 9.5f;
        [Tooltip("Degrees per second it can steer.")]
        [SerializeField, Min(0)] private float steering = 62f;
        [SerializeField, Min(0)] private float push = 15f;
        [Tooltip("Seconds until it can hit again.")]
        [SerializeField, Min(0.1f)] private float hitPause = 1.2f;

        private float age, length, hitLeft, dustLeft, angle;
        private bool rolling;
        private Vector3 direction;

        public override void Begin(int phase)
        {
            age = angle = hitLeft = 0;
            rolling = false;
            length = At(seconds, phase);
        }

        public override MoveResult Tick(float deltaTime)
        {
            age += deltaTime;
            float body = Self.Data.bodyRadius;
            if (!rolling)
            {
                float progress = age / warning;
                Brain.Turn(ToHero, deltaTime, 3);
                direction = Self.transform.forward;
                // Winds up on the spot.
                Spin(-60 * Mathf.Sin(Mathf.Clamp01(progress) * Mathf.PI));
                GetMark(0).ShowStrip(Self.Position, direction, 7, body * 2, progress);
                if (progress < 1) return MoveResult.Running;
                HideMarks();
                rolling = true;
                age = 0;
                Brain.Report(BossAction.Roll, Self.Position, body);
            }
            direction = Vector3.RotateTowards(direction, ToHero.sqrMagnitude > 0.01f ? ToHero.normalized : direction, steering * Mathf.Deg2Rad * deltaTime, 0);
            // Slows down at the end instead of stopping dead.
            float pace = speed * Mathf.Clamp01((length - age) / 0.5f + 0.25f) * Mathf.Clamp01(age / 0.3f + 0.3f);
            Vector3 before = Self.Position;
            Brain.MoveTo(before + direction * (pace * deltaTime));
            // The shore turns it around.
            if (Flat(Self.Position - before).magnitude < pace * deltaTime * 0.5f) direction = ToHero.normalized;
            Self.Place(Self.Position, Quaternion.LookRotation(direction));
            angle += pace / body * Mathf.Rad2Deg * deltaTime;
            Spin(angle);

            hitLeft -= deltaTime;
            if (hitLeft <= 0 && ToHero.magnitude <= body + World.Player.BodyRadius)
            {
                hitLeft = hitPause;
                Brain.Hit(damage, direction * push);
            }
            dustLeft -= deltaTime;
            if (dustLeft <= 0)
            {
                dustLeft = 0.14f;
                Brain.Report(BossAction.Dust, Self.Position, body);
            }
            return age < length && World.Health.IsAlive ? MoveResult.Running : MoveResult.Tired;
        }

        /// <summary>Turns the model around its middle instead of its feet.</summary>
        private void Spin(float degrees)
        {
            float middle = Self.Data.bodyRadius * 0.85f, radians = degrees * Mathf.Deg2Rad;
            Self.Tilt = degrees;
            Self.Lift = middle * (1 - Mathf.Cos(radians));
            Self.Shift = -middle * Mathf.Sin(radians);
        }
    }
}
