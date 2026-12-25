using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace FroggedUp
{
    /// <summary>
    /// The swarm learns. It counts the damage of every attack and regularly grows bubbles that resist the strongest one.
    /// Each bubble has a weak point: the attack the player owns but uses least. Kills with it are worth more.
    /// </summary>
    public class SwarmMemory : MonoBehaviour
    {
        /// <summary>Attacks the swarm can learn. The God Slash is not one of them.</summary>
        public const int Kinds = 5;

        [Header("Rhythm")]
        [Tooltip("Seconds until the first change. Not a multiple of the boss's arrival, so the two do not overlap.")]
        [SerializeField, Min(1)] private float firstSeconds = 75f;
        [SerializeField, Min(5)] private float seconds = 60f;

        [Header("Bubbles")]
        [Tooltip("Share of new bugs that carry one.")]
        [SerializeField, Range(0, 1)] private float bubbleShare = 0.6f;
        [Tooltip("Damage of the resisted attack.")]
        [SerializeField, Range(0.05f, 1)] private float resistedDamage = 0.35f;
        [Tooltip("The sword is the player's own attack and never becomes weaker than this.")]
        [SerializeField, Range(0.05f, 1)] private float resistedSwordDamage = 0.5f;
        [SerializeField, Min(1)] private float weakDamage = 1.75f;
        [Tooltip("Experience and coins for a kill with the weak attack.")]
        [SerializeField, Min(1)] private int weakReward = 2;

        private readonly float[] damage = new float[Kinds];
        private HelperSquad squad;
        private float left;

        /// <summary>False until the swarm has changed for the first time.</summary>
        public bool HasAdapted { get; private set; }
        public AttackKind Resisted { get; private set; }
        public AttackKind Weakness { get; private set; }
        /// <summary>From 0 to 1, until the next change.</summary>
        public float Progress => 1 - Mathf.Clamp01(left / seconds);
        public float GetDamage(AttackKind kind) => damage[(int)kind];

        public event Action Adapted;

        public void Initialize(EnemySystem enemies, HelperSquad helperSquad)
        {
            squad = helperSquad;
            left = firstSeconds;
            enemies.Hurt += (enemy, hit) =>
            {
                // Damage beyond the last bit of health was wasted and taught nobody anything.
                if ((int)hit.kind < Kinds) damage[(int)hit.kind] += hit.amount + Mathf.Min(0, enemy.Health);
            };
            enemies.Spawned += enemy =>
            {
                if (!HasAdapted || enemy.Data.isGiant || Random.value >= bubbleShare) return;
                enemy.GrowBubble(Resisted, Resisted == AttackKind.Sword ? resistedSwordDamage : resistedDamage, Weakness, weakDamage, weakReward);
            };
        }

        public void Tick(float deltaTime)
        {
            left -= deltaTime;
            if (left > 0) return;
            // With only the sword there would be no answer to a bubble.
            if (squad.Frogs.Count == 0) left = 5;
            else Adapt();
        }

        public void Adapt()
        {
            left = seconds;
            int favourite = -1, neglected = -1;
            for (int i = 0; i < Kinds; i++)
            {
                // Never the same attack twice in a row, so no build stays blocked.
                if (!Owns((AttackKind)i) || HasAdapted && i == (int)Resisted) continue;
                if (favourite < 0 || damage[i] > damage[favourite]) favourite = i;
            }
            for (int i = 0; i < Kinds; i++)
            {
                if (i == favourite || !Owns((AttackKind)i)) continue;
                if (neglected < 0 || damage[i] < damage[neglected]) neglected = i;
            }
            if (favourite < 0 || neglected < 0) return;
            Resisted = (AttackKind)favourite;
            Weakness = (AttackKind)neglected;
            HasAdapted = true;
            Array.Clear(damage, 0, Kinds);
            Adapted?.Invoke();
        }

        private bool Owns(AttackKind kind)
        {
            if (kind == AttackKind.Sword) return true;
            foreach (HelperFrog frog in squad.Frogs)
                if (frog.Data.attackKind == kind) return true;
            return false;
        }
    }
}
