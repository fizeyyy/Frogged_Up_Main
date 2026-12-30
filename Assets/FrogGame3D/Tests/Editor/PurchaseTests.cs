using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace FroggedUp.Tests
{
    /// <summary>What is sold for real money, and that nobody pays without getting it.</summary>
    public class PurchaseTests
    {
        private string path;
        private ProgressionConfig config;
        private OfferData[] packs;

        [SetUp]
        public void SetUp()
        {
            path = Path.Combine(Path.GetTempPath(), "pond_test_" + System.Guid.NewGuid().ToString("N") + ".json");
            config = AssetDatabase.LoadAssetAtPath<ProgressionConfig>("Assets/FrogGame3D/Data/Progress/Progression.asset");
            packs = config.offers.Where(offer => offer.IsPurchase).ToArray();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (string end in new[] { "", ".bak", ".tmp" })
            {
                if (File.Exists(path + end)) File.SetAttributes(path + end, FileAttributes.Normal);
                if (Directory.Exists(path + end)) Directory.Delete(path + end);
                File.Delete(path + end);
            }
        }

        private PlayerAccount Load() => new PlayerAccount(new PondProgress(path), config);

        [Test]
        public void PacksAreComplete()
        {
            Assert.IsNotEmpty(packs);
            CollectionAssert.AllItemsAreUnique(packs.Select(pack => pack.productId));
            foreach (OfferData pack in packs)
            {
                // What Google Play accepts. Apple is less strict.
                StringAssert.IsMatch("^[a-z0-9][a-z0-9_.]*$", pack.productId);
                Assert.Greater(pack.coins + pack.diamonds, 0, pack.name);
                Assert.IsFalse(pack.NeedsAd, pack.name);
                Assert.IsNotNull(pack.icon, pack.name);
                Assert.IsNotEmpty(pack.testPrice, pack.name);
            }
        }

        [Test]
        public void PacksCannotBeTakenWithoutTheStore()
        {
            PlayerAccount account = Load();
            foreach (OfferData pack in packs)
            {
                Assert.AreEqual(PurchaseResult.Unavailable, account.Buy(pack));
                Assert.AreEqual(PurchaseResult.Unavailable, account.ClaimForAd(pack));
            }
            foreach (OfferData other in config.offers.Where(offer => !offer.IsPurchase))
                Assert.AreEqual(PurchaseResult.Unavailable, account.Deliver(other, "order"));
            Assert.AreEqual(0, account.Coins + account.Diamonds);
        }

        [Test]
        public void EveryPaymentIsDeliveredOnce()
        {
            PlayerAccount account = Load();
            Assert.AreEqual(PurchaseResult.Done, account.Deliver(packs[0], "first"));
            Assert.AreEqual(PurchaseResult.AlreadyOwned, account.Deliver(packs[0], "first"));
            // The game was closed before the store heard about it.
            Assert.AreEqual(PurchaseResult.AlreadyOwned, Load().Deliver(packs[0], "first"));
            Assert.AreEqual(PurchaseResult.Done, Load().Deliver(packs[0], "second"));
            Assert.AreEqual(packs[0].coins * 2, Load().Coins);
            Assert.AreEqual(packs[0].diamonds * 2, Load().Diamonds);
        }

        [Test]
        public void NothingIsDeliveredWhenTheSaveCannotBeWritten()
        {
            PlayerAccount account = Load();
            // A folder in the place of the temporary file.
            Directory.CreateDirectory(path + ".tmp");
            UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Warning, new System.Text.RegularExpressions.Regex("could not be written"));
            Assert.AreEqual(PurchaseResult.Unavailable, account.Deliver(packs[0], "order"));
            Assert.AreEqual(0, account.Coins + account.Diamonds);
            Directory.Delete(path + ".tmp");
            Assert.AreEqual(PurchaseResult.Done, account.Deliver(packs[0], "order"));
            Assert.AreEqual(packs[0].diamonds, Load().Diamonds);
        }
    }
}
