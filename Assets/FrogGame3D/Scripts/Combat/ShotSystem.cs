using System.Collections.Generic;
using FrogGame;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Reacts when a lobbed shot comes down.</summary>
    public interface IShotReceiver
    {
        void HandleLanding(Vector3 position);
    }

    /// <summary>Owns and moves everything that flies: straight projectiles that pierce and lobbed shots that land.</summary>
    public class ShotSystem : MonoBehaviour
    {
        private readonly List<Projectile> projectiles = new List<Projectile>();
        private readonly List<LobbedShot> lobs = new List<LobbedShot>();
        private readonly Dictionary<Projectile, ComponentPool<Projectile>> projectilePools = new Dictionary<Projectile, ComponentPool<Projectile>>();
        private readonly Dictionary<LobbedShot, ComponentPool<LobbedShot>> lobPools = new Dictionary<LobbedShot, ComponentPool<LobbedShot>>();
        private EnemySystem enemies;

        public void Initialize(EnemySystem enemySystem) => enemies = enemySystem;

        /// <param name="pierce">Bugs it can hit before it is used up.</param>
        public void Fire(Projectile prefab, Vector3 position, Vector3 direction, float speed, float range, int pierce, in DamageInfo hit)
        {
            Projectile shot = GetPool(projectilePools, prefab).Get();
            shot.Launch(prefab, position, direction, speed, range, pierce, hit);
            projectiles.Add(shot);
        }

        public void Lob(LobbedShot prefab, Vector3 from, Vector3 to, float seconds, float height, IShotReceiver receiver)
        {
            LobbedShot shot = GetPool(lobPools, prefab).Get();
            shot.Launch(prefab, from, to, seconds, height, receiver);
            lobs.Add(shot);
        }

        public void Tick(float deltaTime)
        {
            // Backwards, because finished shots leave the list.
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                Projectile shot = projectiles[i];
                if (!shot.Tick(enemies, deltaTime)) continue;
                projectiles.RemoveAt(i);
                projectilePools[shot.Prefab].Release(shot);
            }
            for (int i = lobs.Count - 1; i >= 0; i--)
            {
                LobbedShot shot = lobs[i];
                if (!shot.Tick(deltaTime)) continue;
                lobs.RemoveAt(i);
                lobPools[shot.Prefab].Release(shot);
                shot.Receiver.HandleLanding(shot.Target);
            }
        }

        private ComponentPool<T> GetPool<T>(Dictionary<T, ComponentPool<T>> pools, T prefab) where T : Component
        {
            if (!pools.TryGetValue(prefab, out ComponentPool<T> pool)) pools.Add(prefab, pool = new ComponentPool<T>(prefab, transform, 4));
            return pool;
        }
    }
}
