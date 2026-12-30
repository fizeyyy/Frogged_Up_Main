using UnityEngine;

namespace FroggedUp
{
    /// <summary>How a helper frog chooses its target.</summary>
    public enum TargetRule
    {
        Nearest,
        [Tooltip("The bug with the most other bugs around it.")] Crowd,
        [Tooltip("The nearest bug that is not golden yet.")] NotGolden,
        [Tooltip("A bug in a crowd that is not frozen yet.")] NotFrozen
    }

    /// <summary>One kind of helper frog. What its attack does is decided by the HelperAttack on its prefab.</summary>
    [CreateAssetMenu(menuName = "Frogged Up 3D/Helper Frog", fileName = "New Helper Frog")]
    public class HelperFrogData : ScriptableObject
    {
        [Header("Presentation")]
        public string displayName;
        [Tooltip("One or two words, such as Bomber.")]
        public string role;
        public Sprite icon;
        public HelperFrog prefab;

        [Header("Combat")]
        [Min(0)] public float damage = 10f;
        [Tooltip("Seconds between two attacks.")]
        [Min(0.1f)] public float attackInterval = 1.5f;
        [Tooltip("Reach from the frog, in units.")]
        [Min(1)] public float range = 6f;
        public TargetRule targeting;
        [Tooltip("Lets the swarm know which attack this frog brings.")]
        public AttackKind attackKind = AttackKind.Tongue;

        [Header("Squad")]
        [Tooltip("How many frogs of this kind can follow the hero at once.")]
        [Min(1)] public int maximumCount = 3;
        [Tooltip("Seconds a frog from a card stays. 0 = until the end of the battle. The frog the hero starts with always stays.")]
        [Min(0)] public float staySeconds = 60f;
    }
}
