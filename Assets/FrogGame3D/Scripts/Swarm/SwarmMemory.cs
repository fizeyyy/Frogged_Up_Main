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



        private readonly float[] damage = new float[Kinds];
        private SwarmBalance balance;
        private HelperSquad squad;
        private float left;

        /// <summary>False until the swarm has changed for the first time.</summary>
        public bool HasAdapted { get; private set; }
        public AttackKind Resisted { get; private set; }
        public AttackKind Weakness { get; private set; }
        /// <summary>From 0 to 1, until the next change.</summary>
        public float Progress => 1 - Mathf.Clamp01(left / balance.seconds);
        public float GetDamage(AttackKind kind) => damage[(int)kind];

        public event Action Adapted;
        /// <summary>The frog with the attack that bubbles were weak to has left, so new ones are weak to another.</summary>
        public event Action WeaknessChanged;

        public void Initialize(SwarmBalance swarmBalance, EnemySystem enemies, HelperSquad helperSquad)
        {
            balance = swarmBalance;
            squad = helperSquad;
            left = balance.firstSeconds;
            enemies.Hurt += (enemy, hit) =>
            {
                // Damage beyond the last bit of health was wasted and taught nobody anything.
                if ((int)hit.kind < Kinds) damage[(int)hit.kind] += hit.amount + Mathf.Min(0, enemy.Health);
            };
            squad.Left += _ =>
            {
                if (!HasAdapted || Owns(Weakness)) return;
                int next = FindNeglected((int)Resisted);
                if (next < 0) return;
                Weakness = (AttackKind)next;
                WeaknessChanged?.Invoke();
            };
            enemies.Spawned += enemy =>
            {
                if (!HasAdapted || enemy.Data.isGiant || Random.value >= balance.bubbleShare) return;
                enemy.GrowBubble(Resisted, Resisted == AttackKind.Sword ? balance.resistedSwordDamage : balance.resistedDamage, Weakness, balance.weakDamage, balance.weakReward);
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
            left = balance.seconds;
            int favourite = -1;
            for (int i = 0; i < Kinds; i++)
            {
                // Never the same attack twice in a row, so no build stays blocked.
                if (!Owns((AttackKind)i) || HasAdapted && i == (int)Resisted) continue;
                if (favourite < 0 || damage[i] > damage[favourite]) favourite = i;
            }
            int neglected = FindNeglected(favourite);
            if (favourite < 0 || neglected < 0) return;
            Resisted = (AttackKind)favourite;
            Weakness = (AttackKind)neglected;
            HasAdapted = true;
            Array.Clear(damage, 0, Kinds);
            Adapted?.Invoke();
        }

        /// <summary>The owned attack that did the least damage, or -1.</summary>
        private int FindNeglected(int except)
        {
            int neglected = -1;
            for (int i = 0; i < Kinds; i++)
            {
                if (i == except || !Owns((AttackKind)i)) continue;
                if (neglected < 0 || damage[i] < damage[neglected]) neglected = i;
            }
            return neglected;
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
