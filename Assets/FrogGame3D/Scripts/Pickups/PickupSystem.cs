using System;
using System.Collections.Generic;
using FrogGame;
using UnityEngine;
using Random = UnityEngine.Random;

namespace FroggedUp
{
    /// <summary>Drops coins and experience from dead bugs and lets the hero collect them.</summary>
    public class PickupSystem : MonoBehaviour
    {
        /// <summary>All pickups of one kind.</summary>
        private class Pile
        {
            public readonly List<Pickup> items = new List<Pickup>();
            public ComponentPool<Pickup> pool;
            public Action<int> collected;
        }

        [SerializeField] private HeroData hero;
        [SerializeField] private Pickup coinPrefab;
        [SerializeField] private Pickup experiencePrefab;
        [Tooltip("For each kind. At this many, the oldest one is added to the newest.")]
        [SerializeField, Min(10)] private int maximumOnGround = 150;

        private readonly Pile coins = new Pile(), experience = new Pile();
        private PlayerMotor player;
        private Arena arena;

        /// <summary>Argument: the coins it was worth.</summary>
        public event Action<int> CoinsCollected;
        /// <summary>Argument: the experience it was worth.</summary>
        public event Action<int> ExperienceCollected;

        public void Initialize(EnemySystem enemies, PlayerMotor playerMotor, Arena pond)
        {
            player = playerMotor;
            arena = pond;
            coins.pool = new ComponentPool<Pickup>(coinPrefab, transform, 30);
            coins.collected = value => CoinsCollected?.Invoke(value);
            experience.pool = new ComponentPool<Pickup>(experiencePrefab, transform, 50);
            experience.collected = value => ExperienceCollected?.Invoke(value);
            enemies.Killed += enemy =>
            {
                Scatter(experience, enemy, enemy.Data.experience * enemy.RewardFactor);
                if (Random.value < enemy.Data.coinChance) Scatter(coins, enemy, enemy.CoinReward * enemy.RewardFactor);
            };
        }

        /// <summary>Splits a reward into pieces without losing any of it.</summary>
        private void Scatter(Pile pile, Enemy enemy, int value)
        {
            for (int left = Mathf.Min(enemy.Data.pieces, value); left > 0; left--)
            {
                int piece = value / left;
                value -= piece;
                Drop(pile, enemy.Position, piece, 0.8f + enemy.Data.bodyRadius * (enemy.Data.pieces > 1 ? 2 : 0));
            }
        }

        private void Drop(Pile pile, Vector3 position, int value, float spread)
        {
            if (value <= 0) return;
            if (pile.items.Count >= maximumOnGround)
            {
                // Oldest first in the list, so nothing is ever lost.
                Pickup oldest = pile.items[0];
                value += oldest.Value;
                pile.items.RemoveAt(0);
                pile.pool.Release(oldest);
            }
            Vector2 scatter = Random.insideUnitCircle * spread;
            Pickup item = pile.pool.Get();
            item.Spawn(position, arena.Clamp(position + new Vector3(scatter.x, 0, scatter.y), 0.5f), value);
            pile.items.Add(item);
        }

        public void Tick(float deltaTime)
        {
            Tick(coins, deltaTime);
            Tick(experience, deltaTime);
        }

        private void Tick(Pile pile, float deltaTime)
        {
            for (int i = pile.items.Count - 1; i >= 0; i--)
            {
                Pickup item = pile.items[i];
                if (!item.Tick(player.Position, hero.pickupRadius, deltaTime)) continue;
                pile.items.RemoveAt(i);
                pile.pool.Release(item);
                pile.collected(item.Value);
            }
        }
    }
}
