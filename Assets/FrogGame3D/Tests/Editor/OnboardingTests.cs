using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace FroggedUp.Tests
{
    /// <summary>The way of a new player through the first battles and purchases, with a save file of its own.</summary>
    public class OnboardingTests
    {
        private string path;
        private ProgressionConfig config;
        private OnboardingConfig Onboarding => config.onboarding;

        [SetUp]
        public void SetUp()
        {
            path = Path.Combine(Path.GetTempPath(), "pond_test_" + System.Guid.NewGuid().ToString("N") + ".json");
            config = AssetDatabase.LoadAssetAtPath<ProgressionConfig>("Assets/FrogGame3D/Data/Progress/Progression.asset");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (string end in new[] { "", ".bak", ".tmp" }) File.Delete(path + end);
        }

        /// <summary>Always reads the file again, like a new session.</summary>
        private PlayerAccount Load() => new PlayerAccount(new PondProgress(path), config, () => 100);

        /// <summary>The poorest possible win: no coins collected and nothing killed but the boss.</summary>
        private static RunReward Win(PlayerAccount account) => account.CompleteOnboardingBattle(new RunResult { won = true, pondLevel = 1, bossDamage = 1 });

        [Test]
        public void EveryStepIsSavedAndPaidByTheRewards()
        {
            Assert.AreEqual(OnboardingStep.FirstBattle, Load().Onboarding);
            RunReward first = Win(Load());
            Assert.AreEqual(Onboarding.firstBattle.playerLevel, first.levelAfter);
            Assert.AreEqual(OnboardingStep.SecondBattle, Load().Onboarding);

            RunReward second = Win(Load());
            CollectionAssert.Contains(second.unlocked, Onboarding.unlock);
            CollectionAssert.Contains(second.outfits, Onboarding.cosmetic);
            PlayerAccount account = Load();
            Assert.AreEqual(OnboardingStep.BuyUnlock, account.Onboarding);
            // Nothing had to be lent.
            Assert.AreEqual(first.coins + first.levelCoins + second.coins + second.levelCoins, account.Coins);
            Assert.GreaterOrEqual(account.Coins, Onboarding.unlock.price.amount + Onboarding.cosmetic.price.amount);

            Assert.AreEqual(PurchaseResult.Done, account.Buy(Onboarding.unlock));
            Assert.IsTrue(account.IsEquipped(Onboarding.unlock));
            account = Load();
            Assert.AreEqual(OnboardingStep.Customize, account.Onboarding);
            Assert.AreEqual(PurchaseResult.Done, account.Buy(Onboarding.cosmetic));
            Assert.IsTrue(account.IsWorn(Onboarding.cosmetic));

            account = Load();
            Assert.AreEqual(OnboardingStep.FinalBattle, account.Onboarding);
            Assert.IsNull(account.OnboardingBattle);
            account.FinishOnboarding();
            Assert.AreEqual(OnboardingStep.Done, Load().Onboarding);
        }

        [Test]
        public void EasyBattlesLeaveTheNormalLevelsAlone()
        {
            Win(Load());
            Win(Load());
            PlayerAccount account = Load();
            Assert.AreEqual(1, account.PondLevel);
            Assert.AreEqual(config.firstWinDiamonds, account.CompleteRun(new RunResult { won = true, pondLevel = 1 }).diamonds);
        }

        [Test]
        public void LostBattleIsRepeated()
        {
            Win(Load());
            Load().CompleteOnboardingBattle(new RunResult { pondLevel = 1, kills = 20, coins = 10, bossDamage = 0.5f });
            Assert.AreEqual(OnboardingStep.SecondBattle, Load().Onboarding);
            Assert.AreEqual(1, Load().PondLevel);
        }

        [Test]
        public void MissingMoneyNeverBlocksTheWay()
        {
            Win(Load());
            Win(Load());
            var progress = new PondProgress(path);
            progress.Data.coins = 0;
            progress.Save();
            PlayerAccount account = Load();
            Assert.AreEqual(PurchaseResult.Done, account.Buy(Onboarding.unlock));
            Assert.AreEqual(PurchaseResult.Done, account.Buy(Onboarding.cosmetic));
        }

        [Test]
        public void LessonsAreRememberedOneByOne()
        {
            Load().Learn(BattleLesson.Move);
            Load().Learn(BattleLesson.LevelUp);
            PlayerAccount account = Load();
            Assert.IsTrue(account.Knows(BattleLesson.Move) && account.Knows(BattleLesson.LevelUp));
            Assert.IsFalse(account.Knows(BattleLesson.SupportFrog) || account.Knows(BattleLesson.GodSlash));
        }

        [TestCase("{\"level\":4}")]
        [TestCase("{\"version\":1,\"level\":1,\"experience\":12}")]
        [TestCase("{\"version\":1,\"level\":1,\"owned\":[\"skin_golden\"]}")]
        public void ExistingPlayersSkipEverything(string save)
        {
            File.WriteAllText(path, save);
            Assert.AreEqual(OnboardingStep.Done, Load().Onboarding);
            Assert.AreEqual(OnboardingStep.Done, Load().Onboarding);
        }

        [Test]
        public void ExistingPlayersKeepOutfitsAboveTheirLevel()
        {
            File.WriteAllText(path, "{\"version\":1,\"level\":1,\"owned\":[\"skin_golden\"],\"outfit\":[\"skin_golden\",\"\",\"\",\"\"]}");
            Assert.AreEqual(1, Load().Level);
            Assert.AreEqual("skin_golden", Load().GetWorn(CosmeticSlot.Skin).Id);
        }

        [Test]
        public void OpenedButNeverPlayedStartsTheOnboarding()
        {
            File.WriteAllText(path, "{\"version\":1,\"level\":1,\"frogs\":[\"frog_common\",\"frog_speed\"]}");
            Assert.AreEqual(OnboardingStep.FirstBattle, Load().Onboarding);
        }

        [Test]
        public void OutfitsOpenStepByStep()
        {
            CosmeticData[] items = config.cosmetics.Where(item => !item.startsOwned).ToArray();
            Assert.IsTrue(items.All(item => item.requiredLevel >= Onboarding.cosmetic.requiredLevel && item.requiredLevel <= config.maximumLevel));
            Assert.Greater(items.Select(item => item.requiredLevel).Distinct().Count(), 8);
            Assert.AreEqual(1, items.Count(item => item.requiredLevel == Onboarding.cosmetic.requiredLevel), "One at a time in the onboarding");
        }

        [Test]
        public void EasyBattlesKeepTheirTimeLimits()
        {
            Assert.LessOrEqual(Onboarding.firstBattle.maximumSeconds, 120);
            Assert.LessOrEqual(Onboarding.secondBattle.maximumSeconds, 180);
            foreach (OnboardingBattle battle in new[] { Onboarding.firstBattle, Onboarding.secondBattle })
            {
                Assert.Less(battle.tiresAfter, battle.maximumSeconds);
                Assert.IsTrue(battle.boss != null && battle.spawns != null);
            }
        }
    }
}
