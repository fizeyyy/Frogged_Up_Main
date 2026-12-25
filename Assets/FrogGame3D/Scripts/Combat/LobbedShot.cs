using UnityEngine;

namespace FroggedUp
{
    /// <summary>Flies in an arc to a fixed place, such as a bomb. Moved by ShotSystem.</summary>
    public class LobbedShot : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private TrailRenderer trail;
        [SerializeField] private Vector3 spin = new Vector3(420, 0, 160);

        private Vector3 start;
        private float age, seconds, height;

        public LobbedShot Prefab { get; private set; }
        public Vector3 Target { get; private set; }
        public IShotReceiver Receiver { get; private set; }

        public void Launch(LobbedShot prefab, Vector3 from, Vector3 to, float duration, float arcHeight, IShotReceiver receiver)
        {
            Prefab = prefab;
            Receiver = receiver;
            start = from;
            Target = to;
            seconds = Mathf.Max(0.05f, duration);
            height = arcHeight;
            age = 0;
            transform.position = from;
            if (trail != null) trail.Clear();
        }

        /// <summary>Returns true when it has landed.</summary>
        public bool Tick(float deltaTime)
        {
            age += deltaTime;
            float t = Mathf.Clamp01(age / seconds);
            transform.position = Vector3.Lerp(start, Target, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * height);
            visual.Rotate(spin * deltaTime, Space.Self);
            return t >= 1;
        }
    }
}
