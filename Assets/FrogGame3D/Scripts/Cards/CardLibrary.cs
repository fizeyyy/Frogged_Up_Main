using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>All cards a run can offer, and how they are dealt.</summary>
    [CreateAssetMenu(menuName = "Frogged Up 3D/Cards/Card Library", fileName = "CardLibrary")]
    public class CardLibrary : ScriptableObject
    {
        public List<RunCard> cards = new List<RunCard>();
        [Tooltip("How often each group of cards comes up. Empty = only the weights of the cards count.")]
        public CardChances chances;
        [Tooltip("Offered when fewer upgrades than choices are left.")]
        public RunCard fallback;
        [Tooltip("Cards of the same category in one offer, while others are available.")]
        [Min(1)] public int maximumPerCategory = 2;
        [Tooltip("Every offer contains a Frog card until the hero owns one.")]
        public bool guaranteeFirstFrog = true;
    }
}
