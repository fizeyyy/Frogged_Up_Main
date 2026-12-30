using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FroggedUp.Tests
{
    /// <summary>What ads pay, and how rarely they interrupt.</summary>
    public class AdTests
    {
        private string path;
        private int day;
        private ProgressionConfig config;

        [SetUp]
        public void SetUp()
        {
            path = Path.Combine(Path.GetTempPath(), "pond_test_" + System.Guid.NewGuid().ToString("N") + ".json");
            day = 100;
            config = AssetDatabase.LoadAssetAtPath<ProgressionConfig>("Assets/FrogGame3D/Data/Progress/Progression.asset");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (string end in new[] { "", ".bak", ".tmp" }) File.Delete(path + end);
        }

        private PlayerAccount Load() => new PlayerAccount(new PondProgress(path), config, () => day);

        [Test]
        public void AdOffersHaveADailyLimitOfTheirOwn()
        {
            OfferData[] offers = config.offers.FindAll(offer => offer.NeedsAd).ToArray();
            Assert.AreEqual(2, offers.Length);
            PlayerAccount account = Load();
            for (int i = 0; i < offers[0].adsPerDay; i++) Assert.AreEqual(PurchaseResult.Done, account.ClaimForAd(offers[0]));
            Assert.AreEqual(PurchaseResult.Unavailable, account.ClaimForAd(offers[0]));
            Assert.AreEqual(offers[0].coins * offers[0].adsPerDay, account.Coins);
            Assert.AreEqual(offers[1].adsPerDay, account.GetAdsLeft(offers[1]));

            day--;
            Assert.IsFalse(Load().IsAvailable(offers[0]));
            day += 2;
            Assert.AreEqual(offers[0].adsPerDay, Load().GetAdsLeft(offers[0]));
        }

        [Test]
        public void AdOffersCannotBeBoughtWithoutAnAd()
        {
            PlayerAccount account = Load();
            foreach (OfferData offer in config.offers.FindAll(offer => offer.NeedsAd)) Assert.AreEqual(PurchaseResult.Unavailable, account.Buy(offer));
            Assert.AreEqual(PurchaseResult.Unavailable, account.ClaimForAd(config.offers.Find(offer => !offer.NeedsAd)));
            Assert.AreEqual(0, account.Coins + account.Diamonds);
        }

        [Test]
        public void OnlyCollectedCoinsAreDoubledAndOnlyOnce()
        {
            PlayerAccount account = Load();
            RunReward reward = account.CompleteRun(new RunResult { won = true, pondLevel = 1, kills = 100, coins = 300, bossDamage = 1 });
            Assert.Greater(reward.levelCoins, 0);
            int coins = account.Coins, diamonds = account.Diamonds;
            Assert.IsTrue(account.DoubleCoins(reward));
            Assert.IsFalse(account.DoubleCoins(reward));
            Assert.AreEqual(coins + 300, Load().Coins);
            Assert.AreEqual(diamonds, account.Diamonds);
        }

        private static AdPacing Pace(out AdConfig rules)
        {
            rules = ScriptableObject.CreateInstance<AdConfig>();
            return new AdPacing(rules, 0);
        }

        private static void Play(AdPacing pacing, int runs, float seconds)
        {
            for (int i = 0; i < runs; i++)
            {
                pacing.StartRun();
                pacing.EndRun(seconds);
            }
        }

        [Test]
        public void InterstitialNeedsRunsAndTime()
        {
            AdPacing pacing = Pace(out AdConfig rules);
            Play(pacing, rules.runsBetween - 1, 100);
            Assert.IsFalse(pacing.IsDue(1000));
            Play(pacing, 1, 100);
            Assert.IsFalse(pacing.IsDue(rules.secondsBetween - 1));
            Assert.IsTrue(pacing.IsDue(rules.secondsBetween));

            pacing.Shown(1000);
            Assert.IsFalse(pacing.IsDue(9000));
            Play(pacing, rules.runsBetween, 100);
            Assert.IsFalse(pacing.IsDue(1000 + rules.secondsBetween - 1));
            Assert.IsTrue(pacing.IsDue(1000 + rules.secondsBetween));
        }

        [Test]
        public void NoInterstitialAfterShortRunsRewardedAdsOrEasyBattles()
        {
            AdPacing pacing = Pace(out AdConfig rules);
            Play(pacing, 5, rules.minimumRunSeconds - 1);
            Assert.IsFalse(pacing.IsDue(9000));
            pacing.StartRun();
            pacing.Watched();
            pacing.EndRun(100);
            Assert.IsFalse(pacing.IsDue(9000));
            // An easy battle is never reported as ended.
            pacing.StartRun();
            Assert.IsFalse(pacing.IsDue(9000));
            Play(pacing, 1, 100);
            Assert.IsTrue(pacing.IsDue(9000));
        }
    }
}
