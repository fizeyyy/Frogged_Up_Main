using System;
using System.Collections.Generic;
using FrogGame;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>
    /// Owns every bug in the pond: moves them all in one loop, lets them bite, and takes the damage dealt to them.
    /// No physics and no path finding, so hundreds of bugs stay cheap on a phone.
    /// </summary>
    public class EnemySystem : MonoBehaviour
    {
        [Tooltip("How firmly bugs push each other apart, in units per second.")]
        [SerializeField, Min(0)] private float separation = 3.5f;

        private readonly List<Enemy> active = new List<Enemy>();
        private readonly List<Enemy> dying = new List<Enemy>();
        private readonly List<Enemy> neighbours = new List<Enemy>();
        private readonly Dictionary<EnemyData, ComponentPool<Enemy>> pools = new Dictionary<EnemyData, ComponentPool<Enemy>>();
        private readonly SpatialGrid grid = new SpatialGrid(1.5f);
        private float largestBody, holdLeft;
        private Arena arena;
        private PlayerMotor player;
        private PlayerHealth health;
        private EnemyWorld world;

        /// <summary>Living bugs only.</summary>
        public IReadOnlyList<Enemy> Active => active;

        /// <summary>Strength of bugs that appear from now on.</summary>
        public float HealthFactor { get; set; } = 1;
        public float DamageFactor { get; set; } = 1;
        /// <summary>Not for giants.</summary>
        public float SpeedFactor { get; set; } = 1;

        /// <summary>Raised for every hit, including the last one.</summary>
        public event Action<Enemy, DamageInfo> Hurt;
        public event Action<Enemy> Killed;
        public event Action<Enemy> Spawned;

        public void Initialize(Arena pond, PlayerMotor hero, PlayerHealth heroHealth)
        {
            arena = pond;
            player = hero;
            health = heroHealth;
            world = new EnemyWorld(pond, hero, heroHealth, this);
        }

        /// <summary>Creates bugs ahead of time, so that the first waves cause no stutter.</summary>
        public void Prewarm(EnemyData data, int count)
        {
            if (!pools.ContainsKey(data)) pools.Add(data, new ComponentPool<Enemy>(data.prefab, transform, count));
        }

        public Enemy Spawn(EnemyData data, Vector3 position) => Spawn(data, position, HealthFactor, DamageFactor);

        public Enemy Spawn(EnemyData data, Vector3 position, float healthFactor, float damageFactor)
        {
            Prewarm(data, 0);
            Enemy enemy = pools[data].Get();
            enemy.Spawn(data, position, LookAt(player.Position - position, Quaternion.identity), healthFactor, damageFactor, data.isGiant ? 1 : SpeedFactor);
            if (enemy.Brain != null) enemy.Brain.Begin(enemy, world);
            largestBody = Mathf.Max(largestBody, data.bodyRadius);
            active.Add(enemy);
            Spawned?.Invoke(enemy);
            return enemy;
        }

        /// <summary>Fills the list with every living bug that touches a circle.</summary>
        public void Find(Vector3 center, float radius, List<Enemy> results) => grid.Find(center, radius, largestBody, results);

        /// <summary>The living bug whose body is closest to a point, or null when none touches the circle.</summary>
        public Enemy FindNearest(Vector3 center, float radius)
        {
            Find(center, radius, neighbours);
            Enemy best = null;
            float nearest = float.MaxValue;
            foreach (Enemy enemy in neighbours)
            {
                float distance = (enemy.Position - center).magnitude - enemy.Data.bodyRadius;
                if (distance >= nearest) continue;
                nearest = distance;
                best = enemy;
            }
            return best;
        }

        /// <summary>Returns true when this hit killed the bug.</summary>
        public bool Damage(Enemy enemy, DamageInfo hit)
        {
            if (!enemy.IsAlive || hit.amount <= 0) return false;
            float factor = enemy.GetDamageFactor(hit.kind, hit.direction);
            if (factor <= 0) return false;
            hit.amount *= factor;
            hit.blocked = enemy.Brain != null && enemy.Brain.IsBlocked(hit.kind, hit.direction);
            hit.bubble = enemy.GetBubbleEffect(hit.kind);
            enemy.ApplyDamage(hit);
            Hurt?.Invoke(enemy, hit);
            if (enemy.IsAlive) return false;

            // The order does not matter, and this is faster than closing the gap.
            int index = active.IndexOf(enemy);
            active[index] = active[active.Count - 1];
            active.RemoveAt(active.Count - 1);
            if (enemy.Brain != null) enemy.Brain.End();
            dying.Add(enemy);
            Killed?.Invoke(enemy);
            return true;
        }

        /// <summary>No bug moves or bites for a moment.</summary>
        public void Hold(float seconds) => holdLeft = Mathf.Max(holdLeft, seconds);

        /// <summary>Every bug falls over at once. Gives no rewards and raises no events.</summary>
        public void Clear()
        {
            foreach (Enemy enemy in active)
            {
                if (enemy.Brain != null) enemy.Brain.End();
                enemy.ApplyDamage(new DamageInfo { amount = enemy.Health, direction = enemy.Position - player.Position, knockback = 14 });
                dying.Add(enemy);
            }
            active.Clear();
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0) return;
            grid.Rebuild(active);
            holdLeft -= deltaTime;
            Vector3 target = player.Position;
            for (int i = 0; i < active.Count && holdLeft <= 0; i++)
            {
                Enemy enemy = active[i];
                if (enemy.Brain == null)
                {
                    Move(enemy, target, deltaTime);
                    continue;
                }
                enemy.Brain.Tick(deltaTime);
                enemy.Animate(deltaTime);
            }

            for (int i = dying.Count - 1; i >= 0; i--)
            {
                Enemy enemy = dying[i];
                if (!enemy.AnimateDeath(deltaTime)) continue;
                dying.RemoveAt(i);
                pools[enemy.Data].Release(enemy);
            }
        }

        private void Move(Enemy enemy, Vector3 target, float deltaTime)
        {
            Vector3 position = enemy.Position;
            Vector3 toTarget = target - position;
            toTarget.y = 0;
            float distance = toTarget.magnitude;
            float touching = enemy.Data.bodyRadius + player.BodyRadius;

            Vector3 step = Vector3.zero;
            // A bug that is flying back does not walk.
            bool pushed = enemy.Knockback.sqrMagnitude > 1, stopped = pushed || enemy.IsFrozen;
            if (distance > touching && !stopped) step = toTarget / distance * Mathf.Min(enemy.Speed * deltaTime, distance - touching);
            step += enemy.Knockback * deltaTime;
            step += Separate(enemy, position) * (separation * deltaTime);
            position += step;

            // Bugs crowd around the hero, never inside it.
            Vector3 away = position - target;
            away.y = 0;
            if (away.sqrMagnitude < touching * touching)
                position = target + (away.sqrMagnitude > 1e-6f ? away.normalized : Vector3.forward) * touching;

            Quaternion rotation = enemy.IsFrozen ? enemy.transform.rotation : Quaternion.RotateTowards(enemy.transform.rotation,
                LookAt(toTarget, enemy.transform.rotation), enemy.Data.turnSpeed * deltaTime);
            enemy.Place(arena.Clamp(position, enemy.Data.bodyRadius), rotation);

            bool inReach = health.IsAlive && !pushed && distance <= touching + enemy.Data.attackReach;
            if (enemy.TickAttack(inReach, deltaTime)) health.TakeDamage(enemy.Data.attackDamage * enemy.DamageScale);
            enemy.Animate(deltaTime);
        }

        /// <summary>A push away from every overlapping bug, at most 1 long.</summary>
        private Vector3 Separate(Enemy enemy, Vector3 position)
        {
            float radius = enemy.Data.bodyRadius;
            grid.Find(position, radius, largestBody, neighbours);
            Vector3 push = Vector3.zero;
            foreach (Enemy other in neighbours)
            {
                if (other == enemy) continue;
                Vector3 offset = position - other.Position;
                offset.y = 0;
                float distance = offset.magnitude, wanted = radius + other.Data.bodyRadius;
                if (distance >= wanted) continue;
                // Two bugs on the same spot need any direction, as long as each takes a different one.
                Vector3 direction = distance > 0.001f ? offset / distance
                    : enemy.GetInstanceID() < other.GetInstanceID() ? Vector3.right : Vector3.left;
                push += direction * (1 - distance / wanted);
            }
            return Vector3.ClampMagnitude(push, 1);
        }

        private static Quaternion LookAt(Vector3 direction, Quaternion fallback)
        {
            direction.y = 0;
            return direction.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(direction) : fallback;
        }
    }
}
