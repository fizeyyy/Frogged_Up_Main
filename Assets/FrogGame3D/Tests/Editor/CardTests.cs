using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FroggedUp.Tests
{
    /// <summary>What a level-up may offer.</summary>
    public class CardTests
    {
        private const int Choices = 3, Offers = 3000;

        private CardLibrary library;
        private List<HelperCard> frogs;

        [SetUp]
        public void SetUp()
        {
            library = AssetDatabase.LoadAssetAtPath<CardLibrary>("Assets/FrogGame3D/Data/CardLibrary.asset");
            frogs = library.cards.OfType<HelperCard>().ToList();
        }

        /// <summary>Taking the card for real would need a whole battle.</summary>
        private static void SetLevel(CardDeck deck, RunCard card, int level) =>
            ((Dictionary<RunCard, int>)typeof(CardDeck).GetField("levels", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(deck))[card] = level;

        /// <summary>Whether a card belongs to certain frogs only, and none of them is allowed.</summary>
        private bool IsForeign(RunCard card, ICollection<RunCard> equipped)
        {
            if (card is HelperCard) return !equipped.Contains(card);
            return card.requiresAny.Count > 0 && card.requiresAny.All(other => other is HelperCard && !equipped.Contains(other));
        }

        [Test]
        public void OffersNothingForFrogsThatAreNotEquipped()
        {
            foreach (HelperCard first in frogs)
            foreach (HelperCard second in frogs)
            {
                var equipped = new HashSet<RunCard> { first, second };
                var deck = new CardDeck(library, card => card is not HelperCard || equipped.Contains(card));
                var offer = new List<RunCard>();
                for (int i = 0; i < 200; i++)
                {
                    deck.Deal(20, Choices, offer);
                    foreach (RunCard card in offer) Assert.IsFalse(IsForeign(card, equipped), $"{card.title} with {first.title} and {second.title}");
                }
            }
        }

        [Test]
        public void FrogsThatLeaveGoBackIntoTheDeck()
        {
            HelperCard rage = frogs.Single(card => card.title == "Rage Frog");
            StatCard area = library.cards.OfType<StatCard>().Single(card => card.stat == RunStat.Area);
            var deck = new CardDeck(library, _ => true);
            SetLevel(deck, rage, rage.MaximumLevel);
            Assert.IsFalse(deck.IsAvailable(rage, 20), "All of them are there");
            Assert.IsTrue(deck.IsAvailable(area, 20));
            deck.Return(rage.frog);
            Assert.AreEqual(rage.MaximumLevel - 1, deck.GetLevel(rage));
            Assert.IsTrue(deck.IsAvailable(rage, 20));
            for (int i = 0; i < 5; i++) deck.Return(rage.frog);
            Assert.AreEqual(0, deck.GetLevel(rage));
            Assert.IsFalse(deck.IsAvailable(area, 20), "Nobody is left who throws bombs");
        }

        [Test]
        public void TextsNameOnlyWhatIsOwned()
        {
            StatCard area = library.cards.OfType<StatCard>().Single(card => card.stat == RunStat.Area);
            RunCard Frog(string title) => frogs.Single(card => card.title == title);
            RunCard rage = Frog("Rage Frog"), magic = Frog("Magic Frog");
            var deck = new CardDeck(library, _ => true);
            SetLevel(deck, rage, 1);
            Assert.AreEqual("+15% area for bombs", area.Describe(1, deck));
            SetLevel(deck, magic, 1);
            Assert.AreEqual("+15% area for bombs and frost", area.Describe(1, deck));
            SetLevel(deck, Frog("Golden Frog"), 1);
            Assert.AreEqual("+15% area for bombs, frost and gold", area.Describe(1, deck));
        }

        [Test]
        public void EveryConditionIsMentioned()
        {
            foreach (StatCard card in library.cards.OfType<StatCard>().Where(card => card.mentions.Count > 0))
                CollectionAssert.AreEquivalent(card.requiresAny, card.mentions.Select(mention => mention.card), card.title);
        }

        [Test]
        public void HealthIsOfferedOften()
        {
            RunCard health = library.cards.OfType<HealCard>().Single();
            var deck = new CardDeck(library, _ => true);
            var offer = new List<RunCard>();
            int seen = 0;
            for (int i = 0; i < Offers; i++)
            {
                deck.Deal(5, Choices, offer);
                if (offer.Contains(health)) seen++;
            }
            float share = (float)seen / Offers;
            TestContext.WriteLine($"Health is in {share:P0} of the offers.");
            Assert.That(share, Is.InRange(0.25f, 0.5f));
        }

        [Test]
        public void EveryFrogHasEnoughCardsForAllLevels()
        {
            // The rest comes from taking the frog itself again.
            foreach (HelperCard frog in frogs)
                Assert.GreaterOrEqual(library.cards.OfType<StatCard>().Where(card => card.Trains(frog.frog)).Sum(card => card.MaximumLevel), 6, frog.title);
        }

        [Test]
        public void CardsForOneFrogNeedThatFrog()
        {
            foreach (StatCard card in library.cards.OfType<StatCard>().Where(card => card.trains.Count > 0))
                CollectionAssert.AreEquivalent(card.requiresAny.Cast<HelperCard>().Select(other => other.frog), card.trains, card.title);
        }

        [Test]
        public void ChancesTellNewFrogsFromOnesThatAreThere()
        {
            var chances = ScriptableObject.CreateInstance<CardChances>();
            chances.newFrog = 3;
            chances.sameFrog = 0.5f;
            chances.frogUpgrade = 2;
            HelperCard rage = library.cards.OfType<HelperCard>().First(card => card.title == "Rage Frog");
            Assert.AreEqual(3, chances.GetFactor(rage, 0));
            Assert.AreEqual(0.5f, chances.GetFactor(rage, 1));
            Assert.AreEqual(2, chances.GetFactor(library.cards.OfType<StatCard>().First(card => card.trains.Count > 0), 0));
            Object.DestroyImmediate(chances);
        }

        [Test]
        public void ZeroChanceIsNeverOffered()
        {
            CardLibrary copy = Object.Instantiate(library);
            copy.chances = ScriptableObject.CreateInstance<CardChances>();
            copy.chances.newFrog = 0;
            var deck = new CardDeck(copy, _ => true);
            var offer = new List<RunCard>();
            for (int i = 0; i < 200; i++)
            {
                deck.Deal(5, 3, offer);
                Assert.IsFalse(offer.OfType<HelperCard>().Any());
            }
            Object.DestroyImmediate(copy.chances);
            Object.DestroyImmediate(copy);
        }
    }
}
