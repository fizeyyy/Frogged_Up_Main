using System;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Turns collected experience into hero levels.</summary>
    public class ExperienceSystem : MonoBehaviour
    {
        [Tooltip("Experience for the first level-up. A normal bug is worth 1.")]
        [SerializeField, Min(1)] private int firstLevel = 5;
        [Tooltip("Every further level needs this much more than the one before.")]
        [SerializeField, Min(0)] private int growth = 4;

        public int Level { get; private set; } = 1;
        public int Current { get; private set; }
        public int Needed => firstLevel + growth * (Level - 1);

        /// <summary>Raised once for every level, even when one pickup is worth several.</summary>
        public event Action LeveledUp;

        public void Initialize(PickupSystem pickups) => pickups.ExperienceCollected += Add;

        public void Add(int amount)
        {
            Current += amount;
            while (Current >= Needed)
            {
                Current -= Needed;
                Level++;
                LeveledUp?.Invoke();
            }
        }
    }
}
