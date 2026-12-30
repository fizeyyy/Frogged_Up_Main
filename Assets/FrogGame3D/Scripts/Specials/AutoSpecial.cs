using System;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>A special attack that fires whenever it is recharged and there is something to hit.</summary>
    public abstract class AutoSpecial : MonoBehaviour
    {
        [SerializeField] private Sprite icon;
        [Tooltip("Seconds until the first use after unlocking.")]
        [SerializeField, Min(0)] private float firstDelay = 2f;

        private Action fired;
        private float left;

        protected SpecialContext Context { get; private set; }

        public abstract SpecialKind Kind { get; }
        /// <summary>Seconds between two uses.</summary>
        protected abstract float Cooldown { get; }
        public Sprite Icon => icon;
        /// <summary>0 = locked.</summary>
        public int Level { get; private set; }
        /// <summary>From 0 to 1.</summary>
        public float Charge => Level == 0 ? 0 : 1 - Mathf.Clamp01(left / Cooldown);
        /// <summary>While true, it does not recharge.</summary>
        protected virtual bool IsActive => false;

        /// <summary>1 at the first level, then more by a share for every further one.</summary>
        protected float Growth(float perLevel) => 1 + perLevel * (Mathf.Max(1, Level) - 1);

        public void Initialize(SpecialContext context, Action onFired)
        {
            Context = context;
            fired = onFired;
        }

        public void Upgrade()
        {
            if (Level++ == 0) left = firstDelay;
        }

        public void Tick(float deltaTime)
        {
            if (Level == 0) return;
            if (IsActive)
            {
                TickActive(deltaTime);
                return;
            }
            left -= deltaTime * Context.Services.Stats.Factor(RunStat.SpecialSpeed);
            if (left > 0) return;
            if (!TryFire())
            {
                // Stays ready, but does not search in every frame.
                left = 0.2f;
                return;
            }
            left = Cooldown;
            fired();
        }

        /// <summary>Returns false when there is nothing to hit.</summary>
        protected abstract bool TryFire();
        protected virtual void TickActive(float deltaTime) { }
    }
}
