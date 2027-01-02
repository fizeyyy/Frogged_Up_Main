using System;
using UnityEngine;

namespace FroggedUp
{
    [Serializable]
    public class HeroLevelBalance
    {
        [Tooltip("Experience for the first level-up in a battle. A normal bug is worth 1.")]
        [Min(1)] public int firstLevel = 5;
        [Tooltip("Every further level needs this much more than the one before.")]
        [Min(0)] public int growth = 6;
    }

    [Serializable]
    public class GodSlashBalance
    {
        [Tooltip("Points for the first use. A kill is worth 1.")]
        [Min(1)] public float firstCost = 150;
        [Tooltip("Every use makes the next one this much more expensive.")]
        [Min(1)] public float costGrowth = 1.5f;
        [Tooltip("Extra points for a kill through a weak point.")]
        [Min(0)] public float perWeakKill = 1;
        [Min(0)] public float perGiant = 40;
        [Min(1)] public float radius = 13;
        [Tooltip("Share of a boss's full health. Normal bugs always die.")]
        [Range(0, 1)] public float giantDamage = 0.1f;
    }

    [Serializable]
    public class BladeStormBalance
    {
        [Tooltip("Seconds between two uses.")]
        [Min(0.5f)] public float cooldown = 14;
        [Min(1)] public int waves = 8;
        [Tooltip("Damage of each wave compared with a normal swing.")]
        [Min(0)] public float damage = 0.7f;
        [Tooltip("0.25 = 25% more for every further level.")]
        [Min(0)] public float damagePerLevel = 0.25f;
        [Tooltip("Reach compared with a normal swing.")]
        [Min(0.1f)] public float reach = 1.35f;
        [Min(0)] public float reachPerLevel = 0.08f;
    }

    [Serializable]
    public class WarCryBalance
    {
        [Tooltip("Seconds between two uses.")]
        [Min(0.5f)] public float cooldown = 18;
        [Min(0.1f)] public float seconds = 5;
        [Min(0)] public float secondsPerLevel = 0.5f;
        [Tooltip("Attack speed of the helper frogs. 2 = twice as fast.")]
        [Min(1)] public float speed = 2;
        [Min(0)] public float speedPerLevel = 0.25f;
    }

    [Serializable]
    public class FrogStormBalance
    {
        [Tooltip("Seconds between two uses.")]
        [Min(0.5f)] public float cooldown = 16;
        [Min(0)] public float damage = 22;
        [Tooltip("0.3 = 30% more for every further level.")]
        [Min(0)] public float damagePerLevel = 0.3f;
        [Min(0.1f)] public float radius = 2.3f;
    }

    [Serializable]
    public class FrogLevelBalance
    {
        [Tooltip("Cards for a frog until its next level can be bought.")]
        [Min(1)] public int cardsPerLevel = 5;
        [Tooltip("Gold of the battle for level 2, level 3 and so on. The number of prices decides the highest level.")]
        public int[] prices = { 300, 600 };
        [Tooltip("Seconds a frog from a card stays longer with every level.")]
        [Min(0)] public float staySeconds = 30;
        [Tooltip("0.2 = 20% more damage with every level. Also helps the frog that stays all battle.")]
        [Min(0)] public float damage = 0.2f;
    }

    [Serializable]
    public class SwarmBalance
    {
        [Tooltip("Seconds until the swarm adapts for the first time.")]
        [Min(1)] public float firstSeconds = 75;
        [Min(5)] public float seconds = 60;
        [Tooltip("Share of new bugs that carry a bubble.")]
        [Range(0, 1)] public float bubbleShare = 0.5f;
        [Tooltip("Damage of the resisted attack. 0.45 = 45% gets through.")]
        [Range(0.05f, 1)] public float resistedDamage = 0.45f;
        [Tooltip("The same for the sword, which is the player's own attack.")]
        [Range(0.05f, 1)] public float resistedSwordDamage = 0.5f;
        [Tooltip("Damage of the attack a bubble is weak to.")]
        [Min(1)] public float weakDamage = 1.75f;
        [Tooltip("Multiplies experience and coins for a kill with that attack.")]
        [Min(1)] public int weakReward = 2;
    }

    /// <summary>
    /// The one place to balance the game, like the Master Balance of the 2D game. Its inspector also lists every bug, boss, frog,
    /// card, upgrade and price, so everything can be edited on one page.
    /// </summary>
    [CreateAssetMenu(menuName = "Frogged Up 3D/Master Balance", fileName = "MasterBalance")]
    public class PondBalance : ScriptableObject
    {
        [Header("Difficulty (1 = as set in the tables below; the tutorial battles are not affected)")]
        [Tooltip("How much harder it gets, over time and from level to level. 0 = never harder, 2 = twice as steep.")]
        [Min(0)] public float difficulty = 1;
        [Min(0.01f)] public float bugHealth = 1;
        [Min(0)] public float bugDamage = 1;
        [Min(0)] public float bugSpeed = 1;
        [Tooltip("How many bugs come, and how many can be there at once. Much more than 1.5 can be slow on old phones.")]
        [Range(0.1f, 3)] public float bugCount = 1;
        [Min(0.01f)] public float bossHealth = 1;
        [Min(0)] public float bossDamage = 1;

        [Header("Economy (1 = as set in the tables below)")]
        [Tooltip("Coins collected in a battle.")]
        [Min(0)] public float coins = 1;
        [Tooltip("Prices of the hero upgrades.")]
        [Min(0.01f)] public float upgradePrices = 1;

        [Header("Battle")]
        public HeroLevelBalance heroLevels = new HeroLevelBalance();
        public GodSlashBalance godSlash = new GodSlashBalance();
        public BladeStormBalance bladeStorm = new BladeStormBalance();
        public WarCryBalance warCry = new WarCryBalance();
        public FrogStormBalance frogStorm = new FrogStormBalance();
        [Tooltip("Levels of the helper frogs. They last for one battle.")]
        public FrogLevelBalance frogLevels = new FrogLevelBalance();
        [Tooltip("The swarm learns to resist the attack the player uses most.")]
        public SwarmBalance swarm = new SwarmBalance();

        /// <param name="level">The boss level, starting at 1.</param>
        public float GetBugHealth(RunConfig run, int level, float minutes) => Grow(run.health, minutes) * GetLevelFactor(run.healthPerPond, level) * bugHealth;
        public float GetBugDamage(RunConfig run, int level, float minutes) => Grow(run.damage, minutes) * GetLevelFactor(run.damagePerPond, level) * bugDamage;
        public float GetBossHealth(RunConfig run, int level) => GetLevelFactor(run.healthPerPond, level) * bossHealth;
        public float GetBossDamage(RunConfig run, int level) => GetLevelFactor(run.damagePerPond, level) * bossDamage;

        /// <summary>Every battle starts the same. The difficulty only changes how fast it gets harder.</summary>
        private float Grow(AnimationCurve curve, float minutes)
        {
            float start = curve.Evaluate(0);
            return start + (curve.Evaluate(minutes) - start) * difficulty;
        }

        private float GetLevelFactor(float perLevel, int level) => 1 + perLevel * difficulty * (level - 1);
    }
}
