using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FroggedUp.Tests
{
    /// <summary>The models of the main frog's ranks.</summary>
    public class HeroLookTests
    {
        private static readonly Color Skin = new Color32(0x6F, 0xBF, 0x3F, 255), Steel = new Color32(0xD5, 0xE1, 0xEA, 255), Cloth = new Color32(0xE8, 0x38, 0x2E, 255);
        private List<HeroLook> looks;

        [SetUp]
        public void SetUp()
        {
            string guid = AssetDatabase.FindAssets("t:ProgressionConfig").First();
            looks = AssetDatabase.LoadAssetAtPath<ProgressionConfig>(AssetDatabase.GUIDToAssetPath(guid)).ranks.Select(rank => rank.look).ToList();
        }

        private static bool Has(Mesh mesh, Color color)
        {
            Color wanted = color.linear;
            return mesh.colors.Any(stored => Mathf.Abs(stored.r - wanted.r) + Mathf.Abs(stored.g - wanted.g) + Mathf.Abs(stored.b - wanted.b) < 0.02f);
        }

        [Test]
        public void EveryRankHasItsOwnCompleteModel()
        {
            CollectionAssert.AllItemsAreNotNull(looks);
            CollectionAssert.AllItemsAreUnique(looks);
            foreach (HeroLook look in looks)
                CollectionAssert.AllItemsAreNotNull(new[] { look.body, look.cape, look.leftArm, look.swordArm, look.leftLeg, look.rightLeg }, look.name);
        }

        [Test]
        public void ShopColoursReachEveryModel()
        {
            foreach (HeroLook look in looks)
            {
                Assert.IsTrue(Has(look.body, Skin), look.name + " skin");
                Assert.IsTrue(Has(look.cape, Cloth), look.name + " cape");
                Assert.IsTrue(Has(look.swordArm, Steel), look.name + " blade");
                Assert.IsFalse(Has(look.body, Steel) || Has(look.leftArm, Steel), look.name + " armour must not take the colour of the blade");
            }
        }
    }
}
