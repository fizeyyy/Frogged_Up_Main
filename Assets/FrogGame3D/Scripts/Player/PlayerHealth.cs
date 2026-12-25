using System;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>The main frog's health. At zero the run is over.</summary>
    public class PlayerHealth : MonoBehaviour
    {
        [SerializeField] private HeroData data;
        [SerializeField] private HeroView view;

        public float Maximum { get; private set; }
        public float Current { get; private set; }
        public bool IsAlive => Current > 0;

        /// <summary>Argument: the damage taken.</summary>
        public event Action<float> Hurt;
        public event Action Died;

        public void Initialize(RunStats stats)
        {
            Current = Maximum = data.maximumHealth;
            stats.Changed += stat =>
            {
                if (stat != RunStat.MaximumHealth) return;
                float added = data.maximumHealth + stats.Bonus(stat) - Maximum;
                Maximum += added;
                // New health arrives filled.
                Heal(added);
            };
        }

        public void Heal(float amount)
        {
            if (IsAlive && amount > 0) Current = Mathf.Min(Maximum, Current + amount);
        }

        public void TakeDamage(float amount)
        {
            if (!IsAlive || amount <= 0) return;
            Current = Mathf.Max(0, Current - amount);
            view.ShowHurt();
            Hurt?.Invoke(amount);
            if (IsAlive) return;
            view.ShowDeath();
            Died?.Invoke();
        }
    }
}
