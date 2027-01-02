using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    public enum CardCategory { Frog, Player, Combat, Special }

    /// <summary>What a card may change.</summary>
    public class CardContext
    {
        public RunStats Stats { get; }
        public HelperSquad Squad { get; }
        public PlayerHealth Health { get; }
        public HeroSpecials Specials { get; }
        /// <summary>The card is what the hero brings along from the start, so its frog has no time limit.</summary>
        public bool IsFromStart { get; set; }

        public CardContext(RunStats stats, HelperSquad squad, PlayerHealth health, HeroSpecials specials)
        {
            Stats = stats;
            Squad = squad;
            Health = health;
            Specials = specials;
        }
    }

    /// <summary>One upgrade that a level-up can offer. Subclasses decide what it does.</summary>
    public abstract class RunCard : ScriptableObject
    {
        [Header("Presentation")]
        public string title;
        public Sprite icon;
        public CardCategory category;

        [Header("When it is offered")]
        [Tooltip("Compared with the other cards. 0 = never.")]
        [Min(0)] public float weight = 1;
        [Tooltip("The hero level at which it can first appear.")]
        [Min(1)] public int minimumHeroLevel = 1;
        [Tooltip("At least one of these must be owned. Leave empty for no condition.")]
        public List<RunCard> requiresAny = new List<RunCard>();

        /// <summary>How often it can be taken in one run.</summary>
        public abstract int MaximumLevel { get; }
        /// <param name="nextLevel">The level the card would reach, starting at 1.</param>
        /// <param name="deck">Knows what was taken in this run, so that a text never mentions a frog that is not there.</param>
        public abstract string Describe(int nextLevel, CardDeck deck);
        /// <summary>Whether it is made for this kind of frog and counts for its next level.</summary>
        public virtual bool Trains(HelperFrogData frog) => false;
        public abstract void Apply(CardContext context);
    }
}
