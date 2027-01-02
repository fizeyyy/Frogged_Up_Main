using System;

namespace FroggedUp
{
    /// <summary>Everything cards can improve. Add new ones at the end, because card assets store the number.</summary>
    public enum RunStat
    {
        SwordDamage, AttackSpeed, SwordRange, CriticalChance, MaximumHealth, MoveSpeed,
        FrogDamage, FrogAttackSpeed,
        ShurikenDamage, ShurikenCount, Area, Knockback, FreezeDuration, Chains,
        SpecialSpeed, StormDuration, GodCharge,
        CoinGain,
        BombDamage, TongueDamage, GoldenSpeed
    }

    /// <summary>
    /// The upgrades of this run. Starts empty every time and is never saved. The bought upgrades of PlayerAccount are added at the start,
    /// cards during the run.
    /// </summary>
    public class RunStats
    {
        private readonly float[] bonuses = new float[Enum.GetValues(typeof(RunStat)).Length];

        public event Action<RunStat> Changed;

        /// <summary>The sum of all bonuses, for stats that are added.</summary>
        public float Bonus(RunStat stat) => bonuses[(int)stat];
        /// <summary>1 without upgrades, for stats that are multiplied.</summary>
        public float Factor(RunStat stat) => 1 + bonuses[(int)stat];

        public void Add(RunStat stat, float amount)
        {
            bonuses[(int)stat] += amount;
            Changed?.Invoke(stat);
        }

        /// <summary>Whole points instead of a share, such as +20 health.</summary>
        public static bool IsPoints(RunStat stat) => stat is RunStat.MaximumHealth or RunStat.ShurikenCount or RunStat.Chains;
    }
}
