using UnityEngine;

namespace FroggedUp
{
    /// <summary>Restores health at once. Fills the offer when too few upgrades are left.</summary>
    [CreateAssetMenu(menuName = "Frogged Up 3D/Cards/Heal Card", fileName = "New Heal Card")]
    public class HealCard : RunCard
    {
        [Header("Effect")]
        [Range(0, 1)] public float share = 0.3f;

        public override int MaximumLevel => int.MaxValue;
        public override string Describe(int nextLevel) => $"Restores {Mathf.RoundToInt(share * 100)}% of your health";
        public override void Apply(CardContext context) => context.Health.Heal(context.Health.Maximum * share);
    }
}
