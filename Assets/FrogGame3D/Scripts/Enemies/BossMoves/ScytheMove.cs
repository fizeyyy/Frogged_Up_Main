using UnityEngine;

namespace FroggedUp
{
    /// <summary>Several wide cuts to the front, one after another, with a step towards the hero before each. Behind it is safe.</summary>
    public class ScytheMove : BossMove
    {
        [Tooltip("Cuts in each phase.")]
        [SerializeField] private int[] cuts = { 1, 2, 3 };
        [SerializeField, Min(1)] private float radius = 5f;
        [Tooltip("Width of a cut in degrees.")]
        [SerializeField, Range(30, 300)] private float angle = 150f;
        [SerializeField, Min(0)] private float step = 1.6f;
        [Tooltip("Length of the warning for later cuts, compared with the first.")]
        [SerializeField, Range(0.3f, 1)] private float nextWarning = 0.7f;
        [SerializeField, Min(0)] private float push = 6f;

        private float age;
        private int left, total;

        public override void Begin(int phase)
        {
            age = 0;
            left = total = At(cuts, phase);
        }

        public override MoveResult Tick(float deltaTime)
        {
            age += deltaTime;
            float progress = age / (left == total ? warning : warning * nextWarning);
            // Stops aiming early, so there is time to get behind it.
            if (progress < 0.5f)
            {
                Brain.Turn(ToHero, deltaTime, 3);
                if (ToHero.magnitude > Self.Data.bodyRadius + 1.4f) Brain.MoveTo(Self.Position + Self.transform.forward * (step * deltaTime / (warning * 0.5f)));
            }
            Self.Tilt = Mathf.Lerp(-16, 22, Mathf.InverseLerp(0.85f, 1, progress));
            GetMark(0).ShowCone(Self.Position, Self.transform.forward, radius, angle, progress);
            if (progress < 1) return MoveResult.Running;
            HideMarks();
            Brain.Report(BossAction.Slice, Self.Position, radius, Self.transform.rotation);
            if (ToHero.magnitude <= radius && Vector3.Angle(Self.transform.forward, ToHero) <= angle / 2) Brain.Hit(damage, ToHero.normalized * push);
            age = 0;
            return --left > 0 && World.Health.IsAlive ? MoveResult.Running : MoveResult.Done;
        }
    }
}
