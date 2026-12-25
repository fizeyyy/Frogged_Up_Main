using UnityEngine;

namespace FroggedUp
{
    /// <summary>Something on the ground that flies to the hero when it comes near. Moved by PickupSystem.</summary>
    public class Pickup : MonoBehaviour
    {
        private const float PopSeconds = 0.35f;

        [SerializeField] private Transform visual;
        [SerializeField] private float spin = 200f;
        [SerializeField] private float restHeight = 0.4f;

        private Vector3 start, rest;
        private float age, speed, size;

        public int Value { get; private set; }
        public bool IsChasing { get; private set; }

        public void Spawn(Vector3 from, Vector3 to, int value)
        {
            start = from;
            rest = to;
            Value = value;
            // More valuable ones are bigger.
            size = 1 + 0.35f * Mathf.Log(value, 3);
            age = speed = 0;
            IsChasing = false;
            transform.position = from;
            Tick(Vector3.zero, 0, 0);
        }


        /// <summary>Returns true when the hero has it.</summary>
        public bool Tick(Vector3 hero, float magnetRadius, float deltaTime)
        {
            age += deltaTime;
            visual.Rotate(0, spin * deltaTime, 0, Space.World);
            float t = Mathf.Clamp01(age / PopSeconds);
            visual.localScale = Vector3.one * (size * Mathf.Lerp(0.4f, 1, t));
            if (t < 1)
            {
                transform.position = Vector3.Lerp(start, rest, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 1.4f + restHeight);
                return false;
            }

            Vector3 goal = hero + Vector3.up * 0.8f, offset = goal - transform.position;
            if (!IsChasing)
            {
                transform.position = rest + Vector3.up * (restHeight + Mathf.Sin(age * 3) * 0.08f);
                Vector3 ground = hero - rest;
                IsChasing = ground.x * ground.x + ground.z * ground.z <= magnetRadius * magnetRadius;
                return false;
            }
            // Ever faster, so it always catches the hero.
            speed += 45 * deltaTime;
            float step = speed * deltaTime;
            if (offset.magnitude <= step + 0.3f) return true;
            transform.position += offset.normalized * step;
            return false;
        }
    }
}
