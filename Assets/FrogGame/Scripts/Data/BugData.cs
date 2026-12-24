using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrogGame
{
    public enum BugAbilityType
    {
        [Tooltip("Weaves sideways. value = width in units, rate = weaves per second.")]
        ZigZag,
        [Tooltip("Ignores part of each hit. value = fraction blocked (0.2 = 20%).")]
        Armor,
        [Tooltip("Short sprints. value = speed multiplier, rate = sprints per second.")]
        Dash,
        [Tooltip("Heals over time. value = fraction of maximum health per second.")]
        Regenerate
    }

    [Serializable]
    public class BugAbility
    {
        public BugAbilityType type;
        [Tooltip("Zig Zag: width in units. Armor: fraction blocked. Dash: speed multiplier. Regenerate: fraction healed per second.")]
        [Min(0)] public float value = 1f;
        [Tooltip("Repeats per second for Zig Zag and Dash.")]
        [Min(0)] public float rate = 0.5f;
    }

    [CreateAssetMenu(menuName = "Game Data/Bug", fileName = "New Bug", order = 1)]
    public class BugData : GameDataAsset
    {
        [Header("Sprites and Animation")]
        public Sprite bugSprite;
        [Tooltip("Optional. Frames looped while flying.")]
        public Sprite[] animationFrames;
        [Min(0.1f)] public float animationFramesPerSecond = 14f;
        [Tooltip("Size of the bug. Also scales the tap area.")]
        [Min(0.1f)] public float visualScale = 1f;
        [Tooltip("Multiplies the sprite's colours, so one picture can serve several bugs.")]
        public Color tint = Color.white;
        [Tooltip("Colour of the splash when the bug dies.")]
        public Color deathColor = Color.white;

        [Header("Stats")]
        public Rarity rarity;
        [Min(0.1f)] public double health = 8;
        [Tooltip("The bug never survives more taps or swipes than this, however late the stage. Upgrades can lower it.")]
        [Min(1)] public int maximumTaps = 1;
        [Tooltip("Units per second towards the bottom.")]
        [Min(0.05f)] public float movementSpeed = 1.2f;
        [Tooltip("Tap damage taken by this bug is multiplied by this. 1 = normal, 0 = immune to taps.")]
        [Min(0)] public float manualTapDamageMultiplier = 1f;
        public List<BugAbility> abilities = new List<BugAbility>();

        [Header("Biting")]
        [Tooltip("Health a frog loses with each bite. Frogs have as much health as seconds of lifespan.")]
        [Min(0)] public float biteDamage = 5f;
        [Tooltip("Seconds between two bites.")]
        [Min(0.1f)] public float biteInterval = 1f;

        [Header("Spawning")]
        [Tooltip("Relative chance compared with the other bugs. 0 = never.")]
        [Min(0)] public float spawnWeight = 10f;
        [Tooltip("Does not appear before this stage.")]
        [Min(1)] public int firstStage = 1;

        [Tooltip("Shows the name and health at the top of the screen.")]
        public bool showBossBar;
        [Tooltip("The game-ending giant: never grows a bubble and always comes first in the boss bar.")]
        public bool isGiant;
        [Tooltip("Frogs on the dock can neither target nor hurt this bug. Only the player can: taps, swipes, flings and special attacks.")]
        public bool ignoredByFrogs;

        [Header("Rewards")]
        [Tooltip("Coins given on every kill, before multipliers.")]
        [Min(0)] public double baseCoinReward = 2;
        [Tooltip("Extra rewards, each rolled separately.")]
        public List<RewardEntry> rewards = new List<RewardEntry>();

        [Header("Optional Effects")]
        [Tooltip("Particle prefab played on death instead of the default splash.")]
        public ParticleSystem deathEffect;
        [Tooltip("Camera shake on death. 0 = none.")]
        [Range(0, 1)] public float deathShake;
    }
}
