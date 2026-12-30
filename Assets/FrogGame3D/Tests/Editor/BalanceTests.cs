using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FroggedUp.Tests
{
    /// <summary>The dials of the Master Balance.</summary>
    public class BalanceTests
    {
        private PondBalance balance;
        private RunConfig run;

        [SetUp]
        public void SetUp()
        {
            balance = ScriptableObject.CreateInstance<PondBalance>();
            run = AssetDatabase.LoadAssetAtPath<RunConfig>("Assets/FrogGame3D/Data/RunConfig.asset");
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(balance);

        [Test]
        public void DialsAtOneChangeNothing()
        {
            for (int level = 1; level <= run.LevelCount; level++)
            {
                float health = 1 + run.healthPerPond * (level - 1), damage = 1 + run.damagePerPond * (level - 1);
                Assert.AreEqual(health, balance.GetBossHealth(run, level), 0.0001f);
                Assert.AreEqual(damage, balance.GetBossDamage(run, level), 0.0001f);
                foreach (float minutes in new[] { 0f, 2.5f, 10f })
                {
                    Assert.AreEqual(run.health.Evaluate(minutes) * health, balance.GetBugHealth(run, level, minutes), 0.0001f);
                    Assert.AreEqual(run.damage.Evaluate(minutes) * damage, balance.GetBugDamage(run, level, minutes), 0.0001f);
                }
            }
        }

        [Test]
        public void DifficultyScalesOnlyTheGrowth()
        {
            float normal = balance.GetBossHealth(run, 5) - 1;
            balance.difficulty = 2;
            Assert.AreEqual(1, balance.GetBossHealth(run, 1), 0.0001f);
            Assert.AreEqual(1 + normal * 2, balance.GetBossHealth(run, 5), 0.0001f);
            // Bugs begin with less than their full damage, and a harder game must not make them weaker there.
            Assert.AreEqual(run.damage.Evaluate(0), balance.GetBugDamage(run, 1, 0), 0.0001f);
            Assert.Greater(balance.GetBugDamage(run, 1, 1), run.damage.Evaluate(1));
            balance.difficulty = 0;
            Assert.AreEqual(1, balance.GetBugHealth(run, 5, 10), 0.0001f);
            Assert.AreEqual(run.damage.Evaluate(0), balance.GetBugDamage(run, 5, 10), 0.0001f);
            balance.bugHealth = 3;
            Assert.AreEqual(3, balance.GetBugHealth(run, 5, 10), 0.0001f);
            Assert.AreEqual(1, balance.GetBossHealth(run, 5), 0.0001f, "Bosses have a dial of their own");
        }

        [Test]
        public void UpgradePricesFollowTheirDial()
        {
            HeroUpgradeData upgrade = AssetDatabase.LoadAssetAtPath<ProgressionConfig>("Assets/FrogGame3D/Data/Progress/Progression.asset").upgrades.First();
            Assert.AreEqual(upgrade.baseCost, upgrade.GetCost(0, 1));
            Assert.AreEqual(upgrade.baseCost * 2, upgrade.GetCost(0, 2));
            Assert.Greater(upgrade.GetCost(0, 0.01f), 0);
        }

        [Test]
        public void TheGameUsesTheMasterBalance() =>
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<ProgressionConfig>("Assets/FrogGame3D/Data/Progress/Progression.asset").balance);
    }
}
