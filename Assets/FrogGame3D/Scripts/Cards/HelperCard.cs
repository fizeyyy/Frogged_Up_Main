using UnityEngine;

namespace FroggedUp
{
    /// <summary>The first level unlocks a kind of helper frog, every further level adds another one of it. The level sinks again when a frog leaves.</summary>
    [CreateAssetMenu(menuName = "Frogged Up 3D/Cards/Helper Card", fileName = "New Helper Card")]
    public class HelperCard : RunCard
    {
        [Header("Effect")]
        public HelperFrogData frog;
        [Tooltip("Shown on the first card.")]
        [TextArea] public string unlockText;
        [Tooltip("Shown afterwards.")]
        [TextArea] public string furtherText = "One more joins you";

        public override int MaximumLevel => frog.maximumCount;
        public override string Describe(int nextLevel, CardDeck deck) => (nextLevel <= 1 ? unlockText : furtherText)
            + (deck.GetStay(frog) > 0 ? $"\nStays {Mathf.RoundToInt(deck.GetStay(frog))} seconds" : "");
        public override bool Trains(HelperFrogData kind) => kind == frog;
        public override void Apply(CardContext context) => context.Squad.Add(frog, context.IsFromStart);
    }
}
