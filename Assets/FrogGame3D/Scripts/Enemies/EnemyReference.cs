using UnityEngine;

namespace FroggedUp
{
    /// <summary>Remembers one bug safely: bugs are reused, so a plain reference could suddenly mean another one.</summary>
    public readonly struct EnemyReference
    {
        private readonly Enemy enemy;
        private readonly int id;

        public EnemyReference(Enemy target)
        {
            enemy = target;
            id = target != null ? target.SpawnId : 0;
        }

        /// <summary>The bug while it lives, otherwise null.</summary>
        public Enemy Current => enemy != null && enemy.SpawnId == id && enemy.IsAlive ? enemy : null;
    }
}
