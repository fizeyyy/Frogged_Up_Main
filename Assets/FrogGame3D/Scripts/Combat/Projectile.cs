using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Flies straight ahead and cuts through a number of bugs. Moved by ShotSystem.</summary>
    public class Projectile : MonoBehaviour
    {
        // Never further per step than this, so a slow frame cannot jump over a bug.
        private const float LongestStep = 0.4f;

        [SerializeField] private Transform visual;
        [SerializeField] private TrailRenderer trail;
        [SerializeField, Min(0.05f)] private float radius = 0.35f;
        [Tooltip("Degrees per second around the upright axis.")]
        [SerializeField] private float spin = 1100f;

        private readonly HashSet<int> hits = new HashSet<int>();
        private readonly List<Enemy> found = new List<Enemy>();
        private DamageInfo hit;
        private Vector3 velocity;
        private float distanceLeft;
        private int pierceLeft;

        public Projectile Prefab { get; private set; }

        public void Launch(Projectile prefab, Vector3 position, Vector3 direction, float speed, float range, int pierce, in DamageInfo damage)
        {
            Prefab = prefab;
            direction.y = 0;
            velocity = direction.normalized * speed;
            distanceLeft = range;
            pierceLeft = pierce;
            hit = damage;
            hit.direction = direction;
            hits.Clear();
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
            if (trail != null) trail.Clear();
        }

        /// <summary>Returns true when the projectile is used up.</summary>
        public bool Tick(EnemySystem enemies, float deltaTime)
        {
            visual.Rotate(0, spin * deltaTime, 0, Space.Self);
            float distance = velocity.magnitude * deltaTime;
            int steps = Mathf.Max(1, Mathf.CeilToInt(distance / LongestStep));
            for (int i = 0; i < steps; i++)
            {
                transform.position += velocity * (deltaTime / steps);
                enemies.Find(transform.position, radius, found);
                foreach (Enemy enemy in found)
                {
                    if (!hits.Add(enemy.SpawnId)) continue;
                    enemies.Damage(enemy, hit);
                    if (--pierceLeft <= 0) return true;
                }
            }
            distanceLeft -= distance;
            return distanceLeft <= 0;
        }
    }
}
