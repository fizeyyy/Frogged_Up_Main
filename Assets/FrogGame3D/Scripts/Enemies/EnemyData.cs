using UnityEngine;

namespace FroggedUp
{
    /// <summary>One kind of bug.</summary>
    [CreateAssetMenu(menuName = "Frogged Up 3D/Enemy", fileName = "New Enemy")]
    public class EnemyData : ScriptableObject
    {
        public string displayName;
        public Enemy prefab;
        [Tooltip("Giants cannot be frozen, only slowed, and gold makes them drop 1.5 times the coins instead of 3 times.")]
        public bool isGiant;

        [Header("Movement")]
        [Tooltip("Units per second.")]
        [Min(0)] public float moveSpeed = 2.4f;
        [Tooltip("Speed differs by up to this share between bugs, so a swarm does not move as one block.")]
        [Range(0, 0.5f)] public float speedVariation = 0.12f;
        [Tooltip("Degrees per second.")]
        [Min(1)] public float turnSpeed = 400f;
        [Tooltip("Size of the body on the ground. Bugs keep this distance from each other.")]
        [Min(0.05f)] public float bodyRadius = 0.42f;

        [Header("Health")]
        [Min(1)] public float maximumHealth = 15f;
        [Tooltip("Share of a push that the bug ignores. 1 = cannot be pushed.")]
        [Range(0, 1)] public float knockbackResistance;
        [Tooltip("Colour of the splash when it dies.")]
        public Color deathColor = new Color(1f, 0.42f, 0.37f);

        [Header("Attack")]
        [Min(0)] public float attackDamage = 4f;
        [Tooltip("Seconds between two bites.")]
        [Min(0.1f)] public float attackInterval = 1f;
        [Tooltip("Seconds the bug pulls back before it bites. The hero can still get away.")]
        [Min(0.01f)] public float attackWindup = 0.3f;
        [Tooltip("How far a bite reaches beyond the bug's body.")]
        [Min(0)] public float attackReach = 0.4f;

        [Header("Reward")]
        [Min(0)] public int experience = 1;
        [Min(0)] public int coins = 1;
        [Range(0, 1)] public float coinChance = 1f;
        [Tooltip("The experience and coins are spread over this many pickups.")]
        [Min(1)] public int pieces = 1;
    }
}
