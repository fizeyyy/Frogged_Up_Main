using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace FroggedUp.Tests
{
    /// <summary>The week of daily rewards: one for every day, and missed days only for ads.</summary>
    public class DailyRewardTests
    {
        private const int First = 100;
        private string path;
        private int day;
        private ProgressionConfig config;

        [SetUp]
        public void SetUp()
        {
            path = Path.Combine(Path.GetTempPath(), "pond_test_" + System.Guid.NewGuid().ToString("N") + ".json");
            day = First;
            config = AssetDatabase.LoadAssetAtPath<ProgressionConfig>("Assets/FrogGame3D/Data/Progress/Progression.asset");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (string end in new[] { "", ".bak", ".tmp" }) File.Delete(path + end);
        }

        /// <summary>Always reads the file again, like a new session.</summary>
        private PlayerAccount Load() => new PlayerAccount(new PondProgress(path), config, () => day);

        private static DailyState[] States(PlayerAccount account, int count) => Enumerable.Range(0, count).Select(account.GetDailyState).ToArray();

        [Test]
        public void EveryDayPaysSomething()
        {
            Assert.AreEqual(7, config.dailyRewards.Count);
            Assert.IsTrue(config.dailyRewards.All(reward => reward.coins + reward.diamonds > 0));
        }

        [Test]
        public void TodayIsPaidOnce()
        {
            PlayerAccount account = Load();
            Assert.IsTrue(account.HasDailyReward);
            Assert.AreEqual(PurchaseResult.Done, account.TakeDaily(0, false));
            Assert.AreEqual(PurchaseResult.Unavailable, account.TakeDaily(0, false));
            Assert.AreEqual(PurchaseResult.Unavailable, account.TakeDaily(0, true));
            account = Load();
            Assert.IsFalse(account.HasDailyReward);
            Assert.AreEqual(config.dailyRewards[0].coins, account.Coins);
            Assert.AreEqual(config.dailyRewards[0].diamonds, account.Diamonds);
        }

        [Test]
        public void MissedDayNeedsAnAdAndTodayDoesNot()
        {
            Load().TakeDaily(0, false);
            day += 2;
            PlayerAccount account = Load();
            CollectionAssert.AreEqual(new[] { DailyState.Taken, DailyState.Missed, DailyState.Today, DailyState.Coming }, States(account, 4));
            Assert.AreEqual(PurchaseResult.Unavailable, account.TakeDaily(1, false));
            Assert.AreEqual(PurchaseResult.Unavailable, account.TakeDaily(3, true), "Not even an ad opens tomorrow");
            Assert.AreEqual(PurchaseResult.Done, account.TakeDaily(2, false));
            Assert.IsTrue(account.HasMissedDays);
            Assert.AreEqual(PurchaseResult.Done, account.TakeDaily(1, true));
            Assert.AreEqual(PurchaseResult.Unavailable, account.TakeDaily(1, true));
            Assert.IsFalse(Load().HasMissedDays);
            Assert.AreEqual(config.dailyRewards.Take(3).Sum(reward => reward.coins), account.Coins);
            Assert.AreEqual(config.dailyRewards.Take(3).Sum(reward => reward.diamonds), account.Diamonds);
        }

        [Test]
        public void ANewWeekStartsAfterTheLastDay()
        {
            for (int i = 0; i < 7; i++, day++) Assert.AreEqual(PurchaseResult.Done, Load().TakeDaily(i, false));
            PlayerAccount account = Load();
            Assert.AreEqual(0, account.DailyDay);
            CollectionAssert.AreEqual(new[] { DailyState.Today, DailyState.Coming }, States(account, 2));
            Assert.AreEqual(PurchaseResult.Done, account.TakeDaily(0, false));
            day++;
            CollectionAssert.AreEqual(new[] { DailyState.Taken, DailyState.Today, DailyState.Coming }, States(Load(), 3));
        }

        [Test]
        public void AfterALongBreakTheWeekStartsAgain()
        {
            Load().TakeDaily(0, false);
            day += 30;
            PlayerAccount account = Load();
            Assert.AreEqual(DailyState.Today, account.GetDailyState(0));
            Assert.IsFalse(account.HasMissedDays);
        }

        [Test]
        public void TheWeekWaitsForTheFirstReward()
        {
            Load();
            day += 3;
            Assert.AreEqual(DailyState.Today, Load().GetDailyState(0));
        }

        [Test]
        public void TurningTheClockBackPaysNothing()
        {
            Load().TakeDaily(0, false);
            day--;
            PlayerAccount account = Load();
            Assert.IsFalse(account.HasDailyReward || account.HasMissedDays);
            for (int i = 0; i < 7; i++) Assert.AreEqual(PurchaseResult.Unavailable, account.TakeDaily(i, true));
        }
    }
}
