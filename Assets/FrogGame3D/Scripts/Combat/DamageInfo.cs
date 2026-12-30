using UnityEngine;

namespace FroggedUp
{
    /// <summary>Where a hit came from. Decides the colour of its damage number.</summary>
    public enum AttackKind { Sword, Tongue, Shuriken, Explosion, Frost, Divine }

    /// <summary>What a bug's bubble did to a hit.</summary>
    public enum BubbleEffect { None, Resisted, Weak }

    /// <summary>One hit on a bug.</summary>
    public struct DamageInfo
    {
        public AttackKind kind;
        public float amount;
        public bool critical;
        /// <summary>Filled in by EnemySystem.</summary>
        public BubbleEffect bubble;
        /// <summary>Bounced off armour. Filled in by EnemySystem.</summary>
        public bool blocked;
        /// <summary>Where the push goes. Its length does not matter.</summary>
        public Vector3 direction;
        /// <summary>Units per second.</summary>
        public float knockback;
    }
}
