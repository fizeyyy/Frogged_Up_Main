using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Improves one stat for the rest of the run.</summary>
    [CreateAssetMenu(menuName = "Frogged Up 3D/Cards/Stat Card", fileName = "New Stat Card")]
    public class StatCard : RunCard
    {
        /// <summary>A word that is only shown while its card is owned.</summary>
        [Serializable]
        public class Mention
        {
            public RunCard card;
            public string word;
        }

        [Header("Effect")]
        public RunStat stat;
        [Tooltip("Added at every level. 0.2 = 20%, except for health, shurikens and chains, which are whole points.")]
        public float amount = 0.2f;
        [Tooltip("{0} is replaced by the amount, {1} by the words below.")]
        [TextArea] public string description = "+{0}%";
        [Tooltip("What {1} lists. Only the words of cards taken in this run are shown.")]
        public List<Mention> mentions = new List<Mention>();
        [Tooltip("Counts for the next level of these frogs. Leave empty for upgrades that help all frogs or the hero.")]
        public List<HelperFrogData> trains = new List<HelperFrogData>();
        [SerializeField, Min(1)] private int maximumLevel = 5;

        public override int MaximumLevel => maximumLevel;

        public override string Describe(int nextLevel, CardDeck deck) => string.Format(CultureInfo.InvariantCulture, description,
            Mathf.RoundToInt(RunStats.IsPoints(stat) ? amount : amount * 100), ListMentions(deck));

        public override bool Trains(HelperFrogData frog) => trains.Contains(frog);

        /// <summary>Such as "bombs, frost and gold".</summary>
        private string ListMentions(CardDeck deck)
        {
            List<string> words = mentions.FindAll(mention => deck.GetLevel(mention.card) > 0).ConvertAll(mention => mention.word);
            if (words.Count < 2) return string.Concat(words);
            int last = words.Count - 1;
            return $"{string.Join(", ", words.GetRange(0, last))} and {words[last]}";
        }

        public override void Apply(CardContext context) => context.Stats.Add(stat, amount);
    }
}
