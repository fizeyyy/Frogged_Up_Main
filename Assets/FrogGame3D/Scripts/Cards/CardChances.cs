using UnityEngine;

namespace FroggedUp
{
    /// <summary>
    /// How often each group of cards comes up at a level-up. Multiplies the weight of the single cards, which the Master Balance lists.
    /// Its inspector shows the chances that result.
    /// </summary>
    [CreateAssetMenu(menuName = "Frogged Up 3D/Cards/Card Chances", fileName = "CardChances")]
    public class CardChances : ScriptableObject
    {
        [Header("Frogs (1 = normal, 2 = twice as likely, 0 = never)")]
        [Tooltip("An equipped frog that is not in the battle right now, also when it was there before and has left.")]
        [Min(0)] public float newFrog = 1;
        [Tooltip("One more of a frog that is already there.")]
        [Min(0)] public float sameFrog = 1;
        [Tooltip("Upgrades for one kind of frog, such as bomb damage. They count for its next level.")]
        [Min(0)] public float frogUpgrade = 1;
        [Tooltip("Upgrades for all frogs, such as Hungry Frogs.")]
        [Min(0)] public float allFrogs = 1;

        [Header("Everything else")]
        [Tooltip("Sword, speed and critical hits.")]
        [Min(0)] public float hero = 1;
        [Tooltip("Health at once.")]
        [Min(0)] public float health = 1;
        [Tooltip("Upgrades for all attacks, such as Shove.")]
        [Min(0)] public float combat = 1;
        [Tooltip("Special attacks and their upgrades.")]
        [Min(0)] public float special = 1;

        /// <param name="level">How often the card was taken. 0 for a frog that is not there.</param>
        public float GetFactor(RunCard card, int level)
        {
            if (card is HelperCard) return level == 0 ? newFrog : sameFrog;
            if (card is HealCard) return health;
            if (card is StatCard stat && stat.trains.Count > 0) return frogUpgrade;
            return card.category switch
            {
                CardCategory.Frog => allFrogs,
                CardCategory.Player => hero,
                CardCategory.Special => special,
                _ => combat
            };
        }
    }
}
