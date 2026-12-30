using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Knows the cards taken in this run and deals new offers.</summary>
    public class CardDeck
    {
        private readonly CardLibrary library;
        private readonly Dictionary<RunCard, int> levels = new Dictionary<RunCard, int>();
        private readonly List<RunCard> candidates = new List<RunCard>();

        private readonly System.Predicate<RunCard> allowed;

        /// <param name="isAllowed">Cards for which this is false never appear, such as frogs the player has not equipped.</param>
        public CardDeck(CardLibrary cardLibrary, System.Predicate<RunCard> isAllowed)
        {
            library = cardLibrary;
            allowed = isAllowed;
        }

        public int GetLevel(RunCard card) => levels.TryGetValue(card, out int level) ? level : 0;

        public void Take(RunCard card, CardContext context)
        {
            levels[card] = GetLevel(card) + 1;
            card.Apply(context);
        }

        /// <summary>A frog left: its card can be dealt again, and cards that need this frog no longer appear.</summary>
        public void Return(HelperFrogData frog)
        {
            foreach (RunCard card in levels.Keys)
            {
                if (card is not HelperCard helper || helper.frog != frog) continue;
                if (levels[card] > 1) levels[card]--;
                else levels.Remove(card);
                return;
            }
        }

        /// <summary>Fills the list with different cards. It is only shorter than asked for when nothing at all is left.</summary>
        /// <param name="planned">Dealt first, whatever hero level they need. Can be null.</param>
        public void Deal(int heroLevel, int count, List<RunCard> offer, IReadOnlyList<RunCard> planned = null)
        {
            offer.Clear();
            if (planned != null)
                foreach (RunCard card in planned)
                    if (offer.Count < count && !offer.Contains(card) && IsAvailable(card, int.MaxValue)) offer.Add(card);
            bool needsFrog = library.guaranteeFirstFrog && !OwnsFrog();
            while (offer.Count < count)
            {
                RunCard card = null;
                if (needsFrog && offer.Count == 0) card = Pick(heroLevel, offer, other => other.category == CardCategory.Frog);
                if (card == null) card = Pick(heroLevel, offer, other => CountCategory(offer, other.category) < library.maximumPerCategory);
                if (card == null) card = Pick(heroLevel, offer, _ => true);
                if (card == null && library.fallback != null && !offer.Contains(library.fallback)) card = library.fallback;
                if (card == null) break;
                offer.Add(card);
            }
            // Otherwise a guaranteed card would always be on top.
            for (int i = offer.Count - 1; i > 0; i--)
            {
                int other = Random.Range(0, i + 1);
                (offer[i], offer[other]) = (offer[other], offer[i]);
            }
        }

        public bool IsAvailable(RunCard card, int heroLevel)
        {
            if (!allowed(card) || card.weight <= 0 || heroLevel < card.minimumHeroLevel || GetLevel(card) >= card.MaximumLevel) return false;
            if (card.requiresAny.Count == 0) return true;
            foreach (RunCard required in card.requiresAny)
                if (GetLevel(required) > 0) return true;
            return false;
        }

        private RunCard Pick(int heroLevel, List<RunCard> offer, System.Predicate<RunCard> filter)
        {
            candidates.Clear();
            float total = 0;
            foreach (RunCard card in library.cards)
            {
                if (offer.Contains(card) || !IsAvailable(card, heroLevel) || !filter(card)) continue;
                candidates.Add(card);
                total += card.weight;
            }
            if (candidates.Count == 0) return null;
            float roll = Random.value * total;
            foreach (RunCard card in candidates)
            {
                roll -= card.weight;
                if (roll < 0) return card;
            }
            return candidates[candidates.Count - 1];
        }

        private bool OwnsFrog()
        {
            foreach (RunCard card in levels.Keys)
                if (card is HelperCard) return true;
            return false;
        }

        private static int CountCategory(List<RunCard> offer, CardCategory category)
        {
            int count = 0;
            foreach (RunCard card in offer)
                if (card.category == category) count++;
            return count;
        }
    }
}
