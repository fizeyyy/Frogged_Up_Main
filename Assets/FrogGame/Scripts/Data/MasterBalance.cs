using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrogGame
{
    [Serializable]
    public class PowerBalance
    {
        public HeroPower power;
        [Tooltip("The attack is locked before this stage.")]
        [Min(1)] public int unlockStage = 1;
        [Tooltip("Energy per use. Not used by the God Slash, which recharges with time.")]
        [Min(0)] public float energyCost = 50;
    }

    /// <summary>
    /// The one place to balance the game. Its inspector also lists every frog, upgrade and bug, so unlock stages,
    /// prices and strengths can all be edited on one page.
    /// </summary>
    [CreateAssetMenu(menuName = "Game Data/Config/Master Balance", fileName = "MasterBalance", order = 23)]
    public class MasterBalance : ScriptableObject
    {
        [Header("Stages")]
        [Tooltip("Seconds of play per stage.")]
        [Min(1)] public float secondsPerStage = 60f;
        [Tooltip("Scales every growth value below. 0 = the game never gets harder, 1 = normal, 2 = twice as steep.")]
        [Min(0)] public float difficulty = 1f;

        [Header("Growth Per Stage (0.05 = +5%)")]
        [Tooltip("Bug health. Multiplies up: 0.1 = x1.1, x1.21, ... Taps per bug never exceed the bug's Maximum Taps.")]
        [Min(0)] public float healthPerStage = 0.12f;
        [Tooltip("Bugs per second.")]
        [Min(0)] public float spawnRatePerStage = 0.06f;
        [Min(0)] public float bitePerStage = 0.05f;
        [Min(0)] public float speedPerStage = 0.015f;
        [Tooltip("Coins per bug.")]
        [Min(0)] public float coinsPerStage = 0.06f;

        [Header("Limits")]
        [Tooltip("Seconds between bugs in stage 1.")]
        [Min(0.05f)] public float startingSpawnInterval = 0.8f;
        [Min(1)] public float maximumSpawnRateMultiplier = 3f;
        [Min(1)] public float maximumSpeedMultiplier = 1.5f;

        [Header("Main Frog")]
        [Tooltip("Health before upgrades.")]
        [Min(1)] public float mainFrogHealth = 300f;

        [Header("Hype (the player's attacks fire up the frogs)")]
        [Tooltip("Frog attack speed while the player does nothing. 1 = normal.")]
        [Range(0, 1)] public float dozingFrogSpeed = 0.35f;
        [Tooltip("Frog attack speed at full hype.")]
        [Min(1)] public float hypedFrogSpeed = 1.6f;
        [Tooltip("Share of the hype bar filled by every bug the player hits.")]
        [Range(0, 1)] public float hypePerHit = 0.07f;
        [Range(0, 1)] public float hypePerSpecialAttack = 0.35f;
        [Tooltip("How slowly hype fades. It fades faster the fuller the bar is, so each pace of tapping has its own level.")]
        [Min(0.5f)] public float hypeFadeSeconds = 7f;

        [Header("Giant Beetle")]
        [Tooltip("Seconds into a session before the first giant.")]
        [Min(0)] public float firstGiantDelay = 40f;
        [Tooltip("Seconds between a giant's death and the next one.")]
        [Min(0)] public float giantDelay = 40f;

        [Header("Swarm (bubbles that block one attack)")]
        [Tooltip("The swarm starts to learn in this stage.")]
        [Min(1)] public int swarmStage = 4;
        [Tooltip("Seconds between two changes of what the swarm blocks.")]
        [Min(5)] public float swarmSeconds = 40f;

        [Header("Special Attacks")]
        public List<PowerBalance> specialAttacks = new List<PowerBalance>();
        [Tooltip("Seconds until the God Slash can be used again.")]
        [Min(1)] public float godSlashCooldown = 90f;

        public double GetHealthMultiplier(int stage) => Math.Pow(1 + healthPerStage * difficulty, stage - 1);
        public double GetCoinMultiplier(int stage) => Grow(coinsPerStage, stage);
        public float GetBiteMultiplier(int stage) => (float)Grow(bitePerStage, stage);
        public float GetSpeedMultiplier(int stage) => (float)Math.Min(Grow(speedPerStage, stage), maximumSpeedMultiplier);
        public float GetSpawnRateMultiplier(int stage) => (float)Math.Min(Grow(spawnRatePerStage, stage), maximumSpawnRateMultiplier);

        private double Grow(float perStage, int stage) => 1 + (stage - 1) * (double)perStage * difficulty;

        public PowerBalance GetPower(HeroPower power)
        {
            foreach (PowerBalance entry in specialAttacks)
                if (entry.power == power) return entry;
            Debug.LogError($"Master Balance has no entry for the special attack {power}.", this);
            return new PowerBalance { power = power };
        }
    }
}
