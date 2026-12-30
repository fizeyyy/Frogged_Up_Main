using System;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Puts the boss of the run into the pond and reports what happens to it.</summary>
    public class BossDirector : MonoBehaviour
    {
        [SerializeField] private EnemySystem enemies;
        [Tooltip("Where the boss appears, seen from the hero.")]
        [SerializeField] private Vector3 startOffset = new Vector3(0, 0, 10);

        public Enemy Boss { get; private set; }
        public bool IsDefeated { get; private set; }
        /// <summary>1 = unhurt.</summary>
        public float HealthShare => Boss != null && !IsDefeated ? Mathf.Clamp01(Boss.Health / Boss.MaximumHealth) : 0;

        public event Action<Enemy> Arrived;
        /// <summary>The boss lost enough health to fight in a new way.</summary>
        public event Action<BossBrain.Phase> PhaseChanged;
        public event Action<Enemy> Defeated;
        /// <summary>The boss did something worth showing. Arguments: what, where, how large, and which way.</summary>
        public event Action<BossAction, Vector3, float, Quaternion> Acted;

        public void Initialize()
        {
            enemies.Killed += enemy =>
            {
                if (enemy != Boss || IsDefeated) return;
                IsDefeated = true;
                Defeated?.Invoke(enemy);
            };
        }

        public void Begin(EnemyData data, Vector3 hero, float healthFactor, float damageFactor, int skippedPhases = 0)
        {
            Boss = enemies.Spawn(data, hero + startOffset, healthFactor, damageFactor);
            if (Boss.Brain is BossBrain brain)
            {
                brain.SkipPhases(skippedPhases);
                brain.Acted = (action, position, size, rotation) => Acted?.Invoke(action, position, size, rotation);
                brain.PhaseChanged = phase => PhaseChanged?.Invoke(phase);
            }
            Arrived?.Invoke(Boss);
        }
    }
}
