using UnityEngine;

namespace FroggedUp
{
    /// <summary>Stamps on the ground. Cracks open like slices of a cake, first here and then in between, so the hero has to dance.</summary>
    public class QuakeMove : BossMove
    {
        [Tooltip("Stamps in each phase.")]
        [SerializeField] private int[] stamps = { 2, 2, 3 };
        [Tooltip("Cracks of one stamp. The gaps between them are just as wide.")]
        [SerializeField, Range(2, 8)] private int cracks = 4;
        [SerializeField, Min(1)] private float radius = 9f;
        [SerializeField, Min(0)] private float push = 5f;

        private float age, start;
        private int left;

        private float Width => 180f / cracks;

        public override void Begin(int phase)
        {
            age = 0;
            left = At(stamps, phase);
            // The hero always stands in the first one.
            start = Quaternion.LookRotation(ToHero.sqrMagnitude > 0.01f ? ToHero : Vector3.forward).eulerAngles.y;
        }

        public override MoveResult Tick(float deltaTime)
        {
            age += deltaTime;
            float progress = age / warning, jump = Mathf.InverseLerp(0.55f, 1, progress);
            Self.Lift = progress < 0.55f ? -0.2f * progress / 0.55f : Mathf.Sin(jump * Mathf.PI) * 1.6f;
            for (int i = 0; i < cracks; i++) GetMark(i).ShowCone(Self.Position, GetDirection(i), radius, Width, progress);
            if (progress < 1) return MoveResult.Running;
            HideMarks();
            Self.Lift = 0;
            Brain.Report(BossAction.Quake, Self.Position, radius);
            bool hit = false;
            for (int i = 0; i < cracks; i++) hit |= Vector3.Angle(GetDirection(i), ToHero) <= Width / 2;
            if (hit && ToHero.magnitude <= radius) Brain.Hit(damage, ToHero.normalized * push);
            age = 0;
            start += Width;
            return --left > 0 && World.Health.IsAlive ? MoveResult.Running : MoveResult.Done;
        }

        private Vector3 GetDirection(int index) => Quaternion.Euler(0, start + index * 360f / cracks, 0) * Vector3.forward;
    }
}
