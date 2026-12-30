using System;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Restores health at once, but never above the maximum.</summary>
    [CreateAssetMenu(menuName = "Frogged Up 3D/Cards/Heal Card", fileName = "New Heal Card")]
    public class HealCard : RunCard
    {
        [Header("Effect")]
        [Tooltip("Health points restored. 0 = use the share instead.")]
        [Min(0)] public int points;
        [Tooltip("Part of the maximum health that is restored.")]
        [Range(0, 1)] public float share = 0.3f;

        public override int MaximumLevel => int.MaxValue;
        public override string Describe(int nextLevel, Predicate<RunCard> isOwned) => points > 0
            ? $"Restores {points} health"
            : $"Restores {Mathf.RoundToInt(share * 100)}% of your health";
        public override void Apply(CardContext context) => context.Health.Heal(points > 0 ? points : context.Health.Maximum * share);
    }
}
