using UnityEngine;

namespace FroggedUp
{
    /// <summary>Moves the main frog across the pond and turns it the way it runs.</summary>
    public class PlayerMotor : MonoBehaviour
    {
        [SerializeField] private HeroData data;
        [SerializeField] private HeroView view;

        private HeroInput input;
        private RunStats stats;
        private Arena arena;
        private Vector3 facing;
        private float facingLeft, slowdown = 1;

        public Vector3 Position => transform.position;
        public Vector3 Velocity { get; private set; }
        public float BodyRadius => data.bodyRadius;

        /// <summary>Looks in a direction for a moment, whichever way the frog runs. Used by attacks.</summary>
        public void Face(Vector3 direction, float seconds)
        {
            facing = direction;
            facingLeft = seconds;
        }

        /// <summary>Throws the frog in a direction, in units per second. It catches itself quickly.</summary>
        public void Push(Vector3 velocity)
        {
            if (velocity.sqrMagnitude > 0) Velocity = velocity;
        }

        /// <summary>Slower for the next frame. The strongest slowdown counts.</summary>
        /// <param name="factor">1 = normal speed.</param>
        public void Slow(float factor) => slowdown = Mathf.Min(slowdown, factor);

        /// <summary>Places the frog, but never outside the pond.</summary>
        public void MoveTo(Vector3 position) => transform.position = arena.Clamp(position, data.bodyRadius);

        public void Initialize(HeroInput heroInput, Arena pond, RunStats runStats)
        {
            stats = runStats;
            input = heroInput;
            arena = pond;
            Velocity = Vector3.zero;
        }

        public void Tick(float deltaTime)
        {
            // The camera never turns, so screen up is always world forward.
            Vector2 wish = input.Move;
            float moveSpeed = data.moveSpeed * stats.Factor(RunStat.MoveSpeed) * slowdown;
            slowdown = 1;
            Velocity = Vector3.MoveTowards(Velocity, new Vector3(wish.x, 0, wish.y) * moveSpeed, data.acceleration * deltaTime);
            transform.position = arena.Clamp(transform.position + Velocity * deltaTime, data.bodyRadius);

            facingLeft -= deltaTime;
            Vector3 look = facingLeft > 0 ? facing : new Vector3(wish.x, 0, wish.y);
            if (look.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(look), data.turnSpeed * (facingLeft > 0 ? 2 : 1) * deltaTime);
            view.Tick(Velocity.magnitude / Mathf.Max(0.01f, moveSpeed), deltaTime);
        }
    }
}
