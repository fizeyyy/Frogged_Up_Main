using UnityEngine;

namespace FroggedUp
{
    /// <summary>Starting values of the main frog.</summary>
    [CreateAssetMenu(menuName = "Frogged Up 3D/Hero", fileName = "Hero")]
    public class HeroData : ScriptableObject
    {
        [Header("Movement")]
        [Tooltip("Units per second.")]
        [Min(0)] public float moveSpeed = 5.5f;
        [Tooltip("How quickly the frog reaches its speed, in units per second squared.")]
        [Min(1)] public float acceleration = 45f;
        [Tooltip("Degrees per second.")]
        [Min(1)] public float turnSpeed = 900f;
        [Tooltip("Size of the body on the ground. Bugs stop at its edge.")]
        [Min(0.1f)] public float bodyRadius = 0.5f;
        [Tooltip("Coins closer than this fly to the frog.")]
        [Min(0)] public float pickupRadius = 2.8f;

        [Header("Health")]
        [Min(1)] public float maximumHealth = 100f;

        [Header("Sword")]
        [Min(0)] public float swordDamage = 10f;
        [Tooltip("Seconds between two swings.")]
        [Min(0.05f)] public float swordInterval = 0.75f;
        [Tooltip("Reach from the middle of the frog. It swings as soon as a bug is this close.")]
        [Min(0.5f)] public float swordRange = 3f;
        [Tooltip("Width of a swing in degrees. Every bug inside is hit.")]
        [Range(10, 360)] public float swordArc = 160f;
        [Tooltip("Push on every hit, in units per second.")]
        [Min(0)] public float swordKnockback = 7f;
        [Range(0, 1)] public float criticalChance = 0.1f;
        [Min(1)] public float criticalMultiplier = 2f;
    }
}
