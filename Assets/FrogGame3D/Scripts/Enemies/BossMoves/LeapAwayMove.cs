using UnityEngine;

namespace FroggedUp
{
    /// <summary>Jumps out of reach as soon as the hero is close, and leaves a web where it stood.</summary>
    public class LeapAwayMove : BossMove
    {
        [SerializeField, Min(1)] private float length = 8.5f;
        [SerializeField, Min(0.1f)] private float flightSeconds = 0.65f;
        [SerializeField, Min(0)] private float height = 3.2f;
        [Tooltip("Optional.")]
        [SerializeField] private WebMove web;

        private float age;
        private bool jumped;
        private Vector3 start, end;

        public override bool IsAway => jumped;

        public override void Begin(int phase)
        {
            age = 0;
            jumped = false;
        }

        public override MoveResult Tick(float deltaTime)
        {
            age += deltaTime;
            Brain.Turn(ToHero, deltaTime, 2);
            if (!jumped)
            {
                Self.Lift = -0.3f * Mathf.Clamp01(age / warning);
                if (age < warning) return MoveResult.Running;
                jumped = true;
                age = 0;
                start = Self.Position;
                end = FindPlace();
                if (web != null) web.Drop(start);
                Brain.Report(BossAction.Leap, start, Self.Data.bodyRadius);
            }
            float t = Mathf.Clamp01(age / flightSeconds);
            Brain.MoveTo(Vector3.Lerp(start, end, t));
            Self.Lift = Mathf.Sin(t * Mathf.PI) * height;
            Self.Tilt = 20 * Mathf.Sin(t * Mathf.PI * 2);
            return t < 1 ? MoveResult.Running : MoveResult.Done;
        }

        /// <summary>Away from the hero, unless the shore is there.</summary>
        private Vector3 FindPlace()
        {
            Vector3 away = -ToHero.normalized, best = start;
            float farthest = -1;
            foreach (float angle in new[] { 0f, 50f, -50f, 100f, -100f })
            {
                Vector3 place = World.Arena.Clamp(start + Quaternion.Euler(0, angle, 0) * away * length, Self.Data.bodyRadius);
                float distance = Flat(place - World.Player.Position).magnitude;
                if (distance <= farthest + 0.5f) continue;
                farthest = distance;
                best = place;
            }
            return best;
        }
    }
}
