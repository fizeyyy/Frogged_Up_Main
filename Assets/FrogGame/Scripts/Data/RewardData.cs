using System;
using UnityEngine;

namespace FrogGame
{
    public enum RewardKind
    {
        [Tooltip("Adds an amount of a currency, material or collectible.")]
        Currency,
        [Tooltip("Multiplies all coin rewards for a while.")]
        TemporaryCoinMultiplier
    }

    [CreateAssetMenu(menuName = "Game Data/Reward", fileName = "New Reward", order = 2)]
    public class RewardData : GameDataAsset
    {
        [Header("Presentation")]
        [Tooltip("Optional. Falls back to the currency icon.")]
        public Sprite icon;
        [Tooltip("Show the reward popup when this is received. Leave off for very frequent rewards.")]
        public bool showPopup = true;

        [Header("Reward")]
        public RewardKind kind = RewardKind.Currency;

        [Tooltip("Currency rewards only: what is given. Create a new Currency asset to invent a new kind of reward.")]
        public CurrencyData currency;
        [Tooltip("Currency rewards only: apply coin upgrades, buffs and difficulty scaling to the amount.")]
        public bool affectedByCoinMultipliers;

        [Tooltip("Temporary multiplier only: coin rewards are multiplied by this. The entry's quantity is the duration in seconds.")]
        [Min(1)] public float coinMultiplier = 2f;

        public Sprite DisplayIcon => icon != null ? icon : currency != null ? currency.icon : null;
    }

    /// <summary>A reference to a reward with its own chance and quantity.</summary>
    [Serializable]
    public class RewardEntry
    {
        public RewardData reward;
        [Tooltip("Chance of this reward being given. 1 = always.")]
        [Range(0, 1)] public float probability = 1f;
        [Tooltip("Smallest amount given (duration in seconds for temporary multipliers).")]
        [Min(0)] public float minQuantity = 1f;
        [Tooltip("Largest amount given (duration in seconds for temporary multipliers).")]
        [Min(0)] public float maxQuantity = 1f;

        public double RollQuantity()
        {
            float max = Mathf.Max(minQuantity, maxQuantity);
            bool whole = minQuantity % 1f == 0f && max % 1f == 0f;
            return whole
                ? UnityEngine.Random.Range((int)minQuantity, (int)max + 1)
                : UnityEngine.Random.Range(minQuantity, max);
        }
    }
}
