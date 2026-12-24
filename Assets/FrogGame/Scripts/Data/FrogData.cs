using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrogGame
{
    public enum TargetingStrategy
    {
        ClosestBug,
        LowestHealth,
        HighestReward,
        ClosestToBottom
    }

    public enum FrogAbilityType
    {
        [Tooltip("Chance on every kill to give the assigned reward.")]
        BonusReward,
        [Tooltip("Chance for a hit to deal damage x value.")]
        CriticalHit,
        [Tooltip("Chance to skip the wait and attack again immediately.")]
        DoubleStrike,
        [Tooltip("Hits also damage bugs within 'radius', for damage x value.")]
        SplashDamage
    }

    [Serializable]
    public class FrogAbility
    {
        public FrogAbilityType type;
        [Tooltip("Chance of the ability triggering. 1 = always. Bonus Reward uses the probability below instead.")]
        [Range(0, 1)] public float chance = 0.1f;
        [Tooltip("Damage multiplier for Critical Hit and Splash Damage.")]
        [Min(0)] public float value = 2f;
        [Tooltip("Splash Damage only: radius in world units.")]
        [Min(0)] public float radius = 1.5f;
        [Tooltip("Bonus Reward only: what is given, how much and how often.")]
        public RewardEntry bonusReward;
    }

    [CreateAssetMenu(menuName = "Game Data/Frog", fileName = "New Frog", order = 0)]
    public class FrogData : GameDataAsset
    {
        [Header("Sprites and Animation")]
        public Sprite frogSprite;
        [Tooltip("Optional. Shown while the tongue is out.")]
        public Sprite attackSprite;
        [Tooltip("Optional. Shown while flung through the air: no ground shadow, pivot in the middle.")]
        public Sprite flySprite;
        [Tooltip("Optional. Frames looped while idle; leave empty to use the built-in breathing animation only.")]
        public Sprite[] idleFrames;
        [Min(0.1f)] public float idleFramesPerSecond = 6f;
        [Tooltip("Optional. Sprite for the tip of the tongue.")]
        public Sprite tongueSprite;
        public Color tongueColor = new Color(1f, 0.47f, 0.57f);
        [Tooltip("Optional. Falls back to the frog sprite.")]
        public Sprite shopIcon;
        [Min(0.1f)] public float visualScale = 1f;

        [Header("Shop")]
        public Rarity rarity;
        [Tooltip("Lower numbers are listed first in the shop.")]
        public int sortOrder;
        [Tooltip("Turn off to hide this frog from the shop without deleting the asset.")]
        public bool availableInShop = true;
        [Tooltip("Currency spent. Empty = coins.")]
        public CurrencyData purchaseCurrency;
        [Min(0)] public double purchaseCost = 25;
        [Tooltip("Price is multiplied by this for every living frog of this type. 1 = fixed price.")]
        [Min(1)] public double costGrowthPerOwned = 1.15;
        [Tooltip("The frog cannot be bought before this stage.")]
        [Min(1)] public int unlockStage = 1;

        [Header("Role")]
        [Tooltip("What the frog does besides damage, on the dock and when flung.")]
        public FrogPower power;
        [Tooltip("One or two words for the shop, such as Bomber.")]
        public string role;
        public Color roleColor = Color.white;

        [Header("Combat")]
        [Tooltip("Rage: damage per tongue hit.")]
        [Min(0)] public double baseDamage = 10;
        [Tooltip("Fire rate: seconds between attacks. Lower is faster.")]
        [Min(0.05f)] public float attackInterval = 1.5f;
        [Tooltip("Reach in world units. The play area is 10 units wide.")]
        [Min(0.5f)] public float attackRange = 6.5f;
        [Tooltip("How fast the tongue travels, in units per second.")]
        [Min(1f)] public float tongueSpeed = 22f;
        public TargetingStrategy targeting = TargetingStrategy.ClosestBug;

        [Header("Lifespan")]
        [Tooltip("Seconds the frog lives before upgrades.")]
        [Min(1f)] public float maximumLifespan = 240f;

        [Header("Rewards and Abilities")]
        [Tooltip("Coins from bugs eaten by this frog are multiplied by this.")]
        [Min(0)] public float coinRewardMultiplier = 1f;
        [Tooltip("Text shown in the shop for the special ability.")]
        public string abilityText;
        public List<FrogAbility> abilities = new List<FrogAbility>();

        [Header("Optional Effects")]
        [Tooltip("Particle prefab that stays on the frog, such as sparkles.")]
        public ParticleSystem auraEffect;
        [Tooltip("Particle prefab played when this frog swallows a bug.")]
        public ParticleSystem eatEffect;

        public Sprite ShopIcon => shopIcon != null ? shopIcon : frogSprite;
    }
}
