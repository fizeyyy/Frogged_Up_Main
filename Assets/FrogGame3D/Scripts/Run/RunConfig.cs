using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>The levels with their bosses, and how strong the other bugs become over time.</summary>
    [CreateAssetMenu(menuName = "Frogged Up 3D/Run Config", fileName = "RunConfig")]
    public class RunConfig : ScriptableObject
    {
        [Tooltip("One level for every boss, in order. It is in the pond from the first second, and beating it wins the level.")]
        public List<EnemyData> bosses = new List<EnemyData>();

        [Header("Strength of normal bugs (x = minutes, y = factor)")]
        public AnimationCurve health = AnimationCurve.Linear(0, 1, 10, 3);
        public AnimationCurve damage = AnimationCurve.Linear(0, 1, 10, 1.8f);

        [Header("Every further level")]
        [Tooltip("Added to the health of the boss and all bugs. 0.35 = 35%.")]
        [Min(0)] public float healthPerPond = 0.35f;
        [Min(0)] public float damagePerPond = 0.2f;

        public int LevelCount => bosses.Count;
        /// <summary>After the last boss the first one comes back, stronger.</summary>
        /// <param name="level">Starting at 1.</param>
        public EnemyData GetBoss(int level) => bosses[(level - 1) % bosses.Count];
        /// <summary>How often the player has beaten all bosses before this level.</summary>
        public int GetRound(int level) => (level - 1) / bosses.Count;
    }
}
