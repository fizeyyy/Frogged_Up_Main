using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FroggedUp.Tests
{
    /// <summary>Runs the rules of permanent progress against the real config, with a save file of its own.</summary>
    public class PlayerAccountTests
    {
        private const int Levels = 5;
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

        /// <summary>Always reads the file again, like a new session.</summary>
        private PlayerAccount Load() => new PlayerAccount(new PondProgress(path), config, () => day);

        private PlayerAccount Load(int coins, int diamonds, int experience)
        {
            Load();
            var progress = new PondProgress(path);
            progress.Data.coins = coins;
            progress.Data.diamonds = diamonds;
            progress.Data.experience = experience;
            progress.Save();
            return Load();
        }

        private UnlockData Unlock(string id) => config.unlocks.Find(item => item.Id == id);
        private CosmeticData Cosmetic(string id) => config.cosmetics.Find(item => item.Id == id);

        [Test]
        public void NewGameOwnsTwoFrogsGodSlashAndBladeStorm()
        {
            PlayerAccount account = Load();
            CollectionAssert.AreEquivalent(new[] { "frog_common", "frog_speed", "ability_god_slash", "ability_blade_storm" },
                config.unlocks.Where(account.Owns).Select(item => item.Id));
            Assert.IsTrue(config.unlocks.Where(account.Owns).All(account.IsEquipped));
            Assert.AreEqual("frog_common", account.Leader.Id);
            Assert.AreEqual(1, account.Level);
            Assert.AreEqual(0, account.Coins + account.Diamonds);
        }

        [Test]
        public void ConfigIsComplete()
        {
            IEnumerable<string> ids = config.unlocks.Select(item => item.Id).Concat(config.cosmetics.Select(item => item.Id));
            CollectionAssert.AllItemsAreUnique(ids);
            CollectionAssert.AllItemsAreUnique(config.upgrades.Select(item => item.Id));
            foreach (CosmeticSlot slot in System.Enum.GetValues(typeof(CosmeticSlot)))
                Assert.AreEqual(1, config.cosmetics.Count(item => item.slot == slot && item.startsOwned), slot.ToString());
            Assert.IsTrue(config.cosmetics.All(item => item.icon != null));
            Assert.IsTrue(config.unlocks.All(item => item.icon != null && (item.card != null || item.kind == UnlockKind.Ultimate)));
        }

        [Test]
        public void EveryFrogAndSpecialCardNeedsAnUnlock()
        {
            var library = AssetDatabase.LoadAssetAtPath<CardLibrary>("Assets/FrogGame3D/Data/CardLibrary.asset");
            foreach (RunCard card in library.cards.Where(card => card is HelperCard || card is SpecialCard))
                Assert.AreEqual(1, config.unlocks.Count(item => item.card == card), card.title);
        }

        [Test]
        public void LockedContentCannotBeBoughtWithAnyAmountOfMoney()
        {
            PlayerAccount account = Load(100000, 100000, 0);
            Assert.AreEqual(PurchaseResult.Locked, account.Buy(Unlock("frog_rage")));
            Assert.AreEqual(100000, account.Coins);
            Assert.IsFalse(account.Owns(Unlock("frog_rage")));
            Assert.IsFalse(account.Equip(Unlock("frog_rage")));
        }

        [Test]
        public void UnlockIsPaidOnceAndSaved()
        {
            PlayerAccount account = Load(1000, 0, 160);
            Assert.AreEqual(3, account.Level);
            Assert.AreEqual(PurchaseResult.Done, account.Buy(Unlock("frog_rage")));
            Assert.AreEqual(PurchaseResult.AlreadyOwned, account.Buy(Unlock("frog_rage")));
            Assert.AreEqual(400, account.Coins);

            account = Load();
            Assert.AreEqual(400, account.Coins);
            Assert.IsTrue(account.IsEquipped(Unlock("frog_rage")), "Equipped at once, because a slot was free");
        }

        [Test]
        public void NothingIsTakenWithoutEnoughMoney()
        {
            PlayerAccount account = Load(599, 44, 2000);
            Assert.AreEqual(PurchaseResult.NotEnoughCoins, account.Buy(Unlock("frog_rage")));
            Assert.AreEqual(PurchaseResult.NotEnoughDiamonds, account.Buy(Unlock("ability_frog_storm")));
            Assert.AreEqual(PurchaseResult.NotEnoughDiamonds, account.Buy(Cosmetic("skin_golden")));
            Assert.AreEqual(599, account.Coins);
            Assert.AreEqual(44, account.Diamonds);
        }

        [Test]
        public void UpgradesCostMoreEachTimeAndStopAtTheirMaximum()
        {
            HeroUpgradeData upgrade = config.upgrades[0];
            PlayerAccount account = Load(1000000, 0, 0);
            int coins = account.Coins, last = 0;
            for (int i = 0; i < upgrade.maximumLevel; i++)
            {
                int cost = account.GetPrice(upgrade).amount;
                Assert.Greater(cost, last);
                Assert.AreEqual(PurchaseResult.Done, account.Buy(upgrade));
                coins -= cost;
                Assert.AreEqual(coins, account.Coins);
                last = cost;
            }
            Assert.AreEqual(PurchaseResult.Unavailable, account.Buy(upgrade));
            Assert.AreEqual(coins, account.Coins);
            Assert.AreEqual(upgrade.maximumLevel, Load().GetLevel(upgrade));
        }

        [Test]
        public void UpgradesReachTheRun()
        {
            PlayerAccount account = Load(1000, 0, 0);
            HeroUpgradeData sword = config.upgrades.Find(item => item.stat == RunStat.SwordDamage);
            account.Buy(sword);
            account.Buy(sword);
            var stats = new RunStats();
            account.ApplyUpgrades(stats);
            Assert.AreEqual(2 * sword.amountPerLevel, stats.Bonus(RunStat.SwordDamage), 0.0001f);
            Assert.AreEqual(0, stats.Bonus(RunStat.MoveSpeed));
        }

        [Test]
        public void EveryRankPaysOnce()
        {
            PlayerAccount account = Load(100000000, 0, 1000000);
            var reached = new List<HeroRank>();
            account.RankedUp += reached.Add;
            foreach (HeroUpgradeData upgrade in config.upgrades)
                while (account.Buy(upgrade) == PurchaseResult.Done) { }
            CollectionAssert.AreEqual(config.ranks.Skip(1), reached);
            Assert.AreEqual(config.ranks.Sum(rank => rank.diamonds), account.Diamonds);
        }

        [Test]
        public void LoadoutKeepsItsLimits()
        {
            PlayerAccount account = Load(10000, 1000, 1000);
            Assert.AreEqual(7, account.Level);
            account.Buy(Unlock("frog_rage"));
            account.Buy(Unlock("frog_magic"));
            Assert.IsTrue(account.Owns(Unlock("frog_magic")));
            Assert.IsFalse(account.IsEquipped(Unlock("frog_magic")), "Three slots were full");
            Assert.IsFalse(account.Equip(Unlock("frog_magic")));
            Assert.IsTrue(account.Unequip(Unlock("frog_common")));
            Assert.IsTrue(account.Equip(Unlock("frog_magic")));
            Assert.IsTrue(account.MakeLeader(Unlock("frog_magic")));
            Assert.IsFalse(account.IsAvailable(Unlock("frog_common").card));

            account = Load();
            Assert.AreEqual("frog_magic", account.Leader.Id);
            account.Unequip(Unlock("frog_rage"));
            account.Unequip(Unlock("frog_speed"));
            Assert.IsFalse(account.Unequip(Unlock("frog_magic")), "The last frog stays");
            Assert.IsFalse(account.Unequip(Unlock("ability_god_slash")));
        }

        [Test]
        public void CosmeticsAreWornAfterBuyingAndSaved()
        {
            PlayerAccount account = Load(400, 0, 0);
            Assert.IsFalse(account.Wear(Cosmetic("skin_lagoon")));
            Assert.AreEqual(PurchaseResult.Done, account.Buy(Cosmetic("skin_lagoon")));
            Assert.AreEqual(PurchaseResult.AlreadyOwned, account.Buy(Cosmetic("skin_lagoon")));
            Assert.AreEqual(0, account.Coins);
            Assert.AreEqual("skin_lagoon", Load().GetWorn(CosmeticSlot.Skin).Id);
            Assert.IsTrue(account.Wear(Cosmetic("skin_classic")));
            Assert.AreEqual("skin_classic", Load().GetWorn(CosmeticSlot.Skin).Id);
        }

        [Test]
        public void DailyGiftComesOnceADayEvenWhenTheClockIsTurnedBack()
        {
            OfferData gift = config.offers.Find(offer => offer.daily);
            PlayerAccount account = Load();
            Assert.AreEqual(PurchaseResult.Done, account.Buy(gift));
            Assert.AreEqual(PurchaseResult.Unavailable, account.Buy(gift));
            Assert.AreEqual(gift.coins, account.Coins);
            day--;
            Assert.IsFalse(Load().IsAvailable(gift));
            day += 2;
            Assert.IsTrue(Load().IsAvailable(gift));
        }

        [Test]
        public void ExchangingCurrenciesInACircleLosesMoney()
        {
            OfferData[] coins = config.offers.Where(offer => !offer.daily && offer.coins > 0).ToArray(), diamonds = config.offers.Where(offer => !offer.daily && offer.diamonds > 0).ToArray();
            foreach (OfferData a in coins)
            foreach (OfferData b in diamonds)
                Assert.Less((float)a.coins / a.price.amount * b.diamonds / b.price.amount, 1);
        }

        [Test]
        public void WinPaysMoreTheFirstTimeAndMovesOn()
        {
            PlayerAccount account = Load();
            var win = new RunResult { won = true, pondLevel = 1, kills = 100, coins = 300, bossDamage = 1 };
            RunReward reward = account.CompleteRun(win, Levels);
            Assert.AreEqual(180, reward.experience);
            Assert.AreEqual(config.firstWinDiamonds, reward.diamonds);
            Assert.AreEqual(3, reward.levelAfter);
            CollectionAssert.Contains(reward.unlocked, Unlock("frog_rage"));
            Assert.AreEqual(300 + config.GetLevelCoins(2) + config.GetLevelCoins(3), account.Coins);
            Assert.AreEqual(2, Load().GetPondLevel(Levels));
            Assert.AreEqual(config.repeatWinDiamonds, account.CompleteRun(win, Levels).diamonds);

            win.pondLevel = Levels;
            Assert.AreEqual(config.firstWinDiamonds, account.CompleteRun(win, Levels).diamonds);
            Assert.AreEqual(config.repeatWinDiamonds, account.CompleteRun(win, Levels).diamonds);
            Assert.AreEqual(Levels, account.GetPondLevel(Levels));
        }

        [Test]
        public void LossStillPaysAndStaysOnTheLevel()
        {
            PlayerAccount account = Load();
            RunReward reward = account.CompleteRun(new RunResult { pondLevel = 1, kills = 50, coins = 40, bossDamage = 0.5f }, Levels);
            Assert.AreEqual(40, reward.experience);
            Assert.AreEqual(0, reward.diamonds);
            Assert.AreEqual(40, account.Coins);
            Assert.AreEqual(1, account.GetPondLevel(Levels));
        }

        [Test]
        public void OldSaveKeepsItsLevelAndIsPaidOnce()
        {
            File.WriteAllText(path, "{\"level\":4}");
            PlayerAccount account = Load();
            Assert.AreEqual(4, account.GetPondLevel(Levels));
            Assert.AreEqual(3 * config.oldWinCoins, account.Coins);
            Assert.AreEqual(3 * config.firstWinDiamonds, account.Diamonds);
            Assert.Greater(account.Level, 1);
            Assert.AreEqual(account.Coins, Load().Coins);
        }

        [Test]
        public void DamagedValuesAreRepaired()
        {
            Load();
            var progress = new PondProgress(path);
            progress.Data.coins = -50;
            progress.Data.frogs = new List<string> { "frog_golden", "frog_speed", "frog_speed", "unknown" };
            progress.Data.outfit = new List<string> { "skin_golden" };
            progress.Save();
            PlayerAccount account = Load();
            Assert.AreEqual(0, account.Coins);
            Assert.AreEqual(1, account.GetEquippedCount(UnlockKind.Frog));
            Assert.AreEqual("frog_speed", account.Leader.Id);
            Assert.AreEqual("skin_classic", account.GetWorn(CosmeticSlot.Skin).Id);
        }

        [Test]
        public void UnreadableSaveFallsBackToTheBackup()
        {
            PlayerAccount account = Load(500, 0, 0);
            account.Buy(config.upgrades[0]);
            File.WriteAllText(path, "{ broken");
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("could not be read"));
            Assert.AreEqual(500, Load().Coins, "The state before the last change");
        }
    }
}
