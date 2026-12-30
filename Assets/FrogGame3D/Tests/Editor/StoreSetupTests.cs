using System.Linq;
using FroggedUp.EditorTools;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace FroggedUp.Tests
{
    public class StoreSetupTests
    {
        private const string Mine = "ca-app-pub-1234567890123456";

        private static int CountProblems(string app, string rewarded, string interstitial)
        {
            var ads = ScriptableObject.CreateInstance<AdConfig>();
            ads.android.rewarded = rewarded;
            ads.android.interstitial = interstitial;
            int count = StoreSetup.GetAdProblems(BuildTarget.Android, ads, app).Count;
            Object.DestroyImmediate(ads);
            return count;
        }

        [Test]
        public void WrongAdIdsAreFound()
        {
            Assert.AreEqual(0, CountProblems(Mine + "~1111111111", Mine + "/2222222222", Mine + "/3333333333"));
            Assert.AreEqual(3, CountProblems("ca-app-pub-3940256099942544~3347511713", "", null), "Google's test app and empty units");
            Assert.AreEqual(1, CountProblems(Mine + "/1111111111", Mine + "/2222222222", Mine + "/3333333333"), "An ad unit in place of the app");
            Assert.AreEqual(1, CountProblems(Mine + "~1111111111", Mine + "/2222222222", Mine + "/2222222222"), "The same unit twice");
            Assert.AreEqual(1, CountProblems(Mine + "~1111111111", "ca-app-pub-9999999999999999/2222222222", Mine + "/3333333333"), "Two accounts");
        }

        [Test]
        public void PlaceholderPackageNamesAreRefused()
        {
            Assert.IsTrue(StoreSetup.IsPackageName("com.pondgames.froggedup"));
            foreach (string name in new[] { "", "froggedup", "com.DefaultCompany.2D-URP", "com.yourstudio.froggedup", "com.pond games.frog", "com.pond-games.frog" })
                Assert.IsFalse(StoreSetup.IsPackageName(name), name);
        }

        [Test]
        public void TheFontShowsIndianPrices()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/FrogGame3D/Art/Fonts/LilitaOne SDF.asset");
            var config = AssetDatabase.LoadAssetAtPath<ProgressionConfig>("Assets/FrogGame3D/Data/Progress/Progression.asset");
            foreach (OfferData offer in config.offers.Where(offer => offer.IsPurchase))
            {
                StringAssert.StartsWith("\u20B9", offer.testPrice);
                Assert.IsTrue(font.HasCharacters(offer.testPrice, out uint[] _, true), offer.testPrice);
            }
        }
    }
}
