using System.Globalization;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Improves one stat for the rest of the run.</summary>
    [CreateAssetMenu(menuName = "Frogged Up 3D/Cards/Stat Card", fileName = "New Stat Card")]
    public class StatCard : RunCard
    {
        [Header("Effect")]
        public RunStat stat;
        [Tooltip("Added at every level. 0.2 = 20%, except for health, shurikens and chains, which are whole points.")]
        public float amount = 0.2f;
        [Tooltip("{0} is replaced by the amount.")]
        [TextArea] public string description = "+{0}%";
        [SerializeField, Min(1)] private int maximumLevel = 5;

        public override int MaximumLevel => maximumLevel;

        public override string Describe(int nextLevel) => string.Format(CultureInfo.InvariantCulture, description,
            Mathf.RoundToInt(RunStats.IsPoints(stat) ? amount : amount * 100));

        public override void Apply(CardContext context) => context.Stats.Add(stat, amount);
    }
}
