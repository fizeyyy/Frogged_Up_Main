using System;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Coins are earned in every run and make the frogs stronger. Diamonds come from bosses and player levels and buy rare things.</summary>
    public enum Currency { Coins, Diamonds }

    [Serializable]
    public struct Price
    {
        public Currency currency;
        [Tooltip("0 = free.")]
        [Min(0)] public int amount;

        public Price(Currency currency, int amount)
        {
            this.currency = currency;
            this.amount = amount;
        }
    }
}
