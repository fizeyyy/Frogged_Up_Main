using UnityEngine;

namespace FroggedUp
{
    /// <summary>What a helper frog does when it attacks. One subclass for each kind of attack, placed on the frog's prefab.</summary>
    public abstract class HelperAttack : MonoBehaviour
    {
        protected HelperFrog Frog { get; private set; }
        protected CombatServices Services { get; private set; }

        /// <summary>While true, the frog does not start another attack.</summary>
        public virtual bool IsBusy => false;

        /// <summary>From cards for this kind of frog only. 2 = twice as fast.</summary>
        public virtual float SpeedFactor => 1;

        public virtual void Initialize(HelperFrog frog, CombatServices services)
        {
            Frog = frog;
            Services = services;
        }

        public abstract void Begin(Enemy target);
        public virtual void Tick(float deltaTime) { }
    }
}
