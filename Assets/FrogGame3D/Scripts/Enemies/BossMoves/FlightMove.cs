using UnityEngine;

namespace FroggedUp
{
    /// <summary>
    /// Takes off, circles around the hero while stings rain down, and then dives across the pond several times.
    /// The sword hardly reaches it in the air, but helper frogs do. It crashes when the last dive misses.
    /// </summary>
    public class FlightMove : BossMove
    {
        private enum Step { Rise, Circle, Aim, Dive, Land }

        [SerializeField] private BossShots shots;
        [Tooltip("Dives in each phase.")]
        [SerializeField] private int[] dives = { 1, 2, 3 };
        [SerializeField, Min(0)] private float circleSeconds = 3.6f;
        [SerializeField, Min(1)] private float circleRadius = 5.5f;
        [SerializeField, Min(1)] private float circleSpeed = 9f;
        [SerializeField, Min(0.5f)] private float height = 2.6f;
        [Tooltip("Share of the sword's damage that gets through in the air.")]
        [SerializeField, Range(0, 1)] private float swordFactor = 0.35f;

        [Header("Stings")]
        [Tooltip("Seconds between two stings.")]
        [SerializeField, Min(0.1f)] private float stingPause = 0.6f;
        [SerializeField, Min(0.1f)] private float stingRadius = 1.5f;
        [SerializeField, Min(0.1f)] private float stingWarning = 0.95f;
        [SerializeField, Min(0)] private float stingDamage = 12f;

        [Header("Dive")]
        [SerializeField, Min(1)] private float diveSpeed = 24f;
        [Tooltip("Flies this far past the hero.")]
        [SerializeField, Min(0)] private float overshoot = 5f;
        [SerializeField, Min(0)] private float push = 13f;

        private Step step;
        private float age, stingLeft, diveLength, travelled, side;
        private int left;
        private bool hasHit;
        private Vector3 direction;

        public override bool IsAway => step != Step.Land;
        public override float GetDamageFactor(AttackKind kind) => kind == AttackKind.Sword && (step is Step.Circle or Step.Aim) ? swordFactor : 1;

        public override void Begin(int phase)
        {
            left = At(dives, phase);
            side = Random.value < 0.5f ? 1 : -1;
            stingLeft = stingPause;
            Enter(Step.Rise);
            Brain.Report(BossAction.Fly, Self.Position, Self.Data.bodyRadius * 2);
        }

        public override MoveResult Tick(float deltaTime)
        {
            age += deltaTime;
            switch (step)
            {
                case Step.Rise:
                    Self.Lift = height * Mathf.SmoothStep(0, 1, age / 0.6f);
                    if (age >= 0.6f) Enter(Step.Circle);
                    break;
                case Step.Circle:
                    Self.Lift = height + Mathf.Sin(age * 5) * 0.25f;
                    Circle(deltaTime);
                    if (age >= circleSeconds) Enter(Step.Aim);
                    break;
                case Step.Aim:
                    Aim(deltaTime);
                    break;
                case Step.Dive:
                    Dive(deltaTime);
                    break;
                case Step.Land:
                    Self.Lift = Mathf.Lerp(0.6f, 0, age / 0.25f);
                    if (age >= 0.25f) return hasHit ? MoveResult.Done : MoveResult.Tired;
                    break;
            }
            return MoveResult.Running;
        }

        private void Circle(float deltaTime)
        {
            Vector3 fromHero = -ToHero;
            if (fromHero.sqrMagnitude < 0.01f) fromHero = Vector3.forward;
            // A point a little further along the circle, wherever the hero runs.
            Vector3 goal = World.Player.Position + Quaternion.Euler(0, 40 * side, 0) * fromHero.normalized * circleRadius;
            Vector3 way = Flat(goal - Self.Position);
            Brain.MoveTo(Self.Position + Vector3.ClampMagnitude(way, circleSpeed * deltaTime));
            Brain.Turn(ToHero, deltaTime, 3);
            stingLeft -= deltaTime;
            // The last ones have to land before the dive begins.
            if (stingLeft > 0 || age > circleSeconds - stingWarning * 0.6f) return;
            stingLeft = stingPause;
            // Aims ahead, so standing still and running straight on are both wrong.
            Vector3 target = World.Player.Position + Flat(World.Player.Velocity) * (stingWarning * Random.Range(0, 0.9f));
            shots.Drop(target, 1, stingRadius, 0, stingWarning, 0, stingDamage, World.Arena);
            Brain.Report(BossAction.Sting, Self.Position, Self.Data.bodyRadius);
        }

        private void Aim(float deltaTime)
        {
            float progress = age / warning, width = Self.Data.bodyRadius * 2;
            Self.Lift = Mathf.Lerp(height, 1.4f, progress);
            Self.Tilt = -20 * Mathf.Clamp01(progress * 2);
            if (progress < 0.6f)
            {
                Brain.Turn(ToHero, deltaTime, 6);
                diveLength = ToHero.magnitude + overshoot;
            }
            direction = Self.transform.forward;
            Vector3 end = World.Arena.Clamp(Self.Position + direction * diveLength, Self.Data.bodyRadius);
            float length = Flat(end - Self.Position).magnitude;
            GetMark(0).ShowStrip(Self.Position, direction, length + width / 2, width, progress);
            if (progress < 1) return;
            HideMarks();
            diveLength = length;
            travelled = 0;
            hasHit = false;
            Brain.Report(BossAction.Dive, Self.Position, Self.Data.bodyRadius);
            Enter(Step.Dive);
        }

        private void Dive(float deltaTime)
        {
            float distance = Mathf.Min(diveSpeed * deltaTime, diveLength - travelled);
            // Looks at the whole step, so a slow frame cannot jump over the hero.
            float along = Mathf.Clamp(Vector3.Dot(ToHero, direction), 0, distance);
            if (!hasHit && (ToHero - direction * along).magnitude <= Self.Data.bodyRadius + World.Player.BodyRadius * 0.6f)
            {
                hasHit = true;
                Brain.Hit(damage, direction * push);
            }
            Brain.MoveTo(Self.Position + direction * distance);
            travelled += distance;
            float t = travelled / Mathf.Max(0.01f, diveLength);
            Self.Lift = 1.4f - Mathf.Sin(t * Mathf.PI) * 1.1f;
            Self.Tilt = 30;
            if (diveLength - travelled > 0.05f) return;
            Enter(--left > 0 && World.Health.IsAlive ? Step.Aim : Step.Land);
        }

        private void Enter(Step next)
        {
            step = next;
            age = 0;
        }
    }
}
