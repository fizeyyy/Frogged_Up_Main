using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace FroggedUp.Tests
{
    /// <summary>Levels of the helper frogs within a battle.</summary>
    public class FrogTrainingTests
    {
        private FrogLevelBalance balance;
        private HelperFrogData frog;
        private FrogTraining training;
        private int gold;
        private bool present;

        [SetUp]
        public void SetUp()
        {
            balance = new FrogLevelBalance { cardsPerLevel = 5, prices = new[] { 100, 300 }, staySeconds = 30, damage = 0.2f };
            frog = ScriptableObject.CreateInstance<HelperFrogData>();
            frog.staySeconds = 60;
            gold = 1000;
            present = true;
            training = new FrogTraining(balance, _ => present, price =>
            {
                if (gold < price) return false;
                gold -= price;
                return true;
            });
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(frog);

        private void AddPoints(int count)
        {
            for (int i = 0; i < count; i++) training.AddPoint(frog);
        }

        [Test]
        public void FiveCardsMakeItReadyButNeverBuyIt()
        {
            AddPoints(4);
            Assert.IsFalse(training.IsReady(frog));
            Assert.IsFalse(training.TryLevelUp(frog));
            AddPoints(1);
            Assert.IsTrue(training.IsReady(frog));
            Assert.AreEqual(1, training.GetLevel(frog));
            Assert.AreEqual(1000, gold);
        }

        [Test]
        public void LevelsCostGoldAndMakeFrogsStayLonger()
        {
            Assert.AreEqual(60, training.GetStay(frog));
            AddPoints(6);
            Assert.IsTrue(training.TryLevelUp(frog));
            Assert.AreEqual(900, gold);
            Assert.AreEqual(90, training.GetStay(frog));
            Assert.AreEqual(1.2f, training.GetDamageFactor(frog), 0.0001f);
            Assert.AreEqual(1, training.GetPoints(frog), "The sixth card counts for the next level");
            Assert.IsFalse(training.IsReady(frog));
        }

        [Test]
        public void StopsAtTheHighestLevel()
        {
            AddPoints(5);
            training.TryLevelUp(frog);
            AddPoints(5);
            Assert.IsTrue(training.TryLevelUp(frog));
            Assert.AreEqual(3, training.GetLevel(frog));
            Assert.AreEqual(120, training.GetStay(frog));
            AddPoints(20);
            Assert.IsFalse(training.IsReady(frog));
            Assert.IsFalse(training.TryLevelUp(frog));
            Assert.AreEqual(600, gold);
        }

        [Test]
        public void NothingHappensWithoutEnoughGold()
        {
            gold = 99;
            AddPoints(5);
            Assert.IsFalse(training.TryLevelUp(frog));
            Assert.AreEqual(99, gold);
            Assert.AreEqual(5, training.GetPoints(frog));
            Assert.IsTrue(training.IsReady(frog), "Still offered");
        }

        [Test]
        public void IgnoredOffersComeBackWithTheNextCard()
        {
            AddPoints(5);
            training.Ignore(frog);
            var ready = new List<HelperFrogData>();
            training.FindReady(ready);
            Assert.IsEmpty(ready);
            AddPoints(1);
            Assert.IsTrue(training.IsReady(frog));
        }

        [Test]
        public void OffersWaitWhileTheFrogIsAway()
        {
            AddPoints(5);
            present = false;
            Assert.IsFalse(training.IsReady(frog));
            present = true;
            Assert.IsTrue(training.IsReady(frog));
        }
    }
}
